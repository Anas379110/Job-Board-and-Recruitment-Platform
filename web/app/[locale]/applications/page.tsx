"use client";
import { useTranslations, useLocale } from "next-intl";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { api, Application } from "@/lib/api";
import { getSession, Session } from "@/lib/auth";
import Link from "next/link";

export default function ApplicationsPage() {
  const t = useTranslations("apps");
  const ts = useTranslations("status");
  const locale = useLocale();
  const router = useRouter();
  const [session, setSess] = useState<Session | null | undefined>(undefined);
  useEffect(() => { const s = getSession(); setSess(s); if (!s) router.push(`/${locale}/login`); }, [locale, router]);
  const apps = useQuery({ queryKey: ["my-apps"], queryFn: () => api.myApplications(session!.token), enabled: !!session });

  if (!session) return null;
  return (
    <div>
      <h1 className="text-2xl font-bold mb-4">{t("title")}</h1>
      {(apps.data ?? []).length === 0 && <p className="text-slate-500">{t("none")}</p>}
      <ul className="space-y-3">
        {(apps.data ?? []).map((a: Application) => (
          <li key={a.id} className="bg-white border rounded-lg p-4 flex items-center gap-4">
            <div className="flex-1">
              <Link href={`/${locale}/jobs/${a.jobId}`} className="font-semibold text-indigo-700 hover:underline">{a.title}</Link>
              <p className="text-sm text-slate-600">{a.company} · {t("date")}: {new Date(a.appliedAt).toLocaleDateString(locale)}</p>
            </div>
            <span className="text-xs px-2 py-1 rounded-full bg-indigo-50 text-indigo-700">{ts(a.status as "Applied")}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
