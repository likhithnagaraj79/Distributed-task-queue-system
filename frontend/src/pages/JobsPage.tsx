import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useJobs } from '../hooks/usePolling'
import { StatusBadge } from '../components/StatusBadge'
import { Spinner } from '../components/Spinner'
import { api } from '../api/client'
import type { Job, JobStatus } from '../api/types'

const ALL_STATUSES: JobStatus[] = ['Pending', 'Running', 'Completed', 'Failed', 'Cancelled', 'DeadLetter']

export function JobsPage() {
  const [filter, setFilter] = useState<JobStatus | 'All'>('All')
  const queryClient = useQueryClient()
  const { data: jobs, isLoading, error } = useJobs()

  const cancelMutation = useMutation({
    mutationFn: api.cancelJob,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['jobs'] }),
  })

  if (isLoading) return <Spinner />
  if (error)     return <p className="text-red-500">Failed to load jobs: {String(error)}</p>

  const visible = filter === 'All' ? (jobs ?? []) : (jobs ?? []).filter(j => j.status === filter)

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h2 className="text-2xl font-bold text-gray-900">Jobs</h2>
          <p className="mt-1 text-sm text-gray-500">{(jobs ?? []).length} total · auto-refreshes every 5 s</p>
        </div>

        {/* Status filter */}
        <div className="flex gap-2 flex-wrap">
          {(['All', ...ALL_STATUSES] as const).map(s => (
            <button
              key={s}
              onClick={() => setFilter(s)}
              className={`rounded-full px-3 py-1 text-xs font-medium transition-colors ${
                filter === s
                  ? 'bg-blue-600 text-white'
                  : 'bg-gray-100 text-gray-600 hover:bg-gray-200'
              }`}
            >
              {s}
            </button>
          ))}
        </div>
      </div>

      <div className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-gray-100 bg-gray-50">
            <tr>
              {['Job ID', 'Type', 'Status', 'Retries', 'Worker', 'Created', 'Actions'].map(h => (
                <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">
                  {h}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {visible.length === 0 && (
              <tr>
                <td colSpan={7} className="px-4 py-10 text-center text-gray-400">
                  No jobs match the current filter
                </td>
              </tr>
            )}
            {visible.map(job => (
              <JobRow
                key={job.id}
                job={job}
                cancelling={cancelMutation.variables === job.id && cancelMutation.isPending}
                onCancel={() => cancelMutation.mutate(job.id)}
              />
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}

function JobRow({ job, cancelling, onCancel }: { job: Job; cancelling: boolean; onCancel: () => void }) {
  const canCancel = job.status === 'Pending' || job.status === 'Failed'

  return (
    <tr className="hover:bg-gray-50 transition-colors">
      <td className="px-4 py-3 font-mono text-gray-400">{job.id.slice(0, 8)}…</td>
      <td className="px-4 py-3 text-gray-800 font-medium">{job.jobType}</td>
      <td className="px-4 py-3"><StatusBadge status={job.status} /></td>
      <td className="px-4 py-3 text-gray-500">{job.retryCount}/{job.maxRetries}</td>
      <td className="px-4 py-3 font-mono text-gray-400 text-xs">{job.workerId?.slice(0, 12) ?? '—'}</td>
      <td className="px-4 py-3 text-gray-400 text-xs">{new Date(job.createdAt).toLocaleString()}</td>
      <td className="px-4 py-3">
        {canCancel && (
          <button
            onClick={onCancel}
            disabled={cancelling}
            className="rounded px-2 py-1 text-xs font-medium text-red-600 hover:bg-red-50 disabled:opacity-50 transition-colors"
          >
            {cancelling ? 'Cancelling…' : 'Cancel'}
          </button>
        )}
        {job.error && (
          <span
            title={job.error}
            className="ml-1 cursor-help text-red-400 text-xs"
          >
            ⚠ error
          </span>
        )}
      </td>
    </tr>
  )
}
