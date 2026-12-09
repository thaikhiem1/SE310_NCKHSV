import { api } from './api'

export type DashboardData = {
  role: string
  currentRound: { maDot: number; tenDot: string; ngayBatDau: string; ngayKetThuc: string } | null
  cards: { label: string; value: number }[]
  actions: { label: string; to: string }[]
  recent: { title: string; status: string }[]
}

export const dashboardService = {
  async get(signal?: AbortSignal): Promise<DashboardData> {
    const { data } = await api.get<DashboardData>('/dashboard', { signal })
    return data
  },
}
