import { useEffect, useRef, type DragEvent as ReactDragEvent } from 'react';
import type { DatasetWorkspaceItem } from '../types';
import { DataTable } from './DataTable';

interface DatasetPanelProps {
  items: DatasetWorkspaceItem[];
  selectedDatasetId: string | null;
  isUploading: boolean;
  onUpload: (file: File, datasetName: string) => void;
  onSelectDataset: (datasetId: string) => void;
  onMoveDataset: (datasetId: string, direction: 'earlier' | 'later') => void;
  onRemoveDataset: (datasetId: string) => void;
  onUpdateSnapshot: (datasetId: string, patch: Partial<Pick<DatasetWorkspaceItem, 'snapshotLabel' | 'snapshotDate'>>) => void;
  onSortByDate: () => void;
  onRefreshPreview: () => void;
}

export function DatasetPanel({
  items,
  selectedDatasetId,
  isUploading,
  onUpload,
  onSelectDataset,
  onMoveDataset,
  onRemoveDataset,
  onUpdateSnapshot,
  onSortByDate,
  onRefreshPreview,
}: DatasetPanelProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const selectedItem = items.find((item) => item.dataset.id === selectedDatasetId) ?? items[0] ?? null;
  const dataset = selectedItem?.dataset ?? null;
  const preview = selectedItem?.preview ?? null;
  const table = dataset?.tables[0] ?? null;

  useEffect(() => {
    function stopBrowserFileOpen(event: DragEvent) {
      if (!hasDraggedFiles(event.dataTransfer)) {
        return;
      }

      event.preventDefault();
    }

    window.addEventListener('dragover', stopBrowserFileOpen);
    window.addEventListener('drop', stopBrowserFileOpen);

    return () => {
      window.removeEventListener('dragover', stopBrowserFileOpen);
      window.removeEventListener('drop', stopBrowserFileOpen);
    };
  }, []);

  function uploadFile(file: File | null) {
    if (!file || isUploading) {
      return;
    }

    onUpload(file, inferDatasetName(file));
  }

  function handleDrop(event: ReactDragEvent<HTMLLabelElement>) {
    if (!hasDraggedFiles(event.dataTransfer)) {
      return;
    }

    event.preventDefault();
    uploadFile(event.dataTransfer.files.item(0));
  }

  function handleDragOver(event: ReactDragEvent<HTMLLabelElement>) {
    if (!hasDraggedFiles(event.dataTransfer)) {
      return;
    }

    event.preventDefault();
    event.dataTransfer.dropEffect = 'copy';
  }

  return (
    <section className="workspace-panel" aria-labelledby="datasets-title">
      <div className="panel-heading">
        <div>
          <h1 id="datasets-title">Datasets</h1>
          <p>{dataset ? `${items.length} dataset${items.length === 1 ? '' : 's'} staged · ${dataset.name}` : 'Upload datasets to order snapshots and inspect columns.'}</p>
        </div>
        <div className="panel-heading-actions dataset-actions">
          <label
            className="compact-upload"
            onDragOver={handleDragOver}
            onDrop={handleDrop}
          >
            <input
              ref={inputRef}
              type="file"
              accept=".csv,text/csv"
              onChange={(event) => uploadFile(event.target.files?.[0] ?? null)}
            />
            <span>{isUploading ? 'Importing' : 'Upload CSV'}</span>
          </label>
          <button
            type="button"
            className="btn btn-outline-secondary action-button"
            disabled={items.length < 2}
            onClick={onSortByDate}
          >
            Sort by date
          </button>
          <button
            type="button"
            className="btn btn-outline-secondary action-button"
            disabled={!dataset}
            onClick={onRefreshPreview}
          >
            Refresh rows
          </button>
        </div>
      </div>

      {items.length > 0 ? (
        <section className="snapshot-order-panel" aria-labelledby="snapshot-order-title">
          <div className="subsection-heading">
            <h2 id="snapshot-order-title">Snapshot order</h2>
            <span>{items.length} file{items.length === 1 ? '' : 's'} in timeline sequence</span>
          </div>
          <div className="snapshot-list">
            {items.map((item, index) => (
              <article
                key={item.dataset.id}
                className={`snapshot-row${item.dataset.id === dataset?.id ? ' is-selected' : ''}`}
              >
                <button
                  type="button"
                  className="snapshot-select"
                  onClick={() => onSelectDataset(item.dataset.id)}
                  aria-pressed={item.dataset.id === dataset?.id}
                >
                  <span className="sequence-badge">{item.sequenceIndex}</span>
                  <span>
                    <strong>{item.dataset.name}</strong>
                    <small>{item.dataset.tables.length} table{item.dataset.tables.length === 1 ? '' : 's'} · {item.dataset.status}</small>
                  </span>
                </button>
                <label>
                  <span>Snapshot label</span>
                  <input
                    className="form-control"
                    value={item.snapshotLabel}
                    onChange={(event) => onUpdateSnapshot(item.dataset.id, { snapshotLabel: event.target.value })}
                  />
                </label>
                <label>
                  <span>Snapshot date</span>
                  <input
                    className="form-control"
                    type="date"
                    value={item.snapshotDate}
                    onChange={(event) => onUpdateSnapshot(item.dataset.id, { snapshotDate: event.target.value })}
                  />
                </label>
                <div className="snapshot-order-actions">
                  <button
                    type="button"
                    className="btn btn-outline-secondary btn-sm"
                    disabled={index === 0}
                    onClick={() => onMoveDataset(item.dataset.id, 'earlier')}
                  >
                    Move earlier
                  </button>
                  <button
                    type="button"
                    className="btn btn-outline-secondary btn-sm"
                    disabled={index === items.length - 1}
                    onClick={() => onMoveDataset(item.dataset.id, 'later')}
                  >
                    Move later
                  </button>
                  <button
                    type="button"
                    className="btn btn-outline-danger btn-sm"
                    title={`Remove dataset ${item.dataset.name}`}
                    aria-label={`Remove dataset ${item.dataset.name}`}
                    onClick={() => onRemoveDataset(item.dataset.id)}
                  >
                    Remove
                  </button>
                </div>
              </article>
            ))}
          </div>
        </section>
      ) : null}

      {table ? (
        <>
          <div className="subsection-heading">
            <h2>Detected schema</h2>
            <span>{dataset?.name}</span>
          </div>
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

function inferDatasetName(file: File): string {
  return file.name.replace(/\.[^.]+$/, '') || file.name;
}

function hasDraggedFiles(dataTransfer: DataTransfer | null): boolean {
  return Boolean(dataTransfer?.types && Array.from(dataTransfer.types).includes('Files'));
}
