import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { DefenseSessionDetail, DefenseSessionItem } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field, primary } from '../operations/OperationsUI'
import { councilRoleLabel, formatScore, scheduleStatusLabel } from './defenseResultHelpers'

type CriterionDraft = { diem: string; nhanXet: string }

export default function CouncilScoringPage() {
  const [sessions, setSessions] = useState<DefenseSessionItem[]>([])
  const [selectedId, setSelectedId] = useState<number>(0)
  const [detail, setDetail] = useState<DefenseSessionDetail | null>(null)
  const [drafts, setDrafts] = useState<Record<number, CriterionDraft>>({})
  const [generalComment, setGeneralComment] = useState('')
  const [confirmFail, setConfirmFail] = useState(false)
  const [failReason, setFailReason] = useState('')
  const [search, setSearch] = useState('')

  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [loadingDetail, setLoadingDetail] = useState(false)
  const [saving, setSaving] = useState(false)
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
        const nextDrafts: Record<number, CriterionDraft> = {}
        for (const criterion of data.rubric) {
          const existing = data.diemCuaToi?.chiTiet.find((c) => c.maTieuChi === criterion.maTieuChi)
          nextDrafts[criterion.maTieuChi] = {
            diem: existing ? String(existing.diem) : '',
            nhanXet: existing?.nhanXet ?? '',
          }
        }
        setDrafts(nextDrafts)
        setGeneralComment(data.diemCuaToi?.nhanXet ?? '')
        setConfirmFail(Boolean(data.diemCuaToi?.diemLiet))
        setFailReason(data.diemCuaToi?.lyDoDiemLiet ?? '')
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

  const filteredSessions = useMemo(() => {
    const q = search.trim().toLocaleLowerCase('vi-VN')
    if (!q) return sessions
    return sessions.filter((s) =>
      `${topicCode(s.maDeTai)} ${s.tenDeTai} ${s.tenHoiDong} ${s.phongBaoVe}`.toLocaleLowerCase('vi-VN').includes(q),
    )
  }, [sessions, search])

  const rubricPreview = useMemo(() => {
    if (!detail || detail.rubric.length === 0) {
      return { weighted: null as number | null, failedCriteria: [] as string[], allFilled: false }
    }
    const weightSum = detail.rubric.reduce((sum, r) => sum + r.trongSo, 0)
    let weighted = 0
    let allFilled = true
    let hasInvalidPrecision = false
    const failedCriteria: string[] = []
    for (const r of detail.rubric) {
      const raw = drafts[r.maTieuChi]?.diem ?? ''
      const val = Number(raw)
      if (raw.trim() === '' || Number.isNaN(val) || val < 0 || val > 10) {
        allFilled = false
        continue
      }
      if (Math.round(val * 100) !== Math.round(val * 10000) / 100) {
        hasInvalidPrecision = true
      }
      weighted += (val * r.trongSo) / (weightSum || 100)
      if (r.nguongDiemLiet !== null && val < r.nguongDiemLiet) {
        failedCriteria.push(`${r.tenTieuChi} (${val} < ${r.nguongDiemLiet})`)
      }
    }
    return {
      weighted: allFilled ? Math.round(weighted * 100) / 100 : null,
      failedCriteria,
      allFilled,
      hasInvalidPrecision,
    }
  }, [detail, drafts])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!detail) return
    setError('')
    setNotice('')

    if (!rubricPreview.allFilled) {
      setError('Vui lòng nhập đầy đủ điểm hợp lệ (0–10) cho tất cả tiêu chí Rubric.')
      return
    }
    if (rubricPreview.hasInvalidPrecision) {
      setError('Điểm từng tiêu chí chỉ được tối đa 2 chữ số thập phân.')
      return
    }
    if (generalComment.trim().length < 3) {
      setError('Vui lòng nhập nhận xét chung tối thiểu 3 ký tự.')
      return
    }
    if (rubricPreview.failedCriteria.length > 0) {
      if (!confirmFail) {
        setError('Phát hiện điểm liệt! Vui lòng tick xác nhận lần 2 trước khi lưu.')
        return
      }
      if (failReason.trim().length < 5) {
        setError('Vui lòng nhập lý do điểm liệt tối thiểu 5 ký tự.')
        return
      }
    }

    setSaving(true)
    try {
      await defenseResultsService.submitCouncilScore(detail.phien.maLich, {
        chiTiet: detail.rubric.map((r) => ({
          maTieuChi: r.maTieuChi,
          diem: Number(drafts[r.maTieuChi]?.diem ?? 0),
          nhanXet: drafts[r.maTieuChi]?.nhanXet?.trim() || null,
        })),
        nhanXet: generalComment.trim(),
        xacNhanDiemLiet: rubricPreview.failedCriteria.length > 0 ? confirmFail : false,
        lyDoDiemLiet: rubricPreview.failedCriteria.length > 0 ? failReason.trim() : null,
      })
      setNotice('Đã lưu điểm Hội đồng thành công. Điểm của bạn được ẩn với các thành viên khác cho đến khi Chủ tịch chốt điểm.')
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
        title="Hội đồng · Nhập điểm độc lập (GV10)"
        description="Chấm điểm bảo vệ theo Rubric của đợt. Chỉ mở khi đến giờ bảo vệ; ẩn điểm các thành viên khác trước khi Chủ tịch chốt."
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
        <Metric label="Phiên bảo vệ được phân công" value={sessions.length} />
        <Metric label="Đang mở chấm điểm" value={sessions.filter((s) => s.coTheNhapDiem).length} />
        <Metric label="Bạn đã nhập điểm" value={sessions.filter((s) => s.toiDaCham).length} />
      </div>

      <div className="grid gap-5 lg:grid-cols-[340px_1fr]">
        <section className={`${card} space-y-3`}>
          <h2 className="text-base font-bold text-slate-900">Phiên bảo vệ của tôi</h2>
          <input
            className={field}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Tìm đề tài, Hội đồng, phòng..."
          />
          {filteredSessions.length === 0 ? (
            <Empty text={sessions.length ? 'Không có phiên nào khớp bộ lọc.' : 'Bạn chưa có lịch bảo vệ thuộc Hội đồng.'} />
          ) : (
            <div className="space-y-2.5 max-h-[620px] overflow-y-auto pr-1">
              {filteredSessions.map((s) => {
                const active = s.maLich === selectedId
                return (
                  <button
                    key={s.maLich}
                    type="button"
                    onClick={() => {
                      setSelectedId(s.maLich)
                      setNotice('')
                      setError('')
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
                      {s.tenHoiDong} · Phòng {s.phongBaoVe}
                    </p>
                    <p className="mt-0.5 text-xs text-slate-500">{dateTime(s.thoiGianBatDau)}</p>
                    <div className="mt-2 flex flex-wrap items-center justify-between gap-2 text-xs">
                      <span className={s.toiDaCham ? 'font-semibold text-emerald-700' : 'text-amber-700'}>
                        {s.toiDaCham ? `✓ Đã chấm: ${formatScore(s.diemCuaToi)}` : '• Chưa nhập điểm'}
                      </span>
                      <span className="text-slate-500">
                        HĐ: {s.soThanhVienDaCham}/{s.tongThanhVienHoiDong}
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
            <Empty text="Chọn một phiên bảo vệ bên trái để bắt đầu chấm điểm theo Rubric." />
          ) : (
            <>
              <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 pb-4">
                <div>
                  <div className="flex flex-wrap items-center gap-2">
                    <Link to={`/topics/${detail.phien.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
                      {topicCode(detail.phien.maDeTai)} · {detail.phien.tenDeTai}
                    </Link>
                    <span className={badge}>{scheduleStatusLabel(detail.phien.trangThaiLich)}</span>
                  </div>
                  <p className="mt-1 text-sm text-slate-600">
                    {detail.phien.tenHoiDong} · Phòng {detail.phien.phongBaoVe} · {dateTime(detail.phien.thoiGianBatDau)} –{' '}
                    {dateTime(detail.phien.thoiGianKetThuc)}
                  </p>
                  <p className="mt-1 text-xs text-slate-500">
                    Nhóm SV: {detail.phien.thanhVienNhom.join(', ') || '—'} · GVHD: {detail.phien.tenGVHD || '—'}
                  </p>
                </div>
                <div className="rounded-xl bg-slate-50 px-3.5 py-2 text-right">
                  <p className="text-xs text-slate-500">Điểm của bạn (dự kiến)</p>
                  <p className="text-2xl font-bold tabular-nums text-blue-700">
                    {formatScore(rubricPreview.weighted ?? detail.diemCuaToi?.diemSo)}
                  </p>
                </div>
              </div>

              {!detail.phien.coTheNhapDiem && (
                <Callout>
                  {detail.phien.daChotDiem
                    ? `Phiên bảo vệ đã được Chủ tịch chốt và khóa điểm lúc ${dateTime(detail.phien.ngayChotDiem)}. Không thể chỉnh sửa.`
                    : detail.phien.trangThaiLich !== 'ChinhThuc'
                      ? 'Lịch bảo vệ chưa ở trạng thái Chính thức nên chưa thể nhập điểm.'
                      : `Chưa đến giờ bảo vệ (${dateTime(detail.phien.thoiGianBatDau)}). Chức năng nhập điểm chỉ mở khi đến giờ bảo vệ.`}
                </Callout>
              )}

              <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
                <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                  Trạng thái nhập điểm Hội đồng (ẩn điểm các thành viên khác trước khi chốt)
                </p>
                <div className="mt-2 flex flex-wrap gap-2">
                  {detail.thanhVienHoiDong.map((m) => (
                    <span
                      key={m.maGiangVien}
                      className={`inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-medium ${
                        m.daCham
                          ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
                          : 'border-slate-200 bg-white text-slate-600'
                      }`}
                    >
                      {m.hoTen} ({councilRoleLabel(m.vaiTro)}): {m.daCham ? 'Đã chấm' : 'Chưa chấm'}
                      {m.diemSo !== null ? ` · ${formatScore(m.diemSo)}` : ''}
                    </span>
                  ))}
                </div>
              </div>

              <form onSubmit={(e) => void handleSubmit(e)} className="space-y-4">
                <div className="overflow-x-auto rounded-xl border border-slate-200">
                  <table className="min-w-full divide-y divide-slate-200">
                    <thead className="bg-slate-50">
                      <tr>
                        <th className="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-500">Tiêu chí Rubric</th>
                        <th className="px-4 py-3 text-right text-xs font-semibold uppercase text-slate-500">Trọng số</th>
                        <th className="px-4 py-3 text-right text-xs font-semibold uppercase text-slate-500">Ngưỡng liệt</th>
                        <th className="w-32 px-4 py-3 text-left text-xs font-semibold uppercase text-slate-500">Điểm (0–10)</th>
                        <th className="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-500">Nhận xét tiêu chí</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100 bg-white">
                      {detail.rubric.map((r) => {
                        const draft = drafts[r.maTieuChi] ?? { diem: '', nhanXet: '' }
                        const num = Number(draft.diem)
                        const isFail =
                          draft.diem.trim() !== '' &&
                          !Number.isNaN(num) &&
                          r.nguongDiemLiet !== null &&
                          num < r.nguongDiemLiet
                        return (
                          <tr key={r.maTieuChi} className={isFail ? 'bg-rose-50/60' : undefined}>
                            <td className="px-4 py-3 text-sm font-semibold text-slate-900">
                              {r.thuTu}. {r.tenTieuChi}
                              {isFail && (
                                <span className="ml-2 inline-flex rounded-full bg-rose-100 px-2 py-0.5 text-xs font-semibold text-rose-700">
                                  Dưới điểm liệt
                                </span>
                              )}
                            </td>
                            <td className="px-4 py-3 text-right text-sm tabular-nums text-slate-700">{r.trongSo}%</td>
                            <td className="px-4 py-3 text-right text-sm tabular-nums text-slate-700">
                              {r.nguongDiemLiet !== null ? `< ${r.nguongDiemLiet}` : 'Không'}
                            </td>
                            <td className="px-4 py-3">
                              <input
                                type="number"
                                step="0.25"
                                min="0"
                                max="10"
                                disabled={!detail.phien.coTheNhapDiem}
                                className={`${field} tabular-nums`}
                                value={draft.diem}
                                onChange={(e) =>
                                  setDrafts((prev) => ({
                                    ...prev,
                                    [r.maTieuChi]: { ...draft, diem: e.target.value },
                                  }))
                                }
                                placeholder="0.00"
                              />
                            </td>
                            <td className="px-4 py-3">
                              <input
                                type="text"
                                disabled={!detail.phien.coTheNhapDiem}
                                className={field}
                                value={draft.nhanXet}
                                onChange={(e) =>
                                  setDrafts((prev) => ({
                                    ...prev,
                                    [r.maTieuChi]: { ...draft, nhanXet: e.target.value },
                                  }))
                                }
                                placeholder="Nhận xét chi tiết (tùy chọn)"
                              />
                            </td>
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>

                {rubricPreview.failedCriteria.length > 0 && (
                  <div className="space-y-3 rounded-xl border border-rose-300 bg-rose-50 p-4">
                    <p className="text-sm font-bold text-rose-800">
                      ⚠ Cảnh báo điểm liệt: {rubricPreview.failedCriteria.join(', ')}
                    </p>
                    <p className="text-xs text-rose-700">
                      Theo quy định, khi có tiêu chí dưới ngưỡng điểm liệt, bạn bắt buộc ghi rõ lý do và xác nhận lần 2 để lưu điểm.
                    </p>
                    <label className="block text-sm font-medium text-rose-900">
                      Lý do chấm điểm liệt *
                      <textarea
                        rows={2}
                        disabled={!detail.phien.coTheNhapDiem}
                        className={`${field} mt-1 border-rose-300`}
                        value={failReason}
                        onChange={(e) => setFailReason(e.target.value)}
                        placeholder="Nêu rõ nguyên nhân học thuật/sản phẩm không đạt ngưỡng tối thiểu..."
                      />
                    </label>
                    <label className="flex items-center gap-2 text-sm font-semibold text-rose-900">
                      <input
                        type="checkbox"
                        disabled={!detail.phien.coTheNhapDiem}
                        checked={confirmFail}
                        onChange={(e) => setConfirmFail(e.target.checked)}
                      />
                      Tôi xác nhận lần 2 việc chấm điểm liệt cho đề tài này
                    </label>
                  </div>
                )}

                <label className="block text-sm font-medium text-slate-700">
                  Nhận xét chung của thành viên Hội đồng *
                  <textarea
                    rows={3}
                    disabled={!detail.phien.coTheNhapDiem}
                    className={`${field} mt-1`}
                    value={generalComment}
                    onChange={(e) => setGeneralComment(e.target.value)}
                    placeholder="Đánh giá chất lượng báo cáo, sản phẩm, trả lời phản biện..."
                  />
                </label>

                <div className="flex flex-wrap items-center justify-between gap-3">
                  <span className="text-xs text-slate-500">
                    {detail.diemCuaToi
                      ? `Lần lưu gần nhất: ${dateTime(detail.diemCuaToi.thoiGianNhap)}`
                      : 'Chưa lưu điểm cho phiên này.'}
                  </span>
                  <button
                    type="submit"
                    className={primary}
                    disabled={!detail.phien.coTheNhapDiem || saving}
                  >
                    {saving ? 'Đang lưu...' : detail.diemCuaToi ? 'Cập nhật điểm của tôi' : 'Lưu điểm Hội đồng'}
                  </button>
                </div>
              </form>
            </>
          )}
        </section>
      </div>
    </div>
  )
}
