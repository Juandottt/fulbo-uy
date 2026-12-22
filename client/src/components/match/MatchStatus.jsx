const STATUS = {
  Open: { label: 'Abierto', color: 'border-paid text-paid' },
  Full: { label: 'Completo', color: 'border-ink bg-ink text-white' },
  Played: { label: 'Jugado', color: 'border-soft text-soft' },
}

export default function MatchStatus({ status }) {
  const { label, color } = STATUS[status] ?? { label: status, color: 'border-soft text-soft' }
  return <span className={`shrink-0 rounded border-2 px-2 py-0.5 text-base font-semibold ${color}`}>{label}</span>
}
