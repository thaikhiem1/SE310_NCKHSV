import { useCallback, useEffect, useMemo, useState } from 'react'
import { budgetService } from '../../services/budgetService'
import type {
  BudgetTxType,
  CostCategory,
  RoundBudgetConfig,
  TopicBudgetDetail,
  TopicBudgetListItem,
} from '../../types/budget'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { statusInfo, topicCode } from '../../utils/topicDisplay'
import {
  Callout,
  Empty,
  Metric,
  PageTitle,
  RoundFilter,
  badge,
  card,
  dateTime,
  field,
  primary,
  secondary,
  td,
  th,
  useRounds,
} from '../operations/OperationsUI'

type Audience = 'admin' | 'khoa' | 'giangvien' | 'sinhvien'

const money = (value: number | null | undefined) =>
  value === null || value === undefined ? '—' : `${Math.round(value).toLocaleString('vi-VN')} đ`

const COST_CATEGORIES: Array<{ value: CostCategory; label: string }> = [
  { value: 'VatTuThietBi', label: 'Vật tư / Thiết bị' },
  { value: 'DuLieuCloud', label: 'Dữ liệu / Cloud / API' },
  { value: 'InAnKhaoSat', label: 'In ấn / Khảo sát' },
  { value: 'CongBoKhoaHoc', label: 'Công bố khoa học' },
  { value: 'Khac', label: 'Chi phí khác' },
]

const TX_LABELS: Record<BudgetTxType, string> = {
  TamUng: 'Tạm ứng',
  ThanhToan: 'Thanh toán',
  HoanUng: 'Hoàn ứng',
}

const ESTIMATE_STATUS: Record<string, { label: string; cls: string }> = {
  Nhap: { label: 'Bản nháp', cls: 'bg-slate-100 text-slate-700' },
  ChoGVHD: { label: 'Chờ GVHD xác nhận', cls: 'bg-amber-100 text-amber-800' },
  ChoKhoa: { label: 'Chờ Khoa duyệt', cls: 'bg-blue-100 text-blue-800' },
  DaDuyet: { label: 'Đã phê duyệt', cls: 'bg-emerald-100 text-emerald-800' },
  TuChoi: { label: 'Bị từ chối', cls: 'bg-rose-100 text-rose-800' },
  ThayThe: { label: 'Đã thay thế', cls: 'bg-slate-100 text-slate-500' },
}

const EXPENSE_STATUS: Record<string, { label: string; cls: string }> = {
  ChoGVHD: { label: 'Chờ GVHD xác nhận', cls: 'bg-amber-100 text-amber-800' },
  ChoKhoa: { label: 'Chờ Khoa duyệt', cls: 'bg-blue-100 text-blue-800' },
  DaDuyet: { label: 'Khoa đã duyệt (chờ chi)', cls: 'bg-indigo-100 text-indigo-800' },
  DaGiaiNgan: { label: 'Đã giải ngân / hoàn tất', cls: 'bg-emerald-100 text-emerald-800' },
  TuChoi: { label: 'Từ chối', cls: 'bg-rose-100 text-rose-800' },
}

