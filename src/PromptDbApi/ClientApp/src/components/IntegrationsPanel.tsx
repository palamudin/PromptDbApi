import { useState, type FormEvent } from 'react';
import type { OpenAiIntegrationStatus } from '../types';

interface IntegrationsPanelProps {
  status: OpenAiIntegrationStatus | null;
  isSaving: boolean;
  onSaveOpenAiKey: (apiKey: string) => void;
  onClearOpenAiKey: () => void;
}

export function IntegrationsPanel({
  status,
  isSaving,
  onSaveOpenAiKey,
  onClearOpenAiKey,
}: IntegrationsPanelProps) {
  const [apiKey, setApiKey] = useState('');
  const canSave = apiKey.trim().length > 0 && !isSaving;
  const sourceLabel = status?.source === 'tenant'
    ? 'tenant key'
    : status?.source === 'environment'
      ? 'environment key'
      : 'not configured';

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSave) {
      return;
    }

    onSaveOpenAiKey(apiKey.trim());
    setApiKey('');
  }

  return (
    <section className="workspace-panel integrations-panel" aria-labelledby="integrations-title">
      <div className="panel-heading">
        <div>
          <h1 id="integrations-title">Integrations</h1>
          <p>Planner provider keys</p>
        </div>
        <span className="mode-chip">{status?.configured ? 'Connected' : 'Not connected'}</span>
      </div>

      <div className="integration-grid">
        <section className="integration-block" aria-labelledby="openai-title">
          <div className="integration-heading">
            <div>
              <h2 id="openai-title">OpenAI</h2>
              <p>{status?.model ?? 'gpt-5.4-mini'} · {sourceLabel}</p>
            </div>
            <span className="status-pill">{status?.authority ?? 'read_only_query_planning'}</span>
          </div>

          <form className="secret-form" onSubmit={handleSubmit}>
            <label>
              <span>API key</span>
              <input
                className="form-control"
                type="password"
                autoComplete="off"
                spellCheck={false}
                value={apiKey}
                placeholder={status?.configured ? 'Configured server-side' : 'sk-...'}
                onChange={(event) => setApiKey(event.target.value)}
              />
            </label>
            <div className="integration-actions">
              <button
                type="submit"
                className="btn btn-primary action-button"
                disabled={!canSave}
              >
                {isSaving ? 'Saving' : 'Save key'}
              </button>
              <button
                type="button"
                className="btn btn-outline-secondary action-button"
                disabled={isSaving || !status?.configured || status.source === 'environment'}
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
