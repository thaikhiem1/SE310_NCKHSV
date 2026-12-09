import { api } from './api'
import type { ChangePasswordRequest, LoginRequest, LoginResponse } from '../types/auth'

export async function login(request: LoginRequest): Promise<LoginResponse> {
  const response = await api.post<LoginResponse>('/auth/login', request)
  return response.data
}

export async function changePassword(request: ChangePasswordRequest): Promise<LoginResponse> {
  const response = await api.post<LoginResponse>('/auth/change-password', request)
  return response.data
}

export async function logout(): Promise<void> {
  await api.post('/auth/logout')
}
