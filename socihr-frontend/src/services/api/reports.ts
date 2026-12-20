import { BASE_URL, apiFetch } from "./client";

export async function downloadSessionReportPdf(sessionId: string, sessionDate: string): Promise<void> {
  try {
    const token = localStorage.getItem("token");
    if (!token) throw new Error("Not authenticated. Please login again.");
    
    const res = await apiFetch(`${BASE_URL}/monitoringsession/${sessionId}/report`, {
      headers: {
        Authorization: `Bearer ${token}`
      },
    });
    
    if (!res.ok) {
      const errText = await res.text();
      console.error("PDF response error:", res.status, errText);
      throw new Error(`Server error: ${res.status}`);
    }
    
    const blob = await res.blob();
    if (blob.size === 0) throw new Error("Empty PDF received.");
    
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `monitoring-report-${sessionDate}.pdf`;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
    console.log("PDF downloaded successfully:", a.download);
  } catch (err) {
    const msg = err instanceof Error ? err.message : "Failed to download PDF report.";
    console.error("Download error:", msg);
    throw new Error(msg);
  }
}

export async function downloadSessionReportExcel(sessionId: string, sessionDate: string): Promise<void> {
  try {
    const token = localStorage.getItem("token");
    if (!token) throw new Error("Not authenticated. Please login again.");

    const res = await apiFetch(`${BASE_URL}/monitoringsession/${sessionId}/report-excel`, {
      headers: {
        Authorization: `Bearer ${token}`
      },
    });

    if (!res.ok) {
      const errText = await res.text();
      console.error("Excel response error:", res.status, errText);
      throw new Error(`Server error: ${res.status}`);
    }

    const blob = await res.blob();
    if (blob.size === 0) throw new Error("Empty Excel received.");

    const url = window.URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `monitoring-report-${sessionDate}.xlsx`;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
    console.log("Excel downloaded successfully:", a.download);
  } catch (err) {
    const msg = err instanceof Error ? err.message : "Failed to download Excel report.";
    console.error("Download error:", msg);
    throw new Error(msg);
  }
}

export async function downloadMultiSessionReportExcel(sessionIds: string[]): Promise<void> {
  try {
    const token = localStorage.getItem("token");
    if (!token) throw new Error("Not authenticated. Please login again.");

    const res = await apiFetch(`${BASE_URL}/monitoringsession/multi-report-excel`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ SessionIDs: sessionIds }),
    });

    if (!res.ok) {
      const errText = await res.text();
      console.error("Multi Excel response error:", res.status, errText);
      alert(`Server error (${res.status}): ${errText}`);
      throw new Error(`Server error: ${res.status}`);
    }

    const blob = await res.blob();
    if (blob.size === 0) throw new Error("Empty Excel received.");

    const url = window.URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `combined-monitoring-report-${sessionIds.length}-sessions.xlsx`;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
  } catch (err) {
    const msg = err instanceof Error ? err.message : "Failed to download multi-session Excel report.";
    console.error("Download error:", msg);
    throw new Error(msg);
  }
}

export async function downloadMultiSessionReportPdf(sessionIds: string[]): Promise<void> {
  try {
    const token = localStorage.getItem("token");
    if (!token) throw new Error("Not authenticated. Please login again.");

    const res = await apiFetch(`${BASE_URL}/monitoringsession/multi-report`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ SessionIDs: sessionIds }),
    });

    if (!res.ok) {
      const errText = await res.text();
      console.error("Multi PDF response error:", res.status, errText);
      alert(`Server error (${res.status}): ${errText}`);
      throw new Error(`Server error: ${res.status}`);
    }

    const blob = await res.blob();
    if (blob.size === 0) throw new Error("Empty PDF received.");

    const url = window.URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `combined-monitoring-report-${sessionIds.length}-sessions.pdf`;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
  } catch (err) {
    const msg = err instanceof Error ? err.message : "Failed to download multi-session PDF report.";
    console.error("Download error:", msg);
    throw new Error(msg);
  }
}

