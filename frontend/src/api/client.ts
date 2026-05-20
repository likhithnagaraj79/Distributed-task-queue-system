import type { CreateJobRequest, CreateJobResponse, Job, QueueStats, Worker } from './types'

const BASE = '/api/admin'
const PRODUCER_BASE = '/api/jobs'

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const res = await fetch(url, {
    headers: { 'Content-Type': 'application/json', ...init?.headers },
    ...init,
  })
  if (!res.ok) {
    const text = await res.text().catch(() => res.statusText)
    throw new Error(`${res.status}: ${text}`)
  }
  if (res.status === 204) return undefined as T
  return res.json() as Promise<T>
}

export const api = {
  // ── queue ──────────────────────────────────────────────────────────────
  getQueueStats: () =>
    request<QueueStats>(`${BASE}/queue`),

  // ── jobs ───────────────────────────────────────────────────────────────
  listJobs: (limit = 200) =>
    request<Job[]>(`${BASE}/jobs?limit=${limit}`),

  getJob: (id: string) =>
    request<Job>(`${BASE}/jobs/${id}`),

  cancelJob: (id: string) =>
    request<void>(`${BASE}/jobs/${id}/cancel`, { method: 'POST' }),

  // ── workers ────────────────────────────────────────────────────────────
  listWorkers: () =>
    request<Worker[]>(`${BASE}/workers`),

  // ── produce (via producer api) ─────────────────────────────────────────
  enqueueJob: (body: CreateJobRequest) =>
    request<CreateJobResponse>(PRODUCER_BASE, { method: 'POST', body: JSON.stringify(body) }),
}
