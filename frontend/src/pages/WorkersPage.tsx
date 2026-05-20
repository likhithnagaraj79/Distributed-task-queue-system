import { useWorkers } from '../hooks/usePolling'
import { Spinner } from '../components/Spinner'

export function WorkersPage() {
  const { data: workers, isLoading, error } = useWorkers()

  if (isLoading) return <Spinner />
  if (error)     return <p className="text-red-500">Failed to load workers: {String(error)}</p>

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-2xl font-bold text-gray-900">Workers</h2>
        <p className="mt-1 text-sm text-gray-500">
          {workers?.length ?? 0} active workers (heartbeat within last 2 min) · refreshes every 10 s
        </p>
      </div>

      <div className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-gray-100 bg-gray-50">
            <tr>
              {['Health', 'Worker ID', 'Status', 'Jobs Processed', 'Last Heartbeat'].map(h => (
                <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">
                  {h}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {(workers ?? []).length === 0 && (
              <tr>
                <td colSpan={5} className="px-4 py-10 text-center text-gray-400">
                  No active workers
                </td>
              </tr>
            )}
            {(workers ?? []).map(w => {
              const ageSec = Math.floor((Date.now() - new Date(w.lastHeartbeat).getTime()) / 1000)
              const health = ageSec < 45 ? 'green' : ageSec < 90 ? 'yellow' : 'red'

              return (
                <tr key={w.workerId} className="hover:bg-gray-50 transition-colors">
                  <td className="px-4 py-3">
                    <span className={`inline-block h-2.5 w-2.5 rounded-full ${
                      health === 'green'  ? 'bg-green-400' :
                      health === 'yellow' ? 'bg-yellow-400' :
                                            'bg-red-400'
                    }`} />
                  </td>
                  <td className="px-4 py-3 font-mono text-gray-700 text-xs">{w.workerId}</td>
                  <td className="px-4 py-3">
                    <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${
                      w.status === 'busy'
                        ? 'bg-blue-100 text-blue-700'
                        : 'bg-gray-100 text-gray-600'
                    }`}>
                      {w.status}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-gray-700 font-medium">{w.jobsProcessed.toLocaleString()}</td>
                  <td className="px-4 py-3 text-gray-400 text-xs">
                    {ageSec < 60
                      ? `${ageSec}s ago`
                      : `${Math.floor(ageSec / 60)}m ago`}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </div>
  )
}
