import { BASE_URL, apiFetch, authHeaders, ensureOk, handleResponse } from "./client";

export interface Platform {
  platformID: string;
  platformName: string;
}

export async function getPlatforms(): Promise<Platform[]> {
  const res = await apiFetch(`${BASE_URL}/platform`, { headers: authHeaders() });
  return handleResponse<Platform[]>(res);
}

export interface Company {
  companyID: string;
  companyName: string;
}

export async function getCompanies(): Promise<Company[]> {
  const res = await apiFetch(`${BASE_URL}/company`, { headers: authHeaders() });
  return handleResponse<Company[]>(res);
}

export async function createCompany(name: string): Promise<Company> {
  const res = await apiFetch(`${BASE_URL}/company`, {
    method: "POST",
    headers: authHeaders(),
    body: JSON.stringify({ CompanyName: name })
  });
  return handleResponse<Company>(res);
}

export async function deleteCompany(id: string): Promise<void> {
  const res = await apiFetch(`${BASE_URL}/company/${id}`, { method: "DELETE", headers: authHeaders() });
  await ensureOk(res, "Failed to delete company.");
}

export interface Department {
  departmentID: string;
  departmentName: string;
}

export async function getDepartments(): Promise<Department[]> {
  const res = await apiFetch(`${BASE_URL}/department`, { headers: authHeaders() });
  return handleResponse<Department[]>(res);
}

export async function createDepartment(name: string): Promise<Department> {
  const res = await apiFetch(`${BASE_URL}/department`, {
    method: "POST",
    headers: authHeaders(),
    body: JSON.stringify({ DepartmentName: name })
  });
  return handleResponse<Department>(res);
}

export async function deleteDepartment(id: string): Promise<void> {
  const res = await apiFetch(`${BASE_URL}/department/${id}`, { method: "DELETE", headers: authHeaders() });
  await ensureOk(res, "Failed to delete department.");
}
