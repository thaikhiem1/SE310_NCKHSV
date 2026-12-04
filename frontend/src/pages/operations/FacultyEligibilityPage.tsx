import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import Modal from '../../components/common/Modal'
import { ReasonDialog } from '../../components/kanban/KanbanForms'
import {
  FINAL_REPORT_STATUS, FINAL_VERDICT, SCORE_STATE, finalReportService, type EligibilityItem, type EligibilityPage, type ExtendMilestone, type ScoreType,
} from '../../services/finalReportService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, RoundFilter, badge, card, dateTime, field, primary, secondary, td, th, toIso, useRounds } from './OperationsUI'

const MILESTONE_LABEL: Record<ExtendMilestone, string> = {
  BaoCaoCuoiKy: 'Hạn nộp báo cáo cuối kỳ',
  ChamGVHD: 'Hạn duyệt và chấm của GVHD',
  ChamGVPB: 'Hạn chấm của GVPB',
}

/** Mốc nào được gia hạn theo trạng thái đề tài (khớp FinalReportPolicy.CanExtend ở backend). */
function extendable(status: string): ExtendMilestone[] {
  if (status === 'DangThucHien') return ['BaoCaoCuoiKy']
  if (status === 'ChoGVHDDuyetBaoCaoCuoiKy') return ['BaoCaoCuoiKy', 'ChamGVHD']
  if (status === 'ChoChamBaoCaoCuoiKy') return ['ChamGVHD', 'ChamGVPB']
  return []
}

function currentDeadline(item: EligibilityItem, moc: ExtendMilestone) {
  return moc === 'BaoCaoCuoiKy' ? item.hanNop : moc === 'ChamGVHD' ? item.hanChamGVHD : item.hanChamGVPB
}

function ExtendDialog({ item, onClose, onDone }: { item: EligibilityItem; onClose: () => void; onDone: () => Promise<void> }) {
  const options = extendable(item.trangThaiDeTai)
  const [moc, setMoc] = useState<ExtendMilestone>(options[0])
  const [until, setUntil] = useState('')
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!until || !reason.trim()) { setError('Cần nhập hạn mới và lý do.'); return }
    setBusy(true); setError('')
    try {
      await finalReportService.extend(item.maDeTai, moc, toIso(until), reason.trim())
      toast.success('Đã gia hạn.')
      onClose(); await onDone()
    } catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }
  const current = currentDeadline(item, moc)
  return (
    <Modal open title={`Gia hạn · ${item.tenDeTai}`} onClose={onClose}>
      <form onSubmit={submit} className="space-y-3">
        <label className="block text-sm font-medium text-slate-700">Mốc cần gia hạn
          <select className={`${field} mt-1`} value={moc} onChange={e => setMoc(e.target.value as ExtendMilestone)}>
            {options.map(o => <option key={o} value={o}>{MILESTONE_LABEL[o]}</option>)}
          </select>
        </label>
        <p className="text-sm text-slate-600">Hạn hiện tại: <strong>{dateTime(current)}</strong>. Hạn mới phải muộn hơn và không vượt ngày kết thúc của đợt.</p>
        <label className="block text-sm font-medium text-slate-700">Hạn mới
          <input type="datetime-local" className={`${field} mt-1`} value={until} onChange={e => setUntil(e.target.value)} required />
        </label>
        <label className="block text-sm font-medium text-slate-700">Lý do gia hạn <span className="text-rose-600">(bắt buộc)</span>
          <textarea className={`${field} mt-1`} rows={3} maxLength={2000} value={reason} onChange={e => setReason(e.target.value)} />
        </label>
        {error && <p role="alert" className="rounded-lg bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p>}
        <div className="flex justify-end gap-2">
          <button type="button" className={secondary} onClick={onClose}>Hủy</button>
          <button type="submit" className={primary} disabled={busy}>{busy ? 'Đang lưu...' : 'Gia hạn'}</button>
        </div>
      </form>
    </Modal>
  )
}

