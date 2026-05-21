import type { AskRequest, AskResponse, Dataset, PreviewRowsResponse, UploadResponse } from './types';

async function readJson<T>(response: Response): Promise<T> {
  const text = await response.text();
  const body = text ? JSON.parse(text) : null;

  if (!response.ok) {
    const message = body?.error ?? body?.answer ?? `Request failed with ${response.status}`;
    throw new Error(message);
  }

  return body as T;
}

export async function uploadDataset(file: File, datasetName: string): Promise<UploadResponse> {
  const form = new FormData();
  form.append('file', file);
  form.append('datasetName', datasetName);

  return readJson<UploadResponse>(await fetch('/api/datasets/upload', {
    method: 'POST',
    body: form,
  }));
}

export async function getDataset(datasetId: string): Promise<Dataset> {
  return readJson<Dataset>(await fetch(`/api/datasets/${encodeURIComponent(datasetId)}`));
}

export async function getPreviewRows(datasetId: string, tableId: string, limit = 50): Promise<PreviewRowsResponse> {
  const query = new URLSearchParams({ limit: String(limit) });
  return readJson<PreviewRowsResponse>(
    await fetch(`/api/datasets/${encodeURIComponent(datasetId)}/tables/${encodeURIComponent(tableId)}/rows?${query}`),
  );
}

export async function askDataset(datasetId: string, request: AskRequest): Promise<AskResponse> {
  return readJson<AskResponse>(await fetch(`/api/datasets/${encodeURIComponent(datasetId)}/ask`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(request),
  }));
}
