import apiClient from './client'

// For the organizer
export const getInviteLink = (matchId) =>
  apiClient.get(`/matches/${matchId}/invite-link`).then((r) => r.data || null) // 204 without an active link

export const createInviteLink = (matchId) =>
  apiClient.post(`/matches/${matchId}/invite-link`).then((r) => r.data)

export const deactivateInviteLink = (matchId) =>
  apiClient.delete(`/matches/${matchId}/invite-link`)

// For whoever holds the link
export const getInvitation = (token) =>
  apiClient.get(`/invitations/${token}`).then((r) => r.data)

export const joinAsGuest = (token, name) =>
  apiClient.post(`/invitations/${token}/guests`, { name }).then((r) => r.data)

export const joinAsPlayer = (token) =>
  apiClient.post(`/invitations/${token}/players`).then((r) => r.data)