/** Duyệt cho bảo vệ: lý do bắt buộc khi hai điểm lệch nhau vượt ngưỡng của đợt, còn lại là tùy chọn. */
function ApproveDialog({ item, threshold, passScore, onClose, onDone }: { item: EligibilityItem; threshold: number; passScore: number; onClose: () => void; onDone: () => Promise<void> }) {
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (item.canLyDo && !reason.trim()) { setError('Cần nhập lý do khi duyệt trường hợp này.'); return }
    setBusy(true); setError('')
    try {
      await finalReportService.approveDefense(item.maDeTai, reason.trim())
      toast.success('Đã duyệt đề tài đủ điều kiện bảo vệ.')
      onClose(); await onDone()
    } catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }
  return (
    <Modal open title={`Duyệt cho bảo vệ · ${item.tenDeTai}`} onClose={onClose}>
      <form onSubmit={submit} className="space-y-3">
        <p className="text-sm text-slate-700">
          Điểm GVHD <strong className="tabular-nums">{item.diemGVHD?.toFixed(2)}</strong> · điểm GVPB <strong className="tabular-nums">{item.diemGVPB?.toFixed(2)}</strong>
          {item.doLech !== null && <> · lệch <strong className="tabular-nums">{item.doLech.toFixed(2)}</strong> (ngưỡng {threshold.toFixed(2)}, điểm đạt {passScore.toFixed(2)})</>}
        </p>
        {item.ketLuan && item.ketLuan !== 'DongThuan' && <p role="status" className="rounded-lg border border-amber-300 bg-amber-50 px-3 py-2 text-sm text-amber-900">{FINAL_VERDICT[item.ketLuan].hint} Hãy xem lại nhận xét của cả hai người chấm, hoặc mở khóa điểm để chấm lại.</p>}
        <label className="block text-sm font-medium text-slate-700">Lý do duyệt {item.canLyDo ? <span className="text-rose-600">(bắt buộc)</span> : <span className="text-slate-500">(tùy chọn)</span>}
          <textarea className={`${field} mt-1`} rows={3} maxLength={2000} value={reason} onChange={e => setReason(e.target.value)} />
        </label>
        {error && <p role="alert" className="rounded-lg bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p>}
        <div className="flex justify-end gap-2">
          <button type="button" className={secondary} onClick={onClose}>Hủy</button>
          <button type="submit" className={primary} disabled={busy}>{busy ? 'Đang lưu...' : 'Duyệt cho bảo vệ'}</button>
        </div>
      </form>
    </Modal>
  )
}

/** Mở khóa điểm đã chốt của một người để chấm lại; điểm cũ được ghi vào nhật ký hệ thống. */
function ReopenDialog({ item, onClose, onDone }: { item: EligibilityItem; onClose: () => void; onDone: () => Promise<void> }) {
  const [type, setType] = useState<ScoreType>('DiemGVPB')
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!reason.trim()) { setError('Cần nhập lý do mở khóa.'); return }
    setBusy(true); setError('')
    try {
      const result = await finalReportService.reopenScore(item.maDeTai, type, reason.trim())
      if (result.canGradeNow) toast.success(result.message); else toast.warning(result.message)
      onClose(); await onDone()
    } catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }
  return (
    <Modal open title={`Mở khóa điểm · ${item.tenDeTai}`} onClose={onClose}>
      <form onSubmit={submit} className="space-y-3">
        <label className="block text-sm font-medium text-slate-700">Điểm cần chấm lại
          <select className={`${field} mt-1`} value={type} onChange={e => setType(e.target.value as ScoreType)}>
            <option value="DiemGVPB">GVPB (báo cáo){item.gvpb ? ` · ${item.gvpb}` : ''}</option>
            <option value="DiemGVHD">GVHD (quá trình){item.gvhd ? ` · ${item.gvhd}` : ''}</option>
          </select>
        </label>
        <p className="text-sm text-slate-600">Điểm và nhận xét cũ được giữ làm bản nháp để người chấm xem lại và chốt lần nữa. Giá trị đã chốt được ghi vào nhật ký hệ thống.</p>
        <label className="block text-sm font-medium text-slate-700">Lý do <span className="text-rose-600">(bắt buộc)</span>
          <textarea className={`${field} mt-1`} rows={3} maxLength={2000} value={reason} onChange={e => setReason(e.target.value)} />
        </label>
        {error && <p role="alert" className="rounded-lg bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p>}
        <div className="flex justify-end gap-2">
          <button type="button" className={secondary} onClick={onClose}>Hủy</button>
          <button type="submit" className={primary} disabled={busy}>{busy ? 'Đang lưu...' : 'Mở khóa'}</button>
        </div>
      </form>
    </Modal>
  )
}

const dueLine =(label: string, value: string | null, extended: boolean, overdue: boolean) => (
  <p className={overdue ? 'font-semibold text-rose-700' : 'text-slate-600'}>{label}: {dateTime(value)}{extended ? ' (đã gia hạn)' : ''}{overdue ? ' · quá hạn' : ''}</p>
)

