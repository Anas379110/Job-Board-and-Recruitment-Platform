import { getTranslations, setRequestLocale } from "next-intl/server";
import { api, JobList } from "@/lib/api";
import Link from "next/link";

export const dynamic = "force-dynamic";

export default async function Home({
  params,
  searchParams,
}: {
  params: Promise<{ locale: string }>;
  searchParams: Promise<Record<string, string | undefined>>;
}) {
  const { locale } = await params;
  setRequestLocale(locale);
  const sp = await searchParams;
  const t = await getTranslations("home");
  const tt = await getTranslations("types");
  let list: JobList = { total: 0, page: 1, pageSize: 20, jobs: [] };
  let apiDown = false;
  try {
    list = await api.jobs(sp.q ?? "", sp.location ?? "", sp.type ?? "", Number(sp.page ?? 1));
  } catch { apiDown = true; }

  return (
    <div>
      <h1 className="text-2xl font-bold mb-4">{t("title")}</h1>
      <form className="flex flex-wrap gap-2 mb-6">
        <input name="q" defaultValue={sp.q} placeholder={t("search")} className="border rounded-md px-3 py-2 flex-1 min-w-56" />
        <input name="location" defaultValue={sp.location} placeholder={t("location")} className="border rounded-md px-3 py-2 w-40" />
        <select name="type" defaultValue={sp.type ?? ""} aria-label={t("allTypes")} className="border rounded-md px-3 py-2">
          <option value="">{t("allTypes")}</option>
          {["FullTime", "PartTime", "Contract", "Remote"].map((ty) => <option key={ty} value={ty}>{tt(ty)}</option>)}
        </select>
        <button className="bg-indigo-600 text-white px-4 py-2 rounded-md">{t("apply")}</button>
      </form>
      {apiDown && <p className="text-slate-500">{t("noJobs")}</p>}
      {!apiDown && list.jobs.length === 0 && <p className="text-slate-500">{t("noJobs")}</p>}
      <ul className="space-y-3">
        {list.jobs.map((j) => (
          <li key={j.id} className="bg-white border border-slate-200 rounded-lg p-4 flex items-center gap-4">
            <div className="flex-1">
              <h2 className="font-semibold">{j.title}</h2>
              <p className="text-sm text-slate-600">{j.company} · {j.location} · {tt(j.type as "FullTime")}</p>
            </div>
            <Link href={`/${locale}/jobs/${j.id}`} className="bg-indigo-50 text-indigo-700 px-3 py-1.5 rounded-md text-sm hover:bg-indigo-100">{t("apply")}</Link>
          </li>
        ))}
      </ul>
    </div>
  );
}
