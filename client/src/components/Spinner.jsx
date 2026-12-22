export default function Spinner({ className = 'h-5 w-5 border-2' }) {
  return (
    <span
      aria-hidden="true"
      className={`inline-block shrink-0 rounded-full border-current border-t-transparent animate-spin ${className}`}
    />
  )
}

export function PageSpinner() {
  return (
    <div role="status" className="flex flex-col items-center justify-center py-20 gap-4 text-grass">
      <Spinner className="h-10 w-10 border-[3px]" />
      <p className="text-soft">Cargando...</p>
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
