import { BASE_URL, apiFetch, authHeaders, ensureOk, handleResponse } from "./client";

export interface Staff {
  staffID: string;
  fullName: string;
  department: string;
  position?: string;
  status: string;
  staffType: string;
  createdAt: string;
}

export async function getStaffList(params?: { search?: string; department?: string; status?: string }): Promise<Staff[]> {
  const q = new URLSearchParams();
  if (params?.search) q.set("search", params.search);
  if (params?.department) q.set("department", params.department);
  if (params?.status) q.set("status", params.status);
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/staff?${queryString}` : `${BASE_URL}/staff`;
  const res = await apiFetch(url, { headers: authHeaders() });
  return handleResponse<Staff[]>(res);
}

export async function createStaff(data: { fullName: string; department?: string; position?: string; staffType?: string }): Promise<Staff> {
  const res = await apiFetch(`${BASE_URL}/staff`, { method: "POST", headers: authHeaders(), body: JSON.stringify(data) });
  return handleResponse<Staff>(res);
}

export async function updateStaff(id: string, data: { fullName: string; department?: string; position?: string; staffType?: string }): Promise<Staff> {
  const res = await apiFetch(`${BASE_URL}/staff/${id}`, { method: "PUT", headers: authHeaders(), body: JSON.stringify(data) });
  return handleResponse<Staff>(res);
}

export async function toggleStaffStatus(id: string): Promise<Staff> {
  const res = await apiFetch(`${BASE_URL}/staff/${id}/toggle-status`, { method: "PATCH", headers: authHeaders() });
  return handleResponse<Staff>(res);
}

export interface StaffEngagementStats {
  staffID: string;
  fullName: string;
  department: string;
  position?: string;
  status: string;
  totalPosts: number;
  totalEngagements: number;
  totalCompleted: number;
  totalMissed: number;
  completionRate: number;
}

export async function getStaffEngagementStats(params?: { search?: string; department?: string; status?: string; from?: string; to?: string }): Promise<StaffEngagementStats[]> {
  const q = new URLSearchParams();
  if (params?.search) q.set("search", params.search);
  if (params?.department) q.set("department", params.department);
  if (params?.status) q.set("status", params.status);
  if (params?.from) q.set("from", params.from);
  if (params?.to) q.set("to", params.to);
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/staff/engagement-stats?${queryString}` : `${BASE_URL}/staff/engagement-stats`;
  const res = await apiFetch(url, { headers: authHeaders() });
  return handleResponse<StaffEngagementStats[]>(res);
}

export async function deleteStaff(staffId: string): Promise<void> {
  const res = await apiFetch(`${BASE_URL}/staff/${staffId}`, {
    method: "DELETE",
    headers: authHeaders(),
  });
  await ensureOk(res, "Failed to delete staff.");
}

export async function archiveStaff(staffId: string): Promise<{ message: string }> {
  const res = await apiFetch(`${BASE_URL}/staff/${staffId}/archive`, {
    method: "POST",
    headers: authHeaders(),
  });
  return handleResponse<{ message: string }>(res);
}

export async function restoreStaff(staffId: string): Promise<{ message: string }> {
  const res = await apiFetch(`${BASE_URL}/staff/${staffId}/restore`, {
    method: "POST",
    headers: authHeaders(),
  });
  return handleResponse<{ message: string }>(res);
}

export async function getArchivedStaff(): Promise<Staff[]> {
  const res = await apiFetch(`${BASE_URL}/staff/archived`, { headers: authHeaders() });
  return handleResponse<Staff[]>(res);
}

export interface StaffPagedResult {
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
  items: Staff[];
}

export async function getStaffPaged(params?: {
  search?: string;
  department?: string;
  status?: string;
  page?: number;
  pageSize?: number;
}): Promise<StaffPagedResult> {
  const q = new URLSearchParams();
  if (params?.search) q.set("search", params.search);
  if (params?.department) q.set("department", params.department);
  if (params?.status) q.set("status", params.status);
  if (params?.page) q.set("page", params.page.toString());
  if (params?.pageSize) q.set("pageSize", params.pageSize.toString());
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/staff/paged?${queryString}` : `${BASE_URL}/staff/paged`;
  const res = await apiFetch(url, { headers: authHeaders() });
  return handleResponse<StaffPagedResult>(res);
}
