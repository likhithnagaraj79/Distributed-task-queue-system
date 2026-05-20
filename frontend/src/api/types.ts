export type JobStatus = 'Pending' | 'Running' | 'Completed' | 'Failed' | 'Cancelled' | 'DeadLetter'

export interface Job {
  id: string
  jobType: string
  status: JobStatus
  retryCount: number
  maxRetries: number
  workerId: string | null
  error: string | null
  createdAt: string
  updatedAt: string
}

export interface Worker {
  workerId: string
  status: 'idle' | 'busy'
  jobsProcessed: number
  lastHeartbeat: string
}

export interface QueueStats {
  depth: number
  dlqDepth: number
}

export interface CreateJobRequest {
  jobType: string
  payload: string
  maxRetries?: number
  priority?: number
}

export interface CreateJobResponse {
  jobId: string
  status: string
}
