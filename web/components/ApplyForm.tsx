"use client";
import { useTranslations } from "next-intl";
import { useEffect, useState } from "react";
import Link from "next/link";
import { api } from "@/lib/api";
import { getSession, Session } from "@/lib/auth";
import { useMutation } from "@tanstack/react-query";

export default function ApplyForm({ jobId, locale }: { jobId: string; locale: string }) {
  const t = useTranslations("job");
  const [session, setSess] = useState<Session | null>(null);
  const [cover, setCover] = useState("");
  useEffect(() => { setSess(getSession()); }, []);
  const mut = useMutation({ mutationFn: () => api.apply(jobId, cover, session!.token) });

  if (!session || session.role !== "Candidate") {
    return <p className="mt-6 text-slate-600"><Link href={`/${locale}/login`} className="text-indigo-700 underline">{t("loginToApply")}</Link></p>;
  }
  if (mut.isSuccess) return <p className="mt-6 text-green-700 font-medium">{t("applied")}</p>;
  return (
    <section className="mt-6">
      <h2 className="font-semibold mb-2">{t("apply")}</h2>
      <textarea value={cover} onChange={(e) => setCover(e.target.value)} placeholder={t("coverLetterPh")}
        className="w-full border rounded-md p-3 min-h-28" />
      {mut.isError && <p className="text-red-600 text-sm mt-1">{t("closed")}</p>}
      <button onClick={() => mut.mutate()} disabled={mut.isPending || cover.trim().length < 10}
        className="mt-2 bg-indigo-600 text-white px-4 py-2 rounded-md disabled:opacity-50">{t("submit")}</button>
    </section>
  );
}
