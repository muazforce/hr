import { motion, MotionConfig } from "motion/react";
import SplitText from "../components/SplitText";
import CapabilitiesShowcase from "../components/CapabilitiesShowcase";
import { WorkflowSection, GovernanceSection } from "../components/WorkflowGovernance";
import LandingClosing from "../components/LandingClosing";
import { useNavigate } from "react-router-dom";
import {
  ArrowRight,
  ChevronRight,
} from "lucide-react";
import LandingLogoSphere from "../components/logo-sphere/LandingLogoSphere";
import HeroOrbit from "../components/HeroOrbit";

const EASE = [0.22, 1, 0.36, 1] as const;

function fadeUp(delay = 0) {
  return {
    initial: { opacity: 0, y: 20 },
    whileInView: { opacity: 1, y: 0 },
    viewport: { once: true, amount: 0.1 },
    transition: { duration: 0.6, delay, ease: EASE },
  };
}

const PLATFORMS = [
  { name: "Instagram", metric: "4,820+ Posts Tracked", sub: "Reels & Feed", color: "#E1306C" },
  { name: "TikTok", metric: "9,140+ Posts Tracked", sub: "Short-form Video", color: "#000000" },
  { name: "Facebook", metric: "3,420+ Posts Tracked", sub: "Pages & Groups", color: "#1877F2" },
];

