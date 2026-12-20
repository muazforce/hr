import { BASE_URL, apiFetch, authHeaders, handleResponse } from "./client";

export interface DashboardSnapshot {
  snapshotID: string;
  snapshotName: string;
  snapshotDate: string;
  createdBy: string;
  createdAt: string;
  notes?: string;
}

export async function createSnapshot(name: string, notes?: string, fromDate?: string, toDate?: string, signal?: AbortSignal): Promise<{ snapshotID: string; message: string }> {
  const res = await apiFetch(`${BASE_URL}/dashboard/snapshot/create`, {
    method: "POST",
    headers: authHeaders(),
    signal,
    body: JSON.stringify({ Name: name, Notes: notes, FromDate: fromDate, ToDate: toDate }),
  });
  return handleResponse<{ snapshotID: string; message: string }>(res);
}

export async function getSnapshots(): Promise<DashboardSnapshot[]> {
  const res = await apiFetch(`${BASE_URL}/dashboard/snapshot/list`, { headers: authHeaders() });
  return handleResponse<DashboardSnapshot[]>(res);
}

export async function getSnapshot(id: string) {
  const res = await apiFetch(`${BASE_URL}/dashboard/snapshot/${id}`, { headers: authHeaders() });
  return handleResponse<any>(res);
}

export async function deleteSnapshot(id: string): Promise<{ message: string }> {
  const res = await apiFetch(`${BASE_URL}/dashboard/snapshot/${id}`, {
    method: "DELETE",
    headers: authHeaders(),
  });
  return handleResponse<{ message: string }>(res);
}
