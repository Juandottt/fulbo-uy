import Spinner, { SlowNotice } from './Spinner'

export function Field({ id, label, ...input }) {
  return (
    <div>
      <label htmlFor={id} className="block mb-1 font-semibold">{label}</label>
      <input id={id} className="input" {...input} />
    </div>
  )
}

export function SubmitButton({ busy, busyLabel, children, className = 'btn-primary' }) {
  return (
    <>
      <button type="submit" disabled={busy} className={`btn w-full ${className}`}>
        {busy && <Spinner />}
        {busy ? busyLabel : children}
      </button>
      {busy && <SlowNotice />}
    </>
  )
}

export function FormError({ message }) {
  return message && (
    <p role="alert" className="border-l-4 border-owed bg-owed/5 px-3 py-2 text-owed font-semibold">{message}</p>
  )
}