export async function downloadCustomReportPdf(
  from: string,
  to: string,
  options: {
    showCards?: boolean;
    showRanking?: boolean;
    showPlatformCompany?: boolean;
    showDaily?: boolean;
    showMonitoringSessions?: boolean;
    showStaffTable?: boolean;
  },
  departments?: string[]
): Promise<void> {
  try {
    const token = localStorage.getItem("token");
    if (!token) throw new Error("Not authenticated. Please login again.");

    const params = new URLSearchParams();
    if (from) params.append("from", from);
    if (to) params.append("to", to);
    params.append("showCards", (options.showCards ?? true).toString());
    params.append("showRanking", (options.showRanking ?? true).toString());
    params.append("showPlatformCompany", (options.showPlatformCompany ?? true).toString());
    params.append("showDaily", (options.showDaily ?? true).toString());
    params.append("showMonitoringSessions", (options.showMonitoringSessions ?? true).toString());
    params.append("showStaffTable", (options.showStaffTable ?? true).toString());
    if (departments && departments.length > 0) params.append("departments", departments.join(","));

    const res = await apiFetch(`${BASE_URL}/reports/pdf?${params}`, {
      method: "GET",
      headers: { Authorization: `Bearer ${token}` },
    });

    if (!res.ok) {
      const errText = await res.text();
      console.error("Custom PDF response error:", res.status, errText);
      alert(`Server error (${res.status}): ${errText}`);
      throw new Error(`Server error: ${res.status}`);
    }

    const blob = await res.blob();
    if (blob.size === 0) throw new Error("Empty PDF received.");

    const url = window.URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `SociHR_Custom_Report_${from}_to_${to}.pdf`;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
  } catch (err) {
    const msg = err instanceof Error ? err.message : "Failed to generate custom report.";
    console.error("Download error:", msg);
    throw new Error(msg);
  }
}

export async function downloadCustomReportExcel(
  from: string,
  to: string,
  options: {
    showCards?: boolean;
    showRanking?: boolean;
    showPlatformCompany?: boolean;
    showDaily?: boolean;
    showMonitoringSessions?: boolean;
    showStaffTable?: boolean;
  },
  departments?: string[]
): Promise<void> {
  try {
    const token = localStorage.getItem("token");
    if (!token) throw new Error("Not authenticated. Please login again.");

    const res = await apiFetch(`${BASE_URL}/reports/custom-excel`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({
        DateFrom: from || null,
        DateTo: to || null,
        IncludeSummaryCards: options.showCards ?? true,
        IncludeStaffRanking: options.showRanking ?? true,
        IncludePlatformCompany: options.showPlatformCompany ?? true,
        IncludeDaily: options.showDaily ?? true,
        IncludeStaffTable: options.showStaffTable ?? true,
        IncludeMonitoringSessions: options.showMonitoringSessions ?? true,
        Departments: departments && departments.length > 0 ? departments : null,
      }),
    });

    if (!res.ok) {
      const errText = await res.text();
      console.error("Custom Excel response error:", res.status, errText);
      alert(`Server error (${res.status}): ${errText}`);
      throw new Error(`Server error: ${res.status}`);
    }

    const blob = await res.blob();
    if (blob.size === 0) throw new Error("Empty Excel received.");

    const url = window.URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `SociHR_Custom_Report_${from}_to_${to}.xlsx`;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
  } catch (err) {
    const msg = err instanceof Error ? err.message : "Failed to generate custom Excel report.";
    console.error("Download error:", msg);
    throw new Error(msg);
  }
}

export function buildReportUrl(format: "excel" | "pdf", from?: string, to?: string, departments?: string[]): string {
  const q = new URLSearchParams();
  if (from) q.set("from", from);
  if (to) q.set("to", to);
  if (departments && departments.length > 0) q.set("departments", departments.join(","));
  const queryString = q.toString();
  return queryString ? `${BASE_URL}/reports/${format}?${queryString}` : `${BASE_URL}/reports/${format}`;
}
