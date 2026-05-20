interface Props {
  title: string
  value: number | string
  sub?: string
  color?: 'blue' | 'green' | 'red' | 'purple' | 'yellow' | 'gray'
}

const colorMap = {
  blue:   'bg-blue-50   border-blue-200   text-blue-700',
  green:  'bg-green-50  border-green-200  text-green-700',
  red:    'bg-red-50    border-red-200    text-red-700',
  purple: 'bg-purple-50 border-purple-200 text-purple-700',
  yellow: 'bg-yellow-50 border-yellow-200 text-yellow-700',
  gray:   'bg-gray-50   border-gray-200   text-gray-700',
}

export function StatCard({ title, value, sub, color = 'blue' }: Props) {
  return (
    <div className={`rounded-xl border p-5 shadow-sm ${colorMap[color]}`}>
      <p className="text-sm font-medium opacity-70">{title}</p>
      <p className="mt-1 text-3xl font-bold">{value}</p>
      {sub && <p className="mt-1 text-xs opacity-60">{sub}</p>}
    </div>
  )
}
