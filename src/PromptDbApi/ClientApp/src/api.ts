import type {
  AskRequest,
  AskResponse,
  CodexIntegrationStatus,
  CodexLoginStartResponse,
  Dataset,
  OpenAiIntegrationStatus,
  PreviewRowsResponse,
  UploadResponse,
} from './types';

async function readJson<T>(response: Response): Promise<T> {
  const text = await response.text();
  const contentType = response.headers.get('content-type') ?? '';
  const expectsJson = contentType.includes('json');
  let body: unknown = null;

  if (text && expectsJson) {
    body = JSON.parse(text);
  }

  if (!response.ok) {
    const responseMessage = isRecord(body)
      ? stringValue(body.error) ?? stringValue(body.answer)
      : null;
    const textFallback = text && !expectsJson ? text.trim() : null;
    const message = responseMessage ?? textFallback ?? `Request failed with ${response.status}`;
    throw new Error(message);
  }

  if (text && !expectsJson) {
    throw new Error(`Expected JSON but received ${contentType || 'unknown content type'}.`);
  }

  return body as T;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function stringValue(value: unknown): string | null {
  return typeof value === 'string' && value.trim().length > 0 ? value : null;
}

export async function uploadDataset(file: File, datasetName: string): Promise<UploadResponse> {
  const form = new FormData();
  form.append('file', file);
  form.append('datasetName', datasetName);

  return readJson<UploadResponse>(await fetch('/api/datasets/upload', {
    method: 'POST',
    body: form,
  }));
}

export async function getDataset(datasetId: string): Promise<Dataset> {
  return readJson<Dataset>(await fetch(`/api/datasets/${encodeURIComponent(datasetId)}`));
}

export async function getPreviewRows(datasetId: string, tableId: string, limit = 50): Promise<PreviewRowsResponse> {
  const query = new URLSearchParams({ limit: String(limit) });
  return readJson<PreviewRowsResponse>(
    await fetch(`/api/datasets/${encodeURIComponent(datasetId)}/tables/${encodeURIComponent(tableId)}/rows?${query}`),
  );
}

export async function askDataset(datasetId: string, request: AskRequest): Promise<AskResponse> {
  return readJson<AskResponse>(await fetch(`/api/datasets/${encodeURIComponent(datasetId)}/ask`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(request),
  }));
}

export async function getOpenAiIntegrationStatus(): Promise<OpenAiIntegrationStatus> {
  return readJson<OpenAiIntegrationStatus>(await fetch('/api/integrations/openai'));
}

export async function getCodexIntegrationStatus(): Promise<CodexIntegrationStatus> {
  return readJson<CodexIntegrationStatus>(await fetch('/api/integrations/codex'));
}

export async function startCodexChatGptLogin(): Promise<CodexLoginStartResponse> {
  return readJson<CodexLoginStartResponse>(await fetch('/api/integrations/codex/chatgpt/start', {
    method: 'POST',
  }));
}

export async function startCodexDeviceCodeLogin(): Promise<CodexLoginStartResponse> {
  return readJson<CodexLoginStartResponse>(await fetch('/api/integrations/codex/chatgpt/device-code/start', {
    method: 'POST',
  }));
}

export async function saveCodexApiKey(apiKey: string): Promise<CodexIntegrationStatus> {
  return readJson<CodexIntegrationStatus>(await fetch('/api/integrations/codex/api-key', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ apiKey }),
  }));
}

export async function logoutCodex(): Promise<void> {
  const response = await fetch('/api/integrations/codex/logout', {
    method: 'POST',
  });

  if (!response.ok) {
    await readJson<unknown>(response);
  }
}

export async function saveOpenAiApiKey(apiKey: string): Promise<OpenAiIntegrationStatus> {
  return readJson<OpenAiIntegrationStatus>(await fetch('/api/integrations/openai/api-key', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ apiKey }),
  }));
}

export async function deleteOpenAiApiKey(): Promise<void> {
  const response = await fetch('/api/integrations/openai/api-key', {
    method: 'DELETE',
  });

  if (!response.ok) {
    await readJson<unknown>(response);
  }
}
