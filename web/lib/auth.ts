"use client";
export type Session = { token: string; name: string; role: string };
const KEY = "jb_session";
export function getSession(): Session | null {
  if (typeof window === "undefined") return null;
  try { const s = localStorage.getItem(KEY); return s ? JSON.parse(s) : null; } catch { return null; }
}
export function setSession(s: Session | null) {
  if (s) localStorage.setItem(KEY, JSON.stringify(s)); else localStorage.removeItem(KEY);
}
