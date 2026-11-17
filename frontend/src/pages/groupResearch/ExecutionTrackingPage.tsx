import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { outlineService, type ExecutionItem } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { formatDate, panel, secondary } from './shared'

type Filter = 'all' | 'missingLeader' | 'missingSupervisor' | 'overdue'
const FILTERS: { value: Filter; label: string }[] = [
  { value: 'all', label: 'Tất cả' }, { value: 'missingLeader', label: 'Thiếu chủ nhiệm' },
  { value: 'missingSupervisor', label: 'Thiếu GVHD' }, { value: 'overdue', label: 'Quá hạn' },
]

const daysLeft = (iso: string | null) => (iso ? Math.ceil((Date.parse(iso) - Date.now()) / 86_400_000) : null)

function Cell({ at }: { at: string | null }) {
  return at
    ? <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-sm text-emerald-800">Đã xác nhận {formatDate(at)}</span>
    : <span className="rounded-full bg-amber-100 px-2 py-0.5 text-sm font-medium text-amber-800">Chưa xác nhận</span>
}

/** K06: Khoa theo dõi chủ nhiệm và GVHD đã xác nhận thực hiện chưa, nhắc bên còn thiếu. */
export default function ExecutionTrackingPage() {
  const [items, setItems] = useState<ExecutionItem[] | null>(null)
  const [filter, setFilter] = useState<Filter>('all')
  const [busyId, setBusyId] = useState<number | null>(null)

  const load = useCallback(async () => {
    try { setItems(await outlineService.facultyExecutions()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void load() }, [load])

  const shown = useMemo(() => (items ?? []).filter(item => {
    const left = daysLeft(item.hanXacNhan)
    if (filter === 'missingLeader') return !item.ngayCNDTXacNhan
    if (filter === 'missingSupervisor') return !item.ngayGVHDXacNhan
    if (filter === 'overdue') return left !== null && left < 0
    return true
  }), [items, filter])

  const remind = async (item: ExecutionItem) => {
    setBusyId(item.maDeTai)
    try {
      const result = await outlineService.remindExecution(item.maDeTai)
      toast.success(`Đã gửi nhắc cho ${result.soNguoiDuocNhac} người.`)
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusyId(null) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2, 3].map(i => <div key={i} className="h-16 animate-pulse rounded-xl bg-slate-200/70" />)}</div>

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-2" role="group" aria-label="Bộ lọc">
        {FILTERS.map(f => (
          <button key={f.value} type="button" aria-pressed={filter === f.value} onClick={() => setFilter(f.value)}
            className={`rounded-full border px-4 py-1.5 text-base ${filter === f.value ? 'border-primary bg-primary text-white' : 'border-slate-300 bg-white hover:bg-slate-50'}`}>
            {f.label}
          </button>
        ))}
        <span className="ml-auto text-sm text-slate-500">{shown.length}/{items.length} đề tài</span>
      </div>

      {shown.length === 0 ? (
        <div className={`${panel} text-center text-base text-slate-500`}>
          {items.length === 0 ? 'Không có đề tài nào đang chờ xác nhận thực hiện.' : 'Không có đề tài nào khớp bộ lọc.'}
        </div>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
          <table className="w-full min-w-[56rem] text-left text-base">
            <thead className="bg-slate-50 text-sm text-slate-600">
              <tr>
                <th className="p-3">Đề tài</th><th className="p-3">Chủ nhiệm</th><th className="p-3">GVHD</th>
                <th className="p-3">Hạn xác nhận</th><th className="p-3">Chờ từ</th><th className="p-3" />
              </tr>
            </thead>
            <tbody>
              {shown.map(item => {
                const left = daysLeft(item.hanXacNhan)
                const tone = left === null ? 'text-slate-500' : left < 0 ? 'font-medium text-rose-700' : left <= 3 ? 'font-medium text-amber-700' : 'text-slate-700'
                return (
                  <tr key={item.maDeTai} className="border-t border-slate-100 align-top">
                    <td className="p-3">
                      <Link className="font-medium text-primary underline" to={`/topics/${item.maDeTai}`}>{item.tenDeTai}</Link>
                    </td>
                    <td className="p-3"><p>{item.truongNhom}</p><div className="mt-1"><Cell at={item.ngayCNDTXacNhan} /></div></td>
                    <td className="p-3"><p>{item.gvhd}</p><div className="mt-1"><Cell at={item.ngayGVHDXacNhan} /></div></td>
                    <td className={`p-3 ${tone}`}>
                      {item.hanXacNhan ? <>{formatDate(item.hanXacNhan)}<br /><span className="text-sm">{left! < 0 ? `Quá hạn ${-left!} ngày` : left === 0 ? 'Hạn là hôm nay' : `Còn ${left} ngày`}</span></> : 'Chưa đặt hạn'}
                    </td>
                    <td className="p-3 text-slate-600">{item.ngayDeCuongDat ? formatDate(item.ngayDeCuongDat) : ''}</td>
                    <td className="p-3 text-right">
                      <button className={secondary} disabled={busyId === item.maDeTai} onClick={() => void remind(item)}>
                        {busyId === item.maDeTai ? 'Đang gửi...' : 'Nhắc'}
                      </button>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
