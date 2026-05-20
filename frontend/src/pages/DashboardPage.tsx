import { useJobs, useQueueStats, useWorkers } from '../hooks/usePolling'
import { QueueChart } from '../components/QueueChart'
import { StatCard } from '../components/StatCard'
import { Spinner } from '../components/Spinner'
import type { Job } from '../api/types'

function countByStatus(jobs: Job[]) {
  return jobs.reduce<Record<string, number>>((acc, j) => {
    acc[j.status] = (acc[j.status] ?? 0) + 1
    return acc
  }, {})
}

export function DashboardPage() {
  const { data: stats, isLoading: loadingStats } = useQueueStats()
  const { data: jobs,  isLoading: loadingJobs  } = useJobs()
  const { data: workers } = useWorkers()

  if (loadingStats || loadingJobs) return <Spinner />

  const counts  = countByStatus(jobs ?? [])
  const running = counts['Running']   ?? 0
  const pending = counts['Pending']   ?? 0
  const failed  = counts['Failed']    ?? 0
  const dlq     = counts['DeadLetter'] ?? 0

  return (
    <div className="space-y-8">
      <div>
        <h2 className="text-2xl font-bold text-gray-900">Dashboard</h2>
        <p className="mt-1 text-sm text-gray-500">Live queue health — auto-refreshes every 5 s</p>
      </div>

      {/* Stat cards */}
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-6">
        <StatCard title="Queue Depth"   value={stats?.depth    ?? 0} color="blue"   />
        <StatCard title="DLQ Depth"     value={stats?.dlqDepth ?? 0} color="purple" />
        <StatCard title="Active Workers" value={workers?.length ?? 0} color="green"  />
        <StatCard title="Running Jobs"  value={running}               color="blue"   />
        <StatCard title="Pending Jobs"  value={pending}               color="yellow" />
        <StatCard title="Failed / DLQ"  value={failed + dlq}          color="red"    />
      </div>

      {/* Queue depth chart */}
      <div className="rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
        <h3 className="mb-4 text-sm font-semibold text-gray-700 uppercase tracking-wide">
          Queue Depth Over Time
        </h3>
        <QueueChart />
      </div>

      {/* Recent jobs */}
      <div className="rounded-xl border border-gray-200 bg-white shadow-sm">
        <div className="border-b border-gray-100 px-6 py-4">
          <h3 className="text-sm font-semibold text-gray-700 uppercase tracking-wide">Recent Jobs</h3>
        </div>
        <div className="divide-y divide-gray-50">
          {(jobs ?? []).slice(0, 8).map(job => (
            <div key={job.id} className="flex items-center justify-between px-6 py-3 text-sm">
              <span className="font-mono text-gray-500">{job.id.slice(0, 8)}…</span>
              <span className="text-gray-700">{job.jobType}</span>
              <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${statusColor(job.status)}`}>
                {job.status}
              </span>
              <span className="text-gray-400 text-xs">{relativeTime(job.createdAt)}</span>
            </div>
          ))}
          {(jobs ?? []).length === 0 && (
            <p className="px-6 py-8 text-center text-sm text-gray-400">No jobs yet</p>
          )}
        </div>
      </div>
    </div>
  )
}

function statusColor(status: string) {
  const map: Record<string, string> = {
    Pending:    'bg-yellow-100 text-yellow-700',
    Running:    'bg-blue-100   text-blue-700',
    Completed:  'bg-green-100  text-green-700',
    Failed:     'bg-red-100    text-red-700',
    Cancelled:  'bg-gray-100   text-gray-600',
    DeadLetter: 'bg-purple-100 text-purple-700',
  }
  return map[status] ?? 'bg-gray-100 text-gray-600'
}

function relativeTime(iso: string) {
  const diff = Date.now() - new Date(iso).getTime()
  const s = Math.floor(diff / 1000)
  if (s < 60)   return `${s}s ago`
  if (s < 3600) return `${Math.floor(s / 60)}m ago`
  return `${Math.floor(s / 3600)}h ago`
}
