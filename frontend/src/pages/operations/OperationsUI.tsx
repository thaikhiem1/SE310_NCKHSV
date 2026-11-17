import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { researchOperationsService, type RoundOption } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'

export const card = 'rounded-2xl border border-slate-200 bg-white p-5 shadow-sm'
export const field = 'w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100'
export const primary = 'rounded-xl bg-blue-700 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-50'
export const secondary = 'rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50'
export const badge = 'inline-flex rounded-full bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-700'
export const alert = 'rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900'
export const th = 'px-4 py-3 text-left text-xs font-semibold uppercase tracking-wide text-slate-500'
export const td = 'px-4 py-3 text-sm text-slate-700'
export const dateTime = (v: string | null | undefined) => v ? new Date(v).toLocaleString('vi-VN', { hour12: false }) : '—'
export const toIso = (value: string) => value ? new Date(value).toISOString() : ''
export const localInputValue = (v: string | undefined) => v ? new Date(new Date(v).getTime() - new Date(v).getTimezoneOffset() * 60000).toISOString().slice(0, 16) : ''

export function PageTitle({ title, description, onRefresh, busy }: {
  title: string; description: string; onRefresh?: () => void; busy?: boolean
}) {
  return <div className="flex flex-wrap items-start justify-between gap-3">
    <div><h1 className="text-2xl font-bold text-slate-900">{title}</h1><p className="mt-1 text-sm text-slate-500">{description}</p></div>
    {onRefresh && <button type="button" className={secondary} onClick={onRefresh} disabled={busy}>{busy ? 'Đang tải...' : '↻ Làm mới'}</button>}
  </div>
}
export function Callout({ children }: { children: ReactNode }) {
  return <div className={alert}>{children}</div>
}
export function Empty({ text }: { text: string }) { return <div className="rounded-xl bg-slate-50 px-5 py-9 text-center text-sm text-slate-500">{text}</div> }
export function Metric({ label, value, note }: { label: string; value: string | number; note?: string }) {
  return <div className={card}><p className="text-sm text-slate-500">{label}</p><p className="mt-1 text-3xl font-bold tabular-nums text-slate-900">{value}</p>{note && <p className="mt-1 text-xs text-slate-500">{note}</p>}</div>
}
export function RoundFilter({ rounds, roundId, setRoundId }: {
  rounds: RoundOption[]; roundId: number; setRoundId: (v: number) => void
}) { return <label className="block max-w-md text-sm font-medium text-slate-700">Đợt nghiên cứu
  <select className={`${field} mt-1`} value={roundId} onChange={event => setRoundId(Number(event.target.value))}>
    {rounds.length === 0 && <option value={0}>Chưa có đợt</option>}
    {rounds.map(r => <option key={r.maDot} value={r.maDot}>{r.tenDot} · #{r.maDot}{r.trangThai === 'DaKichHoat' ? ' (Đang kích hoạt)' : ''}</option>)}
  </select>
</label> }

export function useRounds() {
  const [rounds, setRounds] = useState<RoundOption[]>([])
  const [roundId, setRoundId] = useState(0)
  const [loadingRounds, setLoadingRounds] = useState(true)
  const [roundError, setRoundError] = useState('')
  const reloadRounds = useCallback(async () => {
    setLoadingRounds(true)
    try {
      const data = await researchOperationsService.rounds()
      setRounds(data)
      setRoundId(prev => data.some(r => r.maDot === prev) ? prev : data[0]?.maDot ?? 0)
      setRoundError('')
    } catch (error) { setRoundError(getErrorMessage(error)) }
    finally { setLoadingRounds(false) }
  }, [])
  useEffect(() => { void reloadRounds() }, [reloadRounds])
  return { rounds, roundId, setRoundId, loadingRounds, roundError, reloadRounds }
}
