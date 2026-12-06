import { api } from './api'
import type {
  BudgetDecisionPayload,
  BudgetEstimate,
  BudgetExpense,
  CreateExpensePayload,
  DisburseExpensePayload,
  RoundBudgetConfig,
  SaveEstimatePayload,
  TopicBudgetDetail,
  TopicBudgetListItem,
  UpsertRoundBudgetConfigPayload,
} from '../types/budget'

const root = '/budget'

async function downloadPdf(path: string, fallbackName: string) {
  const res = await api.get<Blob>(path, { responseType: 'blob' })
  const disposition = String(res.headers['content-disposition'] ?? '')
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1]
  const filename = encoded
    ? decodeURIComponent(encoded)
    : /filename="?([^";]+)"?/i.exec(disposition)?.[1] ?? fallbackName
  const url = URL.createObjectURL(res.data)
  const a = document.createElement('a')
  a.href = url
  a.download = filename
  a.click()
  setTimeout(() => URL.revokeObjectURL(url), 10000)
}

export const budgetService = {
  getRoundConfig: (roundId: number) =>
    api.get<RoundBudgetConfig>(`${root}/rounds/${roundId}/config`).then((r) => r.data),

  upsertRoundConfig: (roundId: number, payload: UpsertRoundBudgetConfigPayload) =>
    api.put<RoundBudgetConfig>(`${root}/rounds/${roundId}/config`, payload).then((r) => r.data),

  listTopics: (roundId?: number) =>
    api.get<TopicBudgetListItem[]>(`${root}/topics`, { params: roundId ? { roundId } : undefined }).then((r) => r.data),

  topicDetail: (topicId: number) =>
    api.get<TopicBudgetDetail>(`${root}/topics/${topicId}`).then((r) => r.data),

  saveEstimate: (topicId: number, payload: SaveEstimatePayload) =>
    api.post<BudgetEstimate>(`${root}/topics/${topicId}/estimates`, payload).then((r) => r.data),

  supervisorDecideEstimate: (estimateId: number, payload: BudgetDecisionPayload) =>
    api.post<BudgetEstimate>(`${root}/estimates/${estimateId}/supervisor-decide`, payload).then((r) => r.data),

  facultyDecideEstimate: (estimateId: number, payload: BudgetDecisionPayload) =>
    api.post<BudgetEstimate>(`${root}/estimates/${estimateId}/faculty-decide`, payload).then((r) => r.data),

  createExpense: (topicId: number, payload: CreateExpensePayload, file?: File | null) => {
    const form = new FormData()
    form.append('payload', JSON.stringify(payload))
    if (file) form.append('file', file)
    return api
      .post<BudgetExpense>(`${root}/topics/${topicId}/expenses`, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      })
      .then((r) => r.data)
  },

  supervisorDecideExpense: (expenseId: number, payload: BudgetDecisionPayload) =>
    api.post<BudgetExpense>(`${root}/expenses/${expenseId}/supervisor-decide`, payload).then((r) => r.data),

  facultyDecideExpense: (expenseId: number, payload: BudgetDecisionPayload) =>
    api.post<BudgetExpense>(`${root}/expenses/${expenseId}/faculty-decide`, payload).then((r) => r.data),

  disburseExpense: (expenseId: number, payload: DisburseExpensePayload) =>
    api.post<BudgetExpense>(`${root}/expenses/${expenseId}/disburse`, payload).then((r) => r.data),

  exportRoundPdf: (roundId: number) =>
    downloadPdf(`${root}/rounds/${roundId}/export-pdf`, `bao-cao-kinh-phi-dot-${roundId}.pdf`),

  exportTopicPdf: (topicId: number) =>
    downloadPdf(`${root}/topics/${topicId}/export-pdf`, `quyet-toan-kinh-phi-DT-${topicId}.pdf`),

  async openReceipt(docId: number) {
    const res = await api.get<Blob | { url?: string }>(`${root}/receipts/${docId}`, { responseType: 'blob' })
    const data = res.data
    if (data instanceof Blob && data.type.includes('json')) {
      const parsed = JSON.parse(await data.text()) as { url?: string }
      if (parsed.url) window.open(parsed.url, '_blank', 'noopener,noreferrer')
      return
    }
    if (data instanceof Blob) {
      const url = URL.createObjectURL(data)
      window.open(url, '_blank', 'noopener,noreferrer')
      setTimeout(() => URL.revokeObjectURL(url), 15000)
    }
  },
}
