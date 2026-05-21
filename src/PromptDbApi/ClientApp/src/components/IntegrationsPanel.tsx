import { useState, type FormEvent } from 'react';
import type { CodexIntegrationStatus, CodexLoginStartResponse, OpenAiIntegrationStatus } from '../types';

interface IntegrationsPanelProps {
  codexStatus: CodexIntegrationStatus | null;
  codexLogin: CodexLoginStartResponse | null;
  openAiStatus: OpenAiIntegrationStatus | null;
  isSavingOpenAi: boolean;
  isConnectingCodex: boolean;
  onRefresh: () => void;
  onStartCodexChatGptLogin: () => void;
  onStartCodexDeviceCodeLogin: () => void;
  onSaveCodexApiKey: (apiKey: string) => void;
  onLogoutCodex: () => void;
  onSaveOpenAiKey: (apiKey: string) => void;
  onClearOpenAiKey: () => void;
}

export function IntegrationsPanel({
  codexStatus,
  codexLogin,
  openAiStatus,
  isSavingOpenAi,
  isConnectingCodex,
  onRefresh,
  onStartCodexChatGptLogin,
  onStartCodexDeviceCodeLogin,
  onSaveCodexApiKey,
  onLogoutCodex,
  onSaveOpenAiKey,
  onClearOpenAiKey,
}: IntegrationsPanelProps) {
  const [openAiApiKey, setOpenAiApiKey] = useState('');
  const [codexApiKey, setCodexApiKey] = useState('');
  const canSaveOpenAi = openAiApiKey.trim().length > 0 && !isSavingOpenAi;
  const canSaveCodexApiKey = codexApiKey.trim().length > 0 && !isConnectingCodex;
  const openAiSourceLabel = openAiStatus?.source === 'tenant'
    ? 'tenant key'
    : openAiStatus?.source === 'environment'
      ? 'environment key'
      : 'not configured';
  const codexSourceLabel = getCodexSourceLabel(codexStatus);
  const codexConnectionLabel = getCodexConnectionLabel(codexStatus);
  const activeProvider = codexStatus?.configured
    ? codexConnectionLabel
    : openAiStatus?.configured
      ? 'OpenAI API key'
      : 'local deterministic planner';

  function handleOpenAiSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSaveOpenAi) {
      return;
    }

    onSaveOpenAiKey(openAiApiKey.trim());
    setOpenAiApiKey('');
  }

  function handleCodexApiKeySubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSaveCodexApiKey) {
      return;
    }

    onSaveCodexApiKey(codexApiKey.trim());
    setCodexApiKey('');
  }

  return (
    <section className="workspace-panel integrations-panel" aria-labelledby="integrations-title">
      <div className="panel-heading">
        <div>
          <h1 id="integrations-title">Integrations</h1>
          <p>Planner authentication</p>
        </div>
        <div className="panel-heading-actions">
          <span className={`mode-chip ${codexStatus?.configured || openAiStatus?.configured ? 'is-connected' : ''}`}>
            {activeProvider}
          </span>
          <button type="button" className="btn btn-outline-secondary action-button" onClick={onRefresh}>
            Refresh
          </button>
        </div>
      </div>

      <div className="integration-grid">
        <section className="integration-block priority-block" aria-labelledby="codex-title">
          <div className="integration-heading">
            <div>
              <h2 id="codex-title">ChatGPT / Codex</h2>
              <p>{codexSourceLabel} · {codexStatus?.planType ?? 'plan pending'}</p>
            </div>
            <span className={`connection-indicator ${codexStatus?.configured ? 'is-connected' : ''}`}>
              <span aria-hidden="true" />
              {codexStatus?.configured ? 'Connected' : codexStatus?.available ? 'Ready' : 'Unavailable'}
            </span>
          </div>

          {codexStatus?.error ? (
            <div className="integration-warning">{codexStatus.error}</div>
          ) : null}

          <div className="integration-actions">
            <button
              type="button"
              className="btn btn-primary action-button"
              disabled={isConnectingCodex}
              onClick={onStartCodexChatGptLogin}
            >
              {isConnectingCodex ? 'Connecting' : 'Connect ChatGPT'}
            </button>
            <button
              type="button"
              className="btn btn-outline-secondary action-button"
              disabled={isConnectingCodex}
              onClick={onStartCodexDeviceCodeLogin}
            >
              Device code
            </button>
            <button
              type="button"
              className="btn btn-outline-secondary action-button"
              disabled={isConnectingCodex || !codexStatus?.configured}
              onClick={onLogoutCodex}
            >
              Logout
            </button>
          </div>

          {codexLogin ? (
            <div className="device-login-box">
              {codexLogin.authUrl ? (
                <a href={codexLogin.authUrl} target="_blank" rel="noreferrer">Open ChatGPT login</a>
              ) : null}
              {codexLogin.verificationUrl ? (
                <a href={codexLogin.verificationUrl} target="_blank" rel="noreferrer">
                  {codexLogin.verificationUrl}
                </a>
              ) : null}
              {codexLogin.userCode ? (
                <strong>{codexLogin.userCode}</strong>
              ) : null}
            </div>
          ) : null}

          <form className="secret-form compact-secret-form" onSubmit={handleCodexApiKeySubmit}>
            <label>
              <span>Codex API key fallback</span>
              <input
                className="form-control"
                type="password"
                autoComplete="off"
                spellCheck={false}
                value={codexApiKey}
                placeholder={codexStatus?.authMode === 'apiKey' ? 'Configured in Codex' : 'sk-...'}
                onChange={(event) => setCodexApiKey(event.target.value)}
              />
            </label>
            <button
              type="submit"
              className="btn btn-outline-secondary action-button"
              disabled={!canSaveCodexApiKey}
            >
              Save to Codex
            </button>
          </form>

          <div className="integration-note">
            ChatGPT/Codex authentication takes precedence over standalone OpenAI API keys.
          </div>
        </section>

        <section className="integration-block" aria-labelledby="openai-title">
          <div className="integration-heading">
            <div>
              <h2 id="openai-title">OpenAI</h2>
              <p>{openAiStatus?.model ?? 'gpt-5.4-mini'} · {openAiSourceLabel}</p>
            </div>
            <span className={`connection-indicator ${openAiStatus?.configured ? 'is-connected' : ''}`}>
              <span aria-hidden="true" />
              {openAiStatus?.configured ? 'Connected fallback' : 'Optional'}
            </span>
          </div>

          <form className="secret-form" onSubmit={handleOpenAiSubmit}>
            <label>
              <span>API key</span>
              <input
                className="form-control"
                type="password"
                autoComplete="off"
                spellCheck={false}
                value={openAiApiKey}
                placeholder={openAiStatus?.configured ? 'Configured server-side' : 'sk-...'}
                onChange={(event) => setOpenAiApiKey(event.target.value)}
              />
            </label>
            <div className="integration-actions">
              <button
                type="submit"
                className="btn btn-primary action-button"
                disabled={!canSaveOpenAi}
              >
                {isSavingOpenAi ? 'Saving' : 'Save key'}
              </button>
              <button
                type="button"
                className="btn btn-outline-secondary action-button"
                disabled={isSavingOpenAi || !openAiStatus?.configured || openAiStatus.source === 'environment'}
                onClick={onClearOpenAiKey}
              >
                Clear key
              </button>
            </div>
          </form>

          <div className="integration-note">
            <strong>Authority:</strong> LLM proposes read-only SQL only. Validation and execution stay local.
          </div>
        </section>
      </div>
    </section>
  );
}

function getCodexSourceLabel(status: CodexIntegrationStatus | null) {
  if (!status) {
    return 'checking';
  }

  if (!status.available) {
    return 'unavailable';
  }

  if (status.source === 'chatgpt') {
    return status.email ? `ChatGPT ${status.email}` : 'ChatGPT account';
  }

  if (status.source === 'apikey' || status.authMode === 'apiKey') {
    return 'Codex API key';
  }

  return 'not configured';
}

function getCodexConnectionLabel(status: CodexIntegrationStatus | null) {
  if (!status?.configured) {
    return 'local deterministic planner';
  }

  if (status.source === 'chatgpt') {
    return status.email ? `ChatGPT: ${status.email}` : 'ChatGPT: account';
  }

  if (status.source === 'apikey' || status.authMode === 'apiKey') {
    return 'Codex: API key';
  }

  return 'Codex: connected';
}
