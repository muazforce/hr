import { useState, useEffect, useRef, useCallback, useLayoutEffect, useMemo } from "react";
import { createPortal } from "react-dom";
import { useNavigate } from "react-router-dom";
import Layout from "../components/Layout";
import ConfirmationDialog from "../components/ConfirmationDialog";
import {
  CalendarDays,
  Building2,
  ChevronUp,
  ChevronDown,
  Search,
  X,
  FileText,
  FileSpreadsheet
} from "lucide-react";
import {
  getSessions, getPlatforms, getCompanies, createSession, updateSession, deleteSession, archiveSession,
  getEngagements, updateEngagementAction, updateEngagementReason,
  downloadSessionReportPdf, downloadMultiSessionReportPdf,
  downloadSessionReportExcel, downloadMultiSessionReportExcel,
  addStaffToSession, removeStaffFromSession, getStaffList,
  type MonitoringSession, type Platform, type Engagement, type Company, type Staff
} from "../services/api";
import { queryClient } from "../lib/queryClient";
import { queryKeys } from "../lib/queryKeys";
import "./MonitoringPage.css";

function useDebounce<T>(value: T, delay: number): T {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const t = setTimeout(() => setDebounced(value), delay);
    return () => clearTimeout(t);
  }, [value, delay]);
  return debounced;
}

const CREATE_PLATFORMS = ["Instagram", "Facebook", "TikTok"];
const PLATFORM_COLORS: Record<string, string> = {
  Instagram: "#e1306c", Facebook: "#1877f2", TikTok: "#374151", LinkedIn: "#0a66c2"
};

const COMPANY_COLORS = ["#6366f1", "#0ea5e9", "#10b981", "#f59e0b"];

const calculateTicks = (_platformName: string, isLiked: boolean, isCommented: boolean, isShared: boolean) => {
  const expected = 3;
  let ticked = 0;
  if (isLiked) ticked++;
  if (isCommented) ticked++;
  if (isShared) ticked++;
  return { ticked, missed: expected - ticked, expected };
};

function parseDateOnly(dateStr: string) {
  const [y, m, d] = dateStr.split("-").map(Number);
  return new Date(y, m - 1, d);
}

function toTitleCase(str: string): string {
  if (!str) return "";
  return str
    .toLowerCase()
    .split(" ")
    .map((word) => {
      if (word.length === 0) return "";
      if (word.startsWith("(")) {
        return "(" + word.charAt(1).toUpperCase() + word.slice(2);
      }
      return word.charAt(0).toUpperCase() + word.slice(1);
    })
    .join(" ");
}

