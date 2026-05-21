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
  DatasetWorkspaceItem,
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

export function App() {
  const [activeView, setActiveView] = useState<ActiveView>('dataset');
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [workspaceDatasets, setWorkspaceDatasets] = useState<DatasetWorkspaceItem[]>([]);
  const [selectedDatasetId, setSelectedDatasetId] = useState<string | null>(null);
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

  const selectedItem = useMemo(
    () => workspaceDatasets.find((item) => item.dataset.id === selectedDatasetId) ?? workspaceDatasets[0] ?? null,
    [workspaceDatasets, selectedDatasetId],
  );
  const dataset = selectedItem?.dataset ?? null;
  const preview = selectedItem?.preview ?? null;
  const selectedTable = dataset?.tables[0] ?? null;
  const workspaceTitle = useMemo(() => {
    if (!dataset && workspaceDatasets.length === 0) {
      return 'No dataset selected';
    }

    if (!dataset) {
      return `${workspaceDatasets.length} datasets staged`;
    }

    return `${dataset.name} · ${workspaceDatasets.length} dataset${workspaceDatasets.length === 1 ? '' : 's'}`;
  }, [dataset, workspaceDatasets.length]);

  useEffect(() => {
    const searchParams = new URLSearchParams(window.location.search);
    const view = searchParams.get('view');
    if (view === 'upload') {
      setActiveView('dataset');
    } else if (view === 'dataset' || view === 'ask' || view === 'integrations' || view === 'activity') {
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
      setActiveView('dataset');
      replaceWorkspaceUrl(loadedDataset.id, 'dataset');
      setAskResponse(null);
      addActivity('upload', `Imported ${loadedDataset.name}.`);

      const table = loadedDataset.tables[0];
      let rows: PreviewRowsResponse | null = null;
      if (table) {
        rows = await getPreviewRows(loadedDataset.id, table.id, 50);
        addActivity('schema', `Loaded ${rows.rows.length} preview row(s).`);
      }

      setWorkspaceDatasets((items) => addOrReplaceWorkspaceItem(
        items,
        buildWorkspaceItem(loadedDataset, rows, items.length),
      ));
      setSelectedDatasetId(loadedDataset.id);
    } catch (exception) {
      handleError(exception, 'Upload failed.');
    } finally {
      setIsUploading(false);
    }
  }

  async function loadDatasetById(datasetId: string, activityMessage: string, preserveView = false) {
    try {
      const loadedDataset = await getDataset(datasetId);
      if (!preserveView) {
        setActiveView('dataset');
        replaceWorkspaceUrl(loadedDataset.id, 'dataset');
      }
      addActivity('schema', activityMessage);

      const table = loadedDataset.tables[0];
      let rows: PreviewRowsResponse | null = null;
      if (table) {
        rows = await getPreviewRows(loadedDataset.id, table.id, 50);
        addActivity('schema', `Loaded ${rows.rows.length} preview row(s).`);
      }

      setWorkspaceDatasets((items) => addOrReplaceWorkspaceItem(
        items,
        buildWorkspaceItem(loadedDataset, rows, items.length),
      ));
      setSelectedDatasetId(loadedDataset.id);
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
      setWorkspaceDatasets((items) => items.map((item) => item.dataset.id === dataset.id
        ? { ...item, preview: rows }
        : item));
      addActivity('schema', `Refreshed ${rows.rows.length} preview row(s).`);
    } catch (exception) {
      handleError(exception, 'Preview failed.');
    }
  }

  function handleChangeView(view: ActiveView) {
    setActiveView(view);
    replaceWorkspaceUrl(dataset?.id ?? null, view);
  }

  function handleSelectDataset(datasetId: string) {
    setSelectedDatasetId(datasetId);
    setAskResponse(null);
    replaceWorkspaceUrl(datasetId, 'dataset');
  }

  function handleMoveDataset(datasetId: string, direction: 'earlier' | 'later') {
    setWorkspaceDatasets((items) => {
      const currentIndex = items.findIndex((item) => item.dataset.id === datasetId);
      if (currentIndex < 0) {
        return items;
      }

      const targetIndex = direction === 'earlier' ? currentIndex - 1 : currentIndex + 1;
      if (targetIndex < 0 || targetIndex >= items.length) {
        return items;
      }

      const nextItems = [...items];
      [nextItems[currentIndex], nextItems[targetIndex]] = [nextItems[targetIndex], nextItems[currentIndex]];
      return normalizeWorkspaceSequence(nextItems);
    });
  }

  function handleRemoveDataset(datasetId: string) {
    const currentIndex = workspaceDatasets.findIndex((item) => item.dataset.id === datasetId);
    if (currentIndex < 0) {
      return;
    }

    const removedItem = workspaceDatasets[currentIndex];
    const nextItems = removeWorkspaceItem(workspaceDatasets, datasetId);
    const selectedWasRemoved = selectedItem?.dataset.id === datasetId;
    const nextSelectedId = selectedWasRemoved
      ? nextItems[Math.min(currentIndex, nextItems.length - 1)]?.dataset.id ?? null
      : selectedItem?.dataset.id ?? null;

    setWorkspaceDatasets(nextItems);

    if (selectedWasRemoved) {
      setSelectedDatasetId(nextSelectedId);
      setAskResponse(null);
      replaceWorkspaceUrl(nextSelectedId, activeView);
    }

    addActivity('schema', `Unloaded ${removedItem.dataset.name}.`);
  }

  function handleUpdateSnapshot(datasetId: string, patch: Partial<Pick<DatasetWorkspaceItem, 'snapshotLabel' | 'snapshotDate'>>) {
    setWorkspaceDatasets((items) => items.map((item) => item.dataset.id === datasetId
      ? { ...item, ...patch }
      : item));
  }

  function handleSortDatasetsByDate() {
    setWorkspaceDatasets((items) => normalizeWorkspaceSequence([...items].sort(compareWorkspaceItemsByDate)));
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
          <div hidden={activeView !== 'dataset'}>
            <DatasetPanel
              items={workspaceDatasets}
              selectedDatasetId={selectedItem?.dataset.id ?? null}
              isUploading={isUploading}
              onUpload={handleUpload}
              onSelectDataset={handleSelectDataset}
              onMoveDataset={handleMoveDataset}
              onRemoveDataset={handleRemoveDataset}
              onUpdateSnapshot={handleUpdateSnapshot}
              onSortByDate={handleSortDatasetsByDate}
              onRefreshPreview={refreshPreview}
            />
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
            <strong>{workspaceDatasets.length} active</strong>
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

function buildWorkspaceItem(
  dataset: Dataset,
  preview: PreviewRowsResponse | null,
  currentLength: number,
): DatasetWorkspaceItem {
  return {
    dataset,
    preview,
    sequenceIndex: currentLength + 1,
    snapshotLabel: inferSnapshotLabel(dataset.name, currentLength + 1),
    snapshotDate: inferSnapshotDate(dataset.name),
  };
}

function addOrReplaceWorkspaceItem(
  items: DatasetWorkspaceItem[],
  nextItem: DatasetWorkspaceItem,
): DatasetWorkspaceItem[] {
  const existingIndex = items.findIndex((item) => item.dataset.id === nextItem.dataset.id);
  if (existingIndex < 0) {
    return normalizeWorkspaceSequence([...items, nextItem]);
  }

  const nextItems = [...items];
  nextItems[existingIndex] = {
    ...nextItems[existingIndex],
    dataset: nextItem.dataset,
    preview: nextItem.preview,
  };
  return normalizeWorkspaceSequence(nextItems);
}

function removeWorkspaceItem(items: DatasetWorkspaceItem[], datasetId: string): DatasetWorkspaceItem[] {
  return normalizeWorkspaceSequence(items.filter((item) => item.dataset.id !== datasetId));
}

function normalizeWorkspaceSequence(items: DatasetWorkspaceItem[]): DatasetWorkspaceItem[] {
  return items.map((item, index) => ({
    ...item,
    sequenceIndex: index + 1,
  }));
}

function compareWorkspaceItemsByDate(left: DatasetWorkspaceItem, right: DatasetWorkspaceItem) {
  const leftTime = Date.parse(left.snapshotDate);
  const rightTime = Date.parse(right.snapshotDate);
  const leftHasDate = Number.isFinite(leftTime);
  const rightHasDate = Number.isFinite(rightTime);

  if (leftHasDate && rightHasDate && leftTime !== rightTime) {
    return leftTime - rightTime;
  }

  if (leftHasDate !== rightHasDate) {
    return leftHasDate ? -1 : 1;
  }

  return left.sequenceIndex - right.sequenceIndex;
}

function inferSnapshotLabel(datasetName: string, sequenceIndex: number) {
  const trimmed = datasetName.trim();
  return trimmed.length > 0 ? trimmed : `Snapshot ${sequenceIndex}`;
}

function inferSnapshotDate(datasetName: string) {
  const match = datasetName.match(/(20\d{2})[-_ ]?([01]\d)(?:[-_ ]?([0-3]\d))?/);
  if (!match) {
    return '';
  }

  const [, year, month, day] = match;
  return `${year}-${month}-${day ?? '01'}`;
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
