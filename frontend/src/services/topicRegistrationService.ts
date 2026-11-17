import { api } from './api'
import type { StudentTopicRequest, TopicSubmission } from '../types/studentTopic'

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function asSubmission(value: unknown): TopicSubmission {
  if (!isRecord(value) || typeof value.maNhom !== 'number' || typeof value.maDeTai !== 'number'
    || value.trangThai !== 'ChoGVHD' || typeof value.tenDeTai !== 'string'
    || (value.nguonDeXuat !== 'GV_DeXuat' && value.nguonDeXuat !== 'SV_DeXuat')) {
    throw new Error('Máy chủ trả về kết quả đăng ký đề tài không hợp lệ.')
  }
  return value as TopicSubmission
}

export const topicRegistrationService = {
  register: async (groupId: number, request: StudentTopicRequest) =>
    asSubmission((await api.post<unknown>(`/groups/${groupId}/topics/registration`, request)).data),
}
