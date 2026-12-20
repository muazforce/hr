import { useState, useEffect, memo } from "react";
import { motion, AnimatePresence } from "motion/react";
import { Clock, CalendarDays, BarChart3 } from "lucide-react";
import { getSessions, getEngagements, type KpiData } from "../services/api";

const MAX_SESSIONS = 20;
const CONCURRENCY  = 4;

const calculateTicks = (_platformName: string, isLiked: boolean, isCommented: boolean, isShared: boolean) => {
  const expected = 3;
  let ticked = 0;
  if (isLiked) ticked++;
  if (isCommented) ticked++;
  if (isShared) ticked++;
  return { ticked, missed: expected - ticked, expected };
};

interface MetricRow {
  id: string;
  label: string;
  date?: string;
  completed: number;
  missed: number;
  total: number;
  rate: number;
}

const MetricTableRow = memo(({ metric, idx }: { metric: MetricRow; idx: number }) => (
  <motion.tr
    key={metric.id}
    initial={{ opacity: 0, x: -10 }}
    animate={{ opacity: 1, x: 0 }}
    transition={{ delay: idx * 0.02, duration: 0.2 }}
  >
    <td style={{ color: "var(--text-4)", fontWeight: 600 }}>{idx + 1}</td>
    <td style={{ fontWeight: 600, color: "var(--text-1)" }}>{metric.label}</td>
    <td style={{ color: "var(--text-2)", fontSize: 13 }}>
      {metric.date
        ? (() => {
            const [y, m, d] = metric.date!.split("-").map(Number);
            return new Date(y, m - 1, d).toLocaleDateString("en-US", {
              day: "2-digit",
              month: "short",
              year: "numeric",
            });
          })()
        : "—"}
    </td>
    <td style={{ textAlign: "center" }}>
      <span className="badge badge-green">{metric.completed}</span>
    </td>
    <td style={{ textAlign: "center" }}>
      <span className="badge badge-red">{metric.missed}</span>
    </td>
    <td style={{ textAlign: "center", fontWeight: 700, color: "var(--text-1)" }}>{metric.total}</td>
    <td style={{ textAlign: "center" }}>
      <span
        className={`badge ${
          metric.rate >= 75 ? "badge-green" : metric.rate >= 50 ? "badge-amber" : "badge-red"
        }`}
      >
        {metric.rate}%
      </span>
    </td>
  </motion.tr>
));

function getDateRange(filter: string): { from?: string; to?: string } {
  const now = new Date();
  const fmt = (d: Date) => d.toISOString().split("T")[0];
  const today = fmt(now);

  switch (filter) {
    case "today": return { from: today, to: today };
    case "week": {
      const start = new Date(now); start.setDate(now.getDate() - now.getDay());
      return { from: fmt(start), to: today };
    }
    case "month": {
      const start = new Date(now.getFullYear(), now.getMonth(), 1);
      return { from: fmt(start), to: today };
    }
    case "3months": {
      const start = new Date(now); start.setMonth(now.getMonth() - 3);
      return { from: fmt(start), to: today };
    }
    case "6months": {
      const start = new Date(now); start.setMonth(now.getMonth() - 6);
      return { from: fmt(start), to: today };
    }
    case "year": {
      const start = new Date(now); start.setFullYear(now.getFullYear() - 1);
      return { from: fmt(start), to: today };
    }
    default: return {};
  }
}

