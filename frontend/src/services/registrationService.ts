import { api } from './api'
import type { Registration, RegistrationWizard, RegistrationWizardView, ValidationResult } from '../types/registrations'

const path = (id: number) => `/registrations/${id}`

// Protect UI components from unexpected responses (HTML fallback, proxy errors,
// or incompatible API versions). A successful HTTP status alone is not enough.
function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function asRegistration(value: unknown): Registration {
  if (!isRecord(value) || typeof value.maDot !== 'number' ||
      typeof value.tenDot !== 'string' || typeof value.trangThai !== 'string' ||
      typeof value.ngayBatDau !== 'string' || typeof value.ngayKetThuc !== 'string') {
    throw new Error('Máy chủ trả về thông tin đợt không hợp lệ. Vui lòng kiểm tra kết nối API.')
  }
  return value as unknown as Registration
}

export const registrationService = {
  list: async (page = 1) => {
    const { data } = await api.get<unknown>('/registrations', { params: { page, pageSize: 20 } })
    if (!isRecord(data) || !Array.isArray(data.items) || typeof data.total !== 'number' ||
        !data.items.every(item => isRecord(item) && typeof item.maDot === 'number')) {
      throw new Error('Không đọc được danh sách đợt. Máy chủ đã phản hồi dữ liệu không đúng định dạng.')
    }
    return { items: data.items.map(asRegistration), total: data.total, page: Number(data.page ?? page) }
  },
  get: async (id: number) => asRegistration((await api.get<unknown>(path(id))).data),
  create: async (data: { tenDot: string; ngayBatDau: string; ngayKetThuc: string }) =>
    asRegistration((await api.post<unknown>('/registrations', data)).data),
  update: async (id: number, data: { tenDot: string; ngayBatDau: string; ngayKetThuc: string }) =>
    asRegistration((await api.patch<unknown>(path(id), data)).data),
  delete: async (id: number) => api.delete(path(id)),
  wizard: async (id: number): Promise<RegistrationWizardView> => {
    const { data } = await api.get<unknown>(`${path(id)}/configuration`)
    if (!isRecord(data) || !('duLieu' in data) ||
        (data.duLieu !== null && (!isRecord(data.duLieu) ||
          !Array.isArray(data.duLieu.mocThoiGian) || !isRecord(data.duLieu.quyTac) ||
          !isRecord(data.duLieu.chamDiem) || !isRecord(data.duLieu.module)))) {
      throw new Error('Không đọc được cấu hình đợt. Dữ liệu máy chủ trả về chưa hợp lệ.')
    }
    return data as unknown as RegistrationWizardView
  },
  saveWizard: async (id: number, data: RegistrationWizard) => api.put(`${path(id)}/configuration`, data),
  validate: async (id: number): Promise<ValidationResult> => {
    const { data } = await api.post<unknown>(`${path(id)}/validate`)
    if (!isRecord(data) || typeof data.hopLe !== 'boolean' || !isRecord(data.loi)) {
      throw new Error('Máy chủ không trả về kết quả kiểm tra cấu hình hợp lệ.')
    }
    return data as unknown as ValidationResult
  },
  activate: async (id: number) => api.post(`${path(id)}/activate`),
  close: async (id: number) => api.post(`${path(id)}/close`),
}
