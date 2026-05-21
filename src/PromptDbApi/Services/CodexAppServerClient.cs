using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

namespace PromptDbApi.Services;

public sealed class CodexAppServerClient : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConfiguration _configuration;
    private readonly ILogger<CodexAppServerClient> _logger;
    private readonly SemaphoreSlim _startLock = new(1, 1);
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly SemaphoreSlim _turnLock = new(1, 1);
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> _pendingRequests = new();
    private int _nextId;
    private Process? _process;
    private StreamWriter? _stdin;
    private TurnRunState? _activeTurn;
    private bool _initialized;

    public CodexAppServerClient(IConfiguration configuration, ILogger<CodexAppServerClient> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<JsonElement> RequestAsync(string method, object? parameters, CancellationToken cancellationToken)
    {
        await EnsureStartedAsync(cancellationToken);
        return await SendRequestAsync(method, parameters, cancellationToken);
    }

    public async Task<CodexTurnResult> RunTurnAsync(
        object threadStartParameters,
        Func<string, object> turnStartParameters,
        CancellationToken cancellationToken)
    {
        await _turnLock.WaitAsync(cancellationToken);
        try
        {
            await EnsureStartedAsync(cancellationToken);
            var threadResult = await SendRequestAsync("thread/start", threadStartParameters, cancellationToken);
            var threadId = threadResult.GetProperty("thread").GetProperty("id").GetString()
                ?? throw new InvalidOperationException("Codex app-server did not return a thread id.");

            var turnState = new TurnRunState(threadId);
            _activeTurn = turnState;
            try
            {
                var turnResult = await SendRequestAsync("turn/start", turnStartParameters(threadId), cancellationToken);
                var turnId = turnResult.GetProperty("turn").GetProperty("id").GetString()
                    ?? throw new InvalidOperationException("Codex app-server did not return a turn id.");
                turnState.SetTurnId(turnId);
                await turnState.Completed.Task.WaitAsync(cancellationToken);

                return new CodexTurnResult(
                    turnId,
                    turnState.Status ?? "unknown",
                    turnState.Error,
                    turnState.CompletedItems.ToArray());
            }
            finally
            {
                _activeTurn = null;
            }
        }
        finally
        {
            _turnLock.Release();
        }
    }

    private async Task EnsureStartedAsync(CancellationToken cancellationToken)
    {
        if (_initialized && _process is { HasExited: false })
        {
            return;
        }

        await _startLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized && _process is { HasExited: false })
            {
                return;
            }

            if (_process is not null)
            {
                await StopProcessAsync();
            }

            var executablePath = _configuration["Codex:ExecutablePath"] ?? "codex";
            var startInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("app-server");

            _process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start Codex app-server.");
            _stdin = _process.StandardInput;
            _initialized = false;

            _ = Task.Run(ReadStdoutAsync, CancellationToken.None);
            _ = Task.Run(ReadStderrAsync, CancellationToken.None);

            await SendRequestAsync("initialize", new
            {
                clientInfo = new
                {
                    name = "promptdbapi",
                    title = "PromptDbApi",
                    version = "0.1.0"
                },
                capabilities = new
                {
                    optOutNotificationMethods = new[]
                    {
                        "item/agentMessage/delta",
                        "item/reasoning/summaryTextDelta",
                        "item/reasoning/textDelta",
                        "item/commandExecution/outputDelta"
                    }
                }
            }, cancellationToken, skipStartCheck: true);
            await SendNotificationAsync("initialized", new { }, cancellationToken);
            _initialized = true;
        }
        catch
        {
            await StopProcessAsync();
            throw;
        }
        finally
        {
            _startLock.Release();
        }
    }

    private async Task<JsonElement> SendRequestAsync(
        string method,
        object? parameters,
        CancellationToken cancellationToken,
        bool skipStartCheck = false)
    {
        if (!skipStartCheck && (_stdin is null || _process is null || _process.HasExited))
        {
            throw new InvalidOperationException("Codex app-server is not running.");
        }

        var requestId = Interlocked.Increment(ref _nextId);
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_pendingRequests.TryAdd(requestId, completion))
        {
            throw new InvalidOperationException("Could not track Codex app-server request.");
        }

        using var cancellationRegistration = cancellationToken.Register(() =>
        {
            if (_pendingRequests.TryRemove(requestId, out var pending))
            {
                pending.TrySetCanceled(cancellationToken);
            }
        });

        await WriteMessageAsync(new
        {
            method,
            id = requestId,
            @params = parameters ?? new { }
        }, cancellationToken);

        return await completion.Task.WaitAsync(cancellationToken);
    }

    private async Task SendNotificationAsync(string method, object? parameters, CancellationToken cancellationToken)
    {
        await WriteMessageAsync(new
        {
            method,
            @params = parameters ?? new { }
        }, cancellationToken);
    }

    private async Task WriteMessageAsync(object message, CancellationToken cancellationToken)
    {
        if (_stdin is null)
        {
            throw new InvalidOperationException("Codex app-server stdin is unavailable.");
        }

        var line = JsonSerializer.Serialize(message, JsonOptions);
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await _stdin.WriteLineAsync(line.AsMemory(), cancellationToken);
            await _stdin.FlushAsync(cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task ReadStdoutAsync()
    {
        var process = _process;
        if (process is null)
        {
            return;
        }

        try
        {
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                JsonElement message;
                try
                {
                    using var document = JsonDocument.Parse(line);
                    message = document.RootElement.Clone();
                }
                catch (JsonException exception)
                {
                    _logger.LogWarning(exception, "Codex app-server emitted invalid JSON.");
                    continue;
                }

                HandleMessage(message);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Codex app-server stdout reader stopped unexpectedly.");
        }
    }

    private async Task ReadStderrAsync()
    {
        var process = _process;
        if (process is null)
        {
            return;
        }

        try
        {
            while (await process.StandardError.ReadLineAsync() is { } line)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    _logger.LogDebug("Codex app-server: {Line}", line);
                }
            }
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "Codex app-server stderr reader stopped unexpectedly.");
        }
    }

    private void HandleMessage(JsonElement message)
    {
        if (message.TryGetProperty("id", out var idElement) &&
            idElement.ValueKind == JsonValueKind.Number &&
            idElement.TryGetInt32(out var requestId) &&
            _pendingRequests.TryRemove(requestId, out var pending))
        {
            if (message.TryGetProperty("error", out var error))
            {
                pending.TrySetException(new InvalidOperationException(ReadErrorMessage(error)));
                return;
            }

            var result = message.TryGetProperty("result", out var resultElement)
                ? resultElement.Clone()
                : JsonSerializer.SerializeToElement(new { }, JsonOptions);
            pending.TrySetResult(result);
            return;
        }

        HandleNotification(message);
    }

    private void HandleNotification(JsonElement message)
    {
        if (!message.TryGetProperty("method", out var methodElement) ||
            methodElement.ValueKind != JsonValueKind.String)
        {
            return;
        }

        var method = methodElement.GetString();
        if (!message.TryGetProperty("params", out var parameters))
        {
            return;
        }

        var activeTurn = _activeTurn;
        if (activeTurn is null)
        {
            return;
        }

        var threadId = TryGetString(parameters, "threadId");
        if (!string.Equals(threadId, activeTurn.ThreadId, StringComparison.Ordinal))
        {
            return;
        }

        if (string.Equals(method, "item/completed", StringComparison.Ordinal) &&
            parameters.TryGetProperty("item", out var item))
        {
            var turnId = TryGetString(parameters, "turnId");
            if (activeTurn.TurnId is null || string.Equals(turnId, activeTurn.TurnId, StringComparison.Ordinal))
            {
                activeTurn.CompletedItems.Add(item.Clone());
            }

            return;
        }

        if (string.Equals(method, "turn/completed", StringComparison.Ordinal) &&
            parameters.TryGetProperty("turn", out var turn))
        {
            var turnId = TryGetString(turn, "id");
            if (!string.Equals(turnId, activeTurn.TurnId, StringComparison.Ordinal))
            {
                return;
            }

            activeTurn.Status = TryGetString(turn, "status");
            activeTurn.Error = turn.TryGetProperty("error", out var error) && error.ValueKind is not JsonValueKind.Null
                ? ReadErrorMessage(error)
                : null;
            activeTurn.Completed.TrySetResult();
        }
    }

    private static string? TryGetString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static string ReadErrorMessage(JsonElement error)
    {
        if (error.ValueKind == JsonValueKind.String)
        {
            return error.GetString() ?? "Codex app-server error.";
        }

        if (error.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
        {
            return message.GetString() ?? "Codex app-server error.";
        }

        return error.GetRawText();
    }

    private async Task StopProcessAsync()
    {
        _initialized = false;
        foreach (var pending in _pendingRequests.ToArray())
        {
            if (_pendingRequests.TryRemove(pending.Key, out var completion))
            {
                completion.TrySetException(new InvalidOperationException("Codex app-server stopped."));
            }
        }

        if (_process is { HasExited: false } process)
        {
            try
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
            catch (Exception exception)
            {
                _logger.LogDebug(exception, "Could not stop Codex app-server cleanly.");
            }
        }

        _stdin = null;
        _process?.Dispose();
        _process = null;
    }

    public async ValueTask DisposeAsync()
    {
        await StopProcessAsync();
        _startLock.Dispose();
        _writeLock.Dispose();
        _turnLock.Dispose();
    }

    private sealed class TurnRunState
    {
        public TurnRunState(string threadId)
        {
            ThreadId = threadId;
        }

        public string ThreadId { get; }

        public string? TurnId { get; private set; }

        public string? Status { get; set; }

        public string? Error { get; set; }

        public List<JsonElement> CompletedItems { get; } = [];

        public TaskCompletionSource Completed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void SetTurnId(string turnId)
        {
            TurnId = turnId;
        }
    }
}

public sealed record CodexTurnResult(
    string TurnId,
    string Status,
    string? Error,
    IReadOnlyList<JsonElement> CompletedItems);
