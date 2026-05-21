import { useEffect, useRef, useState, type DragEvent as ReactDragEvent } from 'react';

interface UploadPanelProps {
  isUploading: boolean;
  onUpload: (file: File, datasetName: string) => void;
}

export function UploadPanel({ isUploading, onUpload }: UploadPanelProps) {
  const [file, setFile] = useState<File | null>(null);
  const [datasetName, setDatasetName] = useState('');
  const [isDraggingFile, setIsDraggingFile] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  const selectedName = datasetName.trim() || file?.name.replace(/\.[^.]+$/, '') || '';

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

  function submitUpload() {
    if (!file) {
      inputRef.current?.focus();
      return;
    }

    onUpload(file, selectedName);
  }

  function handleDragEnter(event: ReactDragEvent<HTMLLabelElement>) {
    if (!hasDraggedFiles(event.dataTransfer)) {
      return;
    }

    event.preventDefault();
    setIsDraggingFile(true);
  }

  function handleDragOver(event: ReactDragEvent<HTMLLabelElement>) {
    if (!hasDraggedFiles(event.dataTransfer)) {
      return;
    }

    event.preventDefault();
    event.dataTransfer.dropEffect = 'copy';
    setIsDraggingFile(true);
  }

  function handleDragLeave(event: ReactDragEvent<HTMLLabelElement>) {
    if (event.relatedTarget instanceof Node && event.currentTarget.contains(event.relatedTarget)) {
      return;
    }

    setIsDraggingFile(false);
  }

  function handleDrop(event: ReactDragEvent<HTMLLabelElement>) {
    if (!hasDraggedFiles(event.dataTransfer)) {
      return;
    }

    event.preventDefault();
    setIsDraggingFile(false);

    const droppedFile = event.dataTransfer.files.item(0);
    if (droppedFile) {
      setFile(droppedFile);
    }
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

      <label
        className={`drop-zone${isDraggingFile ? ' is-dragging' : ''}`}
        onDragEnter={handleDragEnter}
        onDragOver={handleDragOver}
        onDragLeave={handleDragLeave}
        onDrop={handleDrop}
      >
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

function hasDraggedFiles(dataTransfer: DataTransfer | null): boolean {
  return Boolean(dataTransfer?.types && Array.from(dataTransfer.types).includes('Files'));
}
