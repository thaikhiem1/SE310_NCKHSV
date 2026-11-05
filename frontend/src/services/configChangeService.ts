import { api } from './api'
import type {
  ChangeStatus, ConfigChangeDetail, ConfigChangeList, CreateConfigChangePayload,
} from '../types/configChangeRequest'

const path = '/config-change-requests'

// Bảo vệ giao diện khỏi phản hồi bất thường (HTML fallback, proxy lỗi, API lệch phiên bản),
// cùng cách làm với registrationService.
function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function asList(value: unknown): ConfigChangeList {
  if (!isRecord(value) || !Array.isArray(value.items) || typeof value.total !== 'number' ||
      !isRecord(value.soLuong) || !value.items.every(item => isRecord(item) && typeof item.maYeuCau === 'number')) {
    throw new Error('Không đọc được danh sách yêu cầu. Máy chủ đã phản hồi dữ liệu không đúng định dạng.')
  }
  return value as unknown as ConfigChangeList
}

function asDetail(value: unknown): ConfigChangeDetail {
  if (!isRecord(value) || typeof value.maYeuCau !== 'number' || typeof value.trangThai !== 'string' ||
      !isRecord(value.cauHinhTruoc) || !isRecord(value.cauHinhDeXuat)) {
    throw new Error('Máy chủ trả về chi tiết yêu cầu không hợp lệ. Vui lòng kiểm tra kết nối API.')
  }
  return value as unknown as ConfigChangeDetail
}

export const configChangeService = {
  list: async (params: { trangThai?: ChangeStatus; maDot?: number; page?: number; pageSize?: number }) =>
    asList((await api.get<unknown>(path, { params })).data),
  get: async (id: number) => asDetail((await api.get<unknown>(`${path}/${id}`)).data),
  create: async (payload: CreateConfigChangePayload) =>
    (await api.post<{ maYeuCau: number }>(path, payload)).data,
  approve: async (id: number, ghiChu?: string) =>
    asDetail((await api.post<unknown>(`${path}/${id}/approve`, { ghiChu: ghiChu || null })).data),
  reject: async (id: number, ghiChu: string) =>
    asDetail((await api.post<unknown>(`${path}/${id}/reject`, { ghiChu })).data),
}
