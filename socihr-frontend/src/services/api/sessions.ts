import { BASE_URL, apiFetch, authHeaders, ensureOk, handleResponse } from "./client";

export interface SessionPost {
  postID: string;
  platformID: string;
  platformName: string;
  postLink: string;
  companyID?: string;
  companyName?: string;
}

export interface MonitoringSession {
  sessionID: string;
  sessionDate: string;
  createdBy: string;
  createdAt: string;
  posts: SessionPost[];
  companies: { companyID: string; companyName: string }[];
}

export async function getSessions(): Promise<MonitoringSession[]> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession`, { headers: authHeaders() });
  return handleResponse<MonitoringSession[]>(res);
}

export async function createSession(data: { sessionDate: string; posts: { platformID: string; postLink: string }[]; companyIDs?: string[] }): Promise<{ sessionID: string }> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession`, { method: "POST", headers: authHeaders(), body: JSON.stringify(data) });
  return handleResponse<{ sessionID: string }>(res);
}

export async function updateSession(id: string, data: { sessionDate: string; companyIDs: string[]; platformIDs: string[] }): Promise<MonitoringSession> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/${id}`, {
    method: "PUT",
    headers: authHeaders(),
    body: JSON.stringify({ SessionDate: data.sessionDate, CompanyIDs: data.companyIDs, PlatformIDs: data.platformIDs }),
  });
  return handleResponse<MonitoringSession>(res);
}

export async function deleteSession(id: string): Promise<void> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/${id}`, { method: "DELETE", headers: authHeaders() });
  await ensureOk(res, "Failed to delete session.");
}

export async function updatePostLink(postId: string, postLink: string): Promise<{ postID: string; postLink: string }> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/posts/${postId}/link`, {
    method: "PATCH",
    headers: authHeaders(),
    body: JSON.stringify({ PostLink: postLink }),
  });
  return handleResponse<{ postID: string; postLink: string }>(res);
}

export interface Engagement {
  engagementID: string;
  sessionID: string;
  postID: string;
  staffID: string;
  staffName: string;
  department: string;
  staffType?: string;
  companyID?: string;
  companyName?: string;
  platformID: string;
  platformName: string;
  postLink: string;
  status: string;
  isLiked: boolean;
  isCommented: boolean;
  isShared: boolean;
  reason?: string | null;
  updatedBy: string | null;
  updatedAt: string | null;
}

export async function getEngagements(sessionId: string): Promise<Engagement[]> {
  const res = await apiFetch(`${BASE_URL}/engagement?sessionId=${sessionId}`, { headers: authHeaders() });
  return handleResponse<Engagement[]>(res);
}

export async function updateEngagementStatus(id: string, status: string): Promise<{ engagementID: string; status: string }> {
  const res = await apiFetch(`${BASE_URL}/engagement/${id}/status`, {
    method: "PATCH",
    headers: authHeaders(),
    body: JSON.stringify({ Status: status }),
  });
  return handleResponse<{ engagementID: string; status: string }>(res);
}

export async function updateEngagementAction(
  id: string,
  action: "like" | "comment" | "share",
  value: boolean
): Promise<{ engagementID: string; status: string; isLiked: boolean; isCommented: boolean; isShared: boolean }> {
  const res = await apiFetch(`${BASE_URL}/engagement/${id}/action`, {
    method: "PATCH",
    headers: authHeaders(),
    body: JSON.stringify({ Action: action, Value: value }),
  });
  return handleResponse<{ engagementID: string; status: string; isLiked: boolean; isCommented: boolean; isShared: boolean }>(res);
}

export async function updateEngagementReason(id: string, reason: string): Promise<{ engagementID: string; reason: string | null }> {
  const res = await apiFetch(`${BASE_URL}/engagement/${id}/reason`, {
    method: "PATCH",
    headers: authHeaders(),
    body: JSON.stringify({ Reason: reason }),
  });
  return handleResponse<{ engagementID: string; reason: string | null }>(res);
}

export async function bulkUpdateEngagementStatus(engagementIDs: string[], status: string): Promise<{ message: string; updatedCount: number; status: string }> {
  const res = await apiFetch(`${BASE_URL}/engagement/bulk-update`, {
    method: "POST",
    headers: authHeaders(),
    body: JSON.stringify({ EngagementIDs: engagementIDs, Status: status }),
  });
  return handleResponse<{ message: string; updatedCount: number; status: string }>(res);
}

export async function addStaffToSession(sessionID: string, staffIDs: string[]): Promise<{ message: string; addedStaffCount: number }> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/${sessionID}/add-staff`, {
    method: "POST",
    headers: authHeaders(),
    body: JSON.stringify({ StaffIds: staffIDs }),
  });
  return handleResponse<{ message: string; addedStaffCount: number }>(res);
}

export async function removeStaffFromSession(sessionID: string, staffID: string): Promise<{ message: string; removedEngagements: number }> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/${sessionID}/staff/${staffID}`, {
    method: "DELETE",
    headers: authHeaders(),
  });
  return handleResponse<{ message: string; removedEngagements: number }>(res);
}

export async function archiveSession(sessionId: string): Promise<{ message: string }> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/${sessionId}/archive`, {
    method: "POST",
    headers: authHeaders(),
  });
  return handleResponse<{ message: string }>(res);
}

export async function restoreSession(sessionId: string): Promise<{ message: string }> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/${sessionId}/restore`, {
    method: "POST",
    headers: authHeaders(),
  });
  return handleResponse<{ message: string }>(res);
}

export async function getArchivedSessions(): Promise<MonitoringSession[]> {
  const res = await apiFetch(`${BASE_URL}/monitoringsession/archived`, { headers: authHeaders() });
  return handleResponse<MonitoringSession[]>(res);
}

export interface SessionComparisonResult {
  sessionA: {
    sessionId: string;
    date: string;
    totalStaff: number;
    totalExpected: number;
    completed: number;
    missed: number;
    likes: number;
    comments: number;
    shares: number;
    rate: number;
    departments: { department: string; staffCount: number; completed: number; total: number; rate: number }[];
    platforms: { platform: string; likes: number; comments: number; shares: number; completed: number; total: number }[];
  };
  sessionB: {
    sessionId: string;
    date: string;
    totalStaff: number;
    totalExpected: number;
    completed: number;
    missed: number;
    likes: number;
    comments: number;
    shares: number;
    rate: number;
    departments: { department: string; staffCount: number; completed: number; total: number; rate: number }[];
    platforms: { platform: string; likes: number; comments: number; shares: number; completed: number; total: number }[];
  };
}

export async function compareSessions(sessionA: string, sessionB: string): Promise<SessionComparisonResult> {
  const res = await apiFetch(`${BASE_URL}/dashboard/session-comparison?sessionA=${sessionA}&sessionB=${sessionB}`, {
    headers: authHeaders(),
  });
  return handleResponse<SessionComparisonResult>(res);
}
