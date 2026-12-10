"use client";
import { useTranslations, useLocale } from "next-intl";
import { useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { api } from "@/lib/api";
import { setSession } from "@/lib/auth";

export default function RegisterPage() {
  const t = useTranslations("auth");
  const locale = useLocale();
  const router = useRouter();
  const [f, setF] = useState({ email: "", password: "", name: "", role: "Candidate" });
  const [err, setErr] = useState(false); const [busy, setBusy] = useState(false);

  async function submit(e: React.FormEvent) {
    e.preventDefault(); setBusy(true); setErr(false);
    try {
      const s = await api.register(f.email, f.password, f.name, f.role);
      setSession(s); router.push(`/${locale}`);
    } catch { setErr(true); } finally { setBusy(false); }
  }
  return (
    <form onSubmit={submit} className="max-w-sm mx-auto bg-white border rounded-lg p-6 space-y-3">
      <h1 className="text-xl font-bold">{t("registerTitle")}</h1>
      <input required value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} placeholder={t("name")} className="w-full border rounded-md px-3 py-2" />
      <input type="email" required value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} placeholder={t("email")} className="w-full border rounded-md px-3 py-2" />
      <input type="password" required minLength={8} value={f.password} onChange={(e) => setF({ ...f, password: e.target.value })} placeholder={t("password")} className="w-full border rounded-md px-3 py-2" />
      <select value={f.role} onChange={(e) => setF({ ...f, role: e.target.value })} className="w-full border rounded-md px-3 py-2">
        <option value="Candidate">{t("candidate")}</option>
        <option value="Employer">{t("employer")}</option>
      </select>
      {err && <p className="text-red-600 text-sm">{t("error")}</p>}
      <button disabled={busy} className="w-full bg-indigo-600 text-white py-2 rounded-md disabled:opacity-50">{t("registerBtn")}</button>
      <p className="text-sm text-slate-600">{t("haveAccount")} <Link href={`/${locale}/login`} className="text-indigo-700 underline">{t("login")}</Link></p>
    </form>
  );
}
