import { api } from './api'
import type {
  FacultyBatchApproveResponse,
  FacultyTopicDetail,
  FacultyTopicSummary,
} from '../types/topicApproval'

const unwrap = async <T>(request: Promise<{ data: T }>) => (await request).data

export const topicApprovalService = {
  list: (params?: { roundId?: number; status?: string; search?: string }) =>
    unwrap(
      api.get<FacultyTopicSummary[]>('/faculty/topic-approvals', {
        params: {
          ...(params?.roundId ? { roundId: params.roundId } : {}),
          ...(params?.status && params.status !== 'ALL' ? { status: params.status } : {}),
          ...(params?.search?.trim() ? { search: params.search.trim() } : {}),
        },
      }),
    ),

  detail: (topicId: number) =>
    unwrap(api.get<FacultyTopicDetail>(`/faculty/topic-approvals/${topicId}`)),

  approve: (topicId: number, ghiChu?: string) =>
    unwrap(
      api.post<FacultyTopicDetail>(`/faculty/topic-approvals/${topicId}/approve`, {
        ghiChu: ghiChu || null,
      }),
    ),

  requestRevision: (topicId: number, lyDo: string) =>
    unwrap(
      api.post<FacultyTopicDetail>(`/faculty/topic-approvals/${topicId}/request-revision`, {
        lyDo,
      }),
    ),

  reject: (topicId: number, lyDo: string) =>
    unwrap(
      api.post<FacultyTopicDetail>(`/faculty/topic-approvals/${topicId}/reject`, {
        lyDo,
      }),
    ),

  decide: (topicId: number, ketQua: 'Duyet' | 'YeuCauSua' | 'TuChoi', lyDo?: string) =>
    unwrap(
      api.post<FacultyTopicDetail>(`/faculty/topic-approvals/${topicId}/decision`, {
        ketQua,
        lyDo: lyDo || null,
      }),
    ),

  batchApprove: (maDeTais: number[], ghiChu?: string) =>
    unwrap(
      api.post<FacultyBatchApproveResponse>('/faculty/topic-approvals/batch-approve', {
        maDeTais,
        ghiChu: ghiChu || null,
      }),
    ),
}
