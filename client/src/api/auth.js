import apiClient from './client'
import { PRIVACY_VERSION } from '../privacy'

// Only call it once the person accepted the privacy notice
export const register = (email, password) =>
  apiClient.post('/auth/register', { email, password, privacyVersion: PRIVACY_VERSION }).then((r) => r.data)

export const login = (email, password) =>
  apiClient.post('/auth/login', { email, password }).then((r) => r.data)
