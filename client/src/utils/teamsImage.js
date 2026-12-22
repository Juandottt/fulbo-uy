import { formatDate, sortByName } from './format'

const WIDTH = 1080
const FONT = '"IBM Plex Sans Condensed", "Arial Narrow", Arial, sans-serif'

function fitText(context, text, maxWidth) {
  let fitted = text
  while (fitted.length > 1 && context.measureText(fitted).width > maxWidth) fitted = fitted.slice(0, -1)
  return fitted === text ? text : `${fitted.slice(0, -1)}…`
}

/** A picture of the teams for the group chat. It never shows levels: they are private to the organizer. */
export async function createTeamsImage(match, teams) {
  await Promise.all([document.fonts.load(`700 60px ${FONT}`), document.fonts.load(`600 46px ${FONT}`)])
  const rows = Math.max(teams.team1.players.length, teams.team2.players.length)
  const canvas = document.createElement('canvas')
  canvas.width = WIDTH
  canvas.height = 420 + rows * 84
  const c = canvas.getContext('2d')

  for (let y = 0; y < canvas.height; y += 120) {
    c.fillStyle = (y / 120) % 2 ? '#14553b' : '#175f42'
    c.fillRect(0, y, WIDTH, 120)
  }
  c.fillStyle = '#ffffff'
  c.font = `700 72px ${FONT}`
  c.fillText(fitText(c, match.location, WIDTH - 120), 60, 120)
  c.font = `400 44px ${FONT}`
  c.fillText(fitText(c, formatDate(match.date), WIDTH - 120), 60, 185)

  for (const [i, team] of [teams.team1, teams.team2].entries()) {
    const x = 60 + i * 490
    c.fillStyle = '#ffffff'
    c.font = `700 52px ${FONT}`
    c.fillText(`Equipo ${team.teamNumber}`, x, 290)
    c.font = `600 42px ${FONT}`
    for (const [row, player] of sortByName(team.players).entries()) {
      const y = 320 + row * 84
      c.fillStyle = i ? '#ffd23f' : '#ffffff'
      c.beginPath()
      c.roundRect(x, y, 470, 70, 35)
      c.fill()
      c.fillStyle = '#14211b'
      c.fillText(fitText(c, player.playerName, 410), x + 30, y + 49)
    }
  }
  c.fillStyle = '#ffffff'
  c.font = `600 36px ${FONT}`
  c.fillText('FulboUY', 60, canvas.height - 35)

  const blob = await new Promise((resolve) => canvas.toBlob(resolve, 'image/png'))
  return new File([blob], 'equipos.png', { type: 'image/png' })
}

/** Opens the phone's share menu, or downloads the picture where there is none. */
export async function shareTeams(match, teams) {
  const file = await createTeamsImage(match, teams)
  if (navigator.canShare?.({ files: [file] })) {
    try {
      await navigator.share({ files: [file] })
    } catch (e) {
      if (e.name !== 'AbortError') throw e // closing the menu is not an error
    }
    return
  }
  const link = document.createElement('a')
  link.href = URL.createObjectURL(file)
  link.download = file.name
  link.click()
  setTimeout(() => URL.revokeObjectURL(link.href), 10_000)
}
