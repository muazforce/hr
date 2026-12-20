import { BASE_URL, apiFetch, authHeaders, handleResponse } from "./client";

export interface KpiData {
  totalStaff: number;
  totalSessions: number;
  totalPlatforms: number;
  totalExpected: number;
  totalCompleted: number;
  totalMissed: number;
  completionRate: number;
}

export async function getDashboardKpi(from?: string, to?: string, signal?: AbortSignal): Promise<KpiData> {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/dashboard/kpi?${queryString}` : `${BASE_URL}/dashboard/kpi`;
  const res = await apiFetch(url, { headers: authHeaders(), signal });
  return handleResponse<KpiData>(res);
}

export async function getMonthlyTrend(year?: number, signal?: AbortSignal) {
  const q = year ? `?year=${year}` : "";
  const res = await apiFetch(`${BASE_URL}/dashboard/monthly${q}`, { headers: authHeaders(), signal });
  return handleResponse<{ month: number; completed: number; missed: number; total: number }[]>(res);
}

export async function getWeeklyTrend(from?: string, to?: string, signal?: AbortSignal) {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/dashboard/weekly?${queryString}` : `${BASE_URL}/dashboard/weekly`;
  const res = await apiFetch(url, { headers: authHeaders(), signal });
  return handleResponse<{ week: string; completed: number; missed: number; total: number }[]>(res);
}

export async function getPlatformComparison(from?: string, to?: string, signal?: AbortSignal) {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/dashboard/platform-comparison?${queryString}` : `${BASE_URL}/dashboard/platform-comparison`;
  const res = await apiFetch(url, { headers: authHeaders(), signal });
  return handleResponse<{ platform: string; completed: number; missed: number; total: number }[]>(res);
}

export async function getCompanyPerformance(from?: string, to?: string, signal?: AbortSignal) {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/dashboard/company-performance?${queryString}` : `${BASE_URL}/dashboard/company-performance`;
  const res = await apiFetch(url, { headers: authHeaders(), signal });
  return handleResponse<{ companyID: string; company: string; completed: number; missed: number; total: number; rate: number }[]>(res);
}

export interface CompanySessionPerf {
  sessionId: string;
  date: string;
  label: string;
  likes: number;
  comments: number;
  shares: number;
  completed: number;
  missed: number;
  total: number;
  rate: number;
}

export interface CompanyPerformanceDetail {
  company: { companyID: string; companyName: string };
  sessions: CompanySessionPerf[];
}

export async function getCompanySessionPerformance(
  companyId: string, from?: string, to?: string, signal?: AbortSignal
): Promise<CompanyPerformanceDetail> {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const queryString = q.toString();
  const url = queryString
    ? `${BASE_URL}/company/${companyId}/performance?${queryString}`
    : `${BASE_URL}/company/${companyId}/performance`;
  const res = await apiFetch(url, { headers: authHeaders(), signal });
  return handleResponse<CompanyPerformanceDetail>(res);
}

export interface StaffPerformanceDetail {
  staff: {
    staffID: string;
    fullName: string;
    department: string | null;
    position: string | null;
    staffType: string;
    status: string;
  };
  sessions: CompanySessionPerf[];
}

export async function getStaffSessionPerformance(
  staffId: string, from?: string, to?: string, signal?: AbortSignal
): Promise<StaffPerformanceDetail> {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const queryString = q.toString();
  const url = queryString
    ? `${BASE_URL}/staff/${staffId}/performance?${queryString}`
    : `${BASE_URL}/staff/${staffId}/performance`;
  const res = await apiFetch(url, { headers: authHeaders(), signal });
  return handleResponse<StaffPerformanceDetail>(res);
}

export async function getStaffRanking(order: "top" | "bottom" = "top", limit = 10, from?: string, to?: string, signal?: AbortSignal) {
  const q = new URLSearchParams();
  q.set("order", order);
  q.set("limit", String(limit));
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const queryString = q.toString();
  const url = queryString ? `${BASE_URL}/dashboard/staff-ranking?${queryString}` : `${BASE_URL}/dashboard/staff-ranking`;
  const res = await apiFetch(url, { headers: authHeaders(), signal });
  return handleResponse<{ staffID: string; fullName: string; department: string; completed: number; total: number; completionRate: number }[]>(res);
}

export async function getHeatmap(year?: number, signal?: AbortSignal) {
  const q = year ? `?year=${year}` : "";
  const res = await apiFetch(`${BASE_URL}/dashboard/heatmap${q}`, { headers: authHeaders(), signal });
  return handleResponse<{ date: string; completed: number; total: number }[]>(res);
}

export interface TrendPoint {
  sessionId: string;
  date: string;
  label: string;
  likes: number;
  comments: number;
  shares: number;
  completed: number;
  missed: number;
  total: number;
  rate: number;
}

export async function getDashboardTrend(from?: string, to?: string): Promise<TrendPoint[]> {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  const qs = q.toString();
  const res = await apiFetch(`${BASE_URL}/dashboard/trend${qs ? `?${qs}` : ""}`, { headers: authHeaders() });
  return handleResponse<TrendPoint[]>(res);
}

export interface LeaderboardEntry {
  rank: number;
  staffID: string;
  fullName: string;
  department: string;
  position: string;
  completed: number;
  total: number;
  missed: number;
  completionRate: number;
  likes: number;
  comments: number;
  shares: number;
  score: number;
  tier: "Diamond" | "Gold" | "Silver" | "Bronze";
  medal?: string | null;
}

export async function getLeaderboard(params?: { from?: string; to?: string; department?: string }): Promise<LeaderboardEntry[]> {
  const q = new URLSearchParams();
  if (params?.from) q.set("from", params.from);
  if (params?.to) q.set("to", params.to);
  if (params?.department) q.set("department", params.department);
  const qs = q.toString();
  const res = await apiFetch(`${BASE_URL}/dashboard/leaderboard${qs ? `?${qs}` : ""}`, { headers: authHeaders() });
  return handleResponse<LeaderboardEntry[]>(res);
}
