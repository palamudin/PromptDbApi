import { useEffect, useRef, type DragEvent as ReactDragEvent } from 'react';
import type { Dataset, PreviewRowsResponse } from '../types';
import { DataTable } from './DataTable';

interface DatasetPanelProps {
  dataset: Dataset | null;
  preview: PreviewRowsResponse | null;
  isUploading: boolean;
  onUpload: (file: File, datasetName: string) => void;
  onRefreshPreview: () => void;
}

export function DatasetPanel({
  dataset,
  preview,
  isUploading,
  onUpload,
  onRefreshPreview,
}: DatasetPanelProps) {
  const inputRef = useRef<HTMLInputElement>(null);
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
          <p>{dataset ? `${dataset.name} · ${dataset.status}` : 'Upload a dataset to inspect columns and rows.'}</p>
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
            disabled={!dataset}
            onClick={onRefreshPreview}
          >
            Refresh rows
          </button>
        </div>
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

function inferDatasetName(file: File): string {
  return file.name.replace(/\.[^.]+$/, '') || file.name;
}

function hasDraggedFiles(dataTransfer: DataTransfer | null): boolean {
  return Boolean(dataTransfer?.types && Array.from(dataTransfer.types).includes('Files'));
}
