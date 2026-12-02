import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import Modal from '../../components/common/Modal'
import { ReasonDialog } from '../../components/kanban/KanbanForms'
import {
  FINAL_REPORT_STATUS, SCORE_STATE, finalReportService, type EligibilityItem, type EligibilityPage, type ExtendMilestone,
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

const dueLine = (label: string, value: string | null, extended: boolean, overdue: boolean) => (
  <p className={overdue ? 'font-semibold text-rose-700' : 'text-slate-600'}>{label}: {dateTime(value)}{extended ? ' (đã gia hạn)' : ''}{overdue ? ' · quá hạn' : ''}</p>
)

/**
 * K08: Khoa xét điều kiện bảo vệ. Theo dõi nộp báo cáo, duyệt của GVHD và hai điểm (GVHD, GVPB); đề tài đủ điểm tự chuyển sang
 * "Đủ điều kiện bảo vệ". Quá hạn thì Khoa gia hạn riêng từng đề tài hoặc xác định không đủ điều kiện (kết thúc, không cấm đăng ký).
 */
export default function FacultyEligibilityPage() {
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const [page, setPage] = useState<EligibilityPage | null>(null)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  const [search, setSearch] = useState('')
  const [extending, setExtending] = useState<EligibilityItem | null>(null)
  const [declaring, setDeclaring] = useState<EligibilityItem | null>(null)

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
      <PageTitle title="Điều kiện bảo vệ" description="Theo dõi báo cáo cuối kỳ, duyệt của GVHD và điểm GVHD, GVPB. Đủ điểm thì đề tài tự đủ điều kiện bảo vệ." onRefresh={() => void load()} busy={pending} />
      <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId} />
      {(roundError || error) && <Callout>{roundError || error}</Callout>}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-5">
        <Metric label="Đang theo dõi" value={summary?.tong ?? '—'} />
        <Metric label="Chưa nộp / nộp lại" value={summary?.chuaNop ?? '—'} />
        <Metric label="Chờ GVHD duyệt" value={summary?.choDuyet ?? '—'} />
        <Metric label="Chờ chấm điểm" value={summary?.choCham ?? '—'} />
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
                  </td>
                  <td className={td}>
                    {x.duDieuKien && <span className="font-semibold text-emerald-700">Đủ điều kiện</span>}
                    {x.trangThaiDeTai === 'KhongDuDieuKienBaoVe' && <span className="font-semibold text-rose-700">Không đủ điều kiện</span>}
                    <div className="mt-1 flex flex-wrap gap-1.5">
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
