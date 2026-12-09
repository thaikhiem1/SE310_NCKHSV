import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { appealService } from '../../services/appealService'
import type { AppealDetail, AppealItem } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Empty, Metric, PageTitle, card, dateTime, field, primary, secondary } from '../operations/OperationsUI'
import { appealResultLabel, appealStatusLabel, appealStatusTone, formatScore, scoreSourceLabel } from './defenseResultHelpers'

export default function LecturerAppealResponsePage() {
  const [appeals, setAppeals] = useState<AppealItem[]>([])
  const [selectedId, setSelectedId] = useState(0)
  const [detail, setDetail] = useState<AppealDetail | null>(null)
  const [responseText, setResponseText] = useState('')
  const [suggestedScore, setSuggestedScore] = useState('')

  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const reloadAll = useCallback(() => {
    setLoading(true)
    setRefreshKey((k) => k + 1)
  }, [])

  useEffect(() => {
    let cancelled = false
    void appealService
      .list()
      .then((data) => {
        if (cancelled) return
        setAppeals(data)
        setSelectedId((prev) => (data.some((a) => a.maPhucKhao === prev) ? prev : data[0]?.maPhucKhao ?? 0))
        if (data.length === 0) setDetail(null)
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

  useEffect(() => {
    let cancelled = false
    if (!selectedId) return () => { cancelled = true }
    void appealService
      .detail(selectedId)
      .then((d) => {
        if (cancelled) return
        setDetail(d)
        setResponseText(d.phucKhao.phanHoi ?? '')
        setSuggestedScore('')
      })
      .catch((err) => {
        if (!cancelled) setError(getErrorMessage(err))
      })
    return () => {
      cancelled = true
    }
  }, [selectedId, refreshKey])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!detail) return
    setError('')
    setNotice('')
    if (responseText.trim().length < 5) {
      setError('Vui lòng nhập nội dung phản hồi phúc khảo tối thiểu 5 ký tự.')
      return
    }
    let parsedSuggested: number | null = null
    if (suggestedScore.trim() !== '') {
      parsedSuggested = Number(suggestedScore)
      if (Number.isNaN(parsedSuggested) || parsedSuggested < 0 || parsedSuggested > 10) {
        setError('Điểm đề xuất phải trong khoảng 0–10.')
        return
      }
      if (Math.round(parsedSuggested * 100) !== Math.round(parsedSuggested * 10000) / 100) {
        setError('Điểm đề xuất chỉ được tối đa 2 chữ số thập phân.')
        return
      }
    }
    setSaving(true)
    try {
      await appealService.respond(detail.phucKhao.maPhucKhao, responseText.trim(), parsedSuggested)
      setNotice('Đã gửi phản hồi phúc khảo cho Khoa xem xét quyết định.')
      reloadAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="space-y-5">
      <PageTitle
        title="Giảng viên · Phản hồi phúc khảo (GV13)"
        description="Xem yêu cầu phúc khảo do Khoa chuyển đến, kiểm tra minh chứng của sinh viên và gửi ý kiến phản hồi cho Khoa (UC-40)."
        busy={loading}
        onRefresh={reloadAll}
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
        <Metric label="Được chuyển đến tôi" value={appeals.length} />
        <Metric label="Chờ tôi phản hồi" value={appeals.filter((a) => a.trangThai === 'DangXemXet').length} />
        <Metric label="Đã phản hồi / hoàn tất" value={appeals.filter((a) => a.trangThai === 'DaPhanHoi' || a.trangThai === 'DaXuLy').length} />
      </div>

      <div className="grid gap-5 lg:grid-cols-[350px_1fr]">
        <section className={`${card} space-y-2.5`}>
          <h2 className="text-base font-bold text-slate-900">Yêu cầu cần phản hồi</h2>
          {appeals.length === 0 ? (
            <Empty text="Hiện không có yêu cầu phúc khảo nào được Khoa chuyển đến bạn." />
          ) : (
            <div className="space-y-2.5">
              {appeals.map((a) => (
                <button
                  key={a.maPhucKhao}
                  type="button"
                  onClick={() => {
                    setSelectedId(a.maPhucKhao)
                    setNotice('')
                  }}
                  className={`w-full rounded-xl border p-3.5 text-left transition ${
                    a.maPhucKhao === selectedId ? 'border-blue-600 bg-blue-50/70' : 'border-slate-200 bg-white hover:bg-slate-50'
                  }`}
                >
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-xs font-bold text-blue-700">
                      PK-{a.maPhucKhao} · {topicCode(a.maDeTai)}
                    </span>
                    <span className={`inline-flex rounded-full border px-2 py-0.5 text-[11px] font-semibold ${appealStatusTone(a.trangThai)}`}>
                      {appealStatusLabel(a.trangThai)}
                    </span>
                  </div>
                  <p className="mt-1 line-clamp-2 text-sm font-semibold text-slate-900">{a.tenDeTai}</p>
                  <p className="mt-1 text-xs text-slate-500">Điểm đang phúc khảo: {formatScore(a.diemCu)}</p>
                </button>
              ))}
            </div>
          )}
        </section>

        <section className={`${card} space-y-4`}>
          {!detail ? (
            <Empty text="Chọn một yêu cầu phúc khảo bên trái để xem chi tiết và gửi phản hồi." />
          ) : (
            <>
              <div className="border-b border-slate-100 pb-4">
                <Link to={`/topics/${detail.phucKhao.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
                  PK-{detail.phucKhao.maPhucKhao} · {topicCode(detail.phucKhao.maDeTai)} · {detail.phucKhao.tenDeTai}
                </Link>
                <p className="mt-1 text-sm text-slate-600">
                  Sinh viên: {detail.phucKhao.tenNguoiGui} ({detail.phucKhao.maSoNguoiGui}) · Đối tượng:{' '}
                  <b>{scoreSourceLabel(detail.phucKhao.loaiDiemPhucKhao)}</b> · Điểm cũ: <b>{formatScore(detail.phucKhao.diemCu)}</b>
                </p>
              </div>

              <div className="rounded-xl bg-slate-50 p-4 text-sm">
                <p className="text-xs font-semibold uppercase text-slate-500">Nội dung khiếu nại &amp; minh chứng</p>
                <p className="mt-1 whitespace-pre-wrap text-slate-800">{detail.phucKhao.lyDo}</p>
                {detail.phucKhao.minhChung && (
                  <button
                    type="button"
                    className={`${secondary} mt-3`}
                    onClick={() =>
                      void appealService.downloadEvidence(detail.phucKhao.maPhucKhao).catch((err) => setError(getErrorMessage(err)))
                    }
                  >
                    {detail.phucKhao.minhChungLaTep ? 'Tải tệp minh chứng' : 'Mở liên kết minh chứng'}
                  </button>
                )}
              </div>

              {detail.phucKhao.trangThai === 'DaXuLy' ? (
                <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-900">
                  <p className="font-bold">
                    Khoa đã chốt kết quả: {appealResultLabel(detail.phucKhao.ketQua)} ({dateTime(detail.phucKhao.ngayXuLy)})
                  </p>
                  <p className="mt-1 whitespace-pre-wrap">{detail.phucKhao.phanHoi}</p>
                </div>
              ) : (
                <form onSubmit={(e) => void handleSubmit(e)} className="space-y-3">
                  <label className="block text-sm font-medium text-slate-700">
                    Ý kiến phản hồi gửi Khoa *
                    <textarea
                      rows={4}
                      className={`${field} mt-1`}
                      value={responseText}
                      onChange={(e) => setResponseText(e.target.value)}
                      placeholder="Giải trình căn cứ chấm điểm hoặc đề xuất điều chỉnh sau khi kiểm tra lại minh chứng..."
                    />
                  </label>
                  <label className="block max-w-xs text-sm font-medium text-slate-700">
                    Điểm đề xuất sau rà soát (tùy chọn, 0–10)
                    <input
                      type="number"
                      step="0.25"
                      min="0"
                      max="10"
                      className={`${field} mt-1 tabular-nums`}
                      value={suggestedScore}
                      onChange={(e) => setSuggestedScore(e.target.value)}
                      placeholder="Để trống nếu đề xuất giữ nguyên"
                    />
                  </label>
                  <div className="flex justify-end">
                    <button type="submit" className={primary} disabled={saving}>
                      {saving ? 'Đang gửi...' : 'Gửi phản hồi cho Khoa'}
                    </button>
                  </div>
                </form>
              )}
            </>
          )}
        </section>
      </div>
    </div>
  )
}
