import { getTranslations, setRequestLocale } from "next-intl/server";
import { api, Job } from "@/lib/api";
import Link from "next/link";
import { notFound } from "next/navigation";
import ApplyForm from "@/components/ApplyForm";

export default async function JobPage({ params }: { params: Promise<{ locale: string; id: string }> }) {
  const { locale, id } = await params;
  setRequestLocale(locale);
  const t = await getTranslations("job");
  const tt = await getTranslations("types");
  let job: Job;
  try { job = await api.job(id); } catch { notFound(); }

  const jsonLd = {
    "@context": "https://schema.org",
    "@type": "JobPosting",
    title: job!.title,
    description: job!.description,
    hiringOrganization: { "@type": "Organization", name: job!.company },
    jobLocation: { "@type": "Place", address: job!.location },
    employmentType: job!.type,
    datePosted: job!.postedAt,
    ...(job!.salaryMin || job!.salaryMax
      ? { baseSalary: { "@type": "MonetaryAmount", currency: job!.currency,
          value: { "@type": "QuantitativeValue", minValue: job!.salaryMin, maxValue: job!.salaryMax, unitText: "MONTH" } } }
      : {}),
  };

  return (
    <article>
      <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd) }} />
      <Link href={`/${locale}`} className="text-sm text-indigo-700 hover:underline">← {t("back")}</Link>
      <h1 className="text-3xl font-bold mt-2">{job!.title}</h1>
      <p className="text-slate-600 mt-1">{job!.company} · {job!.location} · {tt(job!.type as "FullTime")}</p>
      {(job!.salaryMin || job!.salaryMax) && (
        <p className="text-slate-700 mt-2">{t("salary")}: {job!.salaryMin ?? "—"}–{job!.salaryMax ?? "—"} {job!.currency}</p>
      )}
      <section className="bg-white border border-slate-200 rounded-lg p-5 mt-5">
        <p className="whitespace-pre-line">{job!.description}</p>
        {job!.requirements && (<><h2 className="font-semibold mt-4">{t("requirements")}</h2><p className="whitespace-pre-line text-slate-700">{job!.requirements}</p></>)}
      </section>
      <ApplyForm jobId={job!.id} locale={locale} />
    </article>
  );
}
