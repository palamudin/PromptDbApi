import { useEffect, useMemo, useState } from 'react';
import {
  askDataset,
  deleteOpenAiApiKey,
  getDataset,
  getOpenAiIntegrationStatus,
  getPreviewRows,
  saveOpenAiApiKey,
  uploadDataset,
} from './api';
import type { ActivityItem, AskResponse, Dataset, OpenAiIntegrationStatus, PreviewRowsResponse } from './types';
import { ActivityPanel } from './components/ActivityPanel';
import { AskPanel } from './components/AskPanel';
import { DatasetPanel } from './components/DatasetPanel';
import { Header } from './components/Header';
import { IntegrationsPanel } from './components/IntegrationsPanel';
import { Sidebar, type ActiveView } from './components/Sidebar';
import { UploadPanel } from './components/UploadPanel';

export function App() {
  const [activeView, setActiveView] = useState<ActiveView>('upload');
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [dataset, setDataset] = useState<Dataset | null>(null);
  const [preview, setPreview] = useState<PreviewRowsResponse | null>(null);
  const [askResponse, setAskResponse] = useState<AskResponse | null>(null);
  const [openAiStatus, setOpenAiStatus] = useState<OpenAiIntegrationStatus | null>(null);
  const [activity, setActivity] = useState<ActivityItem[]>([
    createActivity('system', 'Console ready. Upload a CSV to begin.'),
  ]);
  const [error, setError] = useState<string | null>(null);
  const [isUploading, setIsUploading] = useState(false);
  const [isAsking, setIsAsking] = useState(false);
  const [isSavingIntegration, setIsSavingIntegration] = useState(false);

  const selectedTable = dataset?.tables[0] ?? null;
  const workspaceTitle = useMemo(() => {
    if (!dataset) {
      return 'No dataset selected';
    }

    return `${dataset.name} · ${dataset.tables.length} table${dataset.tables.length === 1 ? '' : 's'}`;
  }, [dataset]);

  useEffect(() => {
    const searchParams = new URLSearchParams(window.location.search);
    const view = searchParams.get('view');
    if (view === 'upload' || view === 'dataset' || view === 'ask' || view === 'integrations' || view === 'activity') {
      setActiveView(view);
    }

    const datasetId = searchParams.get('datasetId');
    if (!datasetId) {
      return;
    }

    void loadDatasetById(datasetId, 'Loaded dataset from URL.', Boolean(view));
  }, []);

  useEffect(() => {
    void refreshOpenAiStatus();
  }, []);

  async function handleUpload(file: File, datasetName: string) {
    setIsUploading(true);
    setError(null);

    try {
      addActivity('upload', `Import started for ${file.name}.`);
      const upload = await uploadDataset(file, datasetName);
      const loadedDataset = await getDataset(upload.datasetId);
      setDataset(loadedDataset);
      setActiveView('dataset');
      replaceWorkspaceUrl(loadedDataset.id, 'dataset');
      setAskResponse(null);
      addActivity('upload', `Imported ${loadedDataset.name}.`);

      const table = loadedDataset.tables[0];
      if (table) {
        const rows = await getPreviewRows(loadedDataset.id, table.id, 50);
        setPreview(rows);
        addActivity('schema', `Loaded ${rows.rows.length} preview row(s).`);
      }
    } catch (exception) {
      handleError(exception, 'Upload failed.');
    } finally {
      setIsUploading(false);
    }
  }

  async function loadDatasetById(datasetId: string, activityMessage: string, preserveView = false) {
    setError(null);
    try {
      const loadedDataset = await getDataset(datasetId);
      setDataset(loadedDataset);
      if (!preserveView) {
        setActiveView('dataset');
        replaceWorkspaceUrl(loadedDataset.id, 'dataset');
      }
      addActivity('schema', activityMessage);

      const table = loadedDataset.tables[0];
      if (table) {
        const rows = await getPreviewRows(loadedDataset.id, table.id, 50);
        setPreview(rows);
        addActivity('schema', `Loaded ${rows.rows.length} preview row(s).`);
      }
    } catch (exception) {
      handleError(exception, 'Dataset load failed.');
    }
  }

  async function refreshPreview() {
    if (!dataset || !selectedTable) {
      return;
    }

    setError(null);
    try {
      const rows = await getPreviewRows(dataset.id, selectedTable.id, 50);
      setPreview(rows);
      addActivity('schema', `Refreshed ${rows.rows.length} preview row(s).`);
    } catch (exception) {
      handleError(exception, 'Preview failed.');
    }
  }

  function handleChangeView(view: ActiveView) {
    setActiveView(view);
    replaceWorkspaceUrl(dataset?.id ?? null, view);
  }

  async function handleAsk(question: string) {
    if (!dataset) {
      return;
    }

    setIsAsking(true);
    setError(null);

    try {
      const response = await askDataset(dataset.id, {
        question,
        mode: 'read_only',
        maxRows: 100,
        returnSql: true,
      });
      setAskResponse(response);
      addActivity('ask', `Prompt returned ${response.rows.length} row(s).`);
    } catch (exception) {
      handleError(exception, 'Ask failed.');
    } finally {
      setIsAsking(false);
    }
  }

  async function refreshOpenAiStatus() {
    try {
      const status = await getOpenAiIntegrationStatus();
      setOpenAiStatus(status);
    } catch (exception) {
      handleError(exception, 'Integration status failed.');
    }
  }

  async function handleSaveOpenAiKey(apiKey: string) {
    setIsSavingIntegration(true);
    setError(null);

    try {
      const status = await saveOpenAiApiKey(apiKey);
      setOpenAiStatus(status);
      addActivity('system', 'OpenAI planner key configured.');
    } catch (exception) {
      handleError(exception, 'OpenAI key save failed.');
    } finally {
      setIsSavingIntegration(false);
    }
  }

  async function handleClearOpenAiKey() {
    setIsSavingIntegration(true);
    setError(null);

    try {
      await deleteOpenAiApiKey();
      await refreshOpenAiStatus();
      addActivity('system', 'OpenAI planner key cleared.');
    } catch (exception) {
      handleError(exception, 'OpenAI key clear failed.');
    } finally {
      setIsSavingIntegration(false);
    }
  }

  function handleError(exception: unknown, fallback: string) {
    const message = exception instanceof Error ? exception.message : fallback;
    setError(message);
    addActivity('error', message);
  }

  function addActivity(kind: ActivityItem['kind'], message: string) {
    setActivity((items) => [createActivity(kind, message), ...items].slice(0, 24));
  }

  return (
    <div className={`app-shell ${sidebarCollapsed ? 'sidebar-collapsed' : ''}`}>
      <Header datasetName={workspaceTitle} />
      <div className="app-body">
        <Sidebar
          activeView={activeView}
          collapsed={sidebarCollapsed}
          onChangeView={handleChangeView}
          onToggleCollapsed={() => setSidebarCollapsed((value) => !value)}
        />
        <main className="workspace">
          {error ? (
            <div className="alert alert-danger compact-alert" role="alert">
              {error}
            </div>
          ) : null}

          <div hidden={activeView !== 'upload'}>
            <UploadPanel isUploading={isUploading} onUpload={handleUpload} />
          </div>
          <div hidden={activeView !== 'dataset'}>
            <DatasetPanel dataset={dataset} preview={preview} onRefreshPreview={refreshPreview} />
          </div>
          <div hidden={activeView !== 'ask'}>
            <AskPanel dataset={dataset} isAsking={isAsking} response={askResponse} onAsk={handleAsk} />
          </div>
          <div hidden={activeView !== 'integrations'}>
            <IntegrationsPanel
              status={openAiStatus}
              isSaving={isSavingIntegration}
              onSaveOpenAiKey={handleSaveOpenAiKey}
              onClearOpenAiKey={handleClearOpenAiKey}
            />
          </div>
          <div hidden={activeView !== 'activity'}>
            <ActivityPanel items={activity} />
          </div>
        </main>
        <aside className="status-rail" aria-label="Current dataset status">
          <div className="rail-section">
            <span className="rail-label">Datasets</span>
            <strong>{dataset ? '1 active' : '0 active'}</strong>
          </div>
          <div className="rail-section">
            <span className="rail-label">Tables</span>
            <strong>{dataset?.tables.length ?? 0}</strong>
          </div>
          <div className="rail-section">
            <span className="rail-label">Preview</span>
            <strong>{preview?.rows.length ?? 0} rows</strong>
          </div>
          <div className="rail-section">
            <span className="rail-label">Mode</span>
            <strong>Read-only</strong>
          </div>
          <div className="rail-section">
            <span className="rail-label">Planner</span>
            <strong>{openAiStatus?.configured ? 'OpenAI' : 'Local'}</strong>
          </div>
        </aside>
      </div>
    </div>
  );
}

function replaceWorkspaceUrl(datasetId: string | null, view: ActiveView) {
  const searchParams = new URLSearchParams();
  if (datasetId) {
    searchParams.set('datasetId', datasetId);
  }
  searchParams.set('view', view);

  window.history.replaceState(null, '', `/?${searchParams.toString()}`);
}

function createActivity(kind: ActivityItem['kind'], message: string): ActivityItem {
  return {
    id: crypto.randomUUID(),
    kind,
    message,
    at: new Intl.DateTimeFormat(undefined, {
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
    }).format(new Date()),
  };
}
