import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { appealService } from '../../services/appealService'
import type { AppealDetail, AppealItem } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Empty, Metric, PageTitle, RoundFilter, card, dateTime, field, primary, secondary, useRounds } from '../operations/OperationsUI'
import { appealResultLabel, appealStatusLabel, appealStatusTone, formatScore, scoreSourceLabel } from './defenseResultHelpers'

export default function FacultyAppealsPage() {
  const { rounds, roundId, setRoundId, loadingRounds, roundError, reloadRounds } = useRounds()
  const [statusFilter, setStatusFilter] = useState('')
  const [appeals, setAppeals] = useState<AppealItem[]>([])
  const [selectedId, setSelectedId] = useState(0)
  const [detail, setDetail] = useState<AppealDetail | null>(null)

  const [assigneeId, setAssigneeId] = useState(0)
  const [assignNote, setAssignNote] = useState('')
  const [decision, setDecision] = useState<'GiuNguyen' | 'DieuChinh'>('GiuNguyen')
  const [newScore, setNewScore] = useState('')
  const [decisionReason, setDecisionReason] = useState('')

  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const reloadAll = useCallback(() => {
    setRefreshKey((k) => k + 1)
  }, [])

  useEffect(() => {
    let cancelled = false
    void Promise.resolve()
      .then(() => {
        if (!cancelled) setLoading(true)
        return appealService.list({
          roundId: roundId || undefined,
          status: statusFilter || undefined,
        })
      })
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
  }, [roundId, statusFilter, refreshKey])

  useEffect(() => {
    let cancelled = false
    if (!selectedId) return () => { cancelled = true }
    void appealService
      .detail(selectedId)
      .then((d) => {
        if (cancelled) return
        setDetail(d)
        setAssigneeId(d.phucKhao.maNguoiDuocChuyen ?? d.giangVienLienQuan[0]?.maNguoiDung ?? 0)
        setAssignNote('')
        setDecision('GiuNguyen')
        setNewScore(String(d.phucKhao.diemCu))
        setDecisionReason('')
      })
      .catch((err) => {
        if (!cancelled) setError(getErrorMessage(err))
      })
    return () => {
      cancelled = true
    }
  }, [selectedId, refreshKey])

  const handleAssign = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!detail || !assigneeId) return
    setError('')
    setNotice('')
    setSaving(true)
    try {
      await appealService.assign(detail.phucKhao.maPhucKhao, assigneeId, assignNote.trim() || undefined)
      setNotice('Đã chuyển yêu cầu phúc khảo đến giảng viên/Hội đồng liên quan để xem xét phản hồi.')
      reloadAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  const handleDecide = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!detail) return
    setError('')
    setNotice('')
    if (decisionReason.trim().length < 5) {
      setError('Vui lòng nhập lý do/kết luận xử lý phúc khảo tối thiểu 5 ký tự.')
      return
    }
    let parsedScore: number | null = null
    if (decision === 'DieuChinh') {
      parsedScore = Number(newScore)
      if (newScore.trim() === '' || Number.isNaN(parsedScore) || parsedScore < 0 || parsedScore > 10) {
        setError('Điểm mới điều chỉnh phải nằm trong khoảng 0–10.')
        return
      }
      if (Math.round(parsedScore * 100) !== Math.round(parsedScore * 10000) / 100) {
        setError('Điểm mới chỉ được tối đa 2 chữ số thập phân.')
        return
      }
    }
    setSaving(true)
    try {
      const updated = await appealService.decide(detail.phucKhao.maPhucKhao, decision, decisionReason.trim(), parsedScore)
      setDetail(updated)
      setNotice(
        decision === 'DieuChinh'
          ? `Đã điều chỉnh điểm từ ${formatScore(updated.phucKhao.diemCu)} → ${formatScore(updated.phucKhao.diemMoi)} và tự động tổng hợp lại bảng điểm!`
          : 'Đã chốt kết quả phúc khảo: Giữ nguyên điểm và thông báo cho sinh viên.',
      )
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
        title="Khoa · Xử lý phúc khảo điểm"
        description="Tiếp nhận yêu cầu phúc khảo từ sinh viên, chuyển giảng viên hoặc Hội đồng liên quan phản hồi, phê duyệt giữ nguyên hoặc điều chỉnh điểm kèm lịch sử trước và sau."
        busy={loading || loadingRounds}
        onRefresh={() => {
          void reloadRounds()
          reloadAll()
        }}
      />

      {(error || roundError) && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700" role="alert">
          {error || roundError}
        </div>
      )}
      {notice && (
        <div className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
          {notice}
        </div>
      )}

      <div className="grid gap-3 sm:grid-cols-4">
        <Metric label="Tổng yêu cầu" value={appeals.length} />
        <Metric label="Chờ tiếp nhận" value={appeals.filter((a) => a.trangThai === 'ChoXuLy').length} />
        <Metric label="GV đã phản hồi" value={appeals.filter((a) => a.trangThai === 'DaPhanHoi').length} />
        <Metric label="Đã xử lý xong" value={appeals.filter((a) => a.trangThai === 'DaXuLy').length} />
      </div>

      <div className={`${card} flex flex-wrap items-end gap-4`}>
        <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId} />
        <label className="block w-60 text-sm font-medium text-slate-700">
          Trạng thái phúc khảo
          <select className={`${field} mt-1`} value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)}>
            <option value="">Tất cả</option>
            <option value="ChoXuLy">Chờ tiếp nhận</option>
            <option value="DangXemXet">Đã chuyển GV/HĐ</option>
            <option value="DaPhanHoi">GV/HĐ đã phản hồi</option>
            <option value="DaXuLy">Đã xử lý</option>
          </select>
        </label>
      </div>

      <div className="grid gap-5 lg:grid-cols-[360px_1fr]">
        <section className={`${card} space-y-2.5`}>
          <h2 className="text-base font-bold text-slate-900">Danh sách yêu cầu ({appeals.length})</h2>
          {appeals.length === 0 ? (
            <Empty text="Không có yêu cầu phúc khảo nào." />
          ) : (
            <div className="space-y-2.5 max-h-[640px] overflow-y-auto pr-1">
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
                  <p className="mt-1 text-xs text-slate-500">
                    SV: {a.tenNguoiGui} ({a.maSoNguoiGui}) · Điểm cũ: <b>{formatScore(a.diemCu)}</b>
                    {a.diemMoi !== null ? ` → ${formatScore(a.diemMoi)}` : ''}
                  </p>
                  <p className="mt-0.5 text-xs text-slate-400">{dateTime(a.ngayGui)}</p>
                </button>
              ))}
            </div>
          )}
        </section>

        <section className={`${card} space-y-5`}>
          {!detail ? (
            <Empty text="Chọn một yêu cầu phúc khảo bên trái để xem chi tiết và xử lý." />
          ) : (
            <>
              <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 pb-4">
                <div>
                  <Link to={`/topics/${detail.phucKhao.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
                    PK-{detail.phucKhao.maPhucKhao} · {topicCode(detail.phucKhao.maDeTai)} · {detail.phucKhao.tenDeTai}
                  </Link>
                  <p className="mt-1 text-sm text-slate-600">
                    Người gửi: <b>{detail.phucKhao.tenNguoiGui}</b> ({detail.phucKhao.maSoNguoiGui}) · Ngày gửi: {dateTime(detail.phucKhao.ngayGui)}
                  </p>
                  <p className="mt-0.5 text-xs text-slate-500">
                    Đối tượng phúc khảo: <b>{scoreSourceLabel(detail.phucKhao.loaiDiemPhucKhao)}</b> · Điểm cũ:{' '}
                    <b>{formatScore(detail.phucKhao.diemCu)}</b>
                    {detail.phucKhao.diemMoi !== null && (
                      <>
                        {' '}
                        → Điểm mới: <b className="text-emerald-700">{formatScore(detail.phucKhao.diemMoi)}</b>
                      </>
                    )}
                  </p>
                </div>
                <span className={`inline-flex rounded-full border px-3 py-1 text-xs font-semibold ${appealStatusTone(detail.phucKhao.trangThai)}`}>
                  {appealStatusLabel(detail.phucKhao.trangThai)}
                </span>
              </div>

              <div className="grid gap-3 sm:grid-cols-2">
                <div className="rounded-xl bg-slate-50 p-3.5 text-sm">
                  <p className="text-xs font-semibold uppercase text-slate-500">Lý do khiếu nại của sinh viên</p>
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

                <div className="rounded-xl bg-slate-50 p-3.5 text-sm">
                  <p className="text-xs font-semibold uppercase text-slate-500">Phản hồi từ GV / Hội đồng</p>
                  <p className="mt-1 text-xs text-slate-500">
                    Người được chuyển: <b>{detail.phucKhao.tenNguoiDuocChuyen ?? 'Chưa chuyển'}</b>
                  </p>
                  <p className="mt-2 whitespace-pre-wrap text-slate-800">
                    {detail.phucKhao.phanHoi ?? 'Chưa có phản hồi từ giảng viên.'}
                  </p>
                </div>
              </div>

              {detail.bangDiemHienTai && (
                <div className="rounded-xl border border-slate-200 p-3.5 text-sm">
                  <p className="text-xs font-semibold uppercase text-slate-500">Bảng điểm tổng hợp hiện tại của đề tài</p>
                  <div className="mt-2 flex flex-wrap gap-4 tabular-nums">
                    <span>GVHD: <b>{formatScore(detail.bangDiemHienTai.diemGVHD)}</b></span>
                    <span>GVPB: <b>{formatScore(detail.bangDiemHienTai.diemGVPB)}</b></span>
                    <span>Hội đồng: <b>{formatScore(detail.bangDiemHienTai.diemHoiDong)}</b></span>
                    <span>Điểm tổng: <b className="text-blue-700">{formatScore(detail.bangDiemHienTai.diemTong)}</b></span>
                    <span>Xếp loại: <b>{detail.bangDiemHienTai.xepLoai ?? '—'}</b></span>
                  </div>
                </div>
              )}

              {detail.phucKhao.trangThai !== 'DaXuLy' ? (
                <div className="grid gap-4 lg:grid-cols-2">
                  {/* Bước 1: Chuyển GV/HĐ */}
                  <form onSubmit={(e) => void handleAssign(e)} className="space-y-3 rounded-xl border border-slate-200 p-4">
                    <h3 className="text-sm font-bold text-slate-900">1. Chuyển GV / Hội đồng xem xét</h3>
                    <label className="block text-sm font-medium text-slate-700">
                      Chọn giảng viên liên quan
                      <select
                        className={`${field} mt-1`}
                        value={assigneeId}
                        onChange={(e) => setAssigneeId(Number(e.target.value))}
                      >
                        <option value={0}>-- Chọn giảng viên --</option>
                        {detail.giangVienLienQuan.map((g) => (
                          <option key={g.maNguoiDung} value={g.maNguoiDung}>
                            {g.hoTen} ({g.maSo}) — {g.vaiTroLienQuan}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label className="block text-sm font-medium text-slate-700">
                      Ghi chú chuyển (tùy chọn)
                      <input
                        className={`${field} mt-1`}
                        value={assignNote}
                        onChange={(e) => setAssignNote(e.target.value)}
                        placeholder="Đề nghị rà soát lại phần minh chứng của nhóm..."
                      />
                    </label>
                    <button type="submit" className={secondary} disabled={!assigneeId || saving}>
                      Chuyển giảng viên phản hồi
                    </button>
                  </form>

                  {/* Bước 2: Khoa phê duyệt kết quả */}
                  <form onSubmit={(e) => void handleDecide(e)} className="space-y-3 rounded-xl border border-blue-200 bg-blue-50/40 p-4">
                    <h3 className="text-sm font-bold text-slate-900">2. Khoa chốt kết quả phúc khảo</h3>
                    <div className="grid gap-3 sm:grid-cols-2">
                      <label className="block text-sm font-medium text-slate-700">
                        Quyết định *
                        <select
                          className={`${field} mt-1`}
                          value={decision}
                          onChange={(e) => setDecision(e.target.value as 'GiuNguyen' | 'DieuChinh')}
                        >
                          <option value="GiuNguyen">Giữ nguyên điểm</option>
                          <option value="DieuChinh">Điều chỉnh điểm</option>
                        </select>
                      </label>
                      {decision === 'DieuChinh' && (
                        <label className="block text-sm font-medium text-slate-700">
                          Điểm mới (0–10) *
                          <input
                            type="number"
                            step="0.25"
                            min="0"
                            max="10"
                            className={`${field} mt-1 tabular-nums`}
                            value={newScore}
                            onChange={(e) => setNewScore(e.target.value)}
                          />
                        </label>
                      )}
                    </div>
                    <label className="block text-sm font-medium text-slate-700">
                      Lý do / kết luận chính thức *
                      <textarea
                        rows={2}
                        className={`${field} mt-1`}
                        value={decisionReason}
                        onChange={(e) => setDecisionReason(e.target.value)}
                        placeholder="Ghi rõ căn cứ giữ nguyên hoặc điều chỉnh điểm..."
                      />
                    </label>
                    <button type="submit" className={primary} disabled={saving}>
                      {saving ? 'Đang lưu...' : 'Chốt quyết định phúc khảo'}
                    </button>
                  </form>
                </div>
              ) : (
                <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-900">
                  <p className="font-bold">
                    ✓ Đã chốt kết quả: {appealResultLabel(detail.phucKhao.ketQua)} · Người xử lý: {detail.phucKhao.tenNguoiXuLy} ({dateTime(detail.phucKhao.ngayXuLy)})
                  </p>
                  <p className="mt-1">
                    So sánh điểm: <b>{formatScore(detail.phucKhao.diemCu)}</b> →{' '}
                    <b>{detail.phucKhao.diemMoi !== null ? formatScore(detail.phucKhao.diemMoi) : formatScore(detail.phucKhao.diemCu)}</b>
                  </p>
                </div>
              )}

              {/* Lịch sử audit trước/sau */}
              <div className="space-y-2 border-t border-slate-100 pt-4">
                <h3 className="text-sm font-bold text-slate-900">Nhật ký xử lý &amp; thay đổi điểm (trước/sau)</h3>
                {detail.lichSuXuLy.length === 0 ? (
                  <p className="text-xs text-slate-500">Chưa có bản ghi nhật ký.</p>
                ) : (
                  <div className="space-y-2">
                    {detail.lichSuXuLy.map((log) => (
                      <div key={log.maNhatKy} className="rounded-xl border border-slate-200 p-3 text-xs">
                        <div className="flex flex-wrap justify-between gap-2">
                          <span className="font-semibold text-slate-900">
                            {log.hanhDong} · {log.nguoiThucHien ?? 'Hệ thống'}
                          </span>
                          <span className="text-slate-500">{dateTime(log.thoiGian)}</span>
                        </div>
                        {log.lyDo && <p className="mt-1 text-slate-700">{log.lyDo}</p>}
                        {(log.giaTriCu || log.giaTriMoi) && (
                          <div className="mt-2 grid gap-2 sm:grid-cols-2">
                            {log.giaTriCu && (
                              <pre className="overflow-x-auto rounded bg-slate-50 p-2 text-[11px] text-slate-600">
                                Trước: {log.giaTriCu}
                              </pre>
                            )}
                            {log.giaTriMoi && (
                              <pre className="overflow-x-auto rounded bg-emerald-50 p-2 text-[11px] text-emerald-800">
                                Sau: {log.giaTriMoi}
                              </pre>
                            )}
                          </div>
                        )}
                      </div>
                    ))}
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
