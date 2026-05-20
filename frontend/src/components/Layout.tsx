import { NavLink, Outlet } from 'react-router-dom'

const nav = [
  { to: '/',        label: 'Dashboard' },
  { to: '/jobs',    label: 'Jobs' },
  { to: '/workers', label: 'Workers' },
  { to: '/enqueue', label: 'Enqueue Job' },
]

export function Layout() {
  return (
    <div className="flex min-h-screen bg-gray-50 font-sans">
      {/* Sidebar */}
      <aside className="w-56 shrink-0 border-r border-gray-200 bg-white shadow-sm">
        <div className="border-b border-gray-100 px-6 py-5">
          <h1 className="text-lg font-bold text-gray-900">TaskQueue</h1>
          <p className="text-xs text-gray-400">Admin Dashboard</p>
        </div>
        <nav className="mt-4 px-3">
          {nav.map(({ to, label }) => (
            <NavLink
              key={to}
              to={to}
              end={to === '/'}
              className={({ isActive }) =>
                `mb-1 flex items-center rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
                  isActive
                    ? 'bg-blue-50 text-blue-700'
                    : 'text-gray-600 hover:bg-gray-100 hover:text-gray-900'
                }`
              }
            >
              {label}
            </NavLink>
          ))}
        </nav>
      </aside>

      {/* Main content */}
      <main className="flex-1 overflow-auto px-8 py-8">
        <Outlet />
      </main>
    </div>
  )
}
