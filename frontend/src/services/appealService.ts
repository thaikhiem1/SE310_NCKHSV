import { api } from './api'
import type { AppealDetail, AppealItem } from '../types/defenseResults'

const root = '/appeals'

async function getBlob(path: string) {
  try {
    return await api.get<Blob>(path, { responseType: 'blob' })
  } catch (error: unknown) {
    const response = (error as { response?: { data?: unknown } })?.response
    if (response?.data instanceof Blob && response.data.type.includes('json')) {
      let message: string | undefined
      try {
        message = (JSON.parse(await response.data.text()) as { message?: string }).message
      } catch {
        // retain original error
      }
      if (message) throw new Error(message)
    }
    throw error
  }
}

export const appealService = {
  list: async (params?: { roundId?: number; status?: string }) =>
    (await api.get<AppealItem[]>(root, { params })).data,

  detail: async (appealId: number) =>
    (await api.get<AppealDetail>(`${root}/${appealId}`)).data,

  submit: async (
    payload: {
      maDeTai: number
      maDiem?: number | null
      maTongHop?: number | null
      lyDo: string
      minhChungLink?: string | null
    },
    file?: File | null,
  ) => {
    const form = new FormData()
    form.append('payload', JSON.stringify(payload))
    if (file) form.append('file', file)
    return (
      await api.post<AppealItem>(root, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      })
    ).data
  },

  assign: async (appealId: number, maNguoiDuocChuyen: number, ghiChu?: string) =>
    (await api.post<AppealItem>(`${root}/${appealId}/assign`, { maNguoiDuocChuyen, ghiChu })).data,

  respond: async (appealId: number, phanHoi: string, diemDeXuat?: number | null) =>
    (await api.post<AppealItem>(`${root}/${appealId}/respond`, { phanHoi, diemDeXuat })).data,

  decide: async (
    appealId: number,
    ketQua: 'GiuNguyen' | 'DieuChinh',
    lyDo: string,
    diemMoi?: number | null,
  ) =>
    (await api.post<AppealDetail>(`${root}/${appealId}/decide`, { ketQua, diemMoi, lyDo })).data,

  downloadEvidence: async (appealId: number) => {
    const res = await getBlob(`${root}/${appealId}/evidence`)
    if (res.data.type.includes('application/json')) {
      const body = JSON.parse(await res.data.text()) as { url: string }
      const parsed = new URL(body.url)
      if (!['http:', 'https:'].includes(parsed.protocol)) throw new Error('Liên kết minh chứng không hợp lệ.')
      window.open(parsed.href, '_blank', 'noopener,noreferrer')
      return
    }
    const disposition = String(res.headers['content-disposition'] ?? '')
    const filename = /filename="?([^";]+)"?/i.exec(disposition)?.[1] ?? `minh-chung-phuc-khao-${appealId}`
    const url = URL.createObjectURL(res.data)
    const a = document.createElement('a')
    a.href = url
    a.download = filename
    a.click()
    setTimeout(() => URL.revokeObjectURL(url), 1000)
  },
}
