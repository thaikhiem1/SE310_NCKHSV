import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { PostDefenseEditItem } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Callout, Empty, PageTitle, card, dateTime, field, primary, secondary } from '../operations/OperationsUI'

type DraftSubmission = {
  ghiChu: string
  linkTaiLieu: string
  snapshot: string
  file: File | null
}

const emptyDraft: DraftSubmission = { ghiChu: '', linkTaiLieu: '', snapshot: '', file: null }

export default function StudentPostDefenseEditsPage() {
  const [items, setItems] = useState<PostDefenseEditItem[]>([])
  const [drafts, setDrafts] = useState<Record<number, DraftSubmission>>({})
  const [fileInputKey, setFileInputKey] = useState(0)
  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [submittingId, setSubmittingId] = useState(0)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const reload = useCallback(() => {
    setLoading(true)
    setRefreshKey((k) => k + 1)
  }, [])

  useEffect(() => {
    let cancelled = false
    void defenseResultsService
      .studentPostDefenseEdits()
      .then((data) => {
        if (cancelled) return
        setItems(data)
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

  const getDraft = (sessionId: number) => drafts[sessionId] ?? emptyDraft
  const patchDraft = (sessionId: number, patch: Partial<DraftSubmission>) =>
    setDrafts((prev) => ({ ...prev, [sessionId]: { ...getDraft(sessionId), ...patch } }))

  const handleSubmit = async (e: React.FormEvent, item: PostDefenseEditItem) => {
    e.preventDefault()
    const draft = getDraft(item.maLich)
    setError('')
    setNotice('')
    if (!draft.file && !draft.linkTaiLieu.trim()) {
      setError('Vui lòng tải lên tệp bản chỉnh sửa hoặc nhập liên kết tài liệu HTTPS.')
      return
    }
    setSubmittingId(item.maLich)
    try {
      const res = await defenseResultsService.submitPostDefenseEdit(
        item.maLich,
        {
          ghiChu: draft.ghiChu.trim() || null,
          linkTaiLieu: draft.linkTaiLieu.trim() || null,
          snapshot: draft.snapshot.trim() || null,
        },
        draft.file,
      )
      setNotice(`${res.message} (Phiên bản v${res.document.phienBan})`)
      setDrafts((prev) => ({ ...prev, [item.maLich]: emptyDraft }))
      setFileInputKey((k) => k + 1)
      reload()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSubmittingId(0)
    }
  }

  return (
    <div className="space-y-5">
      <PageTitle
        title="Chỉnh sửa sau bảo vệ (SV12)"
        description="Xem yêu cầu chỉnh sửa và hạn chót từ Hội đồng, nộp bản chỉnh sửa (lưu đầy đủ lịch sử phiên bản) và theo dõi xác nhận từ Chủ tịch/Thư ký (UC-38)."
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

      {!loading && items.length === 0 ? (
        <div className={card}>
          <Empty text="Hiện không có đề tài nào của bạn cần chỉnh sửa sau bảo vệ (hoặc kết quả chưa được Khoa công bố)." />
        </div>
      ) : (
        <div className="space-y-5">
          {items.map((item) => {
            const draft = getDraft(item.maLich)
            const deadlineTone = item.ngayXacNhanChinhSua
              ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
              : item.quaHan
                ? 'border-rose-200 bg-rose-50 text-rose-700'
                : item.soNgayConLai !== null && item.soNgayConLai <= 3
                  ? 'border-amber-200 bg-amber-50 text-amber-800'
                  : 'border-sky-200 bg-sky-50 text-sky-800'
            return (
              <section key={item.maLich} className={`${card} space-y-4`}>
                <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 pb-4">
                  <div>
                    <Link to={`/topics/${item.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
                      {topicCode(item.maDeTai)} · {item.tenDeTai}
                    </Link>
                    <p className="mt-1 text-sm text-slate-600">
                      {item.tenHoiDong} · Bảo vệ lần {item.lanBaoVe}
                    </p>
                  </div>
                  <span className={`inline-flex rounded-full border px-3 py-1 text-xs font-semibold ${deadlineTone}`}>
                    {item.ngayXacNhanChinhSua
                      ? `✓ Đã xác nhận hoàn tất (${dateTime(item.ngayXacNhanChinhSua)})`
                      : item.quaHan
                        ? '✕ Đã quá hạn chỉnh sửa'
                        : item.hanChinhSua
                          ? `Hạn chót: ${dateTime(item.hanChinhSua)}${item.soNgayConLai !== null ? ` (còn ${item.soNgayConLai} ngày)` : ''}`
                          : 'Đang chờ nộp chỉnh sửa'}
                  </span>
                </div>

                <div className="rounded-xl border border-amber-200 bg-amber-50/70 p-4 text-sm text-amber-950">
                  <p className="font-bold">Nội dung Hội đồng yêu cầu chỉnh sửa:</p>
                  <p className="mt-1 whitespace-pre-wrap">{item.noiDungCanChinhSua || 'Xem chi tiết trong biên bản bảo vệ bên dưới.'}</p>
                </div>

                {item.bienBanBaoVe.length > 0 && (
                  <div className="space-y-1.5">
                    <p className="text-xs font-semibold uppercase text-slate-500">Biên bản bảo vệ của Hội đồng</p>
                    <div className="flex flex-wrap gap-2">
                      {item.bienBanBaoVe.map((doc) => (
                        <button
                          key={doc.maTaiLieu}
                          type="button"
                          className={secondary}
                          onClick={() => void defenseResultsService.downloadDocument(doc.maTaiLieu).catch((err) => setError(getErrorMessage(err)))}
                        >
                          Biên bản v{doc.phienBan} ({dateTime(doc.ngayNop)})
                        </button>
                      ))}
                    </div>
                  </div>
                )}

                {item.coTheNop ? (
                  <form onSubmit={(e) => void handleSubmit(e, item)} className="space-y-3 rounded-xl border border-slate-200 bg-slate-50/60 p-4">
                    <h3 className="text-sm font-bold text-slate-900">Nộp bản chỉnh sửa sau bảo vệ (tạo phiên bản mới)</h3>
                    <div className="grid gap-3 sm:grid-cols-2">
                      <label className="block text-sm font-medium text-slate-700">
                        Tải tệp bản chỉnh sửa (PDF/DOCX/ZIP, ≤ 25 MB)
                        <input
                          key={`${item.maLich}-${fileInputKey}`}
                          type="file"
                          className={`${field} mt-1`}
                          onChange={(e) => patchDraft(item.maLich, { file: e.target.files?.[0] ?? null })}
                        />
                      </label>
                      <label className="block text-sm font-medium text-slate-700">
                        Hoặc liên kết báo cáo/source (HTTPS)
                        <input
                          type="url"
                          className={`${field} mt-1`}
                          value={draft.linkTaiLieu}
                          onChange={(e) => patchDraft(item.maLich, { linkTaiLieu: e.target.value })}
                          placeholder="https://drive.google.com/... hoặc https://github.com/..."
                        />
                      </label>
                    </div>
                    <div className="grid gap-3 sm:grid-cols-2">
                      <label className="block text-sm font-medium text-slate-700">
                        Mô tả các điểm đã chỉnh sửa
                        <input
                          className={`${field} mt-1`}
                          value={draft.ghiChu}
                          onChange={(e) => patchDraft(item.maLich, { ghiChu: e.target.value })}
                          placeholder="Ví dụ: Đã bổ sung phần thực nghiệm chương 4 và sửa lỗi biểu đồ..."
                        />
                      </label>
                      <label className="block text-sm font-medium text-slate-700">
                        Snapshot / Commit hash (nếu gửi liên kết)
                        <input
                          className={`${field} mt-1`}
                          value={draft.snapshot}
                          onChange={(e) => patchDraft(item.maLich, { snapshot: e.target.value })}
                          placeholder="Ví dụ: commit a1b2c3d hoặc bản ngày 10/12"
                        />
                      </label>
                    </div>
                    <div className="flex justify-end">
                      <button type="submit" className={primary} disabled={submittingId === item.maLich}>
                        {submittingId === item.maLich ? 'Đang nộp...' : 'Nộp bản chỉnh sửa'}
                      </button>
                    </div>
                  </form>
                ) : item.quaHan && !item.ngayXacNhanChinhSua ? (
                  <Callout>
                    Đã quá hạn nộp bản chỉnh sửa sau bảo vệ. Hệ thống sẽ ghi nhận quá hạn và chuyển xử lý không đạt nghiệm thu theo quy định.
                  </Callout>
                ) : null}

                <div className="space-y-2 border-t border-slate-100 pt-3">
                  <h4 className="text-sm font-semibold text-slate-800">Lịch sử các phiên bản đã nộp ({item.banChinhSua.length})</h4>
                  {item.banChinhSua.length === 0 ? (
                    <p className="text-sm text-slate-500">Chưa có bản chỉnh sửa nào được nộp.</p>
                  ) : (
                    <div className="space-y-2">
                      {item.banChinhSua.map((doc) => (
                        <div key={doc.maTaiLieu} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-200 px-3.5 py-2.5 text-sm">
                          <div>
                            <span className="font-semibold text-slate-900">Phiên bản v{doc.phienBan}</span>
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
                            {doc.kieuNguon === 'LienKet' ? 'Mở liên kết' : 'Tải xuống'}
                          </button>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              </section>
            )
          })}
        </div>
      )}
    </div>
  )
}
