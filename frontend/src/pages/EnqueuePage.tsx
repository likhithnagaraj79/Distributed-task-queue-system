import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { api } from '../api/client'

const JOB_TYPES = ['email.send', 'data.process']

const EXAMPLES: Record<string, string> = {
  'email.send':    JSON.stringify({ to: 'user@example.com', subject: 'Hello from TaskQueue', body: 'Test email' }, null, 2),
  'data.process':  JSON.stringify({ datasetId: 'ds-001', recordCount: 500 }, null, 2),
}

export function EnqueuePage() {
  const [jobType,    setJobType]    = useState('email.send')
  const [payload,    setPayload]    = useState(EXAMPLES['email.send'])
  const [maxRetries, setMaxRetries] = useState(3)
  const [result,     setResult]     = useState<string | null>(null)

  const mutation = useMutation({
    mutationFn: api.enqueueJob,
    onSuccess: data => setResult(`✓ Job enqueued — ID: ${data.jobId}`),
    onError:   err  => setResult(`✗ Error: ${String(err)}`),
  })

  function handleJobTypeChange(t: string) {
    setJobType(t)
    setPayload(EXAMPLES[t] ?? '{}')
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    setResult(null)
    mutation.mutate({ jobType, payload, maxRetries })
  }

  return (
    <div className="space-y-6 max-w-xl">
      <div>
        <h2 className="text-2xl font-bold text-gray-900">Enqueue Job</h2>
        <p className="mt-1 text-sm text-gray-500">Submit a new job via the Producer API</p>
      </div>

      <form onSubmit={handleSubmit} className="space-y-5 rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
        {/* Job type */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">Job Type</label>
          <select
            value={jobType}
            onChange={e => handleJobTypeChange(e.target.value)}
            className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
          >
            {JOB_TYPES.map(t => <option key={t} value={t}>{t}</option>)}
          </select>
        </div>

        {/* Payload */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">Payload (JSON)</label>
          <textarea
            value={payload}
            onChange={e => setPayload(e.target.value)}
            rows={6}
            className="w-full rounded-lg border border-gray-300 px-3 py-2 font-mono text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
            spellCheck={false}
          />
        </div>

        {/* Max retries */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">
            Max Retries: <span className="font-bold text-blue-600">{maxRetries}</span>
          </label>
          <input
            type="range"
            min={0}
            max={10}
            value={maxRetries}
            onChange={e => setMaxRetries(Number(e.target.value))}
            className="w-full accent-blue-600"
          />
        </div>

        <button
          type="submit"
          disabled={mutation.isPending}
          className="w-full rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-60 transition-colors"
        >
          {mutation.isPending ? 'Submitting…' : 'Enqueue Job'}
        </button>

        {result && (
          <p className={`rounded-lg px-3 py-2 text-sm font-medium ${
            result.startsWith('✓')
              ? 'bg-green-50 text-green-700'
              : 'bg-red-50 text-red-700'
          }`}>
            {result}
          </p>
        )}
      </form>
    </div>
  )
}
