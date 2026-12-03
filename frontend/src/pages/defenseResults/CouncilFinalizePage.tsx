import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { DefenseSessionDetail, DefenseSessionItem } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field, localInputValue, toIso } from '../operations/OperationsUI'
import { conclusionLabel, conclusionTone, councilRoleLabel, formatScore, scheduleStatusLabel } from './defenseResultHelpers'

export default function CouncilFinalizePage() {
  const [sessions, setSessions] = useState<DefenseSessionItem[]>([])
  const [selectedId, setSelectedId] = useState(0)
  const [detail, setDetail] = useState<DefenseSessionDetail | null>(null)

  const [conclusion, setConclusion] = useState<'Dat' | 'DatCoChinhSua' | 'KhongDat'>('Dat')
  const [editContent, setEditContent] = useState('')
  const [editDeadline, setEditDeadline] = useState('')
  const [ackDiscrepancy, setAckDiscrepancy] = useState(false)
  const [note, setNote] = useState('')

  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [loadingDetail, setLoadingDetail] = useState(false)
  const [finalizing, setFinalizing] = useState(false)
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
    void Promise.resolve()
      .then(() => {
        if (!cancelled) setLoadingDetail(true)
        return defenseResultsService.sessionDetail(selectedId)
      })
      .then((data) => {
        if (cancelled) return
        setDetail(data)
        setConclusion((data.phien.ketLuan as 'Dat' | 'DatCoChinhSua' | 'KhongDat') || 'Dat')
        setEditContent(data.phien.noiDungCanChinhSua ?? '')
        setEditDeadline(localInputValue(data.phien.hanChinhSua ?? undefined))
        setAckDiscrepancy(false)
        setNote('')
        setError('')
      })
      .catch((err) => {
        if (!cancelled) setError(getErrorMessage(err))
      })
      .finally(() => {
        if (!cancelled) setLoadingDetail(false)
      })
    return () => {
      cancelled = true
    }
  }, [selectedId, refreshKey])

  const isChair = detail?.phien.vaiTroCuaToi === 'ChuTich'

  const handleFinalize = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!detail) return
    setError('')
    setNotice('')

    if (conclusion === 'DatCoChinhSua') {
      if (editContent.trim().length < 5) {
        setError('Khi kết luận Đạt có chỉnh sửa, bắt buộc nhập nội dung cần chỉnh sửa.')
        return
      }
      if (!editDeadline) {
        setError('Khi kết luận Đạt có chỉnh sửa, bắt buộc chọn hạn hoàn tất chỉnh sửa.')
        return
      }
      if (new Date(editDeadline).getTime() <= Date.now()) {
        setError('Hạn hoàn tất chỉnh sửa sau bảo vệ phải lớn hơn thời điểm hiện tại.')
        return
      }
    }
    if (detail.kiemTraChot.canhBaoChenhLech && !ackDiscrepancy) {
      setError('Điểm các thành viên chênh lệch vượt ngưỡng. Vui lòng đánh dấu xác nhận chênh lệch trước khi chốt.')
      return
    }

    setFinalizing(true)
    try {
      const summary = await defenseResultsService.finalizeCouncilScores(detail.phien.maLich, {
        ketLuan: conclusion,
        noiDungCanChinhSua: conclusion === 'DatCoChinhSua' ? editContent.trim() : null,
        hanChinhSua: conclusion === 'DatCoChinhSua' ? toIso(editDeadline) : null,
        xacNhanChenhLech: ackDiscrepancy,
        ghiChuChot: note.trim() || null,
      })
      setNotice(
        summary.diemTong !== null
          ? `Đã chốt & khóa điểm Hội đồng! Hệ thống tự động tổng hợp điểm tổng: ${formatScore(summary.diemTong)} (${summary.xepLoai ?? '—'}), chờ Khoa công bố tại K12.`
          : `Đã chốt & khóa điểm Hội đồng (TB Hội đồng: ${formatScore(summary.diemHoiDong)}). Chưa đủ nguồn điểm (${summary.nguonThieu.join(', ')}) nên Khoa sẽ tổng hợp lại khi đủ nguồn.`,
      )
      reloadAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setFinalizing(false)
    }
  }

  return (
    <div className="space-y-5">
      <PageTitle
        title="Hội đồng · Chốt điểm & kết luận (GV11)"
        description="Kiểm tra đủ thành viên Hội đồng, cảnh báo chênh lệch điểm, nhập kết luận Hội đồng và khóa điểm. Chỉ Chủ tịch Hội đồng có thẩm quyền chốt."
        busy={loading || loadingDetail}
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
        <Metric label="Phiên vai trò Chủ tịch" value={sessions.filter((s) => s.vaiTroCuaToi === 'ChuTich').length} />
        <Metric label="Chờ chốt điểm" value={sessions.filter((s) => !s.daChotDiem).length} />
        <Metric label="Đã chốt điểm" value={sessions.filter((s) => s.daChotDiem).length} />
      </div>

      <div className="grid gap-5 lg:grid-cols-[340px_1fr]">
        <section className={`${card} space-y-2.5`}>
          <h2 className="text-base font-bold text-slate-900">Danh sách phiên bảo vệ</h2>
          {sessions.length === 0 ? (
            <Empty text="Bạn chưa có phiên bảo vệ nào." />
          ) : (
            <div className="space-y-2.5 max-h-[620px] overflow-y-auto pr-1">
              {sessions.map((s) => {
                const active = s.maLich === selectedId
                return (
                  <button
                    key={s.maLich}
                    type="button"
                    onClick={() => {
                      setSelectedId(s.maLich)
                      setNotice('')
                    }}
                    className={`w-full rounded-xl border p-3.5 text-left transition ${
                      active ? 'border-blue-600 bg-blue-50/70 ring-1 ring-blue-200' : 'border-slate-200 bg-white hover:bg-slate-50'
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
                      Đã chấm: {s.soThanhVienDaCham}/{s.tongThanhVienHoiDong} (tối thiểu {s.soThanhVienToiThieu})
                    </p>
                    <div className="mt-1.5 flex items-center justify-between text-xs">
                      <span className={s.daChotDiem ? 'font-semibold text-emerald-700' : 'text-amber-700'}>
                        {s.daChotDiem ? `✓ Đã chốt (${conclusionLabel(s.ketLuan)})` : '• Chưa chốt điểm'}
                      </span>
                    </div>
                  </button>
                )
              })}
            </div>
          )}
        </section>

        <section className={`${card} space-y-5`}>
          {!detail ? (
            <Empty text="Chọn một phiên bảo vệ bên trái để kiểm tra và chốt điểm." />
          ) : (
            <>
              <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 pb-4">
                <div>
                  <Link to={`/topics/${detail.phien.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
                    {topicCode(detail.phien.maDeTai)} · {detail.phien.tenDeTai}
                  </Link>
                  <p className="mt-1 text-sm text-slate-600">
                    {detail.phien.tenHoiDong} · Phòng {detail.phien.phongBaoVe} · {scheduleStatusLabel(detail.phien.trangThaiLich)}
                  </p>
                </div>
                {detail.phien.daChotDiem && (
                  <span className={`inline-flex rounded-full border px-3 py-1 text-xs font-semibold ${conclusionTone(detail.phien.ketLuan)}`}>
                    Kết luận HĐ: {conclusionLabel(detail.phien.ketLuan)}
                  </span>
                )}
              </div>

              {/* Kiểm tra điều kiện chốt */}
              <div className="grid gap-3 sm:grid-cols-4">
                <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                  <p className="text-xs text-slate-500">Thành viên đã chấm</p>
                  <p className="mt-1 text-xl font-bold tabular-nums text-slate-900">
                    {detail.kiemTraChot.soThanhVienDaCham}/{detail.thanhVienHoiDong.length}
                  </p>
                  <p className="text-xs text-slate-500">Tối thiểu: {detail.kiemTraChot.soThanhVienToiThieu}</p>
                </div>
                <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                  <p className="text-xs text-slate-500">Chủ tịch / Thư ký</p>
                  <p className="mt-1 text-sm font-semibold text-slate-900">
                    CT: {detail.kiemTraChot.chuTichDaCham ? '✓ Đã chấm' : '✕ Chưa'}
                  </p>
                  <p className="text-sm font-semibold text-slate-900">
                    TK: {detail.kiemTraChot.thuKyDaCham ? '✓ Đã chấm' : '✕ Chưa'}
                  </p>
                </div>
                <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                  <p className="text-xs text-slate-500">TB Hội đồng dự kiến</p>
                  <p className="mt-1 text-xl font-bold tabular-nums text-blue-700">
                    {formatScore(detail.diemHoiDongDuKien)}
                  </p>
                  <p className="text-xs text-slate-500">Trọng số HĐ: {detail.trongSoHoiDong}%</p>
                </div>
                <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                  <p className="text-xs text-slate-500">Độ lệch điểm HĐ</p>
                  <p className={`mt-1 text-xl font-bold tabular-nums ${detail.kiemTraChot.canhBaoChenhLech ? 'text-rose-700' : 'text-slate-900'}`}>
                    {formatScore(detail.kiemTraChot.doLechDiem)}
                  </p>
                  <p className="text-xs text-slate-500">Ngưỡng: ≤ {detail.kiemTraChot.nguongChenhLechDiem}</p>
                </div>
              </div>

              {detail.kiemTraChot.lyDoChan.length > 0 && !detail.phien.daChotDiem && (
                <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
                  <p className="font-bold">✕ Chưa thể chốt điểm Hội đồng:</p>
                  <ul className="mt-1 list-disc pl-5 space-y-0.5">
                    {detail.kiemTraChot.lyDoChan.map((r) => (
                      <li key={r}>{r}</li>
                    ))}
                  </ul>
                  {detail.kiemTraChot.thanhVienChuaCham.length > 0 && (
                    <p className="mt-2 text-xs">Chưa nhập điểm: {detail.kiemTraChot.thanhVienChuaCham.join(', ')}</p>
                  )}
                </div>
              )}

              {detail.kiemTraChot.canhBaoChenhLech && !detail.phien.daChotDiem && (
                <div className="rounded-xl border border-amber-300 bg-amber-50 p-4 text-sm text-amber-900">
                  <p className="font-bold">
                    ⚠ Cảnh báo chênh lệch điểm ({formatScore(detail.kiemTraChot.diemThapNhat)} – {formatScore(detail.kiemTraChot.diemCaoNhat)}, lệch{' '}
                    {formatScore(detail.kiemTraChot.doLechDiem)} &gt; {detail.kiemTraChot.nguongChenhLechDiem})
                  </p>
                  <p className="mt-1 text-xs">
                    Chủ tịch nên trao đổi lại với Hội đồng trước khi khóa điểm hoặc đánh dấu xác nhận chênh lệch bên dưới.
                  </p>
                </div>
              )}

              {detail.kiemTraChot.coDiemLiet && (
                <div className="rounded-xl border border-rose-300 bg-rose-50 p-3.5 text-sm text-rose-800">
                  ⚠ Có thành viên Hội đồng chấm <b>điểm liệt</b> ở ít nhất một tiêu chí Rubric. Vui lòng xem xét kỹ kết luận Hội đồng.
                </div>
              )}

              {(!detail.phien.coDiemGVHD || !detail.phien.coDiemGVPB) && (
                <Callout>
                  Lưu ý nguồn tổng hợp (UC-36):{' '}
                  {[
                    !detail.phien.coDiemGVHD ? 'Thiếu điểm GVHD đã chốt' : null,
                    !detail.phien.coDiemGVPB ? 'Thiếu điểm GVPB đã chốt' : null,
                  ]
                    .filter(Boolean)
                    .join(' · ')}
                  . Chủ tịch vẫn có thể chốt điểm Hội đồng; Khoa sẽ tổng hợp điểm tổng khi đủ 3 nguồn.
                </Callout>
              )}

              {/* Bảng thành viên */}
              <div className="overflow-x-auto rounded-xl border border-slate-200">
                <table className="min-w-full divide-y divide-slate-200">
                  <thead className="bg-slate-50">
                    <tr>
                      <th className="px-4 py-2.5 text-left text-xs font-semibold uppercase text-slate-500">Thành viên</th>
                      <th className="px-4 py-2.5 text-left text-xs font-semibold uppercase text-slate-500">Vai trò</th>
                      <th className="px-4 py-2.5 text-left text-xs font-semibold uppercase text-slate-500">Trạng thái</th>
                      <th className="px-4 py-2.5 text-right text-xs font-semibold uppercase text-slate-500">Điểm</th>
                      <th className="px-4 py-2.5 text-left text-xs font-semibold uppercase text-slate-500">Nhận xét</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 bg-white text-sm">
                    {detail.thanhVienHoiDong.map((m) => (
                      <tr key={m.maGiangVien}>
                        <td className="px-4 py-2.5 font-medium text-slate-900">
                          {m.hoTen} <span className="text-xs text-slate-400">({m.maSo})</span>
                        </td>
                        <td className="px-4 py-2.5">{councilRoleLabel(m.vaiTro)}</td>
                        <td className="px-4 py-2.5">
                          {m.daCham ? (
                            <span className="text-emerald-700 font-medium">✓ Đã chấm ({dateTime(m.thoiGianNhap)})</span>
                          ) : (
                            <span className="text-amber-700">Chưa chấm</span>
                          )}
                        </td>
                        <td className="px-4 py-2.5 text-right font-semibold tabular-nums">
                          {m.diemSo !== null ? (
                            <>
                              {formatScore(m.diemSo)}
                              {m.diemLiet && <span className="ml-1 text-xs text-rose-700">(Liệt)</span>}
                            </>
                          ) : m.daCham ? (
                            <span className="text-xs font-normal text-slate-400">Ẩn trước khi chốt</span>
                          ) : (
                            '—'
                          )}
                        </td>
                        <td className="px-4 py-2.5 text-xs text-slate-600">
                          {m.nhanXet ?? (m.daCham && !detail.phien.daChotDiem ? 'Ẩn trước khi chốt' : '—')}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {/* Form chốt điểm cho Chủ tịch */}
              {!detail.phien.daChotDiem ? (
                isChair ? (
                  <form onSubmit={(e) => void handleFinalize(e)} className="space-y-4 rounded-xl border border-blue-200 bg-blue-50/40 p-4">
                    <h3 className="text-base font-bold text-slate-900">Quyết định chốt điểm Hội đồng (Chủ tịch)</h3>
                    <div className="grid gap-3 sm:grid-cols-2">
                      <label className="block text-sm font-medium text-slate-700">
                        Kết luận Hội đồng *
                        <select
                          className={`${field} mt-1`}
                          value={conclusion}
                          onChange={(e) => setConclusion(e.target.value as 'Dat' | 'DatCoChinhSua' | 'KhongDat')}
                        >
                          <option value="Dat">Đạt</option>
                          <option value="DatCoChinhSua">Đạt có chỉnh sửa</option>
                          <option value="KhongDat">Không đạt</option>
                        </select>
                      </label>
                      {conclusion === 'DatCoChinhSua' && (
                        <label className="block text-sm font-medium text-slate-700">
                          Hạn hoàn tất chỉnh sửa *
                          <input
                            type="datetime-local"
                            className={`${field} mt-1`}
                            value={editDeadline}
                            onChange={(e) => setEditDeadline(e.target.value)}
                          />
                        </label>
                      )}
                    </div>

                    {conclusion === 'DatCoChinhSua' && (
                      <label className="block text-sm font-medium text-slate-700">
                        Nội dung Hội đồng yêu cầu chỉnh sửa *
                        <textarea
                          rows={3}
                          className={`${field} mt-1`}
                          value={editContent}
                          onChange={(e) => setEditContent(e.target.value)}
                          placeholder="Liệt kê các nội dung báo cáo/sản phẩm nhóm cần chỉnh sửa sau bảo vệ..."
                        />
                      </label>
                    )}

                    <label className="block text-sm font-medium text-slate-700">
                      Ghi chú chốt điểm (tùy chọn)
                      <input
                        className={`${field} mt-1`}
                        value={note}
                        onChange={(e) => setNote(e.target.value)}
                        placeholder="Ghi chú biên bản chốt điểm của Chủ tịch..."
                      />
                    </label>

                    {detail.kiemTraChot.canhBaoChenhLech && (
                      <label className="flex items-center gap-2 text-sm font-semibold text-amber-900">
                        <input
                          type="checkbox"
                          checked={ackDiscrepancy}
                          onChange={(e) => setAckDiscrepancy(e.target.checked)}
                        />
                        Chủ tịch xác nhận đã rà soát độ lệch điểm vượt ngưỡng và vẫn tiến hành khóa điểm
                      </label>
                    )}

                    <div className="flex justify-end">
                      <button
                        type="submit"
                        disabled={!detail.kiemTraChot.coTheChot || finalizing}
                        className="rounded-xl bg-rose-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-rose-700 disabled:cursor-not-allowed disabled:opacity-50"
                      >
                        {finalizing ? 'Đang chốt & khóa điểm...' : 'Chốt & khóa điểm Hội đồng'}
                      </button>
                    </div>
                  </form>
                ) : (
                  <Callout>
                    Bạn đang ở vai trò <b>{councilRoleLabel(detail.phien.vaiTroCuaToi)}</b>. Chỉ Chủ tịch Hội đồng mới có quyền chốt và khóa điểm.
                  </Callout>
                )
              ) : (
                <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-900">
                  <p className="font-bold">✓ Điểm Hội đồng đã được chốt &amp; khóa lúc {dateTime(detail.phien.ngayChotDiem)}</p>
                  <p className="mt-1">
                    Điểm GVHD: <b>{formatScore(detail.diemGVHD)}</b> · Điểm GVPB: <b>{formatScore(detail.diemGVPB)}</b> · Điểm Hội đồng:{' '}
                    <b>{formatScore(detail.diemHoiDongDuKien)}</b>
                  </p>
                  {detail.phien.noiDungCanChinhSua && (
                    <p className="mt-1">
                      Yêu cầu chỉnh sửa: {detail.phien.noiDungCanChinhSua} (Hạn: {dateTime(detail.phien.hanChinhSua)})
                    </p>
                  )}
                </div>
              )}
            </>
          )}
        </section>
      </div>
    </div>
  )
}
