import { useQuery } from '@tanstack/react-query'
import { api } from '../api/client'

export function useQueueStats() {
  return useQuery({ queryKey: ['queue-stats'], queryFn: api.getQueueStats, refetchInterval: 5_000 })
}

export function useJobs(limit = 200) {
  return useQuery({ queryKey: ['jobs', limit], queryFn: () => api.listJobs(limit), refetchInterval: 5_000 })
}

export function useWorkers() {
  return useQuery({ queryKey: ['workers'], queryFn: api.listWorkers, refetchInterval: 10_000 })
}
