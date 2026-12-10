const API = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000";

export type Job = {
  id: string; title: string; company: string; location: string; type: string;
  description: string; requirements?: string; salaryMin?: number; salaryMax?: number;
  currency: string; postedAt: string; applications: number;
};
export type JobList = { total: number; page: number; pageSize: number; jobs: Job[] };
export type Application = { id: string; jobId: string; title?: string; company?: string;
  candidateName?: string; candidateEmail?: string; coverLetter?: string; status: string; appliedAt: string };

async function req<T>(path: string, init?: RequestInit, token?: string): Promise<T> {
  const res = await fetch(`${API}${path}`, {
    ...init,
    headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}), ...init?.headers },
    cache: "no-store",
  });
  if (!res.ok) throw new Error(`${res.status}`);
  if (res.status === 204) return undefined as T;
  return res.json();
}

export const api = {
  jobs: (q = "", location = "", type = "", page = 1) => {
    const p = new URLSearchParams();
    if (q) p.set("q", q);
    if (location) p.set("location", location);
    if (type) p.set("type", type); // empty string would fail enum binding (400)
    p.set("page", String(page));
    return req<JobList>(`/api/jobs?${p}`);
  },
  job: (id: string) => req<Job>(`/api/jobs/${id}`),
  login: (email: string, password: string) => req<{ token: string; id: string; name: string; role: string }>("/api/auth/login", { method: "POST", body: JSON.stringify({ email, password }) }),
  register: (email: string, password: string, name: string, role: string) => req<{ token: string; id: string; name: string; role: string }>("/api/auth/register", { method: "POST", body: JSON.stringify({ email, password, name, role }) }),
  apply: (jobId: string, coverLetter: string, token: string) => req(`/api/jobs/${jobId}/apply`, { method: "POST", body: JSON.stringify({ coverLetter }) }, token),
  myApplications: (token: string) => req<Application[]>("/api/my/applications", {}, token),
  employerJobs: (token: string) => req<Job[]>("/api/employer/jobs", {}, token),
  createJob: (job: Partial<Job>, token: string) => req<Job>("/api/jobs", { method: "POST", body: JSON.stringify(job) }, token),
  closeJob: (id: string, token: string) => req(`/api/jobs/${id}/close`, { method: "POST" }, token),
  applicants: (jobId: string, token: string) => req<Application[]>(`/api/employer/jobs/${jobId}/applications`, {}, token),
  setStatus: (appId: string, status: string, token: string) => req(`/api/employer/applications/${appId}/status`, { method: "POST", body: JSON.stringify({ status }) }, token),
};
