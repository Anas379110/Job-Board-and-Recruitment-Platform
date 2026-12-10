"use client";
import { useTranslations, useLocale } from "next-intl";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, Application, Job } from "@/lib/api";
import { getSession, Session } from "@/lib/auth";

const STATUSES = ["Applied", "Reviewed", "Interview", "Offer", "Rejected"];
const TYPES = ["FullTime", "PartTime", "Contract", "Remote"];

export default function EmployerPage() {
  const t = useTranslations("employer");
  const tt = useTranslations("types");
  const ts = useTranslations("status");
  const locale = useLocale();
  const router = useRouter();
  const qc = useQueryClient();
  const [session, setSess] = useState<Session | null | undefined>(undefined);
  const [open, setOpen] = useState<string | null>(null);
  const [form, setForm] = useState({ title: "", company: "", location: "", type: "FullTime", description: "", requirements: "", salaryMin: "", salaryMax: "" });

  useEffect(() => { setSess(getSession()); }, []);
  useEffect(() => { if (session === null || (session && session.role !== "Employer")) { if (session !== undefined && session === null) router.push(`/${locale}/login`); } }, [session, locale, router]);

  const jobs = useQuery({ queryKey: ["employer-jobs"], queryFn: () => api.employerJobs(session!.token), enabled: !!session && session.role === "Employer" });
  const applicants = useQuery({ queryKey: ["applicants", open], queryFn: () => api.applicants(open!, session!.token), enabled: !!open && !!session });
  const createMut = useMutation({
    mutationFn: () => api.createJob({ ...form, salaryMin: form.salaryMin ? Number(form.salaryMin) : undefined, salaryMax: form.salaryMax ? Number(form.salaryMax) : undefined }, session!.token),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ["employer-jobs"] }); setForm({ title: "", company: "", location: "", type: "FullTime", description: "", requirements: "", salaryMin: "", salaryMax: "" }); },
  });
  const closeMut = useMutation({ mutationFn: (id: string) => api.closeJob(id, session!.token), onSuccess: () => qc.invalidateQueries({ queryKey: ["employer-jobs"] }) });
  const statusMut = useMutation({ mutationFn: ({ id, status }: { id: string; status: string }) => api.setStatus(id, status, session!.token), onSuccess: () => qc.invalidateQueries({ queryKey: ["applicants", open] }) });

  if (!session || session.role !== "Employer") return null;

  return (
    <div className="space-y-8">
      <h1 className="text-2xl font-bold">{t("title")}</h1>
      <section className="bg-white border rounded-lg p-5">
        <h2 className="font-semibold mb-3">{t("newJob")}</h2>
        <form onSubmit={(e) => { e.preventDefault(); createMut.mutate(); }} className="grid grid-cols-1 md:grid-cols-2 gap-3">
          <input required placeholder={t("titleField")} value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} className="border rounded-md px-3 py-2" />
          <input required placeholder={t("companyField")} value={form.company} onChange={(e) => setForm({ ...form, company: e.target.value })} className="border rounded-md px-3 py-2" />
          <input required placeholder={t("locationField")} value={form.location} onChange={(e) => setForm({ ...form, location: e.target.value })} className="border rounded-md px-3 py-2" />
          <select value={form.type} onChange={(e) => setForm({ ...form, type: e.target.value })} className="border rounded-md px-3 py-2">{TYPES.map((ty) => <option key={ty} value={ty}>{tt(ty)}</option>)}</select>
          <textarea required placeholder={t("descField")} value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} className="border rounded-md px-3 py-2 md:col-span-2 min-h-24" />
          <textarea placeholder={t("reqField")} value={form.requirements} onChange={(e) => setForm({ ...form, requirements: e.target.value })} className="border rounded-md px-3 py-2 md:col-span-2 min-h-20" />
          <input type="number" placeholder={t("salaryMin")} value={form.salaryMin} onChange={(e) => setForm({ ...form, salaryMin: e.target.value })} className="border rounded-md px-3 py-2" />
          <input type="number" placeholder={t("salaryMax")} value={form.salaryMax} onChange={(e) => setForm({ ...form, salaryMax: e.target.value })} className="border rounded-md px-3 py-2" />
          <button disabled={createMut.isPending} className="bg-indigo-600 text-white py-2 rounded-md md:col-span-2 disabled:opacity-50">{t("create")}</button>
        </form>
      </section>
      <section>
        <h2 className="font-semibold mb-3">{t("myJobs")}</h2>
        <ul className="space-y-3">
          {(jobs.data ?? []).map((j: Job) => (
            <li key={j.id} className="bg-white border rounded-lg p-4">
              <div className="flex items-center gap-3">
                <div className="flex-1"><strong>{j.title}</strong> <span className="text-sm text-slate-600">· {j.company} · {j.location}</span></div>
                <span className="text-xs px-2 py-1 rounded-full bg-slate-100">{t("open")}</span>
                <button onClick={() => setOpen(open === j.id ? null : j.id)} className="text-indigo-700 text-sm underline">{t("applicants")} ({j.applications})</button>
                <button onClick={() => closeMut.mutate(j.id)} className="text-red-600 text-sm underline">{t("close")}</button>
              </div>
              {open === j.id && (
                <div className="mt-3 border-t pt-3">
                  {(applicants.data ?? []).length === 0 && <p className="text-sm text-slate-500">{t("none")}</p>}
                  <ul className="space-y-2">
                    {(applicants.data ?? []).map((a: Application) => (
                      <li key={a.id} className="text-sm flex flex-wrap items-center gap-2 bg-slate-50 rounded-md p-2">
                        <span className="font-medium">{a.candidateName}</span>
                        <span className="text-slate-500">{a.candidateEmail}</span>
                        {a.coverLetter && <span className="text-slate-600 italic basis-full">{a.coverLetter}</span>}
                        <select value={a.status} onChange={(e) => statusMut.mutate({ id: a.id, status: e.target.value })} className="ms-auto border rounded px-2 py-1">
                          {STATUSES.map((s) => <option key={s} value={s}>{ts(s as "Applied")}</option>)}
                        </select>
                      </li>
                    ))}
                  </ul>
                </div>
              )}
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}