export default function MonitoringPage() {
  const navigate = useNavigate();
  const [sessions, setSessions] = useState<MonitoringSession[]>([]);
  const [platforms, setPlatforms] = useState<Platform[]>([]);
  const [companies, setCompanies] = useState<Company[]>([]);
  const [loading, setLoading] = useState(true);
  const [showCreate, setShowCreate] = useState(false);
  const [selectedSession, setSelectedSession] = useState<MonitoringSession | null>(null);
  const [engagements, setEngagements] = useState<Engagement[]>([]);
  const [loadingEng, setLoadingEng] = useState(false);
  const [saving, setSaving] = useState(false);
  const [selectedForReport, setSelectedForReport] = useState<Set<string>>(new Set());
  const [bulkAttestStaff, setBulkAttestStaff] = useState<{ staffID: string; staffName: string } | null>(null);
  const [bulkReason, setBulkReason] = useState("");
  const [savingBulk, setSavingBulk] = useState(false);

  const [sessionSearch, setSessionSearch] = useState("");
  const [selectedMonthFilter, setSelectedMonthFilter] = useState<string>("");
  const [isSessionPanelCollapsed, setIsSessionPanelCollapsed] = useState(false);

  const currentSessionIDRef = useRef<string | null>(null);

  const [filterName, setFilterName] = useState("");
  const [filterDept, setFilterDept] = useState("");
  const [filterCompany, setFilterCompany] = useState("");
  const [filterStaffType, setFilterStaffType] = useState("");

  const [selectedStaffID, setSelectedStaffID] = useState<string | null>(null);

  const [reasonModal, setReasonModal] = useState<{ staffName: string; engagementIDs: string[]; current: string } | null>(null);
  const [reasonInput, setReasonInput] = useState("");
  const [savingReason, setSavingReason] = useState(false);

  const [wizardStep, setWizardStep] = useState<1 | 2 | 3>(1);
  const [sessionDate, setSessionDate] = useState(new Date().toISOString().split("T")[0]);
  const [selectedCompanies, setSelectedCompanies] = useState<Set<string>>(new Set());
  const [selectedPlatforms, setSelectedPlatforms] = useState<Set<string>>(new Set());

  const [confirmDialog, setConfirmDialog] = useState<{
    isOpen: boolean;
    title: string;
    message: string;
    onConfirm: () => void;
    isLoading?: boolean;
    confirmLabel?: string;
    danger?: boolean;
  }>({ isOpen: false, title: "", message: "", onConfirm: () => {} });
  
  const [showAddStaffModal, setShowAddStaffModal] = useState(false);
  const [allStaff, setAllStaff] = useState<Staff[]>([]);
  const [selectedStaffForAdd, setSelectedStaffForAdd] = useState<Set<string>>(new Set());
  const [addingStaff, setAddingStaff] = useState(false);

  const [showRemoveStaffModal, setShowRemoveStaffModal] = useState(false);
  const [selectedStaffForRemove, setSelectedStaffForRemove] = useState<Set<string>>(new Set());
  const [removeSearch, setRemoveSearch] = useState("");

  const [showEdit, setShowEdit] = useState(false);
  const [editSession, setEditSession] = useState<MonitoringSession | null>(null);
  const [editDate, setEditDate] = useState("");
  const [editCompanies, setEditCompanies] = useState<Set<string>>(new Set());
  const [editPlatforms, setEditPlatforms] = useState<Set<string>>(new Set());
  const [editWizardStep, setEditWizardStep] = useState<1 | 2 | 3>(1);
  const [editSaving, setEditSaving] = useState(false);

  const debouncedFilterName = useDebounce(filterName, 300);

  const monthGroups = useMemo(() => {
    const map = new Map<string, { key: string; label: string; year: number; month: number; count: number }>();
    for (const s of sessions) {
      if (!s.sessionDate) continue;
      const d = parseDateOnly(s.sessionDate);
      const year = d.getFullYear();
      const month = d.getMonth() + 1;
      const key = `${year}-${String(month).padStart(2, "0")}`;
      const label = d.toLocaleDateString("en-MY", { month: "short", year: "numeric" });
      if (!map.has(key)) {
        map.set(key, { key, label, year, month, count: 0 });
      }
      map.get(key)!.count++;
    }
    return Array.from(map.values()).sort((a, b) => b.key.localeCompare(a.key));
  }, [sessions]);

  const activeMonthFilter = useMemo(() => {
    if (selectedMonthFilter !== "") return selectedMonthFilter;
    return monthGroups.length > 0 ? monthGroups[0].key : "all";
  }, [selectedMonthFilter, monthGroups]);

  const filteredSessions = useMemo(() => {
    return sessions.filter((s) => {
      if (activeMonthFilter !== "all") {
        const d = parseDateOnly(s.sessionDate);
        const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}`;
        if (key !== activeMonthFilter) return false;
      }
      if (sessionSearch.trim()) {
        const q = sessionSearch.toLowerCase();
        const d = parseDateOnly(s.sessionDate);
        const formatted = d.toLocaleDateString("en-MY", { day: "2-digit", month: "short", year: "numeric" }).toLowerCase();
        const weekday = d.toLocaleDateString("en-MY", { weekday: "long" }).toLowerCase();
        const coNames = s.companies?.map(c => c.companyName.toLowerCase()).join(" ") ?? "";
        const platNames = s.posts.map(p => p.platformName.toLowerCase()).join(" ");
        const match = s.sessionDate.includes(q) || formatted.includes(q) || weekday.includes(q) || coNames.includes(q) || platNames.includes(q);
        if (!match) return false;
      }
      return true;
    });
  }, [sessions, activeMonthFilter, sessionSearch]);

  const activeSessionMonthKey = useMemo(() => {
    if (!selectedSession) return null;
    const d = parseDateOnly(selectedSession.sessionDate);
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}`;
  }, [selectedSession]);

  const allInViewSelected = filteredSessions.length > 0 && filteredSessions.every(s => selectedForReport.has(s.sessionID));

  const toggleSelectAllInView = () => {
    if (allInViewSelected) {
      setSelectedForReport(prev => {
        const next = new Set(prev);
        filteredSessions.forEach(s => next.delete(s.sessionID));
        return next;
      });
    } else {
      setSelectedForReport(prev => {
        const next = new Set(prev);
        filteredSessions.forEach(s => next.add(s.sessionID));
        return next;
      });
    }
  };

  useEffect(() => {
    const cachedSessions = queryClient.getQueryData<MonitoringSession[]>(queryKeys.sessions.list);
    const cachedPlatforms = queryClient.getQueryData<Platform[]>(queryKeys.platform.list);
    const cachedCompanies = queryClient.getQueryData<Company[]>(queryKeys.company.list);

    if (cachedSessions) {
      setSessions(cachedSessions);
      if (cachedPlatforms) setPlatforms(cachedPlatforms);
      if (cachedCompanies) setCompanies(cachedCompanies);
      setLoading(false);
    } else {
      setLoading(true);
    }

    Promise.all([
      queryClient.fetchQuery({ queryKey: queryKeys.sessions.list, queryFn: getSessions }),
      queryClient.fetchQuery({ queryKey: queryKeys.platform.list, queryFn: getPlatforms }),
      queryClient.fetchQuery({ queryKey: queryKeys.company.list, queryFn: getCompanies }),
    ])
      .then(([s, p, c]) => { setSessions(s); setPlatforms(p); setCompanies(c); })
      .catch(console.error)
      .finally(() => setLoading(false));
  }, []);
  
  useEffect(() => {
    if (showAddStaffModal) {
      queryClient.fetchQuery({ queryKey: queryKeys.staff.list(), queryFn: () => getStaffList() })
        .then(setAllStaff)
        .catch(console.error);
      setSelectedStaffForAdd(new Set());
    }
  }, [showAddStaffModal]);

  function openCreateModal() {
    setWizardStep(1);
    setSessionDate(new Date().toISOString().split("T")[0]);
    setSelectedCompanies(new Set(companies.map((c) => c.companyID)));
    setSelectedPlatforms(new Set());
    setShowCreate(true);
  }

  async function handleCreateSession(e: React.FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      const posts = platforms
        .filter((p) => selectedPlatforms.has(p.platformID))
        .map((p) => ({ platformID: p.platformID, postLink: "" }));

      if (posts.length === 0) { alert("Please select at least one platform."); return; }
      if (selectedCompanies.size === 0) { alert("Please select at least one company."); return; }

      await createSession({
        sessionDate,
        posts,
        companyIDs: Array.from(selectedCompanies),
      });
      queryClient.invalidateQueries({ queryKey: queryKeys.sessions.all });
      queryClient.invalidateQueries({ queryKey: queryKeys.dashboard.all });
      setShowCreate(false);
      setSelectedPlatforms(new Set());
      setSelectedCompanies(new Set());
      const updated = await queryClient.fetchQuery({ queryKey: queryKeys.sessions.list, queryFn: getSessions });
      setSessions(updated);
    } catch (err: unknown) {
      alert(err instanceof Error ? err.message : "An error occurred.");
    } finally {
      setSaving(false);
    }
  }

  async function handleSelectSession(session: MonitoringSession) {
    const thisSessionID = session.sessionID;
    currentSessionIDRef.current = thisSessionID;

    setSelectedSession(session);
    setSelectedStaffID(null);
    setFilterName("");
    setFilterDept("");
    setFilterCompany("");
    setFilterStaffType("");

    const cachedEng = queryClient.getQueryData<Engagement[]>(queryKeys.sessions.engagements(thisSessionID));
    if (cachedEng) {
      setEngagements(cachedEng);
      setLoadingEng(false);
    } else {
      setEngagements([]);
      setLoadingEng(true);
    }

    try {
      const eng = await queryClient.fetchQuery({
        queryKey: queryKeys.sessions.engagements(thisSessionID),
        queryFn: () => getEngagements(thisSessionID),
      });
      if (currentSessionIDRef.current === thisSessionID) {
        setEngagements(eng);
      }
    } catch (err) {
      console.error(err);
    } finally {
      if (currentSessionIDRef.current === thisSessionID) {
        setLoadingEng(false);
      }
    }
  }

  async function handleAction(eng: Engagement, action: "like" | "comment" | "share", value: boolean) {
    const sessionAtClick = currentSessionIDRef.current;

    const originalLiked = eng.isLiked;
    const originalCommented = eng.isCommented;
    const originalShared = eng.isShared;
    const originalStatus = eng.status;

    const newLiked = action === "like" ? value : eng.isLiked;
    const newCommented = action === "comment" ? value : eng.isCommented;
    const newShared = action === "share" ? value : eng.isShared;
    const completed = newLiked && newCommented && newShared;
    const newStatus = completed ? "Completed" : "Missed";

    setEngagements((prev) => prev.map((e) => {
      if (e.engagementID !== eng.engagementID) return e;
      return { ...e, isLiked: newLiked, isCommented: newCommented, isShared: newShared, status: newStatus };
    }));
    
    try {
      await updateEngagementAction(eng.engagementID, action, value);
    } catch (err) {
      if (currentSessionIDRef.current === sessionAtClick) {
        setEngagements((prev) => prev.map((e) => {
          if (e.engagementID !== eng.engagementID) return e;
          return { ...e, isLiked: originalLiked, isCommented: originalCommented, isShared: originalShared, status: originalStatus };
        }));
      }
      console.error("Failed to update engagement:", err);
      alert(err instanceof Error ? err.message : "Gagal mengemaskini status tick.");
    }
  }

  function openReasonModal(row: { staffName: string; engagements: Engagement[] }) {
    const current = row.engagements.find(e => e.reason)?.reason || "";
    setReasonModal({ staffName: row.staffName, engagementIDs: row.engagements.map(e => e.engagementID), current });
    setReasonInput(current);
  }

  async function saveReason() {
    if (!reasonModal) return;
    setSavingReason(true);
    try {
      await Promise.all(reasonModal.engagementIDs.map(id => updateEngagementReason(id, reasonInput)));
      setEngagements((prev) => prev.map((e) =>
        reasonModal.engagementIDs.includes(e.engagementID) ? { ...e, reason: reasonInput || null } : e
      ));
      setReasonModal(null);
    } catch (err) {
      console.error(err);
    } finally {
      setSavingReason(false);
    }
  }

  function handleMarkAllClick(row: { staffID: string; staffName: string; engagements: Engagement[] }) {
    const allComplete = row.engagements.every(e => e.isLiked && e.isCommented && e.isShared);
    if (allComplete) return;
    const existingReason = row.engagements.find(e => e.reason)?.reason || "";
    setBulkAttestStaff({ staffID: row.staffID, staffName: row.staffName });
    setBulkReason(existingReason);
  }

  async function handleConfirmMarkAll() {
    if (!bulkAttestStaff) return;
    const staffEngs = engagements.filter(e => e.staffID === bulkAttestStaff.staffID);
    if (staffEngs.length === 0) {
      setBulkAttestStaff(null);
      return;
    }
    setSavingBulk(true);
    try {
      const ids = staffEngs.map(e => e.engagementID);
      await Promise.all(ids.map(id => updateEngagementAction(id, "like", true)));
      await Promise.all(ids.map(id => updateEngagementAction(id, "comment", true)));
      await Promise.all(ids.map(id => updateEngagementAction(id, "share", true)));
      if (bulkReason.trim()) {
        await Promise.all(ids.map(id => updateEngagementReason(id, bulkReason.trim())));
      }
      setEngagements((prev) => prev.map((e) =>
        ids.includes(e.engagementID)
          ? { ...e, isLiked: true, isCommented: true, isShared: true, status: "Completed", reason: bulkReason.trim() || e.reason }
          : e
      ));
      setBulkAttestStaff(null);
      setBulkReason("");
    } catch (err) {
      console.error("Failed to mark all complete:", err);
      alert(err instanceof Error ? err.message : "Failed to mark all complete.");
    } finally {
      setSavingBulk(false);
    }
  }

  async function handleDeleteSession(id: string) {
    setConfirmDialog({
      isOpen: true,
      title: "Delete Session",
      message: "Are you sure you want to delete this session? This action cannot be undone.",
      confirmLabel: "Delete",
      danger: true,
      onConfirm: async () => {
        setConfirmDialog(prev => ({ ...prev, isLoading: true }));
        try {
          await deleteSession(id);
          setSessions((prev) => prev.filter((s) => s.sessionID !== id));
          if (selectedSession?.sessionID === id) {
            setSelectedSession(null);
            setEngagements([]);
            currentSessionIDRef.current = null;
          }
        } catch (err: unknown) {
          alert(err instanceof Error ? err.message : "An error occurred.");
        } finally {
          setConfirmDialog({ isOpen: false, title: "", message: "", onConfirm: () => {} });
        }
      }
    });
  }

  async function handleArchiveSession(id: string) {
    setConfirmDialog({
      isOpen: true,
      title: "Archive Session",
      message: "Archive this session? It can be restored later from the Archive page.",
      confirmLabel: "Archive",
      danger: false,
      onConfirm: async () => {
        setConfirmDialog(prev => ({ ...prev, isLoading: true }));
        try {
          await archiveSession(id);
          setSessions((prev) => prev.filter((s) => s.sessionID !== id));
          if (selectedSession?.sessionID === id) {
            setSelectedSession(null);
            setEngagements([]);
            currentSessionIDRef.current = null;
          }
        } catch (err: unknown) {
          alert(err instanceof Error ? err.message : "An error occurred.");
        } finally {
          setConfirmDialog({ isOpen: false, title: "", message: "", onConfirm: () => {} });
        }
      }
    });
  }
  
  function handleRemoveStaffClick() {
    if (!selectedSession || selectedStaffForRemove.size === 0) return;
    const sessionID = selectedSession.sessionID;
    const ids = Array.from(selectedStaffForRemove);
    const names = allStaffRows
      .filter((r) => ids.includes(r.staffID))
      .map((r) => toTitleCase(r.staffName));
    const shown = names.slice(0, 3).join(", ") + (names.length > 3 ? ` +${names.length - 3} lagi` : "");
    setConfirmDialog({
      isOpen: true,
      title: "Remove Staff from Session",
      message: `Keluarkan ${names.length} staf (${shown}) dari sesi ini? Rekod engagement mereka akan dipadam. Staf itu sendiri TIDAK dipadam dari sistem.`,
      confirmLabel: "Remove",
      danger: true,
      onConfirm: async () => {
        setConfirmDialog(prev => ({ ...prev, isLoading: true }));
        try {
          let total = 0;
          for (const staffID of ids) {
            const result = await removeStaffFromSession(sessionID, staffID);
            total += result.removedEngagements;
          }
          setEngagements((prev) => prev.filter((e) => !ids.includes(e.staffID)));
          setSelectedStaffID((prev) => (prev && ids.includes(prev) ? null : prev));
          setSelectedStaffForRemove(new Set());
          setShowRemoveStaffModal(false);
          alert(`${names.length} staff removed (${total} records).`);
        } catch (err: unknown) {
          alert(err instanceof Error ? err.message : "An error occurred.");
        } finally {
          setConfirmDialog({ isOpen: false, title: "", message: "", onConfirm: () => {} });
        }
      }
    });
  }

  async function handleAddStaffToSession() {
    if (!selectedSession || selectedStaffForAdd.size === 0) return;
    const sessionIDAtCall = currentSessionIDRef.current;
    setAddingStaff(true);
    try {
      const result = await addStaffToSession(selectedSession.sessionID, Array.from(selectedStaffForAdd));
      alert(`${result.addedStaffCount} staff added successfully!`);
      if (currentSessionIDRef.current === sessionIDAtCall && sessionIDAtCall) {
        const eng = await getEngagements(sessionIDAtCall);
        if (currentSessionIDRef.current === sessionIDAtCall) {
          setEngagements(eng);
        }
      }
      setShowAddStaffModal(false);
    } catch (err: unknown) {
      alert(err instanceof Error ? err.message : "Failed to add staff.");
    } finally {
      setAddingStaff(false);
    }
  }

  function openEditModal(session: MonitoringSession, e: React.MouseEvent) {
    e.stopPropagation();
    setEditSession(session);
    setEditDate(session.sessionDate);
    const coIDs = new Set(session.companies?.map(c => c.companyID) ?? []);
    setEditCompanies(coIDs);
    const platIDs = new Set(session.posts.map(p => p.platformID));
    setEditPlatforms(platIDs);
    setEditWizardStep(1);
    setShowEdit(true);
  }

  async function handleEditSession(e: React.FormEvent) {
    e.preventDefault();
    if (!editSession) return;
    setEditSaving(true);
    try {
      const updated = await updateSession(editSession.sessionID, {
        sessionDate: editDate,
        companyIDs: Array.from(editCompanies),
        platformIDs: Array.from(editPlatforms),
      });
      setSessions(prev => prev.map(s => s.sessionID === updated.sessionID ? updated : s));
      if (selectedSession?.sessionID === updated.sessionID) {
        setSelectedSession(updated);
        const eng = await getEngagements(updated.sessionID);
        setEngagements(eng);
      }
      setShowEdit(false);
      setEditSession(null);
    } catch (err: unknown) {
      alert(err instanceof Error ? err.message : "An error occurred.");
    } finally {
      setEditSaving(false);
    }
  }

  type StaffRow = { staffID: string; staffName: string; department: string; staffType?: string; engagements: Engagement[] };

  const { allStaffRows, sessionDepts, sessionCompanies } = useMemo(() => {
    const staffMap = new Map<string, StaffRow>();
    engagements.forEach((eng) => {
      if (!staffMap.has(eng.staffID)) {
        staffMap.set(eng.staffID, {
          staffID: eng.staffID,
          staffName: eng.staffName,
          department: eng.department,
          staffType: eng.staffType,
          engagements: []
        });
      }
      staffMap.get(eng.staffID)!.engagements.push(eng);
    });
    const allRows: StaffRow[] = Array.from(staffMap.values()).sort((a, b) => {
      return a.staffName.localeCompare(b.staffName);
    });
    const depts: string[] = Array.from(new Set(allRows.map((r: StaffRow) => r.department).filter(Boolean)));
    const companies: { id: string; name: string }[] = Array.from(
      new Map(engagements.filter((e: Engagement) => e.companyID).map((e: Engagement) => [e.companyID!, e.companyName ?? "No Company"]))
    ).map(([id, name]) => ({ id, name }));
    return { allStaffRows: allRows, sessionDepts: depts, sessionCompanies: companies };
  }, [engagements]);

  const staffRows = useMemo(() => {
    return allStaffRows.filter((row: StaffRow) => {
      const nameOk = !debouncedFilterName || row.staffName.toLowerCase().includes(debouncedFilterName.toLowerCase());
      const deptOk = !filterDept || row.department === filterDept;
      const compOk = !filterCompany || row.engagements.some((e: Engagement) => e.companyID === filterCompany);
      const typeOk = !filterStaffType || (row.staffType || "Permanent") === filterStaffType;
      return nameOk && deptOk && compOk && typeOk;
    });
  }, [allStaffRows, debouncedFilterName, filterDept, filterCompany, filterStaffType]);

  const totalTicks = useMemo(() => {
    let completed = 0;
    let missed = 0;
    engagements.forEach(e => {
      const { ticked, missed: m } = calculateTicks(e.platformName, e.isLiked, e.isCommented, e.isShared);
      completed += ticked;
      missed += m;
    });
    return { completed, missed };
  }, [engagements]);

  const tableData = useMemo(() => {
    if (!selectedSession) {
      return { actionCols: [], coGroups: [], platGroups: [], coEndIndices: new Set() };
    }

    const actionCols: {
      postID: string; platformName: string; companyID: string; companyName: string;
      actionKey: "like" | "comment" | "share";
      label: string; disabled?: boolean;
    }[] = [];

    const platformOrder: Record<string, number> = { Facebook: 0, Instagram: 1, TikTok: 2 };
    let sortedPosts = [...selectedSession.posts].sort((a, b) => {
      const coA = (a.companyName || "").trim().toLowerCase();
      const coB = (b.companyName || "").trim().toLowerCase();
      if (coA !== coB) return coA.localeCompare(coB);
      return (platformOrder[a.platformName] ?? 99) - (platformOrder[b.platformName] ?? 99);
    });
    
    if (filterCompany) {
      sortedPosts = sortedPosts.filter(p => p.companyID === filterCompany);
    }

    sortedPosts.forEach((p) => {
      const plat = p.platformName;
      const coID = p.companyID ?? "";
      const coName = (p.companyName || "No Company").trim();
      const acts: { key: "like" | "comment" | "share"; label: string; disabled?: boolean }[] = [
        { key: "like", label: "Like" },
        { key: "comment", label: "Comment" },
        { key: "share", label: "Share" },
      ];

      acts.forEach((a) =>
        actionCols.push({ postID: p.postID, platformName: plat, companyID: coID, companyName: coName, actionKey: a.key, label: a.label, disabled: a.disabled })
      );
    });

    const coGroups: { companyID: string; name: string; color: string; span: number }[] = [];
    actionCols.forEach((col) => {
      const last = coGroups[coGroups.length - 1];
      if (last && last.name === col.companyName) {
        last.span++;
      } else {
        const idx = companies.findIndex(c => c.companyName === col.companyName);
        coGroups.push({
          companyID: col.companyID,
          name: col.companyName,
          color: idx >= 0 ? COMPANY_COLORS[idx % COMPANY_COLORS.length] : "#6b7280",
          span: 1
        });
      }
    });

    const platGroups: { postID: string; postLink: string; platformName: string; color: string; span: number }[] = [];
    actionCols.forEach((col) => {
      const last = platGroups[platGroups.length - 1];
      if (last && last.platformName === col.platformName && last.postID === col.postID) {
        last.span++;
      } else {
        const post = selectedSession.posts.find(p => p.postID === col.postID);
        platGroups.push({
          postID: col.postID,
          postLink: post?.postLink || "",
          platformName: col.platformName,
          color: PLATFORM_COLORS[col.platformName] || "var(--accent)",
          span: 1
        });
      }
    });

    const coEndIndices = new Set<number>();
    let cumSpan = 0;
    coGroups.forEach((cg) => { cumSpan += cg.span; coEndIndices.add(cumSpan - 1); });

    return { actionCols, coGroups, platGroups, coEndIndices };
  }, [selectedSession, filterCompany, companies]);

  const stepLabels = ["Date", "Company", "Platform"];

  const tableScrollRef = useRef<HTMLDivElement>(null);
  const topScrollRef = useRef<HTMLDivElement>(null);
  const topSpacerRef = useRef<HTMLDivElement>(null);

  const syncScroll = useCallback((source: "top" | "table") => {
    if (source === "top" && topScrollRef.current && tableScrollRef.current) {
      tableScrollRef.current.scrollLeft = topScrollRef.current.scrollLeft;
    } else if (source === "table" && tableScrollRef.current && topScrollRef.current) {
      topScrollRef.current.scrollLeft = tableScrollRef.current.scrollLeft;
    }
  }, []);

  useLayoutEffect(() => {
    const syncWidth = () => {
      if (tableScrollRef.current && topSpacerRef.current) {
        const tableEl = tableScrollRef.current.querySelector('table');
        if (tableEl) {
          topSpacerRef.current.style.width = tableEl.scrollWidth + 'px';
        }
      }
    };
    syncWidth();
    window.addEventListener('resize', syncWidth);
    return () => window.removeEventListener('resize', syncWidth);
  }, [engagements, staffRows, filterCompany]);

  return (
    <Layout>

      <div className="mon-wrap">
        <div className="mon-hdr">
          <div>
            <h1 className="mon-hdr-title">Monitoring Sessions</h1>
            <p className="mon-hdr-sub">Manage and verify staff engagement for each platform post</p>
          </div>
          <div style={{ display: "flex", gap: 8 }}>
            <button
              onClick={() => navigate('/archived', { state: { tab: 'sessions' } })}
              className="btn btn-secondary"
              style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 13 }}
            >
              <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round"><path d="M3 3h18v5H3zM3 8h18v13H3z" /><path d="M9 12h6" /></svg>
              Archived
            </button>
            <button
              id="create-session-btn"
              onClick={openCreateModal}
              className="btn btn-primary"
              style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 13 }}
            >
              <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><line x1="12" y1="5" x2="12" y2="19" /><line x1="5" y1="12" x2="19" y2="12" /></svg>
              New Session
            </button>
          </div>
        </div>

        <div className="sesh-panel">
          <div className="sesh-panel-hd">
            <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
              <CalendarDays size={14} style={{ color: "var(--accent)" }} />
              <div className="sesh-panel-label">Sessions</div>
              <div className="sesh-panel-count">{sessions.length}</div>
            </div>

            {selectedSession && (
              <div className="sesh-active-indicator-tag" title={selectedSession.sessionDate}>
                <span className="sesh-active-dot" />
                <span>
                  Active: <strong>{parseDateOnly(selectedSession.sessionDate).toLocaleDateString("en-MY", { day: "2-digit", month: "short", year: "numeric" })}</strong>
                </span>
              </div>
            )}

            <div style={{ flex: 1 }} />

            <div style={{ display: "flex", gap: 6, alignItems: "center" }}>
              <button
                type="button"
                onClick={() => setIsSessionPanelCollapsed(!isSessionPanelCollapsed)}
                className="btn btn-ghost btn-sm sesh-toggle-btn"
                title={isSessionPanelCollapsed ? "Expand selector" : "Minimize selector"}
              >
                {isSessionPanelCollapsed ? (
                  <>
                    <span>Show Sessions</span>
                    <ChevronDown size={13} />
                  </>
                ) : (
                  <>
                    <span>Minimize</span>
                    <ChevronUp size={13} />
                  </>
                )}
              </button>
            </div>
          </div>

          {isSessionPanelCollapsed ? (
            <div className="sesh-collapsed-bar" onClick={() => setIsSessionPanelCollapsed(false)}>
              <div className="sesh-collapsed-info">
                {selectedSession ? (
                  <>
                    <div className="sesh-cal-badge-mini">
                      <span className="sesh-cal-day-mini">{parseDateOnly(selectedSession.sessionDate).toLocaleDateString("en-MY", { day: "2-digit" })}</span>
                      <span className="sesh-cal-month-mini">{parseDateOnly(selectedSession.sessionDate).toLocaleDateString("en-MY", { month: "short" })}</span>
                    </div>
                    <div>
                      <div className="sesh-collapsed-title">
                        {parseDateOnly(selectedSession.sessionDate).toLocaleDateString("en-MY", { weekday: "long", day: "2-digit", month: "long", year: "numeric" })}
                      </div>
                      <div className="sesh-collapsed-meta">
                        {selectedSession.companies?.length || 0} companies • {new Set(selectedSession.posts.map(p => p.platformName)).size} platforms
                      </div>
                    </div>
                  </>
                ) : (
                  <span style={{ fontSize: 12, color: "var(--text-3)", fontStyle: "italic" }}>No session selected</span>
                )}
              </div>
              <div className="sesh-collapsed-action">
                <button
                  type="button"
                  onClick={(e) => { e.stopPropagation(); setIsSessionPanelCollapsed(false); }}
                  className="btn btn-secondary btn-sm"
                  style={{ fontSize: 11, height: 26, display: "flex", alignItems: "center", gap: 5 }}
                >
                  <CalendarDays size={12} />
                  <span>Change Session</span>
                  <ChevronDown size={12} />
                </button>
              </div>
            </div>
          ) : (
            <>
              <div className="sesh-toolbar">
                <div className="sesh-months-bar">
                  <button
                    type="button"
                    onClick={() => setSelectedMonthFilter("all")}
                    className={`sesh-month-pill ${activeMonthFilter === "all" ? "active" : ""}`}
                  >
                    All
                    <span className="sesh-pill-count">{sessions.length}</span>
                  </button>

                  {monthGroups.map((mg) => {
                    const isPillActive = activeMonthFilter === mg.key;
                    const hasActiveSession = activeSessionMonthKey === mg.key;
                    return (
                      <button
                        key={mg.key}
                        type="button"
                        onClick={() => setSelectedMonthFilter(mg.key)}
                        className={`sesh-month-pill ${isPillActive ? "active" : ""}`}
                        title={`${mg.label} (${mg.count} sessions)`}
                      >
                        {hasActiveSession && !isPillActive && <span className="sesh-active-dot-pill" title="Active session in this month" />}
                        {mg.label}
                        <span className="sesh-pill-count">{mg.count}</span>
                      </button>
                    );
                  })}
                </div>

                <div className="sesh-toolbar-actions">
                  <div className="sesh-search-wrap">
                    <Search size={12} className="sesh-search-ico" />
                    <input
                      type="text"
                      className="sesh-search-inp"
                      placeholder="Filter date / co..."
                      value={sessionSearch}
                      onChange={(e) => setSessionSearch(e.target.value)}
                    />
                    {sessionSearch && (
                      <button
                        type="button"
                        onClick={() => setSessionSearch("")}
                        style={{ position: "absolute", right: 6, top: "50%", transform: "translateY(-50%)", border: "none", background: "transparent", color: "var(--text-3)", cursor: "pointer", padding: 0 }}
                      >
                        <X size={11} />
                      </button>
                    )}
                  </div>

                  {filteredSessions.length > 0 && (
                    <button
                      type="button"
                      onClick={toggleSelectAllInView}
                      className="btn btn-ghost btn-sm"
                      style={{ fontSize: 11, height: 28, whiteSpace: "nowrap" }}
                      title="Select or deselect all sessions in this view"
                    >
                      {allInViewSelected ? "Deselect All" : (activeMonthFilter === "all" ? "Select All" : "Select Month")}
                    </button>
                  )}

                  {selectedForReport.size > 0 && (
                    <>
                      <span style={{ fontSize: 11, color: "var(--accent)", fontWeight: 700, whiteSpace: "nowrap" }}>
                        {selectedForReport.size} selected
                      </span>
                      <button
                        type="button"
                        onClick={() => setSelectedForReport(new Set())}
                        className="btn btn-ghost btn-sm"
                        style={{ fontSize: 11, color: "var(--text-3)", height: 28, padding: "0 6px" }}
                        title="Clear selections"
                      >
                        Clear
                      </button>
                      <button
                        type="button"
                        onClick={async () => {
                          try {
                            await downloadMultiSessionReportPdf(Array.from(selectedForReport));
                          } catch (err) {
                            alert(err instanceof Error ? err.message : "Failed to download PDF.");
                          }
                        }}
                        className="btn btn-primary btn-sm"
                        style={{ display: "flex", alignItems: "center", gap: 5, fontSize: 11, height: 28 }}
                      >
                        <FileText size={11} />
                        PDF ({selectedForReport.size})
                      </button>
                      <button
                        type="button"
                        onClick={async () => {
                          try {
                            await downloadMultiSessionReportExcel(Array.from(selectedForReport));
                          } catch (err) {
                            alert(err instanceof Error ? err.message : "Failed to download Excel.");
                          }
                        }}
                        className="btn btn-secondary btn-sm"
                        style={{ display: "flex", alignItems: "center", gap: 5, fontSize: 11, height: 28 }}
                      >
                        <FileSpreadsheet size={11} />
                        Excel ({selectedForReport.size})
                      </button>
                    </>
                  )}
                </div>
              </div>

              <div className="sesh-grid">
                {loading ? (
                  <div className="loader" style={{ padding: 24, gridColumn: "1 / -1" }}><div className="spin" /></div>
                ) : filteredSessions.length === 0 ? (
                  <div style={{ padding: "24px 10px", color: "var(--text-3)", fontSize: 12, textAlign: "center", gridColumn: "1 / -1" }}>
                    {sessionSearch ? `No sessions match "${sessionSearch}".` : "No sessions found for this period."}
                    {sessionSearch && (
                      <button type="button" onClick={() => setSessionSearch("")} className="btn btn-ghost btn-sm" style={{ marginLeft: 8, fontSize: 11 }}>
                        Clear Search
                      </button>
                    )}
                  </div>
                ) : (
                  filteredSessions.map((s) => {
                    const isActive = selectedSession?.sessionID === s.sessionID;
                    const d = parseDateOnly(s.sessionDate);
                    const dayNum = d.toLocaleDateString("en-MY", { day: "2-digit" });
                    const monthShort = d.toLocaleDateString("en-MY", { month: "short" });
                    const yearNum = d.getFullYear();
                    const weekdayStr = d.toLocaleDateString("en-MY", { weekday: "short" });
                    const uniquePlats = Array.from(new Set(s.posts.map(p => p.platformName)));
                    const coNames = s.companies?.map(c => c.companyName) ?? [];
                    const coCount = coNames.length;

                    return (
                      <div
                        key={s.sessionID}
                        className={`sesh-card ${isActive ? "active" : ""}`}
                        onClick={() => handleSelectSession(s)}
                        title={`Session: ${dayNum} ${monthShort} ${yearNum}`}
                      >
                        <div className="sesh-cal-badge">
                          <span className="sesh-cal-month">{monthShort}</span>
                          <span className="sesh-cal-day">{dayNum}</span>
                          <span className="sesh-cal-year">{weekdayStr}</span>
                        </div>

                        <div className="sesh-card-content">
                          <div className="sesh-card-header">
                            <span className="sesh-card-date-txt">
                              {dayNum} {monthShort} {yearNum}
                            </span>
                            {isActive && <span className="sesh-active-badge">Active</span>}
                          </div>

                          <div className="sesh-card-details">
                            {coCount > 0 && (
                              <span className="sesh-chip-co" title={coNames.join(", ")}>
                                <Building2 size={10.5} style={{ opacity: 0.7 }} />
                                {coCount} {coCount === 1 ? "co." : "cos."}
                              </span>
                            )}
                            <span className="sesh-chip-plats" title={uniquePlats.join(", ")}>
                              <span className="sesh-plat-dots">
                                {uniquePlats.map(pl => (
                                  <span
                                    key={pl}
                                    className="plat-pip"
                                    style={{ background: PLATFORM_COLORS[pl] || "var(--accent)" }}
                                    title={pl}
                                  />
                                ))}
                              </span>
                              {uniquePlats.length} {uniquePlats.length === 1 ? "plat." : "plats."}
                            </span>
                          </div>
                        </div>

                        <div className="sesh-card-side" onClick={(e) => e.stopPropagation()}>
                          <label className="sesh-checkbox-wrap" title="Select for multi-session report export">
                            <input
                              type="checkbox"
                              checked={selectedForReport.has(s.sessionID)}
                              onChange={(e) => {
                                e.stopPropagation();
                                setSelectedForReport(prev => {
                                  const next = new Set(prev);
                                  if (next.has(s.sessionID)) next.delete(s.sessionID);
                                  else next.add(s.sessionID);
                                  return next;
                                });
                              }}
                            />
                          </label>

                          <div className="sesh-card-actions">
                            <button
                              type="button"
                              onClick={(e) => openEditModal(s, e)}
                              className="sesh-btn-act edit"
                              title="Edit Session"
                            >
                              <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"/><path d="M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z"/></svg>
                            </button>
                            <button
                              type="button"
                              onClick={() => handleArchiveSession(s.sessionID)}
                              className="sesh-btn-act archive"
                              title="Archive"
                            >
                              <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M21 8v13H3V8" /><path d="M1 3h22v5H1z" /><path d="M10 12h4" /></svg>
                            </button>
                            <button
                              type="button"
                              onClick={() => handleDeleteSession(s.sessionID)}
                              className="sesh-btn-act delete"
                              title="Delete"
                            >
                              <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><polyline points="3 6 5 6 21 6" /><path d="M19 6l-1 14H6L5 6" /><path d="M10 11v6M14 11v6" /><path d="M9 6V4h6v2" /></svg>
                            </button>
                          </div>
                        </div>
                      </div>
                    );
                  })
                )}
              </div>
            </>
          )}
        </div>

        <div className="mon-grid">
          <div className="engage-area" style={{ width: "100%" }}>
            {!selectedSession ? (
              <div className="engage-empty">
                <div className="engage-empty-ico" style={{ display: "flex", justifyContent: "center" }}>
                  <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" style={{ opacity: 0.4 }}>
                    <rect width="18" height="18" x="3" y="4" rx="2" ry="2"/>
                    <line x1="16" x2="16" y1="2" y2="6"/>
                    <line x1="8" x2="8" y1="2" y2="6"/>
                    <line x1="3" x2="21" y1="10" y2="10"/>
                  </svg>
                </div>
                <p className="engage-empty-title">Select a Session</p>
                <p className="engage-empty-sub">Click any session from the top list to view and manage staff engagement.</p>
              </div>
            ) : (
              <div className="engage-card">
                <div className="engage-card-hd">
                  <div>
                    <div className="engage-card-title">Engagement Matrix</div>
                    <div className="engage-card-sub" style={{ display: "flex", alignItems: "center", gap: 5 }}>
                      <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><rect width="18" height="18" x="3" y="4" rx="2" ry="2"/><line x1="16" x2="16" y1="2" y2="6"/><line x1="8" x2="8" y1="2" y2="6"/><line x1="3" x2="21" y1="10" y2="10"/></svg>
                      {parseDateOnly(selectedSession.sessionDate).toLocaleDateString("en-MY", { weekday: "long", day: "2-digit", month: "long", year: "numeric" })}
                    </div>
                  </div>
                  <div className="stats-row" style={{ gap: 10, alignItems: "center" }}>
                    <span className="stat-chip chip-b" title="Total Staff in Session">
                      <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/></svg>
                      {allStaffRows.length}
                    </span>
                    <span className="stat-chip chip-g" title="Completed Ticks">
                      <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><polyline points="20 6 9 17 4 12"/></svg>
                      {totalTicks.completed}
                    </span>
                    <span className="stat-chip chip-r" title="Missed Ticks">
                      <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/></svg>
                      {totalTicks.missed}
                    </span>
                    <button
                      onClick={() => setShowAddStaffModal(true)}
                      className="btn btn-primary btn-sm"
                      style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 12 }}
                      title="Add Staff to Session"
                    >
                      <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="8.5" cy="7" r="4"/><path d="M20 8v6M23 11h-6"/></svg>
                      Add Staff
                    </button>
                    <button
                      onClick={() => { setSelectedStaffForRemove(new Set()); setRemoveSearch(""); setShowRemoveStaffModal(true); }}
                      className="btn btn-secondary btn-sm"
                      style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 12, color: "var(--red-text)", borderColor: "rgba(239, 68, 68, 0.35)" }}
                      title="Remove Staff from Session"
                    >
                      <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="8.5" cy="7" r="4"/><path d="M20 11h-6"/></svg>
                      Remove Staff
                    </button>
                    <button
                      onClick={() => {
                        try {
                          downloadSessionReportPdf(selectedSession.sessionID, selectedSession.sessionDate);
                        } catch (err) {
                          alert(err instanceof Error ? err.message : "Failed to download PDF.");
                        }
                      }}
                      className="btn btn-secondary btn-sm"
                      style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 12 }}
                      title="Download as PDF"
                    >
                      <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" /><polyline points="7 10 12 15 17 10" /><line x1="12" y1="15" x2="12" y2="3" /></svg>
                      PDF
                    </button>
                    <button
                      onClick={() => {
                        try {
                          downloadSessionReportExcel(selectedSession.sessionID, selectedSession.sessionDate);
                        } catch (err) {
                          alert(err instanceof Error ? err.message : "Failed to download Excel.");
                        }
                      }}
                      className="btn btn-secondary btn-sm"
                      style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 12 }}
                      title="Download as Excel"
                    >
                      <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" /><polyline points="7 10 12 15 17 10" /><line x1="12" y1="15" x2="12" y2="3" /></svg>
                      Excel
                    </button>
                  </div>
                </div>

                <div className="filter-bar">
                  <div className="fi-wrap">
                    <svg className="fi-icon" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5"><circle cx="11" cy="11" r="8"/><path d="m21 21-4.35-4.35"/></svg>
                    <input className="fi-inp" placeholder="Search staff name..." value={filterName} onChange={e => setFilterName(e.target.value)} />
                  </div>
                  <select className="fi-sel" value={filterDept} onChange={e => setFilterDept(e.target.value)}>
                    <option value="">All Departments</option>
                    {sessionDepts.map(d => <option key={d} value={d}>{d}</option>)}
                  </select>
                  <select className="fi-sel" value={filterCompany} onChange={e => setFilterCompany(e.target.value)}>
                    <option value="">All Companies</option>
                    {sessionCompanies.map(c => <option key={c.id} value={c.id!}>{c.name}</option>)}
                  </select>
                  <select className="fi-sel" value={filterStaffType} onChange={e => setFilterStaffType(e.target.value)}>
                    <option value="">All Staff (Permanent & Intern)</option>
                    <option value="Permanent">Permanent Staff</option>
                    <option value="Intern">🎓 Intern Only</option>
                  </select>
                  {(filterName || filterDept || filterCompany || filterStaffType) && (
                    <button
                      className="btn btn-ghost btn-sm"
                      style={{ fontSize: 12, color: "var(--text-3)", height: 32, whiteSpace: "nowrap" }}
                      onClick={() => { setFilterName(""); setFilterDept(""); setFilterCompany(""); setFilterStaffType(""); }}
                    >✕ Clear</button>
                  )}
                </div>

                {loadingEng ? (
                  <div className="loader" style={{ padding: 32 }}><div className="spin" /> Loading...</div>
                ) : engagements.length === 0 ? (
                  <div style={{ padding: "32px 20px", textAlign: "center" }}>
                    <p style={{ color: "var(--text-3)", fontSize: 13 }}>No staff found in this session.</p>
                  </div>
                ) : staffRows.length === 0 ? (
                  <div style={{ padding: "32px 20px", textAlign: "center" }}>
                    <p style={{ color: "var(--text-3)", fontSize: 13 }}>No staff match the current filter.</p>
                  </div>
                ) : (
                  (() => {
                    const { actionCols, coGroups, platGroups, coEndIndices } = tableData;
                    
                    const thStyle: React.CSSProperties = {
                      padding: "6px 5px", textAlign: "center", fontWeight: 600,
                      fontSize: 11, color: "var(--text-2)", whiteSpace: "nowrap"
                    };
                    const tdStyle: React.CSSProperties = {
                      padding: "6px", textAlign: "center", verticalAlign: "middle"
                    };
                    
                    return (
                      <div style={{ width: "100%" }}>
                        <div
                          ref={topScrollRef}
                          onScroll={() => syncScroll("top")}
                          style={{
                            overflowX: "scroll", overflowY: "hidden",
                            height: 10, width: "100%",
                            scrollbarWidth: "thin",
                          }}
                        >
                          <div ref={topSpacerRef} style={{ height: 1, minWidth: 1 }} />
                        </div>
                        <div
                          ref={tableScrollRef}
                          onScroll={() => syncScroll("table")}
                          style={{ overflowX: "auto", width: "100%" }}
                        >
                        <table className="simple-engage-table" style={{
                          width: "100%", fontSize: 13,
                          minWidth: 400 + actionCols.length * 54
                        }}>
                          <thead>
                            <tr style={{ background: "var(--panel-soft)" }}>
                              <th rowSpan={3} style={{ ...thStyle, width: 34, fontSize: 11, color: "var(--text-4)" }}>#</th>
                              <th rowSpan={3} style={{ ...thStyle, textAlign: "left", minWidth: 140, fontSize: 11.5, paddingLeft: 12 }}>Staff Name</th>
                              <th rowSpan={3} style={{ ...thStyle, textAlign: "left", minWidth: 90, fontSize: 11, paddingLeft: 10, borderRight: "2px solid var(--line-2)" }}>Department</th>
                              {coGroups.map((cg) => (
                                <th key={cg.companyID} colSpan={cg.span} style={{
                                  padding: "6px 8px", textAlign: "center", fontWeight: 700,
                                  fontSize: 11, letterSpacing: "0.04em", textTransform: "uppercase",
                                  color: cg.color, background: `${cg.color}10`,
                                  borderRight: "2px solid var(--line-2)"
                                }}>
                                  {cg.name}
                                </th>
                              ))}
                              <th rowSpan={3} style={{ ...thStyle, width: 140 }}>Actions</th>
                            </tr>
                            <tr style={{ background: "var(--panel-soft)" }}>
                              {(() => {
                                let platColIdx = 0;
                                return platGroups.map((pg, pi) => {
                                  const endIdx = platColIdx + pg.span - 1;
                                  const isCoEnd = coEndIndices.has(endIdx);
                                  platColIdx += pg.span;
                                  return (
                                    <th key={pi} colSpan={pg.span} style={{
                                      padding: "6px 6px", textAlign: "center", fontWeight: 600,
                                      fontSize: 11, color: pg.color, background: `${pg.color}08`,
                                      borderRight: isCoEnd ? "2px solid var(--line-2)" : undefined,
                                    }}>
                                      <div style={{ display: "inline-flex", alignItems: "center", justifyContent: "center", gap: 5 }}>
                                        {pg.postLink ? (
                                          <a
                                            href={pg.postLink}
                                            target="_blank"
                                            rel="noopener noreferrer"
                                            title={`Open ${pg.platformName} Post`}
                                            style={{
                                              color: pg.color,
                                              display: "inline-flex",
                                              alignItems: "center",
                                              gap: 4,
                                              fontWeight: 700,
                                              textDecoration: "none",
                                            }}
                                            onMouseEnter={(e) => (e.currentTarget.style.textDecoration = "underline")}
                                            onMouseLeave={(e) => (e.currentTarget.style.textDecoration = "none")}
                                          >
                                            <span>{pg.platformName}</span>
                                            <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6M15 3h6v6M10 14 21 3"/></svg>
                                          </a>
                                        ) : (
                                          <span style={{ color: pg.color, opacity: 0.85 }}>{pg.platformName}</span>
                                        )}
                                      </div>
                                    </th>
                                  );
                                });
                              })()}
                            </tr>
                            <tr style={{ background: "var(--panel-soft)" }}>
                              {actionCols.map((col, ci) => {
                                const platColor = PLATFORM_COLORS[col.platformName] || "var(--accent)";
                                const isLastInCo = coEndIndices.has(ci);
                                return (
                                  <th key={ci} style={{
                                    ...thStyle, fontSize: 10, fontWeight: 600, width: 60, minWidth: 60,
                                    color: col.disabled ? "var(--text-4)" : platColor,
                                    opacity: col.disabled ? 0.35 : 1,
                                    borderRight: isLastInCo ? "2px solid var(--line-2)" : undefined,
                                    padding: "5px 4px"
                                  }}>
                                    {col.label}
                                  </th>
                                );
                              })}
                            </tr>
                          </thead>
                          <tbody>
                            {staffRows.map((row, idx) => {
                              const reason = row.engagements.find(e => e.reason)?.reason;
                              const isRowSel = selectedStaffID === row.staffID;

                              return (
                                <tr
                                  key={row.staffID}
                                  onClick={() => setSelectedStaffID(row.staffID)}
                                  style={{
                                    background: isRowSel ? "rgba(99, 102, 241, 0.06)" : idx % 2 === 0 ? "var(--white)" : "var(--panel-soft)",
                                    cursor: "pointer",
                                    transition: "background 0.1s"
                                  }}
                                >
                                  <td style={{ ...tdStyle, color: "var(--text-4)", fontSize: 11.5 }}>
                                    {idx + 1}
                                  </td>
                                  <td style={{ ...tdStyle, textAlign: "left", fontWeight: 600, color: "var(--text-1)", whiteSpace: "nowrap", paddingLeft: 12 }}>
                                    <span style={{ display: "inline-flex", alignItems: "center", gap: 6 }}>
                                      {toTitleCase(row.staffName)}
                                      {row.staffType === "Intern" && (
                                        <span style={{
                                          fontSize: "0.68rem",
                                          fontWeight: 700,
                                          padding: "1px 6px",
                                          borderRadius: 9999,
                                          background: "var(--amber-soft)",
                                          color: "var(--amber-text)",
                                          border: "1px solid var(--amber-line)",
                                          lineHeight: 1.4,
                                        }}>
                                          🎓 Intern
                                        </span>
                                      )}
                                    </span>
                                  </td>
                                  <td style={{ ...tdStyle, textAlign: "left", color: "var(--text-3)", fontSize: 12, whiteSpace: "nowrap", paddingLeft: 10, borderRight: "2px solid var(--line-2)" }}>
                                    {row.department || "—"}
                                  </td>
                                  {actionCols.map((col, ci) => {
                                    const eng = row.engagements.find(e => e.postID === col.postID);
                                    const isTicked = eng
                                      ? (col.actionKey === "like" ? eng.isLiked : col.actionKey === "comment" ? eng.isCommented : eng.isShared)
                                      : false;
                                    const isLastInGroup =
                                      ci === actionCols.length - 1 ||
                                      actionCols[ci].companyName !== (actionCols[ci + 1]?.companyName ?? "");

                                    return (
                                      <td key={ci} style={{
                                        ...tdStyle,
                                        borderRight: isLastInGroup ? "2px solid var(--line-2)" : undefined
                                      }}>
                                        {eng ? (
                                          col.disabled ? (
                                            <span style={{ fontSize: 11, color: "var(--line-2)" }} title="Disabled">—</span>
                                          ) : (
                                            <input
                                              type="checkbox"
                                              checked={isTicked}
                                              onClick={(e) => e.stopPropagation()}
                                              onChange={(e) => { e.stopPropagation(); handleAction(eng, col.actionKey, e.target.checked); }}
                                              style={{ cursor: "pointer", width: 15, height: 15, accentColor: PLATFORM_COLORS[col.platformName] || "var(--accent)" }}
                                              title={`${col.label}`}
                                            />
                                          )
                                        ) : (
                                          <span style={{ color: "var(--text-4)", fontSize: 11 }}>—</span>
                                        )}
                                      </td>
                                    );
                                  })}
                                  <td style={{ ...tdStyle, padding: "4px 8px" }}>
                                    <div style={{ display: "inline-flex", alignItems: "center", gap: 5 }}>
                                      <button
                                        onClick={(e) => { e.stopPropagation(); handleMarkAllClick(row); }}
                                        title="Mark all 3 as complete"
                                        style={{
                                          fontSize: 10.5, padding: "3px 7px", borderRadius: 6,
                                          border: "1px solid rgba(16, 185, 129, 0.3)",
                                          cursor: "pointer", fontWeight: 600,
                                          background: "rgba(16, 185, 129, 0.08)",
                                          color: "var(--green-text)",
                                          whiteSpace: "nowrap",
                                          display: "inline-flex",
                                          alignItems: "center",
                                          gap: 3.5,
                                          fontFamily: "inherit"
                                        }}
                                      >
                                        <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><polyline points="20 6 9 17 4 12"/></svg>
                                        All 3
                                      </button>
                                      <button
                                        onClick={(e) => { e.stopPropagation(); openReasonModal(row); }}
                                        title={reason || "Add reason"}
                                        style={{
                                          fontSize: 10.5, padding: "3px 7px", borderRadius: 6,
                                          border: reason ? "1px solid rgba(99, 102, 241, 0.4)" : "1px solid var(--line)",
                                          cursor: "pointer", fontWeight: 600,
                                          background: reason ? "rgba(99, 102, 241, 0.08)" : "transparent",
                                          color: reason ? "var(--accent)" : "var(--text-3)",
                                          whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis",
                                          maxWidth: 80, fontFamily: "inherit",
                                          display: "inline-flex",
                                          alignItems: "center",
                                          gap: 3.5
                                        }}
                                      >
                                        <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round"><path d="M12 20h9"/><path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"/></svg>
                                        {reason ? reason : "Reason"}
                                      </button>
                                    </div>
                                  </td>
                                </tr>
                              );
                            })}
                          </tbody>
                        </table>
                      </div>
                      </div>
                    );
                  })()
                )}
              </div>
            )}
          </div>
        </div>
      </div>

      {bulkAttestStaff && typeof document !== "undefined" && createPortal(
        <div
          className="modal-overlay"
          style={{ position: "fixed", inset: 0, zIndex: 9999 }}
          onClick={(e) => e.target === e.currentTarget && !savingBulk && setBulkAttestStaff(null)}
        >
          <div className="modal-box" style={{ maxWidth: 420 }} onClick={(e) => e.stopPropagation()}>
            <div className="modal-head">
              <h2 className="modal-title">Mark All Complete</h2>
              <button onClick={() => !savingBulk && setBulkAttestStaff(null)} className="btn btn-ghost btn-icon btn-sm">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"><line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/></svg>
              </button>
            </div>
            <div style={{ display: "flex", flexDirection: "column", gap: 12, marginTop: 14 }}>
              <div style={{ padding: "8px 12px", background: "var(--surface-2)", borderRadius: 8, border: "1px solid var(--line)" }}>
                <p style={{ fontSize: 13, fontWeight: 600, color: "var(--text-1)" }}>{toTitleCase(bulkAttestStaff.staffName)}</p>
                <p style={{ fontSize: 11.5, color: "var(--text-3)", marginTop: 2 }}>
                  Will mark Like, Comment, and Share as completed for this staff across all platforms in this session.
                </p>
              </div>

              <div>
                <label className="input-label" style={{ marginBottom: 4 }}>Attestation Reason / Note (Optional)</label>
                <textarea
                  className="input"
                  placeholder="e.g. Verified on platform, Urusan Rasmi..."
                  value={bulkReason}
                  onChange={(e) => setBulkReason(e.target.value)}
                  rows={2}
                  style={{ resize: "vertical", fontSize: 12.5 }}
                  autoFocus
                />
              </div>

              <div style={{ display: "flex", gap: 8, justifyContent: "flex-end", marginTop: 4 }}>
                <button className="btn btn-secondary" onClick={() => setBulkAttestStaff(null)} disabled={savingBulk}>Cancel</button>
                <button className="btn btn-primary" onClick={handleConfirmMarkAll} disabled={savingBulk}>
                  {savingBulk ? <><span className="spin" style={{ width: 12, height: 12 }} /> Saving...</> : "Confirm & Complete"}
                </button>
              </div>
            </div>
          </div>
        </div>,
        document.body
      )}

      {showCreate && typeof document !== "undefined" && createPortal(
        <div className="modal-overlay" style={{ position: "fixed", inset: 0, zIndex: 9999 }} onClick={(e) => e.target === e.currentTarget && setShowCreate(false)}>
          <div className="modal-box" style={{ maxWidth: 520 }} onClick={(e) => e.stopPropagation()}>
            <div className="modal-head">
              <h2 className="modal-title">Create New Session</h2>
              <button onClick={() => setShowCreate(false)} className="btn btn-ghost btn-icon btn-sm">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round">
                  <line x1="18" y1="6" x2="6" y2="18" /><line x1="6" y1="6" x2="18" y2="18" />
                </svg>
              </button>
            </div>

            <div style={{ display: "flex", alignItems: "center", gap: 0, marginBottom: 24, padding: "0 4px" }}>
              {stepLabels.map((label, i) => {
                const stepNum = (i + 1) as 1 | 2 | 3;
                const isActive = wizardStep === stepNum;
                const isDone = wizardStep > stepNum;
                return (
                  <div key={i} style={{ display: "flex", alignItems: "center", flex: i < 2 ? 1 : 0 }}>
                    <div style={{ display: "flex", flexDirection: "column", alignItems: "center", gap: 4 }}>
                      <div style={{
                        width: 32, height: 32, borderRadius: "50%", display: "flex", alignItems: "center", justifyContent: "center",
                        fontWeight: 700, fontSize: 13, transition: "all 0.2s",
                        background: isDone ? "var(--green)" : isActive ? "var(--accent)" : "var(--surface-2)",
                        color: isDone || isActive ? "white" : "var(--text-3)",
                        border: `2px solid ${isDone ? "var(--green)" : isActive ? "var(--accent)" : "var(--line)"}`,
                      }}>
                        {isDone ? "✓" : stepNum}
                      </div>
                      <span style={{ fontSize: 11, fontWeight: 600, color: isActive ? "var(--accent)" : isDone ? "var(--green)" : "var(--text-4)", textTransform: "uppercase", letterSpacing: "0.04em" }}>
                        {label}
                      </span>
                    </div>
                    {i < 2 && (
                      <div style={{ flex: 1, height: 2, margin: "0 8px", marginBottom: 18, background: wizardStep > i + 1 ? "var(--green)" : "var(--line)", transition: "background 0.2s" }} />
                    )}
                  </div>
                );
              })}
            </div>

            {wizardStep === 1 && (
              <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
                <div>
                  <label className="input-label">Session Date</label>
                  <input
                    className="input"
                    type="date"
                    value={sessionDate}
                    onChange={(e) => setSessionDate(e.target.value)}
                    required
                    autoFocus
                  />
                  <p style={{ fontSize: 12, color: "var(--text-3)", marginTop: 6, fontStyle: "italic" }}>
                    * Choose the date for this monitoring session.
                  </p>
                </div>
                <div style={{ display: "flex", gap: 8, marginTop: 8 }}>
                  <button type="button" onClick={() => setShowCreate(false)} className="btn btn-secondary" style={{ flex: 1 }}>Cancel</button>
                  <button
                    type="button"
                    onClick={() => setWizardStep(2)}
                    disabled={!sessionDate}
                    className="btn btn-primary"
                    style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}
                  >
                    Next: Select Company
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M9 18l6-6-6-6" /></svg>
                  </button>
                </div>
              </div>
            )}

            {wizardStep === 2 && (
              <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
                <div>
                  <p style={{ fontSize: 12, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 10 }}>
                    Select Companies
                  </p>
                  <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8 }}>
                    {companies.map((c, ci) => {
                      const checked = selectedCompanies.has(c.companyID);
                      const color = COMPANY_COLORS[ci % COMPANY_COLORS.length];
                      return (
                        <label
                          key={c.companyID}
                          style={{
                            display: "flex", alignItems: "center", gap: 10,
                            padding: "12px 14px", borderRadius: 10, cursor: "pointer",
                            border: `1.5px solid ${checked ? color : "var(--line)"}`,
                            background: checked ? `${color}12` : "var(--surface-2)",
                            transition: "all 0.15s",
                          }}
                        >
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={(e) => {
                              setSelectedCompanies((prev) => {
                                const next = new Set(prev);
                                e.target.checked ? next.add(c.companyID) : next.delete(c.companyID);
                                return next;
                              });
                            }}
                            style={{ accentColor: color, width: 15, height: 15 }}
                          />
                          <div style={{ display: "flex", alignItems: "center", gap: 7 }}>
                            <div style={{ width: 10, height: 10, borderRadius: "50%", background: color, flexShrink: 0 }} />
                            <span style={{ fontWeight: 700, fontSize: 13, color: checked ? color : "var(--text-2)" }}>
                              {c.companyName}
                            </span>
                          </div>
                        </label>
                      );
                    })}
                  </div>
                  <p style={{ fontSize: 12, color: "var(--text-3)", fontStyle: "italic", marginTop: 8 }}>
                    * {selectedCompanies.size} of {companies.length} companies selected. Only staff from selected companies will be included.
                  </p>
                </div>
                <div style={{ display: "flex", gap: 8, marginTop: 8 }}>
                  <button type="button" onClick={() => setWizardStep(1)} className="btn btn-secondary" style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}>
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M15 18l-6-6 6-6" /></svg>
                    Back
                  </button>
                  <button
                    type="button"
                    onClick={() => setWizardStep(3)}
                    disabled={selectedCompanies.size === 0}
                    className="btn btn-primary"
                    style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}
                  >
                    Next: Select Platform
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M9 18l6-6-6-6" /></svg>
                  </button>
                </div>
              </div>
            )}

            {wizardStep === 3 && (
              <form onSubmit={handleCreateSession} style={{ display: "flex", flexDirection: "column", gap: 16 }}>
                <div>
                  <p style={{ fontSize: 12, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 10 }}>
                    Select Platforms
                  </p>
                  <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                    {platforms.filter((p) => CREATE_PLATFORMS.some(cp => cp.toLowerCase() === p.platformName.toLowerCase().trim())).map((p) => {
                      const checked = selectedPlatforms.has(p.platformID);
                      return (
                        <label
                          key={p.platformID}
                          style={{
                            display: "flex", alignItems: "center", gap: 8,
                            padding: "10px 16px", borderRadius: 8, cursor: "pointer",
                            border: `1.5px solid ${checked ? PLATFORM_COLORS[p.platformName] : "var(--line)"}`,
                            background: checked ? `${PLATFORM_COLORS[p.platformName]}14` : "var(--surface-2)",
                            transition: "var(--t)", flex: 1, minWidth: 120,
                          }}
                        >
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={(e) => {
                              setSelectedPlatforms((prev) => {
                                const next = new Set(prev);
                                e.target.checked ? next.add(p.platformID) : next.delete(p.platformID);
                                return next;
                              });
                            }}
                            style={{ accentColor: PLATFORM_COLORS[p.platformName] }}
                          />
                          <span style={{ fontWeight: 600, fontSize: 13, color: checked ? PLATFORM_COLORS[p.platformName] : "var(--text-2)" }}>
                            {p.platformName}
                          </span>
                        </label>
                      );
                    })}
                  </div>
                  <p style={{ fontSize: 12, color: "var(--text-3)", fontStyle: "italic", marginTop: 8 }}>
                    * Select which platforms are active for this session.
                  </p>
                </div>

                <div style={{ background: "var(--accent-soft)", border: "1px solid var(--accent-border)", borderRadius: 8, padding: "10px 14px" }}>
                  <p style={{ fontSize: 12, fontWeight: 700, color: "var(--text-2)", marginBottom: 4 }}>Session Summary</p>
                  <p style={{ fontSize: 12, color: "var(--text-3)" }}>{new Date(sessionDate + "T00:00:00").toLocaleDateString("en-US", { day: "2-digit", month: "long", year: "numeric" })}</p>
                  <p style={{ fontSize: 12, color: "var(--text-3)", marginTop: 2 }}>{selectedCompanies.size} company selected</p>
                  <p style={{ fontSize: 12, color: "var(--text-3)", marginTop: 2 }}>{selectedPlatforms.size} platform selected</p>
                </div>

                <div style={{ display: "flex", gap: 8, marginTop: 8 }}>
                  <button type="button" onClick={() => setWizardStep(2)} className="btn btn-secondary" style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}>
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M15 18l-6-6 6-6" /></svg>
                    Back
                  </button>
                  <button type="submit" disabled={saving || selectedPlatforms.size === 0} className="btn btn-primary" style={{ flex: 1 }}>
                    {saving ? <><span className="spin" style={{ width: 12, height: 12 }} /> Saving...</> : "Launch Session"}
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>,
        document.body
      )}
      
      {showEdit && editSession && typeof document !== "undefined" && createPortal(
        <div className="modal-overlay" style={{ position: "fixed", inset: 0, zIndex: 9999 }} onClick={(e) => e.target === e.currentTarget && setShowEdit(false)}>
          <div className="modal-box" style={{ maxWidth: 520 }} onClick={(e) => e.stopPropagation()}>
            <div className="modal-head">
              <h2 className="modal-title">Edit Session</h2>
              <button onClick={() => setShowEdit(false)} className="btn btn-ghost btn-icon btn-sm">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round">
                  <line x1="18" y1="6" x2="6" y2="18" /><line x1="6" y1="6" x2="18" y2="18" />
                </svg>
              </button>
            </div>

            <div style={{ display: "flex", alignItems: "center", gap: 0, marginBottom: 24, padding: "0 4px" }}>
              {(["Date", "Company", "Platform"] as const).map((label, i) => {
                const stepNum = (i + 1) as 1 | 2 | 3;
                const isActive = editWizardStep === stepNum;
                const isDone = editWizardStep > stepNum;
                return (
                  <div key={i} style={{ display: "flex", alignItems: "center", flex: i < 2 ? 1 : 0 }}>
                    <div style={{ display: "flex", flexDirection: "column", alignItems: "center", gap: 4 }}>
                      <div style={{
                        width: 32, height: 32, borderRadius: "50%", display: "flex", alignItems: "center", justifyContent: "center",
                        fontWeight: 700, fontSize: 13, transition: "all 0.2s",
                        background: isDone ? "var(--green)" : isActive ? "var(--accent)" : "var(--surface-2)",
                        color: isDone || isActive ? "white" : "var(--text-3)",
                        border: `2px solid ${isDone ? "var(--green)" : isActive ? "var(--accent)" : "var(--line)"}`,
                      }}>
                        {isDone ? "✓" : stepNum}
                      </div>
                      <span style={{ fontSize: 11, fontWeight: 600, color: isActive ? "var(--accent)" : isDone ? "var(--green)" : "var(--text-4)", textTransform: "uppercase", letterSpacing: "0.04em" }}>
                        {label}
                      </span>
                    </div>
                    {i < 2 && (
                      <div style={{ flex: 1, height: 2, margin: "0 8px", marginBottom: 18, background: editWizardStep > i + 1 ? "var(--green)" : "var(--line)", transition: "background 0.2s" }} />
                    )}
                  </div>
                );
              })}
            </div>

            {editWizardStep === 1 && (
              <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
                <div>
                  <label className="input-label">Session Date</label>
                  <input
                    className="input"
                    type="date"
                    value={editDate}
                    onChange={(e) => setEditDate(e.target.value)}
                    required
                    autoFocus
                  />
                  <p style={{ fontSize: 12, color: "var(--text-3)", marginTop: 6, fontStyle: "italic" }}>
                    * Adjust the date for this session.
                  </p>
                </div>
                <div style={{ display: "flex", gap: 8, marginTop: 8 }}>
                  <button type="button" onClick={() => setShowEdit(false)} className="btn btn-secondary" style={{ flex: 1 }}>Cancel</button>
                  <button
                    type="button"
                    onClick={() => setEditWizardStep(2)}
                    disabled={!editDate}
                    className="btn btn-primary"
                    style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}
                  >
                    Next: Companies
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M9 18l6-6-6-6" /></svg>
                  </button>
                </div>
              </div>
            )}

            {editWizardStep === 2 && (
              <div style={{ display: "flex", flexDirection: "column", gap: 16 }}>
                <div>
                  <p style={{ fontSize: 12, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 10 }}>
                    Select Companies
                  </p>
                  <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8 }}>
                    {companies.map((c, ci) => {
                      const checked = editCompanies.has(c.companyID);
                      const color = COMPANY_COLORS[ci % COMPANY_COLORS.length];
                      return (
                        <label
                          key={c.companyID}
                          style={{
                            display: "flex", alignItems: "center", gap: 10,
                            padding: "12px 14px", borderRadius: 10, cursor: "pointer",
                            border: `1.5px solid ${checked ? color : "var(--line)"}`,
                            background: checked ? `${color}12` : "var(--surface-2)",
                            transition: "all 0.15s",
                          }}
                        >
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={(e) => {
                              setEditCompanies((prev) => {
                                const next = new Set(prev);
                                e.target.checked ? next.add(c.companyID) : next.delete(c.companyID);
                                return next;
                              });
                            }}
                            style={{ accentColor: color, width: 15, height: 15 }}
                          />
                          <div style={{ display: "flex", alignItems: "center", gap: 7 }}>
                            <div style={{ width: 10, height: 10, borderRadius: "50%", background: color, flexShrink: 0 }} />
                            <span style={{ fontWeight: 700, fontSize: 13, color: checked ? color : "var(--text-2)" }}>
                              {c.companyName}
                            </span>
                          </div>
                        </label>
                      );
                    })}
                  </div>
                  <p style={{ fontSize: 12, color: "var(--text-3)", fontStyle: "italic", marginTop: 8 }}>
                    * Untick companies to remove them. Tick to add new ones.
                  </p>
                </div>
                <div style={{ display: "flex", gap: 8, marginTop: 8 }}>
                  <button type="button" onClick={() => setEditWizardStep(1)} className="btn btn-secondary" style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}>
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M15 18l-6-6 6-6" /></svg>
                    Back
                  </button>
                  <button
                    type="button"
                    onClick={() => setEditWizardStep(3)}
                    disabled={editCompanies.size === 0}
                    className="btn btn-primary"
                    style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}
                  >
                    Next: Platforms
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M9 18l6-6-6-6" /></svg>
                  </button>
                </div>
              </div>
            )}

            {editWizardStep === 3 && (
              <form onSubmit={handleEditSession} style={{ display: "flex", flexDirection: "column", gap: 16 }}>
                <div>
                  <p style={{ fontSize: 12, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 10 }}>
                    Select Platforms
                  </p>
                  <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                    {platforms.filter((p) => CREATE_PLATFORMS.some(cp => cp.toLowerCase() === p.platformName.toLowerCase().trim())).map((p) => {
                      const checked = editPlatforms.has(p.platformID);
                      return (
                        <label
                          key={p.platformID}
                          style={{
                            display: "flex", alignItems: "center", gap: 8,
                            padding: "10px 16px", borderRadius: 8, cursor: "pointer",
                            border: `1.5px solid ${checked ? PLATFORM_COLORS[p.platformName] : "var(--line)"}`,
                            background: checked ? `${PLATFORM_COLORS[p.platformName]}14` : "var(--surface-2)",
                            transition: "var(--t)", flex: 1, minWidth: 120,
                          }}
                        >
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={(e) => {
                              setEditPlatforms((prev) => {
                                const next = new Set(prev);
                                e.target.checked ? next.add(p.platformID) : next.delete(p.platformID);
                                return next;
                              });
                            }}
                            style={{ accentColor: PLATFORM_COLORS[p.platformName] }}
                          />
                          <span style={{ fontWeight: 600, fontSize: 13, color: checked ? PLATFORM_COLORS[p.platformName] : "var(--text-2)" }}>
                            {p.platformName}
                          </span>
                        </label>
                      );
                    })}
                  </div>
                  <p style={{ fontSize: 12, color: "var(--text-3)", fontStyle: "italic", marginTop: 8 }}>
                    * Untick to remove a platform, tick to add. Existing engagement data for kept platforms is preserved.
                  </p>
                </div>

                <div style={{ background: "var(--accent-soft)", border: "1px solid var(--accent-border)", borderRadius: 8, padding: "10px 14px" }}>
                  <p style={{ fontSize: 12, fontWeight: 700, color: "var(--text-2)", marginBottom: 4 }}>Changes Summary</p>
                  <p style={{ fontSize: 12, color: "var(--text-3)" }}>{new Date(editDate + "T00:00:00").toLocaleDateString("en-US", { day: "2-digit", month: "long", year: "numeric" })}</p>
                  <p style={{ fontSize: 12, color: "var(--text-3)", marginTop: 2 }}>{editCompanies.size} company selected</p>
                  <p style={{ fontSize: 12, color: "var(--text-3)", marginTop: 2 }}>{editPlatforms.size} platform selected</p>
                </div>

                <div style={{ display: "flex", gap: 8, marginTop: 8 }}>
                  <button type="button" onClick={() => setEditWizardStep(2)} className="btn btn-secondary" style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}>
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round"><path d="M15 18l-6-6 6-6" /></svg>
                    Back
                  </button>
                  <button type="submit" disabled={editSaving || editPlatforms.size === 0} className="btn btn-primary" style={{ flex: 1 }}>
                    {editSaving ? <><span className="spin" style={{ width: 12, height: 12 }} /> Saving...</> : "Save Changes"}
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>,
        document.body
      )}

      {showAddStaffModal && selectedSession && typeof document !== "undefined" && createPortal(
        <div className="modal-overlay" style={{ position: "fixed", inset: 0, zIndex: 9999 }} onClick={(e) => e.target === e.currentTarget && setShowAddStaffModal(false)}>
          <div className="modal-box" style={{ maxWidth: 520 }} onClick={(e) => e.stopPropagation()}>
            <div className="modal-head">
              <h2 className="modal-title">Add Staff to Session</h2>
              <button onClick={() => setShowAddStaffModal(false)} className="btn btn-ghost btn-icon btn-sm">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round">
                  <line x1="18" y1="6" x2="6" y2="18" /><line x1="6" y1="6" x2="18" y2="18" />
                </svg>
              </button>
            </div>
            
            <p style={{ fontSize: 12, color: "var(--text-3)", marginBottom: 16 }}>
              Select staff to add to this monitoring session ({parseDateOnly(selectedSession.sessionDate).toLocaleDateString("en-MY", { day: "2-digit", month: "short", year: "numeric" })})
            </p>
            
            <div style={{ maxHeight: 320, overflowY: "auto", border: "1px solid var(--line)", borderRadius: 10, padding: 8 }}>
              {(() => {
                const availableStaff = allStaff.filter(staff => !allStaffRows.some(row => row.staffID === staff.staffID));
                
                if (availableStaff.length === 0) {
                  return (
                    <div style={{ textAlign: "center", padding: "24px 8px", color: "var(--text-4)" }}>
                      No available staff to add (all staff are already in this session)
                    </div>
                  );
                }
                
                return (
                  <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
                    {availableStaff.map((staff) => {
                      const isChecked = selectedStaffForAdd.has(staff.staffID);
                      
                      return (
                        <label
                          key={staff.staffID}
                          style={{
                            display: "flex", alignItems: "center", gap: 10,
                            padding: "10px 12px", borderRadius: 8, cursor: "pointer",
                            border: `1.5px solid ${isChecked ? "var(--accent)" : "var(--line)"}`,
                            background: isChecked ? "var(--accent-soft)" : "var(--surface-2)",
                            transition: "all 0.15s",
                          }}
                        >
                          <input
                            type="checkbox"
                            checked={isChecked}
                            onChange={(e) => {
                              setSelectedStaffForAdd((prev) => {
                                const next = new Set(prev);
                                e.target.checked ? next.add(staff.staffID) : next.delete(staff.staffID);
                                return next;
                              });
                            }}
                            style={{ accentColor: "var(--accent)", width: 15, height: 15 }}
                          />
                          <div style={{ flex: 1, minWidth: 0 }}>
                            <div style={{ fontWeight: 600, fontSize: 13, color: "var(--text-1)", display: "flex", alignItems: "center", gap: 6 }}>
                              {toTitleCase(staff.fullName)}
                              {staff.staffType === "Intern" && (
                                <span style={{
                                  fontSize: "0.65rem",
                                  fontWeight: 700,
                                  padding: "1px 6px",
                                  borderRadius: 9999,
                                  background: "var(--amber-soft)",
                                  color: "var(--amber-text)",
                                  border: "1px solid var(--amber-line)",
                                  lineHeight: 1.4,
                                }}>
                                  🎓 Intern
                                </span>
                              )}
                            </div>
                            <div style={{ fontSize: 12, color: "var(--text-3)" }}>
                              {staff.department || "No Department"} • {staff.status}
                            </div>
                          </div>
                        </label>
                      );
                    })}
                  </div>
                );
              })()}
            </div>
            
            <div style={{ display: "flex", gap: 8, marginTop: 16 }}>
              <button type="button" onClick={() => setShowAddStaffModal(false)} className="btn btn-secondary" style={{ flex: 1 }}>Cancel</button>
              <button
                type="button"
                onClick={handleAddStaffToSession}
                disabled={addingStaff || selectedStaffForAdd.size === 0}
                className="btn btn-primary"
                style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6 }}
              >
                {addingStaff ? <><span className="spin" style={{ width: 12, height: 12 }} /> Adding...</> : `Add ${selectedStaffForAdd.size} Staff`}
              </button>
            </div>
          </div>
        </div>,
        document.body
      )}
      
      {showRemoveStaffModal && selectedSession && typeof document !== "undefined" && createPortal(
        <div className="modal-overlay" style={{ position: "fixed", inset: 0, zIndex: 9999 }} onClick={(e) => e.target === e.currentTarget && setShowRemoveStaffModal(false)}>
          <div className="modal-box" style={{ maxWidth: 520 }} onClick={(e) => e.stopPropagation()}>
            <div className="modal-head">
              <h2 className="modal-title">Remove Staff from Session</h2>
              <button onClick={() => setShowRemoveStaffModal(false)} className="btn btn-ghost btn-icon btn-sm">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round">
                  <line x1="18" y1="6" x2="6" y2="18" /><line x1="6" y1="6" x2="18" y2="18" />
                </svg>
              </button>
            </div>

            <p style={{ fontSize: 12, color: "var(--text-3)", marginBottom: 12 }}>
              Tick staf yang nak dikeluarkan dari sesi ini ({parseDateOnly(selectedSession.sessionDate).toLocaleDateString("en-MY", { day: "2-digit", month: "short", year: "numeric" })}). Rekod engagement mereka akan dipadam, tapi nama mereka kekal dalam sistem.
            </p>

            <div className="fi-wrap" style={{ marginBottom: 10 }}>
              <svg className="fi-icon" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5"><circle cx="11" cy="11" r="8"/><path d="m21 21-4.35-4.35"/></svg>
              <input className="fi-inp" placeholder="Search staff in this session..." value={removeSearch} onChange={e => setRemoveSearch(e.target.value)} />
            </div>

            <div style={{ maxHeight: 300, overflowY: "auto", border: "1px solid var(--line)", borderRadius: 10, padding: 8 }}>
              {(() => {
                const q = removeSearch.trim().toLowerCase();
                const inSession = allStaffRows.filter(row => !q || row.staffName.toLowerCase().includes(q));

                if (inSession.length === 0) {
                  return (
                    <div style={{ textAlign: "center", padding: "24px 8px", color: "var(--text-4)" }}>
                      {allStaffRows.length === 0 ? "No staff in this session." : "No staff match your search."}
                    </div>
                  );
                }

                return (
                  <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
                    {inSession.map((row) => {
                      const isChecked = selectedStaffForRemove.has(row.staffID);
                      const recCount = row.engagements.length;

                      return (
                        <label
                          key={row.staffID}
                          style={{
                            display: "flex", alignItems: "center", gap: 10,
                            padding: "10px 12px", borderRadius: 8, cursor: "pointer",
                            border: `1.5px solid ${isChecked ? "rgba(239, 68, 68, 0.55)" : "var(--line)"}`,
                            background: isChecked ? "rgba(239, 68, 68, 0.06)" : "var(--surface-2)",
                            transition: "all 0.15s",
                          }}
                        >
                          <input
                            type="checkbox"
                            checked={isChecked}
                            onChange={(e) => {
                              setSelectedStaffForRemove((prev) => {
                                const next = new Set(prev);
                                e.target.checked ? next.add(row.staffID) : next.delete(row.staffID);
                                return next;
                              });
                            }}
                            style={{ accentColor: "var(--red)", width: 15, height: 15 }}
                          />
                          <div style={{ flex: 1, minWidth: 0 }}>
                            <div style={{ fontWeight: 600, fontSize: 13, color: "var(--text-1)", display: "flex", alignItems: "center", gap: 6 }}>
                              {toTitleCase(row.staffName)}
                              {row.staffType === "Intern" && (
                                <span style={{
                                  fontSize: "0.65rem",
                                  fontWeight: 700,
                                  padding: "1px 6px",
                                  borderRadius: 9999,
                                  background: "var(--amber-soft)",
                                  color: "var(--amber-text)",
                                  border: "1px solid var(--amber-line)",
                                  lineHeight: 1.4,
                                }}>
                                  🎓 Intern
                                </span>
                              )}
                            </div>
                            <div style={{ fontSize: 12, color: "var(--text-3)" }}>
                              {row.department || "No Department"} • {recCount} record{recCount === 1 ? "" : "s"}
                            </div>
                          </div>
                        </label>
                      );
                    })}
                  </div>
                );
              })()}
            </div>

            <div style={{ display: "flex", gap: 8, marginTop: 16 }}>
              <button type="button" onClick={() => setShowRemoveStaffModal(false)} className="btn btn-secondary" style={{ flex: 1 }}>Cancel</button>
              <button
                type="button"
                onClick={handleRemoveStaffClick}
                disabled={selectedStaffForRemove.size === 0}
                className="btn btn-primary"
                style={{ flex: 1, display: "flex", alignItems: "center", justifyContent: "center", gap: 6, background: "var(--red)", borderColor: "var(--red)" }}
              >
                {`Remove ${selectedStaffForRemove.size} Staff`}
              </button>
            </div>
          </div>
        </div>,
        document.body
      )}

      {reasonModal && typeof document !== "undefined" && createPortal(
        <div
          className="modal-overlay"
          style={{ position: "fixed", inset: 0, zIndex: 9999 }}
          onClick={() => setReasonModal(null)}
        >
          <div
            className="modal-box"
            style={{ maxWidth: 380 }}
            onClick={(e) => e.stopPropagation()}
          >
            <div className="modal-head">
              <h2 className="modal-title">Reason — {toTitleCase(reasonModal.staffName)}</h2>
              <button onClick={() => setReasonModal(null)} className="btn btn-ghost btn-icon btn-sm">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"><line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/></svg>
              </button>
            </div>
            <p style={{ fontSize: 12, color: "var(--text-3)", marginBottom: 14 }}>Enter reason (applies to all posts for this staff in the session)</p>
            <textarea
              className="input"
              style={{ width: "100%", minHeight: 80, resize: "vertical", fontFamily: "inherit", fontSize: 13 }}
              placeholder="MC, Cuti Tahunan, Urusan Rasmi..."
              value={reasonInput}
              onChange={(e) => setReasonInput(e.target.value)}
              autoFocus
            />
            <div style={{ display: "flex", gap: 8, marginTop: 14 }}>
              <button className="btn btn-ghost" style={{ flex: 1 }} onClick={() => setReasonModal(null)}>Cancel</button>
              <button
                className="btn btn-primary"
                style={{ flex: 1 }}
                disabled={savingReason}
                onClick={saveReason}>
                {savingReason ? "Saving..." : "Save Reason"}
              </button>
            </div>
          </div>
        </div>,
        document.body
      )}

      <ConfirmationDialog
        isOpen={confirmDialog.isOpen}
        title={confirmDialog.title}
        message={confirmDialog.message}
        onConfirm={confirmDialog.onConfirm}
        onCancel={() => setConfirmDialog({ isOpen: false, title: "", message: "", onConfirm: () => {} })}
        isLoading={confirmDialog.isLoading}
        confirmLabel={confirmDialog.confirmLabel}
        danger={confirmDialog.danger}
      />
    </Layout>
  );
}
