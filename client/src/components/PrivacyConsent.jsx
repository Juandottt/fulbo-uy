import { Link } from 'react-router-dom'

/** What is stored and where, before anyone writes their data. The box starts empty: accepting is an action. */
export default function PrivacyConsent({ stored, label, checked, onChange }) {
  return (
    <div className="border-t border-rule pt-3 space-y-1">
      <p>
        {stored} Los datos se guardan fuera de Uruguay, en Sudáfrica. Podés pedir que los borremos.{' '}
        {/* A new tab, so that what is already written stays */}
        <Link to="/privacidad" target="_blank" className="link">Aviso de privacidad</Link>
      </p>
      <label className="flex items-center gap-3 min-h-[44px] font-semibold">
        <input
          type="checkbox"
          checked={checked}
          onChange={(e) => onChange(e.target.checked)}
          required
          className="w-6 h-[44px] shrink-0 accent-grass"
        />
        <span>{label}</span>
      </label>
    </div>
  )
}
