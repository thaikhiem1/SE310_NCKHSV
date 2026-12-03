import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { appealService } from '../../services/appealService'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { AppealItem, TopicResultDetail } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, card, dateTime, field, primary, secondary } from '../operations/OperationsUI'
import { appealResultLabel, appealStatusLabel, appealStatusTone, councilRoleLabel, formatScore, scoreSourceLabel } from './defenseResultHelpers'

export default function StudentAppealsPage() {
  const [results, setResults] = useState<TopicResultDetail[]>([])
  const [appeals, setAppeals] = useState<AppealItem[]>([])

  const [selectedTopicId, setSelectedTopicId] = useState(0)
  const [targetChoice, setTargetChoice] = useState('')
  const [reason, setReason] = useState('')
  const [evidenceLink, setEvidenceLink] = useState('')
  const [evidenceFile, setEvidenceFile] = useState<File | null>(null)
  const [fileInputKey, setFileInputKey] = useState(0)

  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const reload = useCallback(() => {
    setLoading(true)
    setRefreshKey((k) => k + 1)
  }, [])

  useEffect(() => {
    let cancelled = false
    void Promise.all([defenseResultsService.studentResults(), appealService.list()])
      .then(([resList, appList]) => {
        if (cancelled) return
        setResults(resList)
        setAppeals(appList)
        const eligible = resList.find((r) => r.coTheGuiPhucKhao) ?? resList[0]
        setSelectedTopicId((prev) => (resList.some((r) => r.maDeTai === prev) ? prev : eligible?.maDeTai ?? 0))
        setError('')
      })
      .catch((err) => {
        if (!cancelled) setError(getErrorMessage(err))
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [refreshKey])

  const selectedTopic = useMemo(
    () => results.find((r) => r.maDeTai === selectedTopicId) ?? null,
    [results, selectedTopicId],
  )

  const validTargetChoices = useMemo(() => {
    if (!selectedTopic) return [] as string[]
    const list: string[] = []
    if (selectedTopic.ketQuaHienTai?.maTongHop) list.push(`summary:${selectedTopic.ketQuaHienTai.maTongHop}`)
    for (const s of selectedTopic.nguonDiem) list.push(`score:${s.maDiem}`)
    return list
  }, [selectedTopic])

  const effectiveTargetChoice = validTargetChoices.includes(targetChoice)
    ? targetChoice
    : validTargetChoices[0] ?? ''

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!selectedTopic) return
    setError('')
    setNotice('')

    if (reason.trim().length < 10) {
      setError('Vui lòng nhập lý do phúc khảo rõ ràng (tối thiểu 10 ký tự).')
      return
    }
    if (!evidenceFile && !evidenceLink.trim()) {
      setError('Vui lòng đính kèm tệp minh chứng hoặc liên kết minh chứng HTTPS.')
      return
    }
    if (!effectiveTargetChoice) {
      setError('Vui lòng chọn điểm cần phúc khảo.')
      return
    }

    const isScore = effectiveTargetChoice.startsWith('score:')
    const idNum = Number(effectiveTargetChoice.split(':')[1])

    setSubmitting(true)
    try {
      const created = await appealService.submit(
        {
          maDeTai: selectedTopic.maDeTai,
          maDiem: isScore ? idNum : null,
          maTongHop: isScore ? selectedTopic.ketQuaHienTai?.maTongHop ?? null : idNum,
          lyDo: reason.trim(),
          minhChungLink: evidenceLink.trim() || null,
        },
        evidenceFile,
      )
      setNotice(`Đã gửi yêu cầu phúc khảo PK-${created.maPhucKhao} đến Khoa thành công!`)
      setReason('')
      setEvidenceLink('')
      setEvidenceFile(null)
      setFileInputKey((k) => k + 1)
      reload()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="space-y-5">
      <PageTitle
        title="Gửi phúc khảo điểm (SV13)"
        description="Gửi yêu cầu phúc khảo / khiếu nại điểm trong thời hạn quy định kèm lý do và minh chứng, theo dõi tiến trình xử lý từ Khoa và giảng viên (UC-40)."
        busy={loading}
        onRefresh={reload}
      />

      {error && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700" role="alert">
          {error}
        </div>
      )}
      {notice && (
        <div className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
          {notice}
        </div>
      )}

      <div className="grid gap-3 sm:grid-cols-3">
        <Metric label="Tổng yêu cầu đã gửi" value={appeals.length} />
        <Metric label="Đang chờ xử lý" value={appeals.filter((a) => a.trangThai !== 'DaXuLy').length} />
        <Metric label="Đã có kết quả" value={appeals.filter((a) => a.trangThai === 'DaXuLy').length} />
      </div>

      {/* Form gửi phúc khảo */}
      <section className={`${card} space-y-4`}>
        <h2 className="text-base font-bold text-slate-900">Tạo yêu cầu phúc khảo mới</h2>

        {results.length === 0 ? (
          <Empty text="Bạn chưa có đề tài nào để gửi phúc khảo." />
        ) : (
          <>
            <div className="grid gap-3 sm:grid-cols-2">
              <label className="block text-sm font-medium text-slate-700">
                Chọn đề tài
                <select
                  className={`${field} mt-1`}
                  value={selectedTopicId}
                  onChange={(e) => setSelectedTopicId(Number(e.target.value))}
                >
                  {results.map((r) => (
                    <option key={r.maDeTai} value={r.maDeTai}>
                      {topicCode(r.maDeTai)} · {r.tenDeTai}
                    </option>
                  ))}
                </select>
              </label>

              {selectedTopic && (
                <div className="rounded-xl bg-slate-50 px-4 py-2.5 text-sm">
                  <p className="text-xs text-slate-500">Hạn gửi phúc khảo của đợt</p>
                  <p className="font-semibold text-slate-900">{dateTime(selectedTopic.hanPhucKhao)}</p>
                  <p className="text-xs text-slate-500">
                    {selectedTopic.daCongBo
                      ? `Điểm tổng hiện tại: ${formatScore(selectedTopic.ketQuaHienTai?.diemTong)} (${selectedTopic.ketQuaHienTai?.xepLoai ?? '—'})`
                      : 'Chưa công bố điểm'}
                  </p>
                </div>
              )}
            </div>

            {selectedTopic && !selectedTopic.coTheGuiPhucKhao ? (
              <Callout>
                {!selectedTopic.daCongBo
                  ? 'Chỉ có thể gửi phúc khảo sau khi Khoa công bố kết quả chính thức.'
                  : 'Đề tài hiện không thể gửi thêm phúc khảo (đã hết hạn phúc khảo hoặc đang có yêu cầu phúc khảo chờ xử lý).'}
              </Callout>
            ) : selectedTopic ? (
              <form onSubmit={(e) => void handleSubmit(e)} className="space-y-3">
                <label className="block text-sm font-medium text-slate-700">
                  Chọn đối tượng điểm cần phúc khảo *
                  <select
                    className={`${field} mt-1`}
                    value={effectiveTargetChoice}
                    onChange={(e) => setTargetChoice(e.target.value)}
                  >
                    {selectedTopic.ketQuaHienTai?.maTongHop && (
                      <option value={`summary:${selectedTopic.ketQuaHienTai.maTongHop}`}>
                        Bảng điểm tổng hợp (Điểm tổng: {formatScore(selectedTopic.ketQuaHienTai.diemTong)})
                      </option>
                    )}
                    {selectedTopic.nguonDiem.map((s) => (
                      <option key={s.maDiem} value={`score:${s.maDiem}`}>
                        {scoreSourceLabel(s.loaiDiem)}
                        {s.vaiTroHoiDong ? ` (${councilRoleLabel(s.vaiTroHoiDong)})` : ''} — {s.tenNguoiCham}: {formatScore(s.diemSo)}
                      </option>
                    ))}
                  </select>
                </label>

                <label className="block text-sm font-medium text-slate-700">
                  Lý do phúc khảo / khiếu nại điểm *
                  <textarea
                    rows={3}
                    className={`${field} mt-1`}
                    value={reason}
                    onChange={(e) => setReason(e.target.value)}
                    placeholder="Trình bày cụ thể tiêu chí/phần nội dung đề nghị xem xét lại (tối thiểu 10 ký tự)..."
                  />
                </label>

                <div className="grid gap-3 sm:grid-cols-2">
                  <label className="block text-sm font-medium text-slate-700">
                    Đính kèm tệp minh chứng (PDF/DOCX/PNG/JPG/ZIP, ≤ 25 MB)
                    <input
                      key={fileInputKey}
                      type="file"
                      className={`${field} mt-1`}
                      onChange={(e) => setEvidenceFile(e.target.files?.[0] ?? null)}
                    />
                  </label>
                  <label className="block text-sm font-medium text-slate-700">
                    Hoặc liên kết minh chứng (HTTPS)
                    <input
                      type="url"
                      className={`${field} mt-1`}
                      value={evidenceLink}
                      onChange={(e) => setEvidenceLink(e.target.value)}
                      placeholder="https://drive.google.com/..."
                    />
                  </label>
                </div>

                <div className="flex justify-end">
                  <button type="submit" className={primary} disabled={submitting}>
                    {submitting ? 'Đang gửi...' : 'Gửi yêu cầu phúc khảo'}
                  </button>
                </div>
              </form>
            ) : null}
          </>
        )}
      </section>

      {/* Danh sách yêu cầu phúc khảo đã gửi */}
      <section className={`${card} space-y-3`}>
        <h2 className="text-base font-bold text-slate-900">Lịch sử phúc khảo của nhóm</h2>
        {appeals.length === 0 ? (
          <Empty text="Bạn chưa gửi yêu cầu phúc khảo nào." />
        ) : (
          <div className="space-y-3">
            {appeals.map((a) => (
              <article key={a.maPhucKhao} className="rounded-xl border border-slate-200 p-4 space-y-2">
                <div className="flex flex-wrap items-start justify-between gap-2">
                  <div>
                    <Link to={`/topics/${a.maDeTai}`} className="font-semibold text-blue-700 hover:underline">
                      PK-{a.maPhucKhao} · {topicCode(a.maDeTai)} · {a.tenDeTai}
                    </Link>
                    <p className="mt-0.5 text-xs text-slate-500">
                      Đối tượng: <b>{scoreSourceLabel(a.loaiDiemPhucKhao)}</b> · Gửi lúc: {dateTime(a.ngayGui)}
                    </p>
                  </div>
                  <span className={`inline-flex rounded-full border px-2.5 py-0.5 text-xs font-semibold ${appealStatusTone(a.trangThai)}`}>
                    {appealStatusLabel(a.trangThai)}
                  </span>
                </div>

                <p className="text-sm text-slate-700 whitespace-pre-wrap">{a.lyDo}</p>

                <div className="flex flex-wrap items-center justify-between gap-2 pt-1 text-xs text-slate-600">
                  <div className="flex flex-wrap gap-4 tabular-nums">
                    <span>Điểm cũ: <b>{formatScore(a.diemCu)}</b></span>
                    {a.ketQua && (
                      <span>
                        Kết quả: <b>{appealResultLabel(a.ketQua)}</b>
                        {a.diemMoi !== null ? ` → Điểm mới: ${formatScore(a.diemMoi)}` : ''}
                      </span>
                    )}
                    {a.ngayXuLy && <span>Xử lý lúc: {dateTime(a.ngayXuLy)}</span>}
                  </div>
                  {a.minhChung && (
                    <button
                      type="button"
                      className={secondary}
                      onClick={() => void appealService.downloadEvidence(a.maPhucKhao).catch((err) => setError(getErrorMessage(err)))}
                    >
                      Xem minh chứng
                    </button>
                  )}
                </div>

                {a.phanHoi && (
                  <div className="rounded-lg bg-slate-50 p-3 text-xs text-slate-700 whitespace-pre-wrap">
                    <b>Phản hồi / Kết luận:</b> {a.phanHoi}
                  </div>
                )}
              </article>
            ))}
          </div>
        )}
      </section>
    </div>
  )
}
