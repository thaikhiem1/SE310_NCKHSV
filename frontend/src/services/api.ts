import axios from 'axios'

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ||
    (import.meta.env.DEV ? 'http://localhost:5000/api' : '/api'),
  headers: { 'Content-Type': 'application/json' },
})

// Production authentication must be supplied by the team's SSO integration.
// Development authentication is resolved on the server from an existing Admin
// account, and does not require the UI to send an identity header.
