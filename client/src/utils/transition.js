import { flushSync } from 'react-dom'

/** Lets the players glide to their new team, where the browser can do it and the person did not ask for less motion. */
export function withTransition(update) {
  if (!document.startViewTransition || window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    update()
    return
  }
  document.startViewTransition(() => flushSync(update))
}
