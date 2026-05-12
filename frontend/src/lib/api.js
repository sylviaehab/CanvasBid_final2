import axios from 'axios'

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5208'

const apiClient = axios.create({
  baseURL: API_BASE_URL,
})

apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem('cb_token')
  if (token && !config.headers?.Authorization) {
    config.headers = {
      ...config.headers,
      Authorization: `Bearer ${token}`,
    }
  }
  return config
})

function buildUrl(path) {
  return `${API_BASE_URL}${path}`
}

function buildQuery(params) {
  const searchParams = new URLSearchParams()
  Object.entries(params || {}).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      searchParams.set(key, value)
    }
  })
  const query = searchParams.toString()
  return query ? `?${query}` : ''
}

async function request(path, options = {}) {
  const { method = 'GET', body, token } = options
  const headers = {}

  if (token) {
    headers.Authorization = `Bearer ${token}`
  }

  const hasBody = body !== undefined && body !== null
  if (hasBody && !(body instanceof FormData)) {
    headers['Content-Type'] = 'application/json'
  }

  if (hasBody && !(body instanceof FormData)) {
    headers['Content-Type'] = 'application/json'
  }

  try {
    const response = await apiClient.request({
      url: path,
      method,
      headers,
      data: hasBody ? (body instanceof FormData ? body : body) : undefined,
    })

    if (response.status === 204) {
      return null
    }

    return response.data
  } catch (error) {
    const response = error?.response
    const data = response?.data
    let message = 'An unexpected error occurred'

    if (data && typeof data === 'object') {
      // Handle simplified backend structure: { error: "...", details: "..." or {...} }
      if (data.details) {
        if (typeof data.details === 'string') {
          message = data.details
        } else if (typeof data.details === 'object') {
          // Extract validation error messages
          const errorList = Object.values(data.details).flat()
          if (errorList.length > 0) {
            message = errorList.join('. ')
          }
        }
      } else if (data.error) {
        message = data.error
      } else if (data.message) {
        message = data.message
      }
    } else if (typeof data === 'string' && data.trim()) {
      message = data
    } else if (error?.message) {
      message = error.message
    }

    // Final check to remove any accidentally leaked URLs in the frontend display
    message = message.replace(/http[s]?:\/\/[^\s]*/g, '[URL]')

    throw new Error(message)
  }
}

const api = {
  register: (payload) => request('/api/Auth/register', { method: 'POST', body: payload }),
  login: (payload) => request('/api/Auth/login', { method: 'POST', body: payload }),
  logout: (token) => request('/api/Auth/logout', { method: 'POST', token }),

  getArtworks: () => request('/api/artworks'),
  getArtwork: (id) => request(`/api/artworks/${id}`),
  searchArtworks: (params) => request(`/api/artworks/search${buildQuery(params)}`),
  createArtwork: (payload, token) =>
    request('/api/artworks', { method: 'POST', body: payload, token }),
  updateArtwork: (id, payload, token) =>
    request(`/api/artworks/${id}`, { method: 'PUT', body: payload, token }),
  deleteArtwork: (id, token) => request(`/api/artworks/${id}`, { method: 'DELETE', token }),
  extendAuction: (id, newEndTime, token) =>
    request(`/api/artworks/${id}/extend`, { method: 'POST', body: newEndTime, token }),
  listPendingArtworks: (token) => request('/api/admin/artworks/pending', { token }),
  approveArtwork: (id, token) => request(`/api/artworks/${id}/approve`, { method: 'POST', token }),
  rejectArtwork: (id, token) => request(`/api/artworks/${id}/reject`, { method: 'POST', token }),

  placeBid: (payload, token) => request('/api/bids', { method: 'POST', body: payload, token }),
  getBidHistory: (artworkId) => request(`/api/bids/artwork/${artworkId}`),
  getHighestBid: (artworkId) => request(`/api/bids/highest/${artworkId}`),

  getWatchlist: (token) => request('/api/watchlist', { token }),
  addToWatchlist: (payload, token) =>
    request('/api/watchlist', { method: 'POST', body: payload, token }),
  removeFromWatchlist: (artworkId, token) =>
    request(`/api/watchlist/${artworkId}`, { method: 'DELETE', token }),

  getNotifications: (token) => request('/api/notifications', { token }),
  markNotificationRead: (id, token) =>
    request(`/api/notifications/${id}/read`, { method: 'PUT', token }),
  deleteNotification: (id, token) =>
    request(`/api/notifications/${id}`, { method: 'DELETE', token }),

  getMyProfile: (token) => request('/api/Users/MyProfile', { token }),
  getUserById: (id, token) => request(`/api/Users/${id}`, { token }),
  getAllArtists: (token) => request('/api/Users/artists', { token }),
  getAllBuyers: (token) => request('/api/Users/buyers', { token }),
  deactivateUser: (id, token) => request(`/api/Users/${id}/deactivate`, { method: 'PUT', token }),

  listPendingArtists: (token) => request('/api/admin/artists/pending', { token }),
  approveArtist: (id, token) => request(`/api/admin/artists/${id}/approve`, { method: 'POST', token }),
  rejectArtist: (id, token) => request(`/api/admin/artists/${id}/reject`, { method: 'POST', token }),
  getAdminStats: (token) => request('/api/admin/stats', { token }),
}

export const SIGNALR_BASE_URL = import.meta.env.VITE_SIGNALR_URL || API_BASE_URL

export default api
