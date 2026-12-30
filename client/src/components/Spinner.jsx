import { useEffect, useState } from 'react'

export default function Spinner({ className = 'h-5 w-5 border-2' }) {
  return (
    <span
      aria-hidden="true"
      className={`inline-block shrink-0 rounded-full border-current border-t-transparent animate-spin ${className}`}
    />
  )
}

/** The free database sleeps without use, and the first visit waits for it. Shown only while something is loading. */
export function SlowNotice({ label = '' }) {
  const [slow, setSlow] = useState(false)

  useEffect(() => {
    const timer = setTimeout(() => setSlow(true), 4000)
    return () => clearTimeout(timer)
  }, [])

  return (
    <p role="status" className="text-center text-soft">
      {slow ? 'La app se está despertando. Puede tardar un minuto.' : label}
    </p>
  )
}

export function PageSpinner() {
  return (
    <div className="flex flex-col items-center justify-center py-20 gap-4 text-grass">
      <Spinner className="h-10 w-10 border-[3px]" />
      <SlowNotice label="Cargando..." />
    </div>
  )
}

export function SkeletonCard() {
  return (
    <div aria-hidden="true" className="bg-white border border-rule rounded-xl p-4 animate-pulse">
      <div className="h-5 bg-rule rounded w-2/3 mb-3" />
      <div className="h-4 bg-ground rounded w-1/2 mb-5" />
      <div className="h-4 bg-ground rounded w-full" />
    </div>
  )
}
