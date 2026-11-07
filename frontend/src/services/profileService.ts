import { api } from './api'

export async function updateProfileEmail(email: string): Promise<string> {
  const response = await api.patch<{ email: string }>('/profile/email', { email })
  return response.data.email
}
