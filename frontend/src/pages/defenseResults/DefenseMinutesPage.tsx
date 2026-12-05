import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { DefenseSessionDetail, DefenseSessionItem } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Callout, Empty, PageTitle, badge, card, dateTime, field, localInputValue, primary, secondary, toIso } from '../operations/OperationsUI'
import { conclusionLabel, conclusionTone, councilRoleLabel } from './defenseResultHelpers'

export default function DefenseMinutesPage() {
  const [sessions, setSessions] = useState<DefenseSessionItem[]>([])
  const [selectedId, setSelectedId] = useState(0)
  const [detail, setDetail] = useState<DefenseSessionDetail | null>(null)

  const [minutesText, setMinutesText] = useState('')
  const [minutesLink, setMinutesLink] = useState('')
  const [minutesFile, setMinutesFile] = useState<File | null>(null)
  const [fileInputKey, setFileInputKey] = useState(0)
  const [editContent, setEditContent] = useState('')
  const [editDeadline, setEditDeadline] = useState('')
  const [reviewComment, setReviewComment] = useState('')

  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [confirming, setConfirming] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const reloadAll = useCallback(() => {
    setLoading(true)
    setRefreshKey((k) => k + 1)
  }, [])

  useEffect(() => {
    let cancelled = false
    void defenseResultsService
      .lecturerSessions()
      .then((list) => {
        if (cancelled) return
        setSessions(list)
        setSelectedId((prev) => (list.some((s) => s.maLich === prev) ? prev : list[0]?.maLich ?? 0))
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
    void defenseResultsService
      .sessionDetail(selectedId)
      .then((data) => {
        if (cancelled) return
        setDetail(data)
        setEditContent(data.phien.noiDungCanChinhSua ?? '')
        setEditDeadline(localInputValue(data.phien.hanChinhSua ?? undefined))
        setMinutesText('')
        setMinutesLink('')
        setMinutesFile(null)
        setFileInputKey((k) => k + 1)
        setReviewComment('')
      })
      .catch((err) => {
        if (!cancelled) setError(getErrorMessage(err))
      })
    return () => {
      cancelled = true
    }
  }, [selectedId, refreshKey])

  const canManage = detail?.phien.vaiTroCuaToi === 'ThuKy' || detail?.phien.vaiTroCuaToi === 'ChuTich'

  const handleSaveMinutes = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!detail) return
    setError('')
    setNotice('')
    setSaving(true)
    try {
      const res = await defenseResultsService.saveMinutes(
        detail.phien.maLich,
        {
          noiDungBienBan: minutesText.trim() || null,
          linkTaiLieu: minutesLink.trim() || null,
          noiDungCanChinhSua: editContent.trim() || null,
          hanChinhSua: editDeadline ? toIso(editDeadline) : null,
        },
        minutesFile,
      )
      setNotice(res.message)
      reloadAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  const handleConfirmEdit = async (accept: boolean) => {
    if (!detail) return
    setError('')
    setNotice('')
    if (!accept && reviewComment.trim().length < 5) {
      setError('Khi yêu cầu sinh viên sửa lại, bắt buộc nhập lý do tối thiểu 5 ký tự.')
      return
    }
    setConfirming(true)
    try {
      const res = await defenseResultsService.confirmPostDefenseEdit(detail.phien.maLich, accept, reviewComment.trim())
      setNotice(res.message)
      reloadAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setConfirming(false)
    }
  }

  return (
    <div className="space-y-5">
      <PageTitle
        title="Hội đồng · Biên bản & xác nhận chỉnh sửa sau BV (GV12)"
        description="Thư ký / Chủ tịch ghi hoặc tải biên bản bảo vệ, cập nhật yêu cầu chỉnh sửa và xác nhận bản chỉnh sửa nhóm sinh viên nộp lại (UC-38)."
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

      <div className="grid gap-5 lg:grid-cols-[340px_1fr]">
        <section className={`${card} space-y-2.5`}>
          <h2 className="text-base font-bold text-slate-900">Phiên bảo vệ</h2>
          {sessions.length === 0 ? (
            <Empty text="Bạn chưa có phiên bảo vệ nào." />
          ) : (
            <div className="space-y-2.5 max-h-[620px] overflow-y-auto pr-1">
              {sessions.map((s) => (
                <button
                  key={s.maLich}
                  type="button"
                  onClick={() => {
                    setSelectedId(s.maLich)
                    setNotice('')
                  }}
                  className={`w-full rounded-xl border p-3.5 text-left transition ${
                    s.maLich === selectedId ? 'border-blue-600 bg-blue-50/70' : 'border-slate-200 bg-white hover:bg-slate-50'
                  }`}
                >
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-xs font-bold text-blue-700">
                      {topicCode(s.maDeTai)} · Lần {s.lanBaoVe}
                    </span>
                    <span className={badge}>{councilRoleLabel(s.vaiTroCuaToi)}</span>
                  </div>
                  <p className="mt-1 line-clamp-2 text-sm font-semibold text-slate-900">{s.tenDeTai}</p>
                  <p className="mt-1 text-xs text-slate-500">
                    Kết luận: {conclusionLabel(s.ketLuan)}
                    {s.ngayXacNhanChinhSua ? ' · ✓ Đã xác nhận sửa' : ''}
                  </p>
                </button>
              ))}
            </div>
          )}
        </section>

        <section className="space-y-5">
          {!detail ? (
            <div className={card}>
              <Empty text="Chọn một phiên bảo vệ để ghi biên bản hoặc xác nhận bản chỉnh sửa." />
            </div>
          ) : (
            <>
              <div className={`${card} space-y-4`}>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <Link to={`/topics/${detail.phien.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
                      {topicCode(detail.phien.maDeTai)} · {detail.phien.tenDeTai}
                    </Link>
                    <p className="mt-1 text-sm text-slate-600">
                      {detail.phien.tenHoiDong} · Phòng {detail.phien.phongBaoVe} · {dateTime(detail.phien.thoiGianBatDau)}
                    </p>
                  </div>
                  <span className={`inline-flex rounded-full border px-3 py-1 text-xs font-semibold ${conclusionTone(detail.phien.ketLuan)}`}>
                    {conclusionLabel(detail.phien.ketLuan)}
                  </span>
                </div>

                {!canManage && (
                  <Callout>
                    Bạn giữ vai trò <b>Ủy viên</b>. Chỉ <b>Thư ký</b> hoặc <b>Chủ tịch</b> Hội đồng được ghi biên bản và xác nhận chỉnh sửa sau bảo vệ.
                  </Callout>
                )}

                {canManage && (
                  <form onSubmit={(e) => void handleSaveMinutes(e)} className="space-y-3 border-t border-slate-100 pt-4">
                    <h3 className="text-base font-bold text-slate-900">1. Biên bản bảo vệ &amp; yêu cầu chỉnh sửa</h3>
                    <label className="block text-sm font-medium text-slate-700">
                      Ghi biên bản bảo vệ (nội dung văn bản — hoặc tải tệp/gắn liên kết bên dưới)
                      <textarea
                        rows={3}
                        className={`${field} mt-1`}
                        value={minutesText}
                        onChange={(e) => setMinutesText(e.target.value)}
                        placeholder="Ghi nhận câu hỏi phản biện, trả lời của nhóm, nhận xét chung của Hội đồng..."
                      />
                    </label>
                    <div className="grid gap-3 sm:grid-cols-2">
                      <label className="block text-sm font-medium text-slate-700">
                        Tải tệp biên bản (PDF/DOCX, ≤ 25 MB)
                        <input
                          key={fileInputKey}
                          type="file"
                          className={`${field} mt-1`}
                          onChange={(e) => setMinutesFile(e.target.files?.[0] ?? null)}
                        />
                      </label>
                      <label className="block text-sm font-medium text-slate-700">
                        Hoặc liên kết biên bản (HTTPS)
                        <input
                          type="url"
                          className={`${field} mt-1`}
                          value={minutesLink}
                          onChange={(e) => setMinutesLink(e.target.value)}
                          placeholder="https://drive.google.com/..."
                        />
                      </label>
                    </div>
                    <div className="grid gap-3 sm:grid-cols-[1fr_240px]">
                      <label className="block text-sm font-medium text-slate-700">
                        Nội dung yêu cầu chỉnh sửa sau bảo vệ
                        <textarea
                          rows={2}
                          disabled={Boolean(detail.phien.ngayXacNhanChinhSua)}
                          className={`${field} mt-1`}
                          value={editContent}
                          onChange={(e) => setEditContent(e.target.value)}
                          placeholder="Ghi rõ các điểm cần chỉnh sửa nếu kết luận Đạt có chỉnh sửa..."
                        />
                      </label>
                      <label className="block text-sm font-medium text-slate-700">
                        Hạn chỉnh sửa
                        <input
                          type="datetime-local"
                          disabled={Boolean(detail.phien.ngayXacNhanChinhSua)}
                          className={`${field} mt-1`}
                          value={editDeadline}
                          onChange={(e) => setEditDeadline(e.target.value)}
                        />
                      </label>
                    </div>
                    <div className="flex justify-end">
                      <button type="submit" className={primary} disabled={saving}>
                        {saving ? 'Đang lưu...' : 'Lưu biên bản & yêu cầu sửa'}
                      </button>
                    </div>
                  </form>
                )}

                <div className="space-y-2 border-t border-slate-100 pt-4">
                  <h4 className="text-sm font-semibold text-slate-800">Phiên bản biên bản đã lưu ({detail.bienBanBaoVe.length})</h4>
                  {detail.bienBanBaoVe.length === 0 ? (
                    <p className="text-sm text-slate-500">Chưa có biên bản bảo vệ nào.</p>
                  ) : (
                    <div className="space-y-2">
                      {detail.bienBanBaoVe.map((doc) => (
                        <div key={doc.maTaiLieu} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-200 px-3.5 py-2.5 text-sm">
                          <div>
                            <span className="font-semibold text-slate-900">Biên bản v{doc.phienBan}</span>
                            <span className="ml-2 text-xs text-slate-500">
                              {doc.nguoiNop} · {dateTime(doc.ngayNop)}
                            </span>
                            {doc.ghiChu && <p className="text-xs text-slate-600">{doc.ghiChu}</p>}
                          </div>
                          <button
                            type="button"
                            className={secondary}
                            onClick={() => void defenseResultsService.downloadDocument(doc.maTaiLieu).catch((err) => setError(getErrorMessage(err)))}
                          >
                            {doc.kieuNguon === 'LienKet' ? 'Mở liên kết' : 'Tải biên bản'}
                          </button>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              </div>

              {/* Phần 2: Xác nhận bản chỉnh sửa sau bảo vệ */}
              <div className={`${card} space-y-4`}>
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <h3 className="text-base font-bold text-slate-900">2. Bản chỉnh sửa sau bảo vệ từ nhóm sinh viên</h3>
                  {detail.phien.ngayXacNhanChinhSua ? (
                    <span className="inline-flex rounded-full border border-emerald-200 bg-emerald-50 px-3 py-1 text-xs font-semibold text-emerald-800">
                      ✓ Đã xác nhận hoàn tất ({dateTime(detail.phien.ngayXacNhanChinhSua)} · {detail.phien.nguoiXacNhanChinhSua})
                    </span>
                  ) : detail.phien.hanChinhSua ? (
                    <span className="inline-flex rounded-full border border-amber-200 bg-amber-50 px-3 py-1 text-xs font-semibold text-amber-800">
                      Hạn nộp: {dateTime(detail.phien.hanChinhSua)}
                    </span>
                  ) : null}
                </div>

                {detail.banChinhSua.length === 0 ? (
                  <Empty text="Nhóm sinh viên chưa nộp bản chỉnh sửa sau bảo vệ nào." />
                ) : (
                  <div className="space-y-2">
                    {detail.banChinhSua.map((doc) => (
                      <div key={doc.maTaiLieu} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-200 px-3.5 py-2.5 text-sm">
                        <div>
                          <span className="font-semibold text-slate-900">Bản chỉnh sửa v{doc.phienBan}</span>
                          <span className="ml-2 inline-flex rounded-full bg-slate-100 px-2 py-0.5 text-xs text-slate-700">{doc.trangThai}</span>
                          <p className="text-xs text-slate-500">
                            {doc.nguoiNop} · {dateTime(doc.ngayNop)} {doc.ghiChu ? `· ${doc.ghiChu}` : ''}
                          </p>
                        </div>
                        <button
                          type="button"
                          className={secondary}
                          onClick={() => void defenseResultsService.downloadDocument(doc.maTaiLieu).catch((err) => setError(getErrorMessage(err)))}
                        >
                          {doc.kieuNguon === 'LienKet' ? 'Mở liên kết' : 'Tải bản sửa'}
                        </button>
                      </div>
                    ))}
                  </div>
                )}

                {canManage && !detail.phien.ngayXacNhanChinhSua && detail.banChinhSua.length > 0 && (
                  <div className="space-y-3 border-t border-slate-100 pt-4">
                    <label className="block text-sm font-medium text-slate-700">
                      Nhận xét xác nhận / lý do trả về sửa lại
                      <textarea
                        rows={2}
                        className={`${field} mt-1`}
                        value={reviewComment}
                        onChange={(e) => setReviewComment(e.target.value)}
                        placeholder="Nhập nhận xét (bắt buộc nếu yêu cầu nhóm chỉnh sửa thêm)..."
                      />
                    </label>
                    <div className="flex flex-wrap justify-end gap-2">
                      <button
                        type="button"
                        className="rounded-xl border border-rose-300 bg-white px-4 py-2.5 text-sm font-semibold text-rose-700 hover:bg-rose-50 disabled:opacity-50"
                        disabled={confirming}
                        onClick={() => void handleConfirmEdit(false)}
                      >
                        Yêu cầu sửa lại
                      </button>
                      <button
                        type="button"
                        className="rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                        disabled={confirming}
                        onClick={() => void handleConfirmEdit(true)}
                      >
                        {confirming ? 'Đang xử lý...' : 'Xác nhận hoàn tất chỉnh sửa'}
                      </button>
                    </div>
                  </div>
                )}
              </div>
            </>
          )}
        </section>
      </div>
    </div>
  )
}