export default function BudgetManagementPage({ audience }: { audience: Audience }) {
  const { rounds, roundId, setRoundId, loadingRounds, roundError, reloadRounds } = useRounds()

  const [topics, setTopics] = useState<TopicBudgetListItem[]>([])
  const [selectedTopicId, setSelectedTopicId] = useState(0)
  const [detail, setDetail] = useState<TopicBudgetDetail | null>(null)
  const [roundConfig, setRoundConfig] = useState<RoundBudgetConfig | null>(null)

  const [loading, setLoading] = useState(false)
  const [busyKey, setBusyKey] = useState('')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  // Form cấu hình đợt (Admin - UC-50)
  const [cfgMax, setCfgMax] = useState('5000000')
  const [cfgAdvancePct, setCfgAdvancePct] = useState('50')
  const [cfgRequireSettle, setCfgRequireSettle] = useState(true)
  const [cfgAllowSupplement, setCfgAllowSupplement] = useState(true)
  const [cfgNote, setCfgNote] = useState('')

  // Form lập dự toán (SV - UC-51)
  const [estimateItems, setEstimateItems] = useState<Array<{
    loaiChiPhi: CostCategory
    tenKhoanMuc: string
    soTienDuKien: string
    ghiChu: string
  }>>([{ loaiChiPhi: 'VatTuThietBi', tenKhoanMuc: '', soTienDuKien: '', ghiChu: '' }])
  const [estimateReason, setEstimateReason] = useState('')

  // Form tạo khoản chi (SV - UC-54)
  const [txType, setTxType] = useState<BudgetTxType>('TamUng')
  const [txCategoryId, setTxCategoryId] = useState<string>('')
  const [txAmount, setTxAmount] = useState('')
  const [txDesc, setTxDesc] = useState('')
  const [txLink, setTxLink] = useState('')
  const [txFile, setTxFile] = useState<File | null>(null)

  // Modal/inline quyết định
  const [capInput, setCapInput] = useState('')
  const [decisionNote, setDecisionNote] = useState('')
  const [disburseRef, setDisburseRef] = useState('')

  const loadList = useCallback(async () => {
    if (!roundId) return
    setLoading(true)
    try {
      const [list, cfg] = await Promise.all([
        budgetService.listTopics(roundId),
        budgetService.getRoundConfig(roundId),
      ])
      setTopics(list)
      setRoundConfig(cfg)
      setCfgMax(String(cfg.hanMucToiDaMoiDeTai))
      setCfgAdvancePct(String(cfg.tyLeTamUngToiDa))
      setCfgRequireSettle(cfg.batBuocQuyetToanTruocNghiemThu)
      setCfgAllowSupplement(cfg.choPhepBoSungDuToan)
      setCfgNote(cfg.ghiChu ?? '')
      setSelectedTopicId((prev) => (list.some((x) => x.maDeTai === prev) ? prev : list[0]?.maDeTai ?? 0))
      setError('')
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setLoading(false)
    }
  }, [roundId])

  const loadDetail = useCallback(async (topicId: number) => {
    if (!topicId) {
      setDetail(null)
      return
    }
    try {
      const d = await budgetService.topicDetail(topicId)
      setDetail(d)
      if (d.duToanHienTai && d.duToanHienTai.trangThai === 'Nhap') {
        setEstimateItems(
          d.duToanHienTai.hangMucs.map((h) => ({
            loaiChiPhi: h.loaiChiPhi,
            tenKhoanMuc: h.tenKhoanMuc,
            soTienDuKien: String(h.soTienDuKien),
            ghiChu: h.ghiChu ?? '',
          })),
        )
        setEstimateReason(d.duToanHienTai.lyDo ?? '')
      }
      if (d.duToanHienTai) {
        setCapInput(String(d.duToanHienTai.hanMucDuocCap ?? d.duToanHienTai.tongDuToan))
      }
    } catch (err) {
      setError(getErrorMessage(err))
    }
  }, [])

  useEffect(() => { void loadList() }, [loadList])
  useEffect(() => { void loadDetail(selectedTopicId) }, [selectedTopicId, loadDetail])

  const refreshAll = async () => {
    await loadList()
    if (selectedTopicId) await loadDetail(selectedTopicId)
  }

  const handleSaveRoundConfig = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!roundId) return
    setBusyKey('cfg')
    setError('')
    setNotice('')
    try {
      const saved = await budgetService.upsertRoundConfig(roundId, {
        hanMucToiDaMoiDeTai: Number(cfgMax || 0),
        tyLeTamUngToiDa: Number(cfgAdvancePct || 0),
        batBuocQuyetToanTruocNghiemThu: cfgRequireSettle,
        choPhepBoSungDuToan: cfgAllowSupplement,
        ghiChu: cfgNote.trim() || null,
      })
      setRoundConfig(saved)
      setNotice('Đã lưu cấu hình định mức kinh phí cho Đợt.')
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleSaveEstimate = async (submitNow: boolean) => {
    if (!detail) return
    setBusyKey('estimate')
    setError('')
    setNotice('')
    try {
      await budgetService.saveEstimate(detail.maDeTai, {
        guiDuyetNgay: submitNow,
        lyDo: estimateReason.trim() || null,
        hangMucs: estimateItems.map((it) => ({
          loaiChiPhi: it.loaiChiPhi,
          tenKhoanMuc: it.tenKhoanMuc.trim(),
          soTienDuKien: Number(it.soTienDuKien || 0),
          ghiChu: it.ghiChu.trim() || null,
        })),
      })
      setNotice(submitNow ? 'Đã gửi dự toán kinh phí chờ GVHD xác nhận.' : 'Đã lưu nháp dự toán kinh phí.')
      await refreshAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleEstimateDecision = async (estimateId: number, accept: boolean) => {
    setBusyKey(`est-${estimateId}`)
    setError('')
    setNotice('')
    try {
      if (audience === 'giangvien') {
        await budgetService.supervisorDecideEstimate(estimateId, { chapNhan: accept, lyDo: decisionNote.trim() || null })
      } else {
        await budgetService.facultyDecideEstimate(estimateId, {
          chapNhan: accept,
          hanMucDuocCap: accept ? Number(capInput || 0) : null,
          lyDo: decisionNote.trim() || null,
        })
      }
      setDecisionNote('')
      setNotice(accept ? 'Đã phê duyệt dự toán kinh phí.' : 'Đã từ chối / trả lại dự toán kinh phí.')
      await refreshAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleCreateExpense = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!detail) return
    setBusyKey('expense-create')
    setError('')
    setNotice('')
    try {
      await budgetService.createExpense(
        detail.maDeTai,
        {
          maHangMuc: txCategoryId ? Number(txCategoryId) : null,
          loaiGiaoDich: canRefundAfterStop ? 'HoanUng' : txType,
          soTienDeNghi: Number(txAmount || 0),
          noiDung: txDesc.trim(),
          linkChungTu: txLink.trim() || null,
        },
        txFile,
      )
      setTxAmount('')
      setTxDesc('')
      setTxLink('')
      setTxFile(null)
      setNotice(`Đã gửi đề nghị ${TX_LABELS[txType]} chờ GVHD xác nhận.`)
      await refreshAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleExpenseDecision = async (expenseId: number, accept: boolean, amount?: number) => {
    setBusyKey(`exp-${expenseId}`)
    setError('')
    setNotice('')
    try {
      if (audience === 'giangvien') {
        await budgetService.supervisorDecideExpense(expenseId, { chapNhan: accept, lyDo: decisionNote.trim() || null })
      } else {
        await budgetService.facultyDecideExpense(expenseId, {
          chapNhan: accept,
          soTienDuyet: accept ? amount ?? null : null,
          lyDo: decisionNote.trim() || null,
        })
      }
      setDecisionNote('')
      setNotice(accept ? 'Đã xác nhận / duyệt khoản chi.' : 'Đã từ chối khoản chi.')
      await refreshAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const handleDisburse = async (expenseId: number) => {
    setBusyKey(`disb-${expenseId}`)
    setError('')
    setNotice('')
    try {
      await budgetService.disburseExpense(expenseId, {
        maThamChieuGiaiNgan: disburseRef.trim(),
        ghiChu: decisionNote.trim() || null,
      })
      setDisburseRef('')
      setDecisionNote('')
      setNotice('Đã xác nhận giải ngân minh bạch kèm mã chứng từ.')
      await refreshAll()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey('')
    }
  }

  const approvedEstimate = useMemo(
    () => detail?.lichSuDuToan.find((e) => e.trangThai === 'DaDuyet') ?? null,
    [detail],
  )

  const canRefundAfterStop = Boolean(
    detail &&
      !detail.coTheChinhSua &&
      detail.soCai.tamUngChuaQuyetToan > 0 &&
      ['Rut', 'KhongDuDieuKienBaoVe', 'KhongDatNghiemThu'].includes(detail.trangThaiDeTai),
  )

  const pageMeta = {
    admin: { title: 'Admin · Định mức & theo dõi kinh phí (UC-50)', desc: 'Thiết lập trần kinh phí mỗi đề tài, tỷ lệ tạm ứng tối đa và quy tắc quyết toán theo Đợt.' },
    khoa: { title: 'Khoa · Phê duyệt dự toán & giải ngân kinh phí (UC-53..55)', desc: 'Duyệt hạn mức, phê duyệt tạm ứng/thanh toán/hoàn ứng và kiểm soát quyết toán trước nghiệm thu.' },
    giangvien: { title: 'GVHD · Xác nhận dự toán & khoản chi đề tài (UC-52, UC-54)', desc: 'Kiểm tra tính hợp lý của dự toán và chứng từ chi tiêu của nhóm hướng dẫn.' },
    sinhvien: { title: 'Sinh viên · Dự toán & sổ cái kinh phí đề tài (UC-51, UC-54)', desc: 'Lập dự toán, đề nghị tạm ứng/thanh toán/hoàn ứng kèm chứng từ và theo dõi số dư minh bạch.' },
  }[audience]

  return (
    <div className="space-y-5">
      <PageTitle title={pageMeta.title} description={pageMeta.desc} busy={loading || loadingRounds} onRefresh={() => void reloadRounds()} />

      {(error || roundError) && <p role="alert" className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700">{error || roundError}</p>}
      {notice && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-800">{notice}</p>}

      <div className={card}>
        <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId} />
      </div>

      {/* UC-50: Cấu hình định mức theo Đợt */}
      {audience === 'admin' && roundConfig && (
        <form onSubmit={(e) => void handleSaveRoundConfig(e)} className={`${card} space-y-4`}>
          <h2 className="text-lg font-bold text-slate-900">Cấu hình định mức kinh phí · {roundConfig.tenDot}</h2>
          <div className="grid gap-4 sm:grid-cols-2">
            <label className="text-sm font-medium text-slate-700">
              Trần kinh phí tối đa / đề tài (VNĐ, 0 = không giới hạn)
              <input type="number" min={0} step={50000} className={`${field} mt-1`} value={cfgMax} onChange={(e) => setCfgMax(e.target.value)} />
            </label>
            <label className="text-sm font-medium text-slate-700">
              Tỷ lệ tạm ứng tối đa (% hạn mức được cấp)
              <input type="number" min={0} max={100} step={1} className={`${field} mt-1`} value={cfgAdvancePct} onChange={(e) => setCfgAdvancePct(e.target.value)} />
            </label>
          </div>
          <div className="flex flex-wrap gap-6 text-sm text-slate-700">
            <label className="inline-flex items-center gap-2">
              <input type="checkbox" checked={cfgRequireSettle} onChange={(e) => setCfgRequireSettle(e.target.checked)} />
              Bắt buộc quyết toán &amp; hoàn ứng xong trước khi Nghiệm thu đạt
            </label>
            <label className="inline-flex items-center gap-2">
              <input type="checkbox" checked={cfgAllowSupplement} onChange={(e) => setCfgAllowSupplement(e.target.checked)} />
              Cho phép lập dự toán bổ sung sau khi đã duyệt
            </label>
          </div>
          <label className="block text-sm font-medium text-slate-700">
            Ghi chú quy định kinh phí
            <input className={`${field} mt-1`} value={cfgNote} onChange={(e) => setCfgNote(e.target.value)} placeholder="VD: Hóa đơn điện tử hợp lệ, hoàn ứng trong vòng 15 ngày..." />
          </label>
          <button type="submit" className={primary} disabled={busyKey === 'cfg'}>Lưu cấu hình kinh phí Đợt</button>
        </form>
      )}

      {/* Bảng tổng hợp đề tài */}
      <section className={`${card} space-y-3`}>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="text-lg font-bold text-slate-900">Danh sách kinh phí đề tài đang thực hiện ({topics.length})</h2>
          {(audience === 'khoa' || audience === 'admin') && roundId > 0 && topics.length > 0 && (
            <button
              type="button"
              className={secondary}
              onClick={() => void budgetService.exportRoundPdf(roundId).catch((err) => setError(getErrorMessage(err)))}
            >
              Xuất báo cáo kinh phí Đợt (PDF)
            </button>
          )}
        </div>
        {topics.length === 0 ? (
          <Empty text="Chưa có đề tài nào bước vào giai đoạn thực hiện trong đợt này." />
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200">
              <thead className="bg-slate-50">
                <tr>
                  <th className={th}>Đề tài</th>
                  <th className={th}>Trạng thái</th>
                  <th className={th}>Hạn mức cấp</th>
                  <th className={th}>Đã chi thực tế</th>
                  <th className={th}>Đang chờ</th>
                  <th className={th}>Còn lại</th>
                  <th className={th}>Tạm ứng treo</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {topics.map((item) => (
                  <tr
                    key={item.maDeTai}
                    onClick={() => setSelectedTopicId(item.maDeTai)}
                    className={`cursor-pointer hover:bg-blue-50/50 ${selectedTopicId === item.maDeTai ? 'bg-blue-50/80' : ''}`}
                  >
                    <td className={td}>
                      <span className="font-semibold text-blue-800">{topicCode(item.maDeTai)}</span> · {item.tenDeTai}
                      {item.tenGVHD && <div className="text-xs text-slate-500">GVHD: {item.tenGVHD}</div>}
                    </td>
                    <td className={td}><span className={badge}>{statusInfo(item.trangThaiDeTai).label}</span></td>
                    <td className={`${td} tabular-nums font-medium`}>{money(item.hanMucDuocCap)}</td>
                    <td className={`${td} tabular-nums`}>{money(item.tongDaChiThucTe)}</td>
                    <td className={`${td} tabular-nums`}>{money(item.tongDangChoDuyet)}</td>
                    <td className={`${td} tabular-nums font-semibold text-emerald-700`}>{money(item.conLaiKhaDung)}</td>
                    <td className={`${td} tabular-nums ${item.tamUngChuaQuyetToan > 0 ? 'font-semibold text-amber-700' : ''}`}>
                      {money(item.tamUngChuaQuyetToan)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {/* Chi tiết sổ cái & thao tác theo đề tài */}
      {detail && (
        <div className="space-y-5">
          <div className="grid gap-3 sm:grid-cols-4">
            <Metric label="Hạn mức được cấp" value={money(detail.soCai.hanMucDuocCap)} note={`Trần Đợt: ${detail.cauHinhDot.hanMucToiDaMoiDeTai > 0 ? money(detail.cauHinhDot.hanMucToiDaMoiDeTai) : 'Không giới hạn'}`} />
            <Metric label="Đã chi thực tế" value={money(detail.soCai.tongDaChiThucTe)} note={`Tạm ứng: ${money(detail.soCai.tongTamUngDaGiaiNgan)} · TT: ${money(detail.soCai.tongThanhToanDaGiaiNgan)}`} />
            <Metric label="Còn lại khả dụng" value={money(detail.soCai.conLaiKhaDung)} note={`Đang chờ duyệt: ${money(detail.soCai.tongDangChoDuyet)}`} />
            <Metric label="Tạm ứng chưa quyết toán" value={money(detail.soCai.tamUngChuaQuyetToan)} note={`Trần tạm ứng: ${detail.cauHinhDot.tyLeTamUngToiDa}%`} />
          </div>

          {detail.lyDoChanQuyetToan.length > 0 && (
            <Callout>
              <b>Lưu ý quyết toán trước Nghiệm thu:</b> {detail.lyDoChanQuyetToan.join(' · ')}
            </Callout>
          )}

          {!detail.coTheChinhSua && (
            <Callout>Đề tài đã chuyển sang giai đoạn lưu trữ/nghiệm thu hoặc kết thúc: dữ liệu kinh phí ở chế độ chỉ đọc.</Callout>
          )}

          {/* Dự toán kinh phí */}
          <section className={`${card} space-y-4`}>
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h3 className="text-lg font-bold text-slate-900">
                Dự toán kinh phí {detail.duToanHienTai ? `(v${detail.duToanHienTai.phienBan})` : ''}
              </h3>
              <div className="flex flex-wrap items-center gap-2">
                {detail.duToanHienTai && (
                  <span className={`rounded-full px-3 py-1 text-xs font-semibold ${(ESTIMATE_STATUS[detail.duToanHienTai.trangThai] ?? ESTIMATE_STATUS.Nhap).cls}`}>
                    {(ESTIMATE_STATUS[detail.duToanHienTai.trangThai] ?? ESTIMATE_STATUS.Nhap).label}
                  </span>
                )}
                <button
                  type="button"
                  className={secondary}
                  onClick={() => void budgetService.exportTopicPdf(detail.maDeTai).catch((err) => setError(getErrorMessage(err)))}
                >
                  Tải bảng quyết toán PDF
                </button>
              </div>
            </div>

            {detail.duToanHienTai && (
              <div className="space-y-2 rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm">
                <p>
                  Tổng dự toán: <b>{money(detail.duToanHienTai.tongDuToan)}</b> · Hạn mức được cấp:{' '}
                  <b>{money(detail.duToanHienTai.hanMucDuocCap)}</b> · Người lập: {detail.duToanHienTai.tenNguoiTao}
                </p>
                {detail.duToanHienTai.lyDo && <p className="text-slate-600">Ghi chú / Lý do: {detail.duToanHienTai.lyDo}</p>}
                <ul className="list-disc pl-5 space-y-1">
                  {detail.duToanHienTai.hangMucs.map((h) => (
                    <li key={h.maHangMuc}>
                      [{COST_CATEGORIES.find((c) => c.value === h.loaiChiPhi)?.label ?? h.loaiChiPhi}] <b>{h.tenKhoanMuc}</b>: {money(h.soTienDuKien)}
                      {h.ghiChu ? ` (${h.ghiChu})` : ''}
                    </li>
                  ))}
                </ul>

                {/* Duyệt dự toán cho GVHD / Khoa */}
                {detail.coTheChinhSua &&
                  ((audience === 'giangvien' && detail.duToanHienTai.trangThai === 'ChoGVHD') ||
                    (audience === 'khoa' && detail.duToanHienTai.trangThai === 'ChoKhoa')) && (
                    <div className="mt-3 space-y-3 border-t border-slate-200 pt-3">
                      <div className="grid gap-3 sm:grid-cols-2">
                        {audience === 'khoa' && (
                          <label className="text-sm font-medium text-slate-700">
                            Hạn mức cấp chính thức (VNĐ)
                            <input type="number" min={1} className={`${field} mt-1`} value={capInput} onChange={(e) => setCapInput(e.target.value)} />
                          </label>
                        )}
                        <label className="text-sm font-medium text-slate-700">
                          Nhận xét / Lý do (bắt buộc nếu từ chối)
                          <input className={`${field} mt-1`} value={decisionNote} onChange={(e) => setDecisionNote(e.target.value)} placeholder="Nhập nhận xét hoặc lý do..." />
                        </label>
                      </div>
                      <div className="flex gap-2">
                        <button type="button" className={primary} disabled={busyKey === `est-${detail.duToanHienTai.maDuToan}`}
                          onClick={() => void handleEstimateDecision(detail.duToanHienTai!.maDuToan, true)}>
                          {audience === 'giangvien' ? 'Xác nhận chuyển Khoa' : 'Phê duyệt cấp hạn mức'}
                        </button>
                        <button type="button" className={secondary} disabled={busyKey === `est-${detail.duToanHienTai.maDuToan}`}
                          onClick={() => void handleEstimateDecision(detail.duToanHienTai!.maDuToan, false)}>
                          Từ chối / Trả lại
                        </button>
                      </div>
                    </div>
                  )}
              </div>
            )}

            {/* Form lập dự toán (CNĐT) */}
            {audience === 'sinhvien' && detail.coTheChinhSua &&
              (!detail.duToanHienTai || !['ChoGVHD', 'ChoKhoa'].includes(detail.duToanHienTai.trangThai)) &&
              (!approvedEstimate || detail.cauHinhDot.choPhepBoSungDuToan) && (
                <div className="space-y-3 rounded-xl border border-dashed border-slate-300 p-4">
                  <p className="text-sm font-semibold text-slate-800">
                    {approvedEstimate ? 'Lập dự toán bổ sung / điều chỉnh' : 'Lập dự toán kinh phí đề tài'}
                  </p>
                  {estimateItems.map((it, idx) => (
                    <div key={idx} className="grid gap-2 sm:grid-cols-[180px_1fr_150px_1fr_auto]">
                      <select className={field} value={it.loaiChiPhi} onChange={(e) => {
                        const next = [...estimateItems]; next[idx].loaiChiPhi = e.target.value as CostCategory; setEstimateItems(next)
                      }}>
                        {COST_CATEGORIES.map((c) => <option key={c.value} value={c.value}>{c.label}</option>)}
                      </select>
                      <input className={field} placeholder="Tên khoản mục *" value={it.tenKhoanMuc} onChange={(e) => {
                        const next = [...estimateItems]; next[idx].tenKhoanMuc = e.target.value; setEstimateItems(next)
                      }} />
                      <input type="number" min={1} className={field} placeholder="Số tiền (đ) *" value={it.soTienDuKien} onChange={(e) => {
                        const next = [...estimateItems]; next[idx].soTienDuKien = e.target.value; setEstimateItems(next)
                      }} />
                      <input className={field} placeholder="Ghi chú" value={it.ghiChu} onChange={(e) => {
                        const next = [...estimateItems]; next[idx].ghiChu = e.target.value; setEstimateItems(next)
                      }} />
                      {estimateItems.length > 1 && (
                        <button type="button" className={secondary} onClick={() => setEstimateItems(estimateItems.filter((_, i) => i !== idx))}>Xóa</button>
                      )}
                    </div>
                  ))}
                  <input className={field} placeholder="Lý do / thuyết minh dự toán (nếu có)" value={estimateReason} onChange={(e) => setEstimateReason(e.target.value)} />
                  <div className="flex flex-wrap gap-2">
                    <button type="button" className={secondary} onClick={() => setEstimateItems([...estimateItems, { loaiChiPhi: 'Khac', tenKhoanMuc: '', soTienDuKien: '', ghiChu: '' }])}>
                      + Thêm hạng mục
                    </button>
                    <button type="button" className={secondary} disabled={busyKey === 'estimate'} onClick={() => void handleSaveEstimate(false)}>
                      Lưu nháp
                    </button>
                    <button type="button" className={primary} disabled={busyKey === 'estimate'} onClick={() => void handleSaveEstimate(true)}>
                      Gửi GVHD xác nhận
                    </button>
                  </div>
                </div>
              )}
          </section>

          {/* Khoản chi / Tạm ứng / Thanh toán / Hoàn ứng */}
          <section className={`${card} space-y-4`}>
            <h3 className="text-lg font-bold text-slate-900">Lịch sử tạm ứng, thanh toán &amp; hoàn ứng ({detail.khoanChis.length})</h3>

            {audience === 'sinhvien' && (detail.coTheChinhSua || canRefundAfterStop) && approvedEstimate && (
              <form onSubmit={(e) => void handleCreateExpense(e)} className="space-y-3 rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="text-sm font-semibold text-slate-800">
                  {canRefundAfterStop ? 'Tạo đề nghị hoàn ứng thu hồi tạm ứng' : 'Tạo đề nghị chi / tạm ứng / hoàn ứng mới'}
                </p>
                <div className="grid gap-3 sm:grid-cols-3">
                  <label className="text-sm font-medium text-slate-700">
                    Loại giao dịch
                    <select className={`${field} mt-1`} value={canRefundAfterStop ? 'HoanUng' : txType} onChange={(e) => setTxType(e.target.value as BudgetTxType)}>
                      {!canRefundAfterStop && <option value="TamUng">Tạm ứng</option>}
                      {!canRefundAfterStop && <option value="ThanhToan">Thanh toán (bắt buộc chứng từ)</option>}
                      <option value="HoanUng">Hoàn ứng (bắt buộc chứng từ)</option>
                    </select>
                  </label>
                  <label className="text-sm font-medium text-slate-700">
                    Thuộc hạng mục dự toán
                    <select className={`${field} mt-1`} value={txCategoryId} onChange={(e) => setTxCategoryId(e.target.value)}>
                      <option value="">-- Không gắn hạng mục cụ thể --</option>
                      {approvedEstimate.hangMucs.map((h) => (
                        <option key={h.maHangMuc} value={h.maHangMuc}>{h.tenKhoanMuc} ({money(h.soTienDuKien)})</option>
                      ))}
                    </select>
                  </label>
                  <label className="text-sm font-medium text-slate-700">
                    Số tiền đề nghị (VNĐ) *
                    <input type="number" min={1} className={`${field} mt-1`} value={txAmount} onChange={(e) => setTxAmount(e.target.value)} required />
                  </label>
                </div>
                <div className="grid gap-3 sm:grid-cols-3">
                  <label className="text-sm font-medium text-slate-700 sm:col-span-2">
                    Nội dung chi tiêu / diễn giải *
                    <input className={`${field} mt-1`} value={txDesc} onChange={(e) => setTxDesc(e.target.value)} required placeholder="VD: Mua GPU cloud credit tháng 12 phục vụ huấn luyện mô hình" />
                  </label>
                  <label className="text-sm font-medium text-slate-700">
                    Link chứng từ (hoặc tải tệp)
                    <input className={`${field} mt-1`} value={txLink} onChange={(e) => setTxLink(e.target.value)} placeholder="https://..." />
                  </label>
                </div>
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <input type="file" accept=".pdf,.png,.jpg,.jpeg,.docx,.xlsx" onChange={(e) => setTxFile(e.target.files?.[0] ?? null)} className="text-xs text-slate-600" />
                  <button type="submit" className={primary} disabled={busyKey === 'expense-create'}>Gửi đề nghị kinh phí</button>
                </div>
              </form>
            )}

            {detail.khoanChis.length === 0 ? (
              <Empty text="Chưa có khoản tạm ứng, thanh toán hay hoàn ứng nào." />
            ) : (
              <div className="space-y-3">
                {(audience === 'giangvien' || audience === 'khoa') && (detail.coTheChinhSua || canRefundAfterStop) && (
                  <div className="grid gap-3 sm:grid-cols-2">
                    <input className={field} value={decisionNote} onChange={(e) => setDecisionNote(e.target.value)} placeholder="Lý do / ghi chú khi duyệt hoặc từ chối..." />
                    {audience === 'khoa' && (
                      <input className={field} value={disburseRef} onChange={(e) => setDisburseRef(e.target.value)} placeholder="Mã chứng từ / UNC (để trống hệ thống tự sinh)..." />
                    )}
                  </div>
                )}

                <div className="overflow-x-auto">
                  <table className="min-w-full divide-y divide-slate-200">
                    <thead className="bg-slate-50">
                      <tr>
                        <th className={th}>Giao dịch</th>
                        <th className={th}>Nội dung &amp; Chứng từ</th>
                        <th className={th}>Số tiền</th>
                        <th className={th}>Trạng thái</th>
                        <th className={th}>Thao tác</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {detail.khoanChis.map((exp) => {
                        const st = EXPENSE_STATUS[exp.trangThai] ?? EXPENSE_STATUS.ChoGVHD
                        return (
                          <tr key={exp.maKhoanChi}>
                            <td className={td}>
                              <span className="font-semibold text-slate-900">{TX_LABELS[exp.loaiGiaoDich]}</span>
                              <div className="text-xs text-slate-500">{dateTime(exp.ngayTao)}</div>
                            </td>
                            <td className={td}>
                              <div className="font-medium text-slate-900">{exp.noiDung}</div>
                              <div className="text-xs text-slate-500">
                                Người gửi: {exp.tenNguoiDeNghi}
                                {exp.tenHangMuc ? ` · Hạng mục: ${exp.tenHangMuc}` : ''}
                                {exp.maThamChieuGiaiNgan ? ` · Mã CT: ${exp.maThamChieuGiaiNgan}` : ''}
                              </div>
                              {exp.lyDoTuChoi && <div className="text-xs text-rose-700">Lý do từ chối: {exp.lyDoTuChoi}</div>}
                              {exp.maTaiLieuChungTu && (
                                <button type="button" className="mt-1 text-xs font-semibold text-blue-700 hover:underline"
                                  onClick={() => void budgetService.openReceipt(exp.maTaiLieuChungTu!)}>
                                  Xem chứng từ đính kèm
                                </button>
                              )}
                            </td>
                            <td className={`${td} tabular-nums`}>
                              <div>Đề nghị: <b>{money(exp.soTienDeNghi)}</b></div>
                              {exp.soTienDuyet !== null && <div className="text-xs text-emerald-700">Duyệt: {money(exp.soTienDuyet)}</div>}
                            </td>
                            <td className={td}>
                              <span className={`rounded-full px-2.5 py-1 text-xs font-semibold ${st.cls}`}>{st.label}</span>
                            </td>
                            <td className={td}>
                              <div className="flex flex-wrap gap-1.5">
                                {(detail.coTheChinhSua || (canRefundAfterStop && exp.loaiGiaoDich === 'HoanUng')) && audience === 'giangvien' && exp.trangThai === 'ChoGVHD' && (
                                  <>
                                    <button type="button" className={primary} disabled={busyKey === `exp-${exp.maKhoanChi}`}
                                      onClick={() => void handleExpenseDecision(exp.maKhoanChi, true)}>Xác nhận</button>
                                    <button type="button" className={secondary} disabled={busyKey === `exp-${exp.maKhoanChi}`}
                                      onClick={() => void handleExpenseDecision(exp.maKhoanChi, false)}>Từ chối</button>
                                  </>
                                )}
                                {(detail.coTheChinhSua || (canRefundAfterStop && exp.loaiGiaoDich === 'HoanUng')) && audience === 'khoa' && exp.trangThai === 'ChoKhoa' && (
                                  <>
                                    <button type="button" className={primary} disabled={busyKey === `exp-${exp.maKhoanChi}`}
                                      onClick={() => void handleExpenseDecision(exp.maKhoanChi, true, exp.soTienDeNghi)}>Duyệt chi</button>
                                    <button type="button" className={secondary} disabled={busyKey === `exp-${exp.maKhoanChi}`}
                                      onClick={() => void handleExpenseDecision(exp.maKhoanChi, false)}>Từ chối</button>
                                  </>
                                )}
                                {(detail.coTheChinhSua || (canRefundAfterStop && exp.loaiGiaoDich === 'HoanUng')) && audience === 'khoa' && exp.trangThai === 'DaDuyet' && (
                                  <button type="button" className={primary} disabled={busyKey === `disb-${exp.maKhoanChi}`}
                                    onClick={() => void handleDisburse(exp.maKhoanChi)}>Xác nhận giải ngân</button>
                                )}
                              </div>
                            </td>
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>
              </div>
            )}
          </section>
        </div>
      )}
    </div>
  )
}
