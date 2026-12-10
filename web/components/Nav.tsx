"use client";
import Link from "next/link";
import { useLocale, useTranslations } from "next-intl";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { getSession, setSession, Session } from "@/lib/auth";

export default function Nav() {
  const t = useTranslations("nav");
  const ts = useTranslations("site");
  const locale = useLocale();
  const pathname = usePathname();
  const router = useRouter();
  const [session, setSess] = useState<Session | null>(null);
  useEffect(() => { setSess(getSession()); }, [pathname]);

  const other = locale === "ar" ? "en" : "ar";
  const switchPath = pathname.replace(`/${locale}`, `/${other}`);

  return (
    <header className="bg-white border-b border-slate-200">
      <div className="max-w-5xl mx-auto px-4 py-3 flex items-center gap-4">
        <Link href={`/${locale}`} className="font-bold text-lg text-indigo-700">{ts("name")}</Link>
        <nav className="flex items-center gap-3 text-sm ms-auto">
          {session?.role === "Employer" && <Link href={`/${locale}/employer`} className="hover:text-indigo-700">{t("employer")}</Link>}
          {session?.role === "Candidate" && <Link href={`/${locale}/applications`} className="hover:text-indigo-700">{t("applications")}</Link>}
          {session ? (
            <button onClick={() => { setSession(null); setSess(null); router.push(`/${locale}`); }} className="hover:text-indigo-700">{t("logout")} ({session.name})</button>
          ) : (
            <>
              <Link href={`/${locale}/login`} className="hover:text-indigo-700">{t("login")}</Link>
              <Link href={`/${locale}/register`} className="bg-indigo-600 text-white px-3 py-1.5 rounded-md hover:bg-indigo-700">{t("register")}</Link>
            </>
          )}
          <Link href={switchPath} className="border border-slate-300 px-2 py-1 rounded-md text-xs">{other === "ar" ? "العربية" : "English"}</Link>
        </nav>
      </div>
    </header>
  );
}
