import { useEffect, useMemo, useState } from 'react';
import {
  askDataset,
  deleteOpenAiApiKey,
  getCodexIntegrationStatus,
  getDataset,
  getOpenAiIntegrationStatus,
  getPreviewRows,
  logoutCodex,
  saveCodexApiKey,
  saveOpenAiApiKey,
  startCodexChatGptLogin,
  startCodexDeviceCodeLogin,
  uploadDataset,
} from './api';
import type {
  ActivityItem,
  AskResponse,
  CodexIntegrationStatus,
  CodexLoginStartResponse,
  Dataset,
  OpenAiIntegrationStatus,
  PreviewRowsResponse,
} from './types';
import { ActivityPanel } from './components/ActivityPanel';
import { AlertModal, type AlertKind } from './components/AlertModal';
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
  const [codexStatus, setCodexStatus] = useState<CodexIntegrationStatus | null>(null);
  const [codexLogin, setCodexLogin] = useState<CodexLoginStartResponse | null>(null);
  const [openAiStatus, setOpenAiStatus] = useState<OpenAiIntegrationStatus | null>(null);
  const [activity, setActivity] = useState<ActivityItem[]>([
    createActivity('system', 'Console ready. Upload a CSV to begin.'),
  ]);
  const [isUploading, setIsUploading] = useState(false);
  const [isAsking, setIsAsking] = useState(false);
  const [isSavingIntegration, setIsSavingIntegration] = useState(false);
  const [isConnectingCodex, setIsConnectingCodex] = useState(false);
  const [alert, setAlert] = useState<{ kind: AlertKind; title: string; message: string } | null>(null);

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
    void refreshIntegrationStatuses();
  }, []);

  async function handleUpload(file: File, datasetName: string) {
    setIsUploading(true);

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

    try {
      const response = await askDataset(dataset.id, {
        question,
        mode: 'read_only',
        maxRows: 100,
        returnSql: true,
      });
      setAskResponse(response);
      addActivity('ask', `Prompt returned ${response.rows.length} row(s).`);
      if (response.warnings.length > 0) {
        showAlert('warning', 'Planner warning', response.warnings.join(' '));
      }
    } catch (exception) {
      handleError(exception, 'Ask failed.');
    } finally {
      setIsAsking(false);
    }
  }

  async function refreshIntegrationStatuses() {
    await Promise.all([refreshCodexStatus(), refreshOpenAiStatus()]);
  }

  async function refreshCodexStatus() {
    try {
      const status = await getCodexIntegrationStatus();
      setCodexStatus(status);
    } catch (exception) {
      handleError(exception, 'Codex integration status failed.');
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

  async function handleStartCodexChatGptLogin() {
    setIsConnectingCodex(true);

    try {
      const login = await startCodexChatGptLogin();
      setCodexLogin(login);
      if (login.authUrl) {
        window.open(login.authUrl, '_blank', 'noopener,noreferrer');
      }
      addActivity('system', 'Codex ChatGPT login started.');
    } catch (exception) {
      handleError(exception, 'Codex ChatGPT login failed.');
    } finally {
      setIsConnectingCodex(false);
    }
  }

  async function handleStartCodexDeviceCodeLogin() {
    setIsConnectingCodex(true);

    try {
      const login = await startCodexDeviceCodeLogin();
      setCodexLogin(login);
      addActivity('system', 'Codex device-code login started.');
    } catch (exception) {
      handleError(exception, 'Codex device-code login failed.');
    } finally {
      setIsConnectingCodex(false);
    }
  }

  async function handleSaveCodexApiKey(apiKey: string) {
    setIsConnectingCodex(true);

    try {
      const status = await saveCodexApiKey(apiKey);
      setCodexStatus(status);
      setCodexLogin(null);
      addActivity('system', 'Codex API key configured.');
    } catch (exception) {
      handleError(exception, 'Codex API key save failed.');
    } finally {
      setIsConnectingCodex(false);
    }
  }

  async function handleLogoutCodex() {
    setIsConnectingCodex(true);

    try {
      await logoutCodex();
      setCodexLogin(null);
      await refreshCodexStatus();
      addActivity('system', 'Codex authentication cleared.');
    } catch (exception) {
      handleError(exception, 'Codex logout failed.');
    } finally {
      setIsConnectingCodex(false);
    }
  }

  async function handleSaveOpenAiKey(apiKey: string) {
    setIsSavingIntegration(true);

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
    showAlert('danger', 'Action failed', message);
    addActivity('error', message);
  }

  function showAlert(kind: AlertKind, title: string, message: string) {
    setAlert({ kind, title, message });
  }

  function addActivity(kind: ActivityItem['kind'], message: string) {
    setActivity((items) => [createActivity(kind, message), ...items].slice(0, 24));
  }

  return (
    <div className={`app-shell ${sidebarCollapsed ? 'sidebar-collapsed' : ''}`}>
      {alert ? (
        <AlertModal
          kind={alert.kind}
          title={alert.title}
          message={alert.message}
          onClose={() => setAlert(null)}
        />
      ) : null}
      <Header datasetName={workspaceTitle} />
      <div className="app-body">
        <Sidebar
          activeView={activeView}
          collapsed={sidebarCollapsed}
          onChangeView={handleChangeView}
          onToggleCollapsed={() => setSidebarCollapsed((value) => !value)}
        />
        <main className="workspace">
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
              codexStatus={codexStatus}
              codexLogin={codexLogin}
              openAiStatus={openAiStatus}
              isSavingOpenAi={isSavingIntegration}
              isConnectingCodex={isConnectingCodex}
              onRefresh={refreshIntegrationStatuses}
              onStartCodexChatGptLogin={handleStartCodexChatGptLogin}
              onStartCodexDeviceCodeLogin={handleStartCodexDeviceCodeLogin}
              onSaveCodexApiKey={handleSaveCodexApiKey}
              onLogoutCodex={handleLogoutCodex}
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
            <strong>{plannerLabel(codexStatus, openAiStatus)}</strong>
          </div>
        </aside>
      </div>
    </div>
  );
}

function plannerLabel(codexStatus: CodexIntegrationStatus | null, openAiStatus: OpenAiIntegrationStatus | null) {
  if (codexStatus?.configured) {
    return codexStatus.source === 'chatgpt' ? 'Codex' : 'Codex key';
  }

  return openAiStatus?.configured ? 'OpenAI' : 'Local';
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
