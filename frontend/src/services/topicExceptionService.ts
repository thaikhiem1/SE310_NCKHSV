import { api } from './api'
import type {
  CreateTopicExceptionPayload,
  EligibleExceptionTopic,
  TopicExceptionDetail,
  TopicExceptionItem,
} from '../types/topicException'

const unwrap = async <T>(request: Promise<{ data: T }>) => (await request).data

export const topicExceptionService = {
  myLockedTopics: (roundId?: number) =>
    unwrap(
      api.get<EligibleExceptionTopic[]>('/topic-exception-requests/my-topics', {
        params: roundId ? { roundId } : {},
      }),
    ),

  list: (params?: {
    roundId?: number
    topicId?: number
    kind?: string
    status?: string
    search?: string
  }) =>
    unwrap(
      api.get<TopicExceptionItem[]>('/topic-exception-requests', {
        params: {
          ...(params?.roundId ? { roundId: params.roundId } : {}),
          ...(params?.topicId ? { topicId: params.topicId } : {}),
          ...(params?.kind && params.kind !== 'ALL' ? { kind: params.kind } : {}),
          ...(params?.status && params.status !== 'ALL' ? { status: params.status } : {}),
          ...(params?.search?.trim() ? { search: params.search.trim() } : {}),
        },
      }),
    ),

  detail: (requestId: number) =>
    unwrap(api.get<TopicExceptionDetail>(`/topic-exception-requests/${requestId}`)),

  create: (payload: CreateTopicExceptionPayload) =>
    unwrap(
      api.post<TopicExceptionDetail>(
        `/topics/${payload.maDeTai}/exception-requests`,
        payload,
      ),
    ),

  createWithdrawal: (topicId: number, loaiRut: 'RutDeTai' | 'RutNhom', lyDo: string, maSinhVien?: number) =>
    unwrap(
      api.post<TopicExceptionDetail>(`/topics/${topicId}/withdrawal-requests`, {
        loaiRut,
        lyDo,
        maSinhVien: maSinhVien ?? null,
      }),
    ),

  approve: (requestId: number, ghiChu?: string) =>
    unwrap(
      api.post<TopicExceptionDetail>(`/topic-exception-requests/${requestId}/approve`, {
        ghiChu: ghiChu || null,
      }),
    ),

  reject: (requestId: number, lyDo: string) =>
    unwrap(
      api.post<TopicExceptionDetail>(`/topic-exception-requests/${requestId}/reject`, {
        lyDo,
      }),
    ),
}
