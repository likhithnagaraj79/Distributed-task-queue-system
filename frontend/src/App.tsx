import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { Layout } from './components/Layout'
import { DashboardPage } from './pages/DashboardPage'
import { JobsPage } from './pages/JobsPage'
import { WorkersPage } from './pages/WorkersPage'
import { EnqueuePage } from './pages/EnqueuePage'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, staleTime: 2_000 },
  },
})

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Routes>
          <Route element={<Layout />}>
            <Route index        element={<DashboardPage />} />
            <Route path="jobs"    element={<JobsPage />} />
            <Route path="workers" element={<WorkersPage />} />
            <Route path="enqueue" element={<EnqueuePage />} />
            <Route path="*"       element={<Navigate to="/" replace />} />
          </Route>
        </Routes>
      </BrowserRouter>
    </QueryClientProvider>
  )
}
