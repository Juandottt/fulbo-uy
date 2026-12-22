import { useState, useCallback, useEffect } from 'react'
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
      <div className="fixed bottom-4 right-4 flex flex-col gap-2 z-50 max-w-xs w-full pointer-events-none">
        {toasts.map((t) => (
          <ToastItem key={t.id} toast={t} onDismiss={dismiss} />
        ))}
      </div>
    </ToastContext.Provider>
  )
}

function ToastItem({ toast, onDismiss }) {
  const [visible, setVisible] = useState(false)

  useEffect(() => {
    const timer = setTimeout(() => setVisible(true), 10)
    return () => clearTimeout(timer)
  }, [])

  const colorMap = {
    success: 'bg-green-900 border-green-700 text-green-200',
    error: 'bg-red-900 border-red-700 text-red-200',
    info: 'bg-gray-800 border-gray-600 text-gray-200',
  }

  const iconMap = {
    success: '✓',
    error: '✕',
    info: 'ℹ',
  }

  return (
    <div
      className={`pointer-events-auto flex items-start gap-3 border rounded-xl px-4 py-3 shadow-lg transition-all duration-300 ${
        colorMap[toast.type] ?? colorMap.info
      } ${visible ? 'opacity-100 translate-y-0' : 'opacity-0 translate-y-2'}`}
    >
      <span className="font-bold text-sm mt-0.5">{iconMap[toast.type] ?? 'ℹ'}</span>
      <span className="text-sm flex-1 leading-snug">{toast.message}</span>
      <button
        onClick={() => onDismiss(toast.id)}
        aria-label="Cerrar aviso"
        className="text-xs opacity-60 hover:opacity-100 transition-opacity h-6 w-6 -mr-1"
      >
        ✕
      </button>
    </div>
  )
}
