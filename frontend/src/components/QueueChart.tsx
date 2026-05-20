import { useEffect, useRef, useState } from 'react'
import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { api } from '../api/client'

interface DataPoint { time: string; depth: number; dlq: number }

export function QueueChart() {
  const [data, setData] = useState<DataPoint[]>([])
  const intervalRef = useRef<ReturnType<typeof setInterval> | undefined>(undefined)

  useEffect(() => {
    const poll = async () => {
      try {
        const stats = await api.getQueueStats()
        setData(prev => {
          const point: DataPoint = {
            time:  new Date().toLocaleTimeString(),
            depth: stats.depth,
            dlq:   stats.dlqDepth,
          }
          return [...prev.slice(-29), point]
        })
      } catch { /* ignore during development */ }
    }

    poll()
    intervalRef.current = setInterval(poll, 5_000)
    return () => clearInterval(intervalRef.current)
  }, [])

  if (data.length === 0) {
    return (
      <div className="flex h-48 items-center justify-center text-gray-400 text-sm">
        Collecting queue data…
      </div>
    )
  }

  return (
    <ResponsiveContainer width="100%" height={200}>
      <LineChart data={data} margin={{ top: 5, right: 20, left: 0, bottom: 5 }}>
        <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
        <XAxis dataKey="time" tick={{ fontSize: 11 }} interval="preserveStartEnd" />
        <YAxis tick={{ fontSize: 11 }} allowDecimals={false} />
        <Tooltip />
        <Line type="monotone" dataKey="depth" stroke="#3b82f6" strokeWidth={2} dot={false} name="Queue" />
        <Line type="monotone" dataKey="dlq"   stroke="#a855f7" strokeWidth={2} dot={false} name="DLQ" />
      </LineChart>
    </ResponsiveContainer>
  )
}
