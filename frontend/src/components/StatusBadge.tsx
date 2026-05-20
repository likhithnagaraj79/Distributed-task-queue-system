import type { JobStatus } from '../api/types'

const styles: Record<JobStatus, string> = {
  Pending:    'bg-yellow-100 text-yellow-800 border-yellow-200',
  Running:    'bg-blue-100   text-blue-800   border-blue-200',
  Completed:  'bg-green-100  text-green-800  border-green-200',
  Failed:     'bg-red-100    text-red-800    border-red-200',
  Cancelled:  'bg-gray-100   text-gray-600   border-gray-200',
  DeadLetter: 'bg-purple-100 text-purple-800 border-purple-200',
}

export function StatusBadge({ status }: { status: JobStatus }) {
  return (
    <span className={`inline-flex items-center px-2 py-0.5 rounded-full text-xs font-medium border ${styles[status]}`}>
      {status}
    </span>
  )
}
