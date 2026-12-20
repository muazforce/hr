import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { flushSync } from "react-dom";
import { spillKeyframes } from "@/lib/inkSpill";

type Theme = "light" | "dark";

interface ThemeContextType {
  theme: Theme;
  toggleTheme: (from?: Element | null) => void;
}

const STORAGE_KEY = "socihr-theme";
const SPILL_DURATION_MS = 1400;
const SWITCHING_CLASS = "theme-switching";

const ThemeContext = createContext<ThemeContextType | undefined>(undefined);

function getInitialTheme(): Theme {
  const saved = localStorage.getItem(STORAGE_KEY);
  if (saved === "dark" || saved === "light") return saved;
  return window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
}

function applyTheme(theme: Theme) {
  const root = document.documentElement;
  root.classList.toggle("dark", theme === "dark");
  root.setAttribute("data-theme", theme);
  root.style.colorScheme = theme;
  localStorage.setItem(STORAGE_KEY, theme);
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [theme, setTheme] = useState<Theme>(getInitialTheme);
  const current = useRef(theme);
  const busy = useRef(false);

  useEffect(() => {
    applyTheme(current.current);
  }, []);

  const commit = useCallback((next: Theme) => {
    current.current = next;
    document.documentElement.classList.add(SWITCHING_CLASS);
    applyTheme(next);
    flushSync(() => setTheme(next));
  }, []);

  const endSwitch = useCallback(() => {
    requestAnimationFrame(() => document.documentElement.classList.remove(SWITCHING_CLASS));
  }, []);

  const toggleTheme = useCallback(
    (from?: Element | null) => {
      if (busy.current) return;
      const next: Theme = current.current === "light" ? "dark" : "light";
      const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
      if (reduced || typeof document.startViewTransition !== "function") {
        commit(next);
        endSwitch();
        return;
      }

      const w = window.innerWidth;
      const h = window.innerHeight;
      let x = w - 48;
      let y = 40;
      if (from) {
        const b = from.getBoundingClientRect();
        x = b.left + b.width / 2;
        y = b.top + b.height / 2;
      }

      busy.current = true;
      const transition = document.startViewTransition(() => commit(next));
      transition.ready
        .then(() => {
          document.documentElement.animate(spillKeyframes(x, y, w, h), {
            duration: SPILL_DURATION_MS,
            easing: "linear",
            pseudoElement: "::view-transition-new(root)",
          });
        })
        .catch(() => {});
      transition.finished.finally(() => {
        busy.current = false;
        endSwitch();
      });
    },
    [commit, endSwitch],
  );

  const value = useMemo(() => ({ theme, toggleTheme }), [theme, toggleTheme]);

  return (
    <ThemeContext.Provider value={value}>
      <div className="app-stage">
        <div className="app-scroll">{children}</div>
      </div>
    </ThemeContext.Provider>
  );
}

export function useTheme() {
  const context = useContext(ThemeContext);
  if (!context) {
    throw new Error("useTheme must be used within a ThemeProvider");
  }
  return context;
}
