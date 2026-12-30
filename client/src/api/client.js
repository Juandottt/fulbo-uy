import axios from 'axios'

// Sent when the API rejects the stored token (expired or signed with another key).
export const SESSION_REJECTED = 'fulbouy:session-rejected'

const apiClient = axios.create({
  baseURL: '/api',
})

// Agrega el Bearer token automáticamente en cada request
apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem('token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// Las respuestas sin un mensaje propio, como las de Azure o las de validación, vienen en inglés
function describe(response) {
  if (!response) return 'No se pudo conectar. Revisá tu conexión y probá de nuevo.'
  if (response.data?.message) return response.data.message
  if (response.status === 400) return 'Hay un dato que no es válido. Revisalo y probá de nuevo.'
  if (response.status === 404) return 'No encontramos lo que buscás.'
  return 'La app no pudo responder. Probá de nuevo en un rato.'
}

// Transforma errores de la API en mensajes legibles
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401 && localStorage.getItem('token')) {
      window.dispatchEvent(new Event(SESSION_REJECTED))
    }
    return Promise.reject(new Error(describe(error.response)))
  }
)

export default apiClient
