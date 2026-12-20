import { BASE_URL, apiFetch, authHeaders, ensureOk, handleResponse } from "./client";

export interface AppUser {
  userID: string;
  username: string;
  role: string;
  departmentID?: string;
  departmentName?: string;
}

export async function getUsers(): Promise<AppUser[]> {
  const res = await apiFetch(`${BASE_URL}/users`, { headers: authHeaders() });
  return handleResponse<AppUser[]>(res);
}

export async function createUser(data: { username: string; password: string; role: string; departmentID?: string }): Promise<AppUser> {
  const res = await apiFetch(`${BASE_URL}/users`, { method: "POST", headers: authHeaders(), body: JSON.stringify(data) });
  return handleResponse<AppUser>(res);
}

export async function updateUser(id: string, data: { username?: string; password?: string; departmentID?: string }): Promise<AppUser> {
  const res = await apiFetch(`${BASE_URL}/users/${id}`, { method: "PUT", headers: authHeaders(), body: JSON.stringify(data) });
  return handleResponse<AppUser>(res);
}

export async function deleteUser(id: string): Promise<void> {
  const res = await apiFetch(`${BASE_URL}/users/${id}`, { method: "DELETE", headers: authHeaders() });
  await ensureOk(res, "An error occurred.");
}
