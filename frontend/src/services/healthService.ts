import { api } from './api'
import type { HealthStatus } from '../types/health'

export async function getDatabaseHealth(): Promise<HealthStatus> {
  const response = await api.get<HealthStatus>('/health/db')
  return response.data
}
