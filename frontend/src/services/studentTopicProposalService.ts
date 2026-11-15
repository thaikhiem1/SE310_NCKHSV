import { api } from './api'
import type {
  StudentTopicProposalPayload,
  StudentTopicProposalUpdate,
  TopicSubmission,
  TopicVersion,
  TopicVersionComparison,
} from '../types/studentTopic'

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function asSubmission(value: unknown): TopicSubmission {
  if (!isRecord(value) || typeof value.maNhom !== 'number' || typeof value.maDeTai !== 'number'
    || typeof value.tenDeTai !== 'string' || typeof value.trangThai !== 'string'
    || (value.nguonDeXuat !== 'GV_DeXuat' && value.nguonDeXuat !== 'SV_DeXuat')) {
    throw new Error('Máy chủ trả về đề xuất không hợp lệ.')
  }
  return value as TopicSubmission
}

function asVersions(value: unknown): TopicVersion[] {
  if (!Array.isArray(value) || !value.every(item => isRecord(item)
    && typeof item.soPhienBan === 'number' && typeof item.tenDeTai === 'string'
    && isRecord(item.nguoiSua) && typeof item.ngaySua === 'string')) {
    throw new Error('Máy chủ trả về lịch sử phiên bản không hợp lệ.')
  }
  return value as TopicVersion[]
}

function asComparison(value: unknown): TopicVersionComparison {
  if (!isRecord(value) || !isRecord(value.from) || !isRecord(value.to)
    || !Array.isArray(value.changedFields) || !value.changedFields.every(field => typeof field === 'string')) {
    throw new Error('Máy chủ trả về nội dung so sánh phiên bản không hợp lệ.')
  }
  return value as TopicVersionComparison
}

export const studentTopicProposalService = {
  create: async (groupId: number, request: StudentTopicProposalPayload) =>
    asSubmission((await api.post<unknown>(`/groups/${groupId}/topics/proposals`, request)).data),
  update: async (groupId: number, topicId: number, request: StudentTopicProposalUpdate) =>
    asSubmission((await api.put<unknown>(`/groups/${groupId}/topics/proposals/${topicId}`, request)).data),
  current: async (groupId: number) =>
    asSubmission((await api.get<unknown>(`/groups/${groupId}/topics/current`)).data),
  versions: async (groupId: number, topicId: number) =>
    asVersions((await api.get<unknown>(`/groups/${groupId}/topics/proposals/${topicId}/versions`)).data),
  compare: async (groupId: number, topicId: number, from: number, to: number) =>
    asComparison((await api.get<unknown>(
      `/groups/${groupId}/topics/proposals/${topicId}/versions/compare`, { params: { from, to } },
    )).data),
}
