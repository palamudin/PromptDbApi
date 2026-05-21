import { useRef, useState } from 'react';

interface UploadPanelProps {
  isUploading: boolean;
  onUpload: (file: File, datasetName: string) => void;
}

export function UploadPanel({ isUploading, onUpload }: UploadPanelProps) {
  const [file, setFile] = useState<File | null>(null);
  const [datasetName, setDatasetName] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);

  const selectedName = datasetName.trim() || file?.name.replace(/\.[^.]+$/, '') || '';

  function submitUpload() {
    if (!file) {
      inputRef.current?.focus();
      return;
    }

    onUpload(file, selectedName);
  }

  return (
    <section className="workspace-panel upload-panel" aria-labelledby="upload-title">
      <div className="panel-heading">
        <div>
          <h1 id="upload-title">Upload</h1>
          <p>Drop CSV or select file</p>
        </div>
        <span className="mode-chip">CSV only</span>
      </div>

      <label className="drop-zone">
        <input
          ref={inputRef}
          type="file"
          accept=".csv,text/csv"
          onChange={(event) => setFile(event.target.files?.[0] ?? null)}
        />
        <span className="drop-title">{file ? file.name : 'Drop CSV or select file'}</span>
        <span className="drop-subtitle">A normalized PostgreSQL table will be created after import.</span>
      </label>

      <div className="field-grid">
        <label>
          <span>Dataset name</span>
          <input
            className="form-control"
            value={datasetName}
            placeholder={file ? file.name.replace(/\.[^.]+$/, '') : 'Orders May'}
            onChange={(event) => setDatasetName(event.target.value)}
          />
        </label>
        <button
          type="button"
          className="btn btn-primary action-button"
          disabled={!file || isUploading}
          onClick={submitUpload}
        >
          {isUploading ? 'Importing' : 'Import dataset'}
        </button>
      </div>
    </section>
  );
}