export default function EngagementMetrics({ filter = "month", kpiData: kpiProp }: { filter?: string; kpiData?: KpiData | null }) {
  const [mode, setMode] = useState<"session" | "overall">("session");
  const [metrics, setMetrics] = useState<MetricRow[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    loadData();
  }, [mode, filter]);

  async function loadData() {
    setLoading(true);
    try {
      if (mode === "overall") {
        const kpiData = kpiProp ?? await (async () => {
          const { from, to } = getDateRange(filter);
          const { getDashboardKpi } = await import("../services/api");
          return getDashboardKpi(from, to);
        })();
        setMetrics([
          {
            id: "overall",
            label: "All Sessions Combined",
            completed: kpiData.totalCompleted,
            missed: kpiData.totalMissed,
            total: kpiData.totalExpected,
            rate: kpiData.completionRate,
          },
        ]);
      } else {
        const allSessions = await getSessions();
        const limited = allSessions.slice(0, MAX_SESSIONS);

        async function fetchWithLimit<T>(tasks: (() => Promise<T>)[], limit: number): Promise<T[]> {
          const results: T[] = [];
          let index = 0;
          async function worker() {
            while (index < tasks.length) {
              const i = index++;
              results[i] = await tasks[i]();
            }
          }
          await Promise.all(Array.from({ length: Math.min(limit, tasks.length) }, worker));
          return results;
        }

        const allData = await fetchWithLimit(
          limited.map((session) => () =>
            getEngagements(session.sessionID).then((engagements) => ({ session, engagements }))
          ),
          CONCURRENCY
        );

        const sessionMetrics: MetricRow[] = allData.map(({ session, engagements }, idx) => {
          let totalCompleted = 0;
          let totalMissed = 0;
          let totalExpected = 0;
          
          engagements.forEach(e => {
            const { ticked, missed, expected } = calculateTicks(
              e.platformName, 
              e.isLiked, 
              e.isCommented, 
              e.isShared
            );
            totalCompleted += ticked;
            totalMissed += missed;
            totalExpected += expected;
          });
          
          const rate = totalExpected > 0 ? Math.round((totalCompleted / totalExpected) * 100) : 0;

          return {
            id: session.sessionID,
            label: `Session ${idx + 1}`,
            date: session.sessionDate,
            completed: totalCompleted,
            missed: totalMissed,
            total: totalExpected,
            rate,
          };
        });

        sessionMetrics.sort((a, b) => (b.date || "").localeCompare(a.date || ""));
        setMetrics(sessionMetrics);
      }
    } catch (err) {
      if (err instanceof DOMException && err.name === "AbortError") return;
      console.error("Failed to load metrics:", err);
    } finally {
      setLoading(false);
    }
  }

  return (
    <motion.div
      className="card chart-animate"
      initial={{ opacity: 0, y: 20 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.6, ease: [0.16, 1, 0.3, 1] }}
      style={{ marginTop: 24 }}
    >
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 20, flexWrap: "wrap", gap: 12 }}>
        <div>
          <h2 style={{ fontSize: 15, fontWeight: 700, color: "var(--text-1)", marginBottom: 4 }}>
            Engagement Tick Metrics
          </h2>
          <p style={{ fontSize: 12, color: "var(--text-3)" }}>
            View completion statistics {mode === "overall" ? "across all sessions" : "by individual session"}
          </p>
        </div>

        <div style={{ display: "flex", gap: 4, background: "var(--surface-2)", borderRadius: 8, padding: 3, border: "1px solid var(--line)" }}>
          <button
            onClick={() => setMode("overall")}
            className={`btn btn-sm ${mode === "overall" ? "btn-primary" : "btn-ghost"}`}
            style={{ height: 32 }}
          >
            <Clock size={14} aria-hidden="true" />
            Overall
          </button>
          <button
            onClick={() => setMode("session")}
            className={`btn btn-sm ${mode === "session" ? "btn-primary" : "btn-ghost"}`}
            style={{ height: 32 }}
          >
            <CalendarDays size={14} aria-hidden="true" />
            By Session
          </button>
        </div>
      </div>

      {loading ? (
        <div className="loader" style={{ padding: "40px 0" }}>
          <div className="spin" />
          <span>Loading metrics...</span>
        </div>
      ) : metrics.length === 0 ? (
        <div className="empty" style={{ padding: "40px 20px" }}>
          <div className="empty-ico"><BarChart3 size={28} aria-hidden="true" /></div>
          <p className="empty-title">No Data Available</p>
          <p className="empty-desc">No engagement data found for the selected view.</p>
        </div>
      ) : (
        <AnimatePresence mode="wait">
          <motion.div
            key={mode}
            initial={{ opacity: 0, y: 10 }}
            animate={{ opacity: 1, y: 0 }}
            exit={{ opacity: 0, y: -10 }}
            transition={{ duration: 0.3 }}
          >
            {mode === "overall" ? (
              <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(160px, 1fr))", gap: 16 }}>
                <div style={{ background: "var(--green-soft)", border: "1px solid var(--green-line)", borderRadius: 10, padding: 16, textAlign: "center" }}>
                  <p style={{ fontSize: 11, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 6 }}>
                    Completed
                  </p>
                  <p style={{ fontSize: 32, fontWeight: 800, color: "var(--green)", letterSpacing: "-0.03em" }}>
                    {metrics[0].completed}
                  </p>
                  <p style={{ fontSize: 11, color: "var(--text-3)", marginTop: 4 }}>
                    Total ticks completed
                  </p>
                </div>

                <div style={{ background: "var(--red-soft)", border: "1px solid var(--red-line)", borderRadius: 10, padding: 16, textAlign: "center" }}>
                  <p style={{ fontSize: 11, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 6 }}>
                    Missed
                  </p>
                  <p style={{ fontSize: 32, fontWeight: 800, color: "var(--red)", letterSpacing: "-0.03em" }}>
                    {metrics[0].missed}
                  </p>
                  <p style={{ fontSize: 11, color: "var(--text-3)", marginTop: 4 }}>
                    Total ticks missed
                  </p>
                </div>

                <div style={{ background: "var(--accent-soft)", border: "1px solid var(--accent-border)", borderRadius: 10, padding: 16, textAlign: "center" }}>
                  <p style={{ fontSize: 11, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 6 }}>
                    Total
                  </p>
                  <p style={{ fontSize: 32, fontWeight: 800, color: "var(--accent-text)", letterSpacing: "-0.03em" }}>
                    {metrics[0].total}
                  </p>
                  <p style={{ fontSize: 11, color: "var(--text-3)", marginTop: 4 }}>
                    Overall engagements
                  </p>
                </div>

                <div
                  style={{
                    background: metrics[0].rate >= 75 ? "var(--green-soft)" : metrics[0].rate >= 50 ? "var(--amber-soft)" : "var(--red-soft)",
                    border: `1px solid ${metrics[0].rate >= 75 ? "var(--green-line)" : metrics[0].rate >= 50 ? "var(--amber-line)" : "var(--red-line)"}`,
                    borderRadius: 10,
                    padding: 16,
                    textAlign: "center",
                  }}
                >
                  <p style={{ fontSize: 11, fontWeight: 700, color: "var(--text-3)", textTransform: "uppercase", letterSpacing: "0.05em", marginBottom: 6 }}>
                    Completion Rate
                  </p>
                  <p
                    style={{
                      fontSize: 32,
                      fontWeight: 800,
                      color: metrics[0].rate >= 75 ? "var(--green)" : metrics[0].rate >= 50 ? "var(--amber)" : "var(--red)",
                      letterSpacing: "-0.03em",
                    }}
                  >
                    {metrics[0].rate}%
                  </p>
                  <p style={{ fontSize: 11, color: "var(--text-3)", marginTop: 4 }}>
                    Success percentage
                  </p>
                </div>
              </div>
            ) : (
              <div className="tbl-wrap" style={{ maxHeight: 400, overflowY: "auto" }}>
                <table className="tbl">
                  <thead>
                    <tr>
                      <th style={{ width: 40 }}>#</th>
                      <th>Session</th>
                      <th>Date</th>
                      <th style={{ textAlign: "center" }}>Completed</th>
                      <th style={{ textAlign: "center" }}>Missed</th>
                      <th style={{ textAlign: "center" }}>Total</th>
                      <th style={{ textAlign: "center" }}>Rate</th>
                    </tr>
                  </thead>
                  <tbody>
                    {metrics.map((metric, idx) => (
                      <MetricTableRow key={metric.id} metric={metric} idx={idx} />
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </motion.div>
        </AnimatePresence>
      )}
    </motion.div>
  );
}
