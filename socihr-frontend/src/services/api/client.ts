export const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5094/api";

export function authHeaders(): Record<string, string> {
  return {
    "Content-Type": "application/json",
    Authorization: localStorage.getItem("token") ? `Bearer ${localStorage.getItem("token")}` : "",
  };
}

export function apiFetch(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  return fetch(input, init);
}

export async function handleResponse<T>(res: Response): Promise<T> {
  if (!res.ok) {
    if (res.status === 401) {
      localStorage.removeItem("token");
      localStorage.removeItem("username");
      localStorage.removeItem("role");
      localStorage.removeItem("departmentId");
      localStorage.removeItem("departmentName");
      window.location.replace("/login");
      throw new Error("Sesi tamat. Sila log masuk semula.");
    }
    const text = await res.text();
    let message = "An error occurred. Please try again.";
    try {
      const err = JSON.parse(text);
      if (err?.message) message = err.message;
      else if (err?.errors && typeof err.errors === "object") {
        const first = Object.values(err.errors).flat().find((v) => typeof v === "string");
        if (first) message = first as string;
        else if (typeof err?.title === "string") message = err.title;
      } else if (typeof err?.title === "string") message = err.title;
    } catch {
    }
    throw new Error(message);
  }
  return res.json();
}

export async function ensureOk(res: Response, fallback: string): Promise<void> {
  if (res.ok) return;
  const text = await res.text();
  let message = text || fallback;
  try {
    const err = JSON.parse(text);
    message = err?.message || fallback;
  } catch {}
  throw new Error(message);
}
