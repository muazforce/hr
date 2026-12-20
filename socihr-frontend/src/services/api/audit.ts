import { BASE_URL, apiFetch, authHeaders, handleResponse } from "./client";

export interface AuditItem {
  auditID: string;
  engagementID: string;
  previousStatus: string;
  newStatus: string;
  updatedBy: string;
  updatedAt: string;
  staffName: string;
  department: string;
  platformName: string;
  sessionDate: string;
}

export async function getAuditTrail(page = 1, pageSize = 50): Promise<{ total: number; page: number; pageSize: number; items: AuditItem[] }> {
  const res = await apiFetch(`${BASE_URL}/audit?page=${page}&pageSize=${pageSize}`, { headers: authHeaders() });
  return handleResponse<{ total: number; page: number; pageSize: number; items: AuditItem[] }>(res);
}
