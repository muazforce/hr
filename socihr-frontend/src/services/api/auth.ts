import { BASE_URL, apiFetch, handleResponse } from "./client";

export interface LoginResult {
  token?: string;
  username: string;
  role?: string;
  departmentId?: string;
  departmentName?: string;
  requires2FA?: boolean;
  pendingToken?: string;
}

export async function login(username: string, password: string): Promise<LoginResult> {
  const res = await apiFetch(`${BASE_URL}/auth/login`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ Username: username, Password: password }),
  });
  return handleResponse<LoginResult>(res);
}

export async function verifyTotp(pendingToken: string, code: string): Promise<LoginResult> {
  const res = await apiFetch(`${BASE_URL}/auth/2fa/verify`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ PendingToken: pendingToken, Code: code }),
  });
  return handleResponse<LoginResult>(res);
}
