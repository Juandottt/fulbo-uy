import { useState, useCallback } from 'react'
import { ToastContext } from './useToast'

let _id = 0

// More than this would cover the page on a phone
const MAX_VISIBLE = 2

export function ToastProvider({ children }) {
  const [toasts, setToasts] = useState([])

  const dismiss = useCallback((id) => {
    setToasts((prev) => prev.filter((t) => t.id !== id))
  }, [])

  const show = useCallback((message, type = 'info') => {
    const id = ++_id
    setToasts((prev) => [...prev, { id, message, type }].slice(-MAX_VISIBLE))
    setTimeout(() => dismiss(id), 3500)
  }, [dismiss])

  return (
    <ToastContext.Provider value={show}>
      {children}
      <div role="status" className="fixed top-4 inset-x-4 sm:left-auto sm:w-80 flex flex-col gap-2 z-50 pointer-events-none">
        {toasts.map((t) => (
          <ToastItem key={t.id} toast={t} onDismiss={dismiss} />
        ))}
      </div>
    </ToastContext.Provider>
  )
}

function ToastItem({ toast, onDismiss }) {
  return (
    <div
      className={`pointer-events-auto flex items-center gap-2 rounded-lg pl-4 pr-1 py-1 text-white shadow-lg ${
        toast.type === 'error' ? 'bg-owed' : 'bg-ink'
      }`}
    >
      <span className="flex-1 min-w-0 break-words">{toast.message}</span>
      <button onClick={() => onDismiss(toast.id)} aria-label="Cerrar aviso" className="h-11 w-11 shrink-0 text-xl">
        <span aria-hidden="true">×</span>
      </button>
    </div>
  )
}