export default function LandingPage() {
  const navigate = useNavigate();

  return (
    <MotionConfig reducedMotion="user">
      <div
        style={{
          fontFamily: "'DM Sans', -apple-system, BlinkMacSystemFont, 'Geist', sans-serif",
          color: "#0f172a",
          background: "#FFFFFF",
          overflowX: "hidden",
          minHeight: "100vh",
        }}
      >
        <div
          style={{
            position: "fixed",
            top: 16,
            left: 0,
            right: 0,
            zIndex: 100,
            display: "flex",
            justifyContent: "center",
            width: "100%",
            pointerEvents: "none",
            padding: "0 16px",
          }}
        >
          <nav
            className="landing-nav"
            style={{
              pointerEvents: "auto",
              display: "flex",
              alignItems: "center",
              gap: 4,
              padding: "6px 8px 6px 16px",
              borderRadius: 16,
              background: "rgba(255, 255, 255, 0.88)",
              backdropFilter: "blur(40px) saturate(180%)",
              WebkitBackdropFilter: "blur(40px) saturate(180%)",
              border: "1px solid rgba(0, 0, 0, 0.08)",
              boxShadow: "0 8px 32px rgba(0, 0, 0, 0.08)",
            }}
          >
            <a
              href="#top"
              style={{
                display: "flex",
                alignItems: "center",
                gap: 8,
                marginRight: 12,
                textDecoration: "none",
              }}
            >
              <img
                src="/logo.png"
                alt="SociHR"
                style={{ width: 28, height: 28, objectFit: "contain", display: "block" }}
                onError={(e) => { (e.target as HTMLElement).style.display = "none"; }}
              />
              <span style={{ fontSize: 15, fontWeight: 800, color: "#0f172a", letterSpacing: "-0.02em" }}>
                SociHR
              </span>
            </a>

            <div className="landing-nav-links" style={{ display: "flex", alignItems: "center" }}>
              {[
                { label: "Capabilities", href: "#capabilities" },
                { label: "Demo", href: "#introduction" },
                { label: "How it works", href: "#workflow" },
                { label: "Technology", href: "#technology" },
                { label: "Security", href: "#governance" },
              ].map((link) => (
                <a
                  key={link.label}
                  href={link.href}
                  style={{
                    display: "block",
                    padding: "6px 12px",
                    borderRadius: 10,
                    fontSize: 13,
                    fontWeight: 500,
                    color: "#64748b",
                    textDecoration: "none",
                    transition: "color 0.15s, background 0.15s",
                  }}
                  onMouseEnter={(e) => {
                    (e.currentTarget as HTMLElement).style.color = "#0f172a";
                    (e.currentTarget as HTMLElement).style.background = "rgba(0,0,0,0.03)";
                  }}
                  onMouseLeave={(e) => {
                    (e.currentTarget as HTMLElement).style.color = "#64748b";
                    (e.currentTarget as HTMLElement).style.background = "transparent";
                  }}
                >
                  {link.label}
                </a>
              ))}
            </div>

            <button
              id="nav-signin"
              className="landing-nav-cta"
              onClick={() => navigate("/login")}
              style={{
                display: "inline-flex",
                alignItems: "center",
                gap: 6,
                height: 36,
                padding: "0 16px",
                marginLeft: 6,
                borderRadius: 12,
                background: "#4f46e5",
                color: "#fff",
                fontSize: 13,
                fontWeight: 700,
                border: "none",
                cursor: "pointer",
                boxShadow: "0 2px 10px rgba(79, 70, 229, 0.28)",
                transition: "transform 0.15s, background 0.15s",
              }}
              onMouseEnter={(e) => {
                (e.currentTarget as HTMLButtonElement).style.background = "#4338ca";
                (e.currentTarget as HTMLButtonElement).style.transform = "translateY(-1px)";
              }}
              onMouseLeave={(e) => {
                (e.currentTarget as HTMLButtonElement).style.background = "#4f46e5";
                (e.currentTarget as HTMLButtonElement).style.transform = "translateY(0)";
              }}
            >
              Sign In
              <ChevronRight size={13} />
            </button>
          </nav>
        </div>

        <section
          id="top"
          style={{
            position: "relative",
            minHeight: "100dvh",
            display: "flex",
            alignItems: "center",
            paddingTop: 36,
          }}
        >
          <div
            style={{
              width: "100%",
              maxWidth: 1280,
              margin: "0 auto",
              padding: "44px 28px 80px",
              display: "grid",
              gridTemplateColumns: "1.1fr 1fr",
              gap: 48,
              alignItems: "center",
            }}
            className="hero-grid"
          >
            <motion.div
              initial={{ opacity: 0, y: 24 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.7, ease: EASE }}
              style={{ position: "relative", zIndex: 2 }}
            >
              <div
                aria-hidden="true"
                style={{
                  position: "absolute",
                  top: -60,
                  left: -40,
                  width: 380,
                  height: 340,
                  background: "radial-gradient(circle, rgba(79, 70, 229, 0.08) 0%, transparent 70%)",
                  filter: "blur(40px)",
                  pointerEvents: "none",
                }}
              />

              <h1
                className="landing-hero-title"
                style={{
                  fontSize: "clamp(2.7rem, 5.2vw, 4.4rem)",
                  fontWeight: 900,
                  lineHeight: 1.1,
                  letterSpacing: "-0.04em",
                  color: "#0f172a",
                  marginBottom: 22,
                }}
              >
                <span style={{ display: "block" }}>
                  <SplitText
                    text="Track the posts."
                    delay={0.05}
                    duration={0.6}
                    yOffset={32}
                    once
                  />
                </span>
                <span style={{ display: "block", color: "#4f46e5" }}>
                  <SplitText
                    text="Verify the impact."
                    delay={0.05}
                    duration={0.6}
                    yOffset={32}
                    style={{ color: "#4f46e5" }}
                    once
                  />
                </span>
                <span style={{ display: "block", color: "rgba(15, 23, 42, 0.35)" }}>
                  <SplitText
                    text="Defend the data."
                    delay={0.045}
                    duration={0.6}
                    yOffset={32}
                    style={{ color: "rgba(15, 23, 42, 0.35)" }}
                    once
                  />
                </span>
              </h1>

              <p
                className="landing-hero-sub"
                style={{
                  fontSize: 17,
                  lineHeight: 1.65,
                  color: "#64748b",
                  maxWidth: 480,
                  marginBottom: 36,
                }}
              >
                SociHR automatically tracks and audits employee social engagement across Instagram, TikTok, and Facebook for enterprise people teams.
              </p>

              <div className="landing-hero-ctas" style={{ display: "flex", alignItems: "center", gap: 14, flexWrap: "wrap" }}>
                <button
                  id="hero-get-started"
                  onClick={() => navigate("/login")}
                  style={{
                    display: "inline-flex",
                    alignItems: "center",
                    gap: 10,
                    height: 52,
                    padding: "0 26px",
                    borderRadius: 14,
                    background: "#4f46e5",
                    color: "#fff",
                    fontSize: 14,
                    fontWeight: 700,
                    border: "none",
                    cursor: "pointer",
                    boxShadow: "0 6px 20px rgba(79, 70, 229, 0.32)",
                    transition: "transform 0.15s, box-shadow 0.15s, background 0.15s",
                  }}
                  onMouseEnter={(e) => {
                    (e.currentTarget as HTMLButtonElement).style.background = "#4338ca";
                    (e.currentTarget as HTMLButtonElement).style.transform = "translateY(-2px)";
                    (e.currentTarget as HTMLButtonElement).style.boxShadow = "0 10px 28px rgba(79, 70, 229, 0.4)";
                  }}
                  onMouseLeave={(e) => {
                    (e.currentTarget as HTMLButtonElement).style.background = "#4f46e5";
                    (e.currentTarget as HTMLButtonElement).style.transform = "translateY(0)";
                    (e.currentTarget as HTMLButtonElement).style.boxShadow = "0 6px 20px rgba(79, 70, 229, 0.32)";
                  }}
                >
                  Launch Workspace
                  <ArrowRight size={15} />
                </button>

                <a
                  href="#capabilities"
                  style={{
                    display: "inline-flex",
                    alignItems: "center",
                    gap: 8,
                    height: 52,
                    padding: "0 22px",
                    borderRadius: 14,
                    background: "transparent",
                    border: "1.5px solid rgba(0, 0, 0, 0.09)",
                    color: "#475569",
                    fontSize: 14,
                    fontWeight: 600,
                    textDecoration: "none",
                    transition: "border-color 0.15s, color 0.15s",
                  }}
                  onMouseEnter={(e) => {
                    (e.currentTarget as HTMLElement).style.borderColor = "#4f46e5";
                    (e.currentTarget as HTMLElement).style.color = "#0f172a";
                  }}
                  onMouseLeave={(e) => {
                    (e.currentTarget as HTMLElement).style.borderColor = "rgba(0, 0, 0, 0.09)";
                    (e.currentTarget as HTMLElement).style.color = "#475569";
                  }}
                >
                  What it does
                  <ChevronRight size={14} />
                </a>
              </div>
            </motion.div>

            <motion.div
              initial={{ opacity: 0, scale: 0.94 }}
              animate={{ opacity: 1, scale: 1 }}
              transition={{ duration: 0.8, delay: 0.15, ease: EASE }}
              style={{
                position: "relative",
                display: "flex",
                justifyContent: "center",
                alignItems: "center",
              }}
            >
              <HeroOrbit />
            </motion.div>
          </div>
        </section>

        <section
          className="landing-section"
          style={{
            background: "#FFFFFF",
            borderTop: "1px solid rgba(0, 0, 0, 0.07)",
            borderBottom: "1px solid rgba(0, 0, 0, 0.07)",
            padding: "24px 28px",
          }}
        >
          <div
            className="landing-pipeline"
            style={{
              maxWidth: 1240,
              margin: "0 auto",
              display: "flex",
              alignItems: "center",
              justifyContent: "space-between",
              flexWrap: "wrap",
              gap: 20,
            }}
          >
            <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
              <span style={{ position: "relative", display: "flex", width: 8, height: 8 }}>
                <span
                  style={{
                    position: "absolute",
                    inset: 0,
                    borderRadius: "50%",
                    background: "#10b981",
                    animation: "ping-slow 2s cubic-bezier(0, 0, 0.2, 1) infinite",
                  }}
                />
                <span style={{ position: "relative", borderRadius: "50%", width: 8, height: 8, background: "#10b981" }} />
              </span>
              <span style={{ fontSize: 11.5, fontWeight: 800, letterSpacing: "0.1em", textTransform: "uppercase", color: "#64748b" }}>
                Active Multi-Platform Pipeline
              </span>
            </div>

            <div className="landing-pipeline-cards" style={{ display: "flex", alignItems: "center", gap: 16, flexWrap: "wrap" }}>
              {PLATFORMS.map((p) => (
                <motion.div
                  key={p.name}
                  whileHover={{ y: -2, borderColor: "#c7d2fe", boxShadow: "0 6px 18px rgba(79, 70, 229, 0.06)" }}
                  transition={{ duration: 0.2 }}
                  style={{
                    display: "flex",
                    alignItems: "center",
                    gap: 10,
                    padding: "8px 16px",
                    borderRadius: 12,
                    background: "#f8fafc",
                    border: "1px solid #f1f5f9",
                    cursor: "default",
                  }}
                >
                  <div
                    style={{
                      width: 26,
                      height: 26,
                      borderRadius: 8,
                      background: p.name === "Instagram" ? "rgba(225, 48, 108, 0.1)" : p.name === "TikTok" ? "rgba(0,0,0,0.06)" : "rgba(24, 119, 242, 0.1)",
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "center",
                      flexShrink: 0,
                    }}
                  >
                    {p.name === "Instagram" && (
                      <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="#E1306C" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                        <rect width="20" height="20" x="2" y="2" rx="5" ry="5" />
                        <path d="M16 11.37A4 4 0 1 1 12.63 8 4 4 0 0 1 16 11.37z" />
                        <line x1="17.5" x2="17.51" y1="6.5" y2="6.5" />
                      </svg>
                    )}
                    {p.name === "TikTok" && (
                      <svg width="13" height="13" viewBox="0 0 24 24" fill="#000000">
                        <path d="M19.59 6.69a4.83 4.83 0 0 1-3.77-4.25V2h-3.45v13.67a2.89 2.89 0 0 1-5.2 1.74 2.89 2.89 0 0 1 2.31-4.64c.298-.002.595.042.88.13V9.4a6.33 6.33 0 0 0-1-.08A6.34 6.34 0 0 0 3 15.66a6.34 6.34 0 0 0 10.82 4.49 6.3 6.3 0 0 0 1.86-4.49v-7a8.16 8.16 0 0 0 4.77 1.52v-3.49z" />
                      </svg>
                    )}
                    {p.name === "Facebook" && (
                      <svg width="13" height="13" viewBox="0 0 24 24" fill="#1877F2">
                        <path d="M24 12.073c0-6.627-5.373-12-12-12s-12 5.373-12 12c0 5.99 4.388 10.954 10.125 11.854v-8.385H7.078v-3.47h3.047V9.43c0-3.007 1.792-4.669 4.533-4.669 1.312 0 2.686.235 2.686.235v2.953H15.83c-1.491 0-1.956.925-1.956 1.874v2.25h3.328l-.532 3.47h-2.796v8.385C19.612 23.027 24 18.062 24 12.073z" />
                      </svg>
                    )}
                  </div>
                  <div>
                    <div style={{ fontSize: 13, fontWeight: 800, color: "#0f172a", lineHeight: 1.1 }}>
                      {p.name}
                    </div>
                    <div style={{ fontSize: 11, fontWeight: 600, color: "#64748b" }}>
                      {p.metric}
                    </div>
                  </div>
                </motion.div>
              ))}
            </div>
          </div>
        </section>

        <CapabilitiesShowcase />

        <section
          id="introduction"
          className="landing-section"
          style={{
            background: "#FFFFFF",
            borderBottom: "1px solid rgba(0, 0, 0, 0.07)",
            padding: "100px 28px",
          }}
        >
          <div style={{ maxWidth: 960, margin: "0 auto", textAlign: "center" }}>
            <motion.div {...fadeUp()} style={{ marginBottom: 36 }}>
              <span style={{ fontSize: 11, fontWeight: 800, letterSpacing: "0.12em", textTransform: "uppercase", color: "#4f46e5" }}>
                Introduction
              </span>
              <h2
                style={{
                  fontSize: "clamp(2rem, 3.8vw, 3.2rem)",
                  fontWeight: 900,
                  letterSpacing: "-0.035em",
                  color: "#0f172a",
                  lineHeight: 1.1,
                  margin: "10px 0 14px",
                }}
              >
                See SociHR in action.
              </h2>
              <p style={{ fontSize: 16, color: "#64748b", lineHeight: 1.6, margin: 0, maxWidth: 620, marginLeft: "auto", marginRight: "auto" }}>
                Watch this short introduction to understand how SociHR tracks, verifies, and audits employee social engagement.
              </p>
            </motion.div>

            <motion.div
              {...fadeUp(0.1)}
              style={{
                background: "#0f172a",
                border: "1px solid rgba(0, 0, 0, 0.1)",
                borderRadius: 20,
                padding: 10,
                boxShadow: "0 20px 60px rgba(15, 23, 42, 0.18)",
              }}
            >
              <video
                controls
                preload="metadata"
                poster="/manual/introduction-poster.png"
                src="/manual/introduction.mp4"
                style={{ width: "100%", borderRadius: 12, display: "block", background: "#000", maxHeight: "70vh" }}
              >
                Browser anda tidak menyokong video.{" "}
                <a href="/manual/introduction.mp4" download>
                  Muat turun video introduction
                </a>
                .
              </video>
            </motion.div>
          </div>
        </section>

        <WorkflowSection />

        <section id="technology" className="landing-stack" aria-labelledby="landing-stack-title">
          <div className="landing-stack__copy">
            <h2 id="landing-stack-title">The technology<br />behind SociHR.</h2>
            <p>From the interface to the API, database and deployment—explore the tools that bring this workspace together.</p>
            <div className="landing-stack__labels"><span>React</span><span>ASP.NET Core</span><span>Supabase</span><span>Render</span><span>GitHub</span></div>
          </div>
          <LandingLogoSphere />
        </section>

        <GovernanceSection />

        <LandingClosing />

        <style>{`
          #top, #introduction, #technology {
            scroll-margin-top: 100px;
          }
          @media (max-width: 1024px) {
            .hero-grid {
              grid-template-columns: 1fr !important;
              padding-top: 100px !important;
            }
            .capabilities-grid {
              grid-template-columns: 1fr !important;
            }
            .capabilities-grid > div {
              grid-column: span 1 !important;
            }
            .cap-wide {
              flex-direction: column !important;
            }
            .workflow-grid {
              grid-template-columns: 1fr !important;
            }
            .security-grid {
              grid-template-columns: 1fr !important;
            }
          }
          @media (max-width: 640px) {
            .hero-grid {
              padding: 100px 20px 56px !important;
              gap: 28px !important;
            }
            .landing-hero-ctas > * {
              width: 100% !important;
              justify-content: center !important;
            }
          }
        `}</style>
      </div>
    </MotionConfig>
  );
}
