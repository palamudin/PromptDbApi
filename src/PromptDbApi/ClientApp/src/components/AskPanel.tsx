import { useState, type FormEvent, type KeyboardEvent } from 'react';
import type { AskResponse, Dataset } from '../types';
import { DataTable } from './DataTable';

interface AskPanelProps {
  dataset: Dataset | null;
  isAsking: boolean;
  response: AskResponse | null;
  onAsk: (question: string) => void;
}

export function AskPanel({ dataset, isAsking, response, onAsk }: AskPanelProps) {
  const [question, setQuestion] = useState('Which customer spent the most?');
  const canAsk = Boolean(dataset && !isAsking && question.trim().length > 0);

  function submitQuestion() {
    if (!canAsk) {
      return;
    }

    onAsk(question.trim());
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    submitQuestion();
  }

  function handleQuestionKeyDown(event: KeyboardEvent<HTMLTextAreaElement>) {
    if (event.key !== 'Enter' || event.shiftKey) {
      return;
    }

    event.preventDefault();
    submitQuestion();
  }

  return (
    <section className="workspace-panel ask-panel" aria-labelledby="ask-title">
      <div className="panel-heading">
        <div>
          <h1 id="ask-title">Ask this dataset</h1>
          <p>{dataset ? `Querying ${dataset.name}` : 'Upload a dataset before asking questions.'}</p>
        </div>
        <span className="mode-chip">Read-only</span>
      </div>

      <form className="prompt-form" onSubmit={handleSubmit}>
        <label className="prompt-box">
          <span>Prompt</span>
          <textarea
            className="form-control"
            rows={4}
            value={question}
            onChange={(event) => setQuestion(event.target.value)}
            onKeyDown={handleQuestionKeyDown}
          />
        </label>

        <div className="prompt-actions">
          <button
            type="submit"
            className="btn btn-primary action-button"
            disabled={!canAsk}
          >
            {isAsking ? 'Asking' : 'Ask'}
          </button>
        </div>
      </form>

      <div className="answer-grid">
        <div className="answer-block">
          <h2>Answer</h2>
          <p>{response?.answer ?? 'No answer yet.'}</p>
          <span className="confidence-label">Confidence: {response?.confidence ?? 'none'}</span>
        </div>
        <div className="answer-block sql-block">
          <h2>Generated SQL</h2>
          <pre>{response?.sql ?? 'SQL will appear after a prompt is accepted.'}</pre>
        </div>
      </div>

      {response && response.warnings.length > 0 ? (
        <div className="alert alert-warning compact-alert">
          {response.warnings.join(' ')}
        </div>
      ) : null}

      <div className="subsection-heading">
        <h2>Rows</h2>
        <span>{response?.rows.length ?? 0} returned rows</span>
      </div>
      <DataTable rows={response?.rows ?? []} emptyText="No query rows yet." />
    </section>
  );
}
