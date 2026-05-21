import type { Dataset, PreviewRowsResponse } from '../types';
import { DataTable } from './DataTable';

interface DatasetPanelProps {
  dataset: Dataset | null;
  preview: PreviewRowsResponse | null;
  onRefreshPreview: () => void;
}

export function DatasetPanel({ dataset, preview, onRefreshPreview }: DatasetPanelProps) {
  const table = dataset?.tables[0] ?? null;

  return (
    <section className="workspace-panel" aria-labelledby="schema-title">
      <div className="panel-heading">
        <div>
          <h1 id="schema-title">Detected schema</h1>
          <p>{dataset ? `${dataset.name} · ${dataset.status}` : 'Upload a dataset to inspect columns and rows.'}</p>
        </div>
        <button type="button" className="btn btn-outline-secondary btn-sm" disabled={!dataset} onClick={onRefreshPreview}>
          Refresh rows
        </button>
      </div>

      {table ? (
        <>
          <div className="table-scroll">
            <table className="table table-sm align-middle data-table">
              <thead>
                <tr>
                  <th>Column</th>
                  <th>Physical name</th>
                  <th>Type</th>
                  <th>Nullable</th>
                </tr>
              </thead>
              <tbody>
                {table.columns.map((column) => (
                  <tr key={column.id}>
                    <td>{column.displayName}</td>
                    <td><code>{column.physicalName}</code></td>
                    <td>{column.type}</td>
                    <td>{column.isNullable ? 'Yes' : 'No'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="subsection-heading">
            <h2>Rows</h2>
            <span>{preview?.rows.length ?? 0} preview rows</span>
          </div>
          <DataTable rows={preview?.rows ?? []} emptyText="No preview rows loaded." />
        </>
      ) : (
        <div className="empty-state">No dataset selected.</div>
      )}
    </section>
  );
}
