import { api } from './api'
import type {
  DefenseDocument,
  DefenseSessionDetail,
  DefenseSessionItem,
  FinalizeCouncilScorePayload,
  MyCouncilScore,
  PostDefenseEditItem,
  RoundScoreboard,
  ScoreSummaryRow,
  SubmitCouncilScorePayload,
  TopicResultDetail,
} from '../types/defenseResults'

const root = '/defense-results'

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

function triggerDownload(blob: Blob, fallbackName: string, dispositionHeader?: string) {
  const disposition = String(dispositionHeader ?? '')
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1]
  const filename = encoded
    ? decodeURIComponent(encoded)
    : /filename="?([^";]+)"?/i.exec(disposition)?.[1] ?? fallbackName
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = filename
  a.click()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

export const defenseResultsService = {
  lecturerSessions: async (roundId?: number) =>
    (await api.get<DefenseSessionItem[]>(`${root}/sessions`, { params: roundId ? { roundId } : undefined })).data,

  sessionDetail: async (sessionId: number) =>
    (await api.get<DefenseSessionDetail>(`${root}/sessions/${sessionId}`)).data,

  submitCouncilScore: async (sessionId: number, payload: SubmitCouncilScorePayload) =>
    (await api.post<MyCouncilScore>(`${root}/sessions/${sessionId}/scores`, payload)).data,

  finalizeCouncilScores: async (sessionId: number, payload: FinalizeCouncilScorePayload) =>
    (await api.post<ScoreSummaryRow>(`${root}/sessions/${sessionId}/finalize`, payload)).data,

  saveMinutes: async (
    sessionId: number,
    payload: {
      noiDungBienBan?: string | null
      noiDungCanChinhSua?: string | null
      hanChinhSua?: string | null
      linkTaiLieu?: string | null
      snapshot?: string | null
    },
    file?: File | null,
  ) => {
    const form = new FormData()
    form.append('payload', JSON.stringify(payload))
    if (file) form.append('file', file)
    return (
      await api.post<{ document: DefenseDocument | null; message: string }>(
        `${root}/sessions/${sessionId}/minutes`,
        form,
        { headers: { 'Content-Type': 'multipart/form-data' } },
      )
    ).data
  },

  confirmPostDefenseEdit: async (sessionId: number, chapNhan: boolean, nhanXet?: string) =>
    (
      await api.post<{ maLich: number; chapNhan: boolean; ngayXacNhanChinhSua: string | null; message: string }>(
        `${root}/sessions/${sessionId}/confirm-edit`,
        { chapNhan, nhanXet },
      )
    ).data,

  roundScoreboard: async (roundId: number) =>
    (await api.get<RoundScoreboard>(`${root}/rounds/${roundId}/scoreboard`)).data,

  recalculateTopic: async (topicId: number) =>
    (await api.post<ScoreSummaryRow>(`${root}/topics/${topicId}/recalculate`)).data,

  publishResults: async (roundId: number, maDeTais?: number[]) =>
    (
      await api.post<{ maDot: number; soLuongCongBo: number; message: string }>(
        `${root}/rounds/${roundId}/publish`,
        maDeTais ? { maDeTais } : {},
      )
    ).data,

  exportRoundPdf: async (roundId: number) => {
    const res = await getBlob(`${root}/rounds/${roundId}/export-pdf`)
    triggerDownload(res.data, `bang-diem-dot-${roundId}.pdf`, String(res.headers['content-disposition'] ?? ''))
  },

  exportTopicPdf: async (topicId: number) => {
    const res = await getBlob(`${root}/topics/${topicId}/export-pdf`)
    triggerDownload(res.data, `phieu-diem-DT-${String(topicId).padStart(3, '0')}.pdf`, String(res.headers['content-disposition'] ?? ''))
  },

  approveRetake: async (topicId: number, lyDo: string) =>
    (
      await api.post<{ maDeTai: number; trangThaiMoi: string; lanBaoVeTiepTheo: number; message: string }>(
        `${root}/topics/${topicId}/retake`,
        { lyDo },
      )
    ).data,

  studentResults: async () =>
    (await api.get<TopicResultDetail[]>(`${root}/student/results`)).data,

  topicResult: async (topicId: number) =>
    (await api.get<TopicResultDetail>(`${root}/topics/${topicId}/result`)).data,

  studentPostDefenseEdits: async () =>
    (await api.get<PostDefenseEditItem[]>(`${root}/student/post-defense-edits`)).data,

  submitPostDefenseEdit: async (
    sessionId: number,
    payload: { ghiChu?: string | null; linkTaiLieu?: string | null; snapshot?: string | null },
    file?: File | null,
  ) => {
    const form = new FormData()
    form.append('payload', JSON.stringify(payload))
    if (file) form.append('file', file)
    return (
      await api.post<{ document: DefenseDocument; message: string }>(
        `${root}/sessions/${sessionId}/submit-edit`,
        form,
        { headers: { 'Content-Type': 'multipart/form-data' } },
      )
    ).data
  },

  downloadDocument: async (docId: number) => {
    const res = await getBlob(`${root}/documents/${docId}`)
    if (res.data.type.includes('application/json')) {
      const body = JSON.parse(await res.data.text()) as { url: string }
      const parsed = new URL(body.url)
      if (!['http:', 'https:'].includes(parsed.protocol)) throw new Error('Liên kết không hợp lệ.')
      window.open(parsed.href, '_blank', 'noopener,noreferrer')
      return
    }
    triggerDownload(res.data, `tai-lieu-bao-ve-${docId}`, String(res.headers['content-disposition'] ?? ''))
  },
}
