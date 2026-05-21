export type InferredColumnType = 'Text' | 'Integer' | 'Decimal' | 'Boolean' | 'Timestamp';

export interface DatasetColumn {
  id: string;
  tableId: string;
  displayName: string;
  physicalName: string;
  type: InferredColumnType;
  isNullable: boolean;
  ordinal: number;
}

export interface DatasetTable {
  id: string;
  datasetId: string;
  displayName: string;
  physicalName: string;
  columns: DatasetColumn[];
}

export interface Dataset {
  id: string;
  tenantId: string;
  name: string;
  status: string;
  createdAt: string;
  tables: DatasetTable[];
}

export interface UploadResponse {
  datasetId: string;
  status: string;
  tables: string[];
}

export interface PreviewRowsResponse {
  datasetId: string;
  tableId: string;
  columns: DatasetColumn[];
  rows: Record<string, unknown>[];
}

export interface DatasetWorkspaceItem {
  dataset: Dataset;
  preview: PreviewRowsResponse | null;
  sequenceIndex: number;
  snapshotLabel: string;
  snapshotDate: string;
}

export interface AskRequest {
  question: string;
  mode: 'read_only';
  maxRows: number;
  returnSql: boolean;
}

export interface AskResponse {
  answer: string;
  sql: string | null;
  rows: Record<string, unknown>[];
  warnings: string[];
  confidence: string;
}

export interface OpenAiIntegrationStatus {
  provider: 'openai';
  configured: boolean;
  source: 'tenant' | 'environment' | 'none';
  model: string;
  authority: string;
}

export interface CodexIntegrationStatus {
  provider: 'codex';
  available: boolean;
  configured: boolean;
  source: 'chatgpt' | 'apikey' | 'none' | 'unavailable' | string;
  authMode: 'chatgpt' | 'chatgptAuthTokens' | 'apiKey' | string | null;
  email: string | null;
  planType: string | null;
  error: string | null;
}

export interface CodexLoginStartResponse {
  type: 'chatgpt' | 'chatgptDeviceCode' | string;
  loginId: string | null;
  authUrl: string | null;
  verificationUrl: string | null;
  userCode: string | null;
}

export interface ActivityItem {
  id: string;
  kind: 'upload' | 'schema' | 'ask' | 'error' | 'system';
  message: string;
  at: string;
}
