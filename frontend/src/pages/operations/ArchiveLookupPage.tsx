import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { researchOperationsService, type ArchiveResult, type RoundOption } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field, secondary, td, th } from './OperationsUI'

export default function ArchiveLookupPage() {
  const [rounds, setRounds] = useState<RoundOption[]>([])
  const [round, setRound] = useState(0)
  const [keyword, setKeyword] = useState('')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [result, setResult] = useState<ArchiveResult | null>(null)
  const [error, setError] = useState('')
  const [refresh, setRefresh] = useState(0)
  const [loading, setLoading] = useState(false)
  useEffect(() => { let mounted = true
    void researchOperationsService.rounds().then(data => { if (mounted) setRounds(data) }).catch(() => {})
    return () => { mounted = false }
  }, [])
  useEffect(() => {
    let mounted = true
    setLoading(true)
    void researchOperationsService.archive({ roundId: round || undefined, keyword: search, page, pageSize: 20 })
      .then(data => { if (mounted) { setResult(data); setError('') } })
      .catch(e => { if (mounted) setError(getErrorMessage(e)) })
      .finally(() => { if (mounted) setLoading(false) })
    return () => { mounted = false }
  }, [round, search, page, refresh])
  return <div className="space-y-5"><PageTitle title="Kho lưu trữ & tra cứu" description="AD07 / UC46 · Tra cứu metadata những đề tài đã được đánh dấu hoàn tất và lưu trữ."
    busy={loading} onRefresh={() => setRefresh(x => x + 1)}/>
    <Callout>Kho chỉ hiển thị đề tài đã có cờ <strong>DaLuuTru</strong> và trạng thái hoàn tất/lưu trữ, không trộn đề tài bị từ chối hoặc chưa nghiệm thu.
      Hệ thống chưa hỗ trợ xem/tải bộ hồ sơ nghiệm thu đầy đủ; dữ liệu dưới đây chỉ là metadata có trong database.</Callout>
    <div className="grid gap-3 sm:grid-cols-2"><Metric label="Đề tài trong bộ lọc" value={result?.total ?? '—'}/>
      <Metric label="Trang kết quả" value={page}/></div>
    <form className={`${card} flex flex-wrap items-end gap-3`} onSubmit={e => { e.preventDefault(); setSearch(keyword); setPage(1) }}>
      <label className="min-w-48 flex-1 text-sm font-medium">Tìm theo tên đề tài
        <input className={`${field} mt-1`} placeholder="Tên nghiên cứu..." value={keyword} maxLength={100} onChange={e => setKeyword(e.target.value)}/></label>
      <label className="min-w-44 text-sm font-medium">Đợt nghiên cứu
        <select className={`${field} mt-1`} value={round} onChange={e => { setRound(Number(e.target.value)); setPage(1) }}>
          <option value={0}>Tất cả đợt</option>{rounds.map(x => <option key={x.maDot} value={x.maDot}>{x.tenDot}</option>)}
        </select></label>
      <button className={secondary} type="submit">Tìm kiếm</button>
      <button className={secondary} type="button" onClick={() => { setKeyword(''); setSearch(''); setRound(0); setPage(1) }}>Xóa lọc</button>
    </form>
    {error && <p role="alert" className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700">{error}</p>}
    <section className={`${card} overflow-x-auto`}><table className="min-w-[740px] w-full"><thead><tr className="border-b"><th className={th}>Mã / Tên đề tài</th><th className={th}>Đợt</th><th className={th}>Trạng thái</th><th className={th}>Tài liệu</th><th className={th}>Ngày lưu trữ</th></tr></thead>
      <tbody className="divide-y divide-slate-100">{result?.items.map(t => <tr key={t.maDeTai}><td className={td}><Link to={`/topics/${t.maDeTai}`} className="font-semibold text-blue-700 hover:underline">#{t.maDeTai} · {t.tenDeTai}</Link></td>
        <td className={td}>#{t.maDot}</td><td className={td}><span className={badge}>{t.trangThai}</span></td>
        <td className={td}>{t.soTaiLieu}</td><td className={td}>{dateTime(t.ngayLuuTru)}</td></tr>)}</tbody></table>
      {!loading && !result?.items.length && <Empty text="Chưa có đề tài hoàn tất và được lưu trữ phù hợp với bộ lọc."/>}</section>
    <div className="flex items-center justify-end gap-3 text-sm text-slate-600"><span>{result?.total ?? 0} kết quả · Trang {page}</span>
      <button className={secondary} disabled={page <= 1 || loading} onClick={() => setPage(p => Math.max(1, p - 1))}>Trước</button>
      <button className={secondary} disabled={loading || !result || page * result.pageSize >= result.total} onClick={() => setPage(p => p + 1)}>Sau</button>
    </div>
  </div>
}