/**
 * K08: Khoa xét điều kiện bảo vệ. Theo dõi nộp báo cáo, duyệt của GVHD và hai điểm (GVHD, GVPB). Đề tài đủ hai điểm chốt KHÔNG tự
 * chuyển: Khoa duyệt cho bảo vệ (lệch điểm vượt ngưỡng của đợt thì bắt buộc ghi lý do), mở khóa điểm để chấm lại, hoặc xác định không
 * đủ điều kiện (kết thúc, không cấm đăng ký). Quá hạn thì Khoa gia hạn riêng từng đề tài.
 */
export default function FacultyEligibilityPage() {
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const [page, setPage] = useState<EligibilityPage | null>(null)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  const [search, setSearch] = useState('')
  const [extending, setExtending] = useState<EligibilityItem | null>(null)
  const [declaring, setDeclaring] = useState<EligibilityItem | null>(null)
  const [approving, setApproving] = useState<EligibilityItem | null>(null)
  const [reopening, setReopening] = useState<EligibilityItem | null>(null)

  const load = useCallback(async () => {
    if (!roundId) return
    setPending(true); setError('')
    try { setPage(await finalReportService.eligibility(roundId)) }
    catch (e) { setError(getErrorMessage(e)) }
    finally { setPending(false) }
  }, [roundId])
  useEffect(() => { void load() }, [load])

  const rows = useMemo(() => {
    const term = search.trim().toLowerCase()
    return (page?.items ?? []).filter(i => !term || i.tenDeTai.toLowerCase().includes(term) || String(i.maDeTai).includes(term))
  }, [page, search])
  const summary = page?.tongHop

  return (
    <div className="space-y-5">
      <PageTitle title="Điều kiện bảo vệ" description="Theo dõi báo cáo cuối kỳ, duyệt của GVHD và điểm GVHD, GVPB. Đủ hai điểm thì Khoa duyệt cho bảo vệ, đề tài không tự chuyển." onRefresh={() => void load()} busy={pending} />
      <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId} />
      {(roundError || error) && <Callout>{roundError || error}</Callout>}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-6">
        <Metric label="Đang theo dõi" value={summary?.tong ?? '—'} />
        <Metric label="Chưa nộp / nộp lại" value={summary?.chuaNop ?? '—'} />
        <Metric label="Chờ GVHD duyệt" value={summary?.choDuyet ?? '—'} />
        <Metric label="Chờ chấm điểm" value={summary?.choCham ?? '—'} />
        <Metric label="Chờ Khoa duyệt" value={summary?.choKhoaDuyet ?? '—'} note={page ? `Điểm đạt ${page.diemDat.toFixed(2)} · ngưỡng lệch ${page.nguongChenhLech.toFixed(2)}` : undefined} />
        <Metric label="Đủ điều kiện bảo vệ" value={summary?.duDieuKien ?? '—'} note={summary && summary.quaHan > 0 ? `${summary.quaHan} đề tài quá hạn` : undefined} />
      </div>

      <label className="block max-w-md text-sm font-medium text-slate-700">Tìm đề tài
        <input className={`${field} mt-1`} value={search} placeholder="Tên hoặc mã đề tài" onChange={e => setSearch(e.target.value)} />
      </label>

      <div className={`${card} overflow-x-auto`}>
        <table className="min-w-[1080px] w-full">
          <thead><tr className="border-b border-slate-200">
            <th className={th}>Đề tài</th><th className={th}>Trạng thái</th><th className={th}>Báo cáo cuối kỳ</th><th className={th}>Hạn</th><th className={th}>Điểm</th><th className={th}>Thao tác</th>
          </tr></thead>
          <tbody className="divide-y divide-slate-100">
            {rows.map(x => {
              const report = FINAL_REPORT_STATUS[x.trangThaiBaoCao]
              return (
                <tr key={x.maDeTai} className="align-top">
                  <td className={td}>
                    <Link className="font-semibold text-blue-700 hover:underline" to={`/topics/${x.maDeTai}`}>#{x.maDeTai} · {x.tenDeTai}</Link>
                    <p className="mt-1 text-xs text-slate-500">Nhóm: {x.truongNhom}</p>
                    <p className="text-xs text-slate-500">GVHD: {x.gvhd || '—'} · GVPB: {x.gvpb ?? 'chưa phân công'}</p>
                  </td>
                  <td className={td}><span className={badge}>{topicStatusLabel(x.trangThaiDeTai)}</span></td>
                  <td className={td}>
                    <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${report.chip}`}>{report.label}</span>
                    <p className="mt-1 text-xs text-slate-500">Đã nộp {x.soLanNop}/{x.soLanToiDa} lần{x.nopMuon ? ' · nộp muộn' : ''}</p>
                  </td>
                  <td className={`${td} whitespace-nowrap text-xs`}>
                    {dueLine('Nộp', x.hanNop, x.giaHanNop, x.quaHanNop)}
                    {dueLine('GVHD', x.hanChamGVHD, x.giaHanChamGVHD, x.quaHanCham && x.trangThaiDiemGVHD !== 'DaChot')}
                    {dueLine('GVPB', x.hanChamGVPB, x.giaHanChamGVPB, x.quaHanCham && x.trangThaiDiemGVPB !== 'DaChot')}
                  </td>
                  <td className={`${td} whitespace-nowrap text-xs`}>
                    <p>GVHD: <span className={`rounded-full px-2 py-0.5 font-semibold ${SCORE_STATE[x.trangThaiDiemGVHD].chip}`}>{SCORE_STATE[x.trangThaiDiemGVHD].label}</span>{x.diemGVHD !== null && <strong className="ml-1 tabular-nums">{x.diemGVHD.toFixed(2)}</strong>}</p>
                    <p className="mt-1">GVPB: <span className={`rounded-full px-2 py-0.5 font-semibold ${SCORE_STATE[x.trangThaiDiemGVPB].chip}`}>{SCORE_STATE[x.trangThaiDiemGVPB].label}</span>{x.diemGVPB !== null && <strong className="ml-1 tabular-nums">{x.diemGVPB.toFixed(2)}</strong>}</p>
                    {x.doLech !== null && x.ketLuan && (
                      <p className="mt-1" title={FINAL_VERDICT[x.ketLuan].hint}>
                        <span className={`rounded-full px-2 py-0.5 font-semibold ${FINAL_VERDICT[x.ketLuan].chip}`}>{FINAL_VERDICT[x.ketLuan].label}</span>
                        <span className="ml-1 text-slate-600">lệch {x.doLech.toFixed(2)}</span>
                      </p>
                    )}
                  </td>
                  <td className={td}>
                    {x.choKhoaDuyet && <span className="font-semibold text-blue-700">Chờ Khoa duyệt</span>}
                    {x.duDieuKien && <span className="font-semibold text-emerald-700">Đủ điều kiện</span>}
                    {x.trangThaiDeTai === 'KhongDuDieuKienBaoVe' && <span className="font-semibold text-rose-700">Không đủ điều kiện</span>}
                    <div className="mt-1 flex flex-wrap gap-1.5">
                      {x.coTheDuyet && <button className={`${primary} !px-3 !py-1.5`} onClick={() => setApproving(x)}>Duyệt cho bảo vệ</button>}
                      {x.coTheMoKhoa && <button className={`${secondary} !px-3 !py-1.5`} onClick={() => setReopening(x)}>Mở khóa điểm</button>}
                      {x.coTheGiaHan && <button className={`${secondary} !px-3 !py-1.5`} onClick={() => setExtending(x)}>Gia hạn</button>}
                      {x.coTheKhongDuDieuKien && <button className="rounded-xl border border-rose-300 bg-white px-3 py-1.5 text-sm font-semibold text-rose-700 hover:bg-rose-50" onClick={() => setDeclaring(x)}>Không đủ điều kiện</button>}
                    </div>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
        {!pending && rows.length === 0 && <Empty text="Chưa có đề tài nào ở giai đoạn báo cáo cuối kỳ trong đợt này." />}
      </div>

      {extending && <ExtendDialog item={extending} onClose={() => setExtending(null)} onDone={load} />}
      {approving && <ApproveDialog item={approving} threshold={page?.nguongChenhLech ?? 0} passScore={page?.diemDat ?? 0} onClose={() => setApproving(null)} onDone={load} />}
      {reopening && <ReopenDialog item={reopening} onClose={() => setReopening(null)} onDone={load} />}
      {declaring && (
        <ReasonDialog open title={`Không đủ điều kiện bảo vệ · ${declaring.tenDeTai}`} label="Lý do" confirmLabel="Xác định không đủ điều kiện"
          onClose={() => setDeclaring(null)}
          onSubmit={async reason => {
            await finalReportService.declareIneligible(declaring.maDeTai, reason)
            toast.success('Đã xác định đề tài không đủ điều kiện bảo vệ.')
            await load()
          }} />
      )}
    </div>
  )
}
