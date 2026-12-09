import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { RoundScoreboard, ScoreSummaryRow } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, RoundFilter, card, dateTime, field, primary, secondary, th, td, useRounds } from '../operations/OperationsUI'
import { conclusionLabel, conclusionTone, formatScore, summaryStatusLabel, summaryStatusTone } from './defenseResultHelpers'

export default function FacultyScorePublicationPage() {
  const { rounds, roundId, setRoundId, loadingRounds, roundError, reloadRounds } = useRounds()
  const [board, setBoard] = useState<RoundScoreboard | null>(null)
  const [selectedTopicIds, setSelectedTopicIds] = useState<number[]>([])
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState('all')

  const [retakeTarget, setRetakeTarget] = useState<ScoreSummaryRow | null>(null)
  const [retakeReason, setRetakeReason] = useState('')

  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(false)
  const [busyKey, setBusyKey] = useState('')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const reloadBoard = useCallback(() => {
    setRefreshKey((k) => k + 1)
  }, [])

  useEffect(() => {
    let cancelled = false
    if (!roundId) return () => { cancelled = true }
    void Promise.resolve()
      .then(() => {
        if (!cancelled) setLoading(true)
        return defenseResultsService.roundScoreboard(roundId)
      })
      .then((data) => {
        if (cancelled) return
        setBoard(data)
        setSelectedTopicIds([])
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
  }, [roundId, refreshKey])

  const filteredRows = useMemo(() => {
    const rows = board?.danhSach ?? []
    const q = search.trim().toLocaleLowerCase('vi-VN')
    return rows.filter((r) => {
      if (statusFilter !== 'all' && r.trangThaiTongHop !== statusFilter) return false
      if (!q) return true
      return `${topicCode(r.maDeTai)} ${r.tenDeTai} ${r.tenHoiDong ?? ''} ${r.thanhVienNhom.join(' ')}`
        .toLocaleLowerCase('vi-VN')
        .includes(q)
    })
  }, [board, search, statusFilter])

  const publishableIds = useMemo(
    () => filteredRows.filter((r) => r.coTheCongBo).map((r) => r.maDeTai),
    [filteredRows],
  )

  const toggleSelect = (topicId: number) => {
    setSelectedTopicIds((prev) => (prev.includes(topicId) ? prev.filter((id) => id !== topicId) : [...prev, topicId]))
  }

  const handlePublish = async (topicIds?: number[]) => {
    if (!roundId) return
    setError('')
    setNotice('')
    setBusyKey('publish')
    try {
      const res = await defenseResultsService.publishResults(roundId, topicIds)
      setNotice(res.message)
      reloadBoard()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleRecalculate = async (topicId: number) => {
    setError('')
    setNotice('')
    setBusyKey(`recalc-${topicId}`)
    try {
      const updated = await defenseResultsService.recalculateTopic(topicId)
      setNotice(`Đã tổng hợp điểm đề tài ${topicCode(topicId)}: Điểm tổng ${formatScore(updated.diemTong)} (${updated.xepLoai ?? '—'}).`)
      reloadBoard()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleExportRoundPdf = async () => {
    if (!roundId) return
    setError('')
    setBusyKey('export-round')
    try {
      await defenseResultsService.exportRoundPdf(roundId)
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleApproveRetake = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!retakeTarget) return
    setError('')
    setNotice('')
    if (retakeReason.trim().length < 5) {
      setError('Vui lòng nhập lý do mở lượt bảo vệ lại tối thiểu 5 ký tự.')
      return
    }
    setBusyKey(`retake-${retakeTarget.maDeTai}`)
    try {
      const res = await defenseResultsService.approveRetake(retakeTarget.maDeTai, retakeReason.trim())
      setNotice(res.message)
      setRetakeTarget(null)
      setRetakeReason('')
      reloadBoard()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const rows = board?.danhSach ?? []

  return (
    <div className="space-y-5">
      <PageTitle
        title="Khoa · Tổng hợp điểm & công bố kết quả (K12)"
        description="Xem điểm 3 nguồn GVHD – GVPB – Hội đồng, tự động tổng hợp điểm tổng & xếp loại, công bố kết quả, xuất bảng điểm PDF và duyệt bảo vệ lại (UC-36, UC-37, UC-39)."
        busy={loading || loadingRounds}
        onRefresh={() => {
          void reloadRounds()
          reloadBoard()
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

      <div className={`${card} flex flex-wrap items-end justify-between gap-4`}>
        <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId} />
        <div className="flex flex-wrap gap-2">
          <button
            type="button"
            className={secondary}
            disabled={!roundId || busyKey === 'export-round' || rows.every((r) => r.diemTong === null)}
            onClick={() => void handleExportRoundPdf()}
          >
            {busyKey === 'export-round' ? 'Đang tạo PDF...' : 'Xuất bảng điểm PDF đợt'}
          </button>
          <button
            type="button"
            className={primary}
            disabled={
              !roundId ||
              busyKey === 'publish' ||
              (selectedTopicIds.length === 0 && publishableIds.length === 0)
            }
            onClick={() => void handlePublish(selectedTopicIds.length > 0 ? selectedTopicIds : undefined)}
          >
            {busyKey === 'publish'
              ? 'Đang công bố...'
              : selectedTopicIds.length > 0
                ? `Công bố ${selectedTopicIds.length} đề tài đã chọn`
                : `Công bố tất cả chờ duyệt (${publishableIds.length})`}
          </button>
        </div>
      </div>

      {board && (
        <>
          <div className="grid gap-3 sm:grid-cols-4">
            <Metric label="Tổng lượt bảo vệ" value={rows.length} />
            <Metric label="Chờ công bố" value={rows.filter((r) => r.coTheCongBo).length} />
            <Metric label="Đã công bố / điều chỉnh" value={rows.filter((r) => r.trangThaiTongHop === 'DaCongBo' || r.trangThaiTongHop === 'DaDieuChinh').length} />
            <Metric
              label="Trọng số đợt"
              value={`${board.trongSoGVHD}/${board.trongSoGVPB}/${board.trongSoHoiDong}`}
              note={`GVHD / GVPB / HĐ · Điểm đạt ≥ ${board.diemDat}`}
            />
          </div>

          <Callout>
            Khoa kiểm tra dữ liệu tổng hợp từ 3 nguồn điểm (GVHD, GVPB, Hội đồng) trước khi công bố — không nhập tay lại điểm. Hạn phúc khảo của đợt:{' '}
            <b>{dateTime(board.hanPhucKhao)}</b> · Số lần bảo vệ lại tối đa: <b>{board.soLanBaoVeLaiToiDa}</b>.
          </Callout>

          <div className={`${card} grid gap-3 sm:grid-cols-[1fr_240px]`}>
            <input
              className={field}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Tìm mã đề tài, tên đề tài, Hội đồng, sinh viên..."
            />
            <select className={field} value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)}>
              <option value="all">Tất cả trạng thái điểm</option>
              <option value="Nhap">Chưa đủ nguồn điểm</option>
              <option value="DaTinh">Đã tổng hợp (chờ công bố)</option>
              <option value="DaCongBo">Đã công bố</option>
              <option value="DaDieuChinh">Đã điều chỉnh sau phúc khảo</option>
            </select>
          </div>

          <div className={`${card} overflow-x-auto p-0`}>
            {filteredRows.length === 0 ? (
              <div className="p-5">
                <Empty text="Chưa có đề tài nào có lịch hoặc điểm bảo vệ trong đợt này." />
              </div>
            ) : (
              <table className="min-w-full divide-y divide-slate-200">
                <thead className="bg-slate-50">
                  <tr>
                    <th className="w-10 px-3 py-3 text-center">
                      <input
                        type="checkbox"
                        aria-label="Chọn tất cả chờ công bố"
                        checked={publishableIds.length > 0 && publishableIds.every((id) => selectedTopicIds.includes(id))}
                        onChange={(e) => setSelectedTopicIds(e.target.checked ? publishableIds : [])}
                      />
                    </th>
                    <th className={th}>Đề tài &amp; Hội đồng</th>
                    <th className={th}>Lần</th>
                    <th className={`${th} text-right`}>GVHD</th>
                    <th className={`${th} text-right`}>GVPB</th>
                    <th className={`${th} text-right`}>HĐ</th>
                    <th className={`${th} text-right`}>Điểm tổng</th>
                    <th className={th}>Xếp loại &amp; Kết luận</th>
                    <th className={th}>Trạng thái</th>
                    <th className={th}>Thao tác</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 bg-white">
                  {filteredRows.map((r) => (
                    <tr key={`${r.maDeTai}-${r.lanBaoVe}`} className="hover:bg-slate-50/70">
                      <td className="px-3 py-3 text-center">
                        <input
                          type="checkbox"
                          disabled={!r.coTheCongBo}
                          checked={selectedTopicIds.includes(r.maDeTai)}
                          onChange={() => toggleSelect(r.maDeTai)}
                        />
                      </td>
                      <td className={td}>
                        <Link to={`/topics/${r.maDeTai}`} className="font-semibold text-blue-700 hover:underline">
                          {topicCode(r.maDeTai)} · {r.tenDeTai}
                        </Link>
                        <p className="mt-0.5 text-xs text-slate-500">
                          {r.tenHoiDong ?? 'Chưa gắn HĐ'} · SV: {r.thanhVienNhom.join(', ') || '—'}
                        </p>
                        {r.nguonThieu.length > 0 && (
                          <p className="mt-0.5 text-xs font-medium text-rose-700">Thiếu nguồn: {r.nguonThieu.join(', ')}</p>
                        )}
                      </td>
                      <td className={`${td} tabular-nums font-semibold`}>#{r.lanBaoVe}</td>
                      <td className={`${td} text-right tabular-nums`}>{formatScore(r.diemGVHD)}</td>
                      <td className={`${td} text-right tabular-nums`}>{formatScore(r.diemGVPB)}</td>
                      <td className={`${td} text-right tabular-nums`}>{formatScore(r.diemHoiDong)}</td>
                      <td className={`${td} text-right text-base font-bold tabular-nums text-slate-900`}>
                        {formatScore(r.diemTong)}
                      </td>
                      <td className={td}>
                        <p className="font-semibold text-slate-900">{r.xepLoai ?? '—'}</p>
                        <span className={`mt-1 inline-flex rounded-full border px-2 py-0.5 text-xs font-medium ${conclusionTone(r.ketLuanHD)}`}>
                          HĐ: {conclusionLabel(r.ketLuanHD)}
                        </span>
                      </td>
                      <td className={td}>
                        <span className={`inline-flex rounded-full border px-2.5 py-0.5 text-xs font-medium ${summaryStatusTone(r.trangThaiTongHop)}`}>
                          {summaryStatusLabel(r.trangThaiTongHop)}
                        </span>
                        {r.ngayCongBo && <p className="mt-1 text-xs text-slate-500">{dateTime(r.ngayCongBo)}</p>}
                        {r.dangCoPhucKhao && (
                          <p className="mt-0.5 text-xs font-semibold text-amber-700">Đang có phúc khảo</p>
                        )}
                      </td>
                      <td className={td}>
                        <div className="flex flex-wrap gap-1.5">
                          {r.ngayChotDiem && r.trangThaiTongHop === 'Nhap' && (
                            <button
                              type="button"
                              className="rounded-lg border border-blue-300 bg-blue-50 px-2.5 py-1.5 text-xs font-semibold text-blue-700 hover:bg-blue-100"
                              disabled={busyKey === `recalc-${r.maDeTai}`}
                              onClick={() => void handleRecalculate(r.maDeTai)}
                            >
                              Tổng hợp lại
                            </button>
                          )}
                          {r.coTheCongBo && (
                            <button
                              type="button"
                              className="rounded-lg bg-blue-700 px-2.5 py-1.5 text-xs font-semibold text-white hover:bg-blue-800"
                              disabled={busyKey === 'publish'}
                              onClick={() => void handlePublish([r.maDeTai])}
                            >
                              Công bố
                            </button>
                          )}
                          {r.diemTong !== null && (
                            <button
                              type="button"
                              className="rounded-lg border border-slate-300 bg-white px-2.5 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                              onClick={() => void defenseResultsService.exportTopicPdf(r.maDeTai).catch((err) => setError(getErrorMessage(err)))}
                            >
                              PDF
                            </button>
                          )}
                          {r.coTheBaoVeLai && (
                            <button
                              type="button"
                              className="rounded-lg border border-amber-300 bg-amber-50 px-2.5 py-1.5 text-xs font-semibold text-amber-900 hover:bg-amber-100"
                              onClick={() => {
                                setRetakeTarget(r)
                                setRetakeReason('')
                              }}
                            >
                              Mở bảo vệ lại
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      )}

      {/* Modal duyệt mở lượt Bảo vệ lại (UC-39) */}
      {retakeTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <form onSubmit={(e) => void handleApproveRetake(e)} className="w-full max-w-lg rounded-2xl bg-white p-6 shadow-xl space-y-4">
            <h3 className="text-lg font-bold text-slate-900">
              Mở lượt bảo vệ lại · {topicCode(retakeTarget.maDeTai)}
            </h3>
            <p className="text-sm text-slate-600">
              Đề tài <b>{retakeTarget.tenDeTai}</b> có kết quả lần {retakeTarget.lanBaoVe} là <b>Không đạt</b>. Khi mở bảo vệ lại, điểm GVHD (
              {formatScore(retakeTarget.diemGVHD)}) và GVPB ({formatScore(retakeTarget.diemGVPB)}) sẽ được giữ nguyên; đề tài quay về danh sách chờ xếp lịch Hội đồng lần{' '}
              <b>{retakeTarget.lanBaoVe + 1}</b>.
            </p>
            <label className="block text-sm font-medium text-slate-700">
              Lý do phê duyệt bảo vệ lại *
              <textarea
                rows={3}
                className={`${field} mt-1`}
                value={retakeReason}
                onChange={(e) => setRetakeReason(e.target.value)}
                placeholder="Ghi nhận quyết định cho nhóm bảo vệ lại lần tiếp theo..."
              />
            </label>
            <div className="flex justify-end gap-2">
              <button type="button" className={secondary} onClick={() => setRetakeTarget(null)}>
                Hủy
              </button>
              <button type="submit" className={primary} disabled={busyKey.startsWith('retake-')}>
                Xác nhận mở bảo vệ lại
              </button>
            </div>
          </form>
        </div>
      )}
    </div>
  )
}
