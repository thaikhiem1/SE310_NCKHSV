import axios from 'axios'
import { api } from './api'
import type {
  CatalogueParams, CreateTopicPayload, MyTopicsParams, TopicDetail, TopicPage, TopicPayload, TopicPeriodOption,
  TopicSupervisor,
} from '../types/topic'

const path = '/topics'

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function asPage(value: unknown): TopicPage {
  if (!isRecord(value) || !Array.isArray(value.items) || typeof value.totalItems !== 'number' ||
      !value.items.every(item => isRecord(item) && typeof item.maDeTai === 'number')) {
    throw new Error('Không đọc được danh sách đề tài. Máy chủ đã phản hồi dữ liệu không đúng định dạng.')
  }
  return value as unknown as TopicPage
}

function asDetail(value: unknown): TopicDetail {
  if (!isRecord(value) || typeof value.maDeTai !== 'number' || typeof value.tenDeTai !== 'string') {
    throw new Error('Máy chủ trả về chi tiết đề tài không hợp lệ.')
  }
  return value as unknown as TopicDetail
}

function asPeriods(value: unknown): TopicPeriodOption[] {
  if (!Array.isArray(value) || !value.every(item => isRecord(item) && typeof item.maDot === 'number')) {
    throw new Error('Không đọc được danh sách đợt.')
  }
  return value as TopicPeriodOption[]
}

/** Lỗi trả về từ API đề tài: ưu tiên thông điệp nghiệp vụ (403/409) và lỗi theo từng trường (422). */
export type TopicApiError = { message: string; fieldErrors: Record<string, string> }

export function topicApiError(error: unknown): TopicApiError {
  if (axios.isAxiosError(error)) {
    if (!error.response) return { message: 'Không thể kết nối đến máy chủ. Vui lòng thử lại.', fieldErrors: {} }
    const body = error.response.data as
      | { message?: string; title?: string; errors?: Record<string, string[]> } | undefined
    const fieldErrors: Record<string, string> = {}
    if (body?.errors && typeof body.errors === 'object') {
      for (const [key, messages] of Object.entries(body.errors)) {
        if (Array.isArray(messages) && messages.length) fieldErrors[key] = messages.join(' ')
      }
    }
    const message = body?.message ?? body?.title ??
      (error.response.status === 403 ? 'Bạn không có quyền thực hiện thao tác này.' : 'Thao tác không thành công.')
    return { message, fieldErrors }
  }
  return { message: error instanceof Error ? error.message : 'Đã xảy ra lỗi không xác định.', fieldErrors: {} }
}

export const topicService = {
  periods: async () => asPeriods((await api.get<unknown>(`${path}/periods`)).data),
  catalogueLecturers: async () => {
    const data = (await api.get<unknown>(`${path}/catalogue/lecturers`)).data
    if (!Array.isArray(data) || !data.every(item => isRecord(item) && typeof item.ma === 'number')) {
      throw new Error('Không đọc được danh sách giảng viên.')
    }
    return data as TopicSupervisor[]
  },
  listMine: async (params: MyTopicsParams) => asPage((await api.get<unknown>(`${path}/mine`, { params })).data),
  create: async (payload: CreateTopicPayload) => asDetail((await api.post<unknown>(path, payload)).data),
  update: async (id: number, payload: TopicPayload) =>
    asDetail((await api.put<unknown>(`${path}/${id}`, payload)).data),
  cancel: async (id: number) => asDetail((await api.post<unknown>(`${path}/${id}/cancel`)).data),
  getMine: async (id: number) => asDetail((await api.get<unknown>(`${path}/mine/${id}`)).data),
  catalogue: async (params: CatalogueParams) =>
    asPage((await api.get<unknown>(`${path}/catalogue`, { params })).data),
  catalogueDetail: async (id: number) => asDetail((await api.get<unknown>(`${path}/catalogue/${id}`)).data),
}
