import { useEffect, useState } from 'react'
import { useAuthSession } from '../../hooks/useAuthSession'
import CompletionWorkflowPage from './CompletionWorkflowPage'
import ArchiveIndexPanel from './ArchiveIndexPanel'
import { completionService } from '../../services/completionService'
import { researchOperationsService, type ArchiveResult, type RoundOption } from '../../services/researchOperationsService'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field, secondary, td, th } from './OperationsUI'

export default function ArchiveLookupPage() {
  const { user } = useAuthSession()
  const [selected, setSelected] = useState(0)
  const [rounds, setRounds] = useState<RoundOption[]>([])
  const [round, setRound] = useState(0)
  const [keyword, setKeyword] = useState('')
  const [search, setSearch] = useState('')
  const [area, setArea] = useState('')
  const [areaFilter, setAreaFilter] = useState('')
  const [page, setPage] = useState(1)
  const [loaded, setLoaded] = useState<{ key: string; result: ArchiveResult | null; error: string } | null>(null)
  const [exportError, setError] = useState('')
  const [refresh, setRefresh] = useState(0)
  const requestKey = JSON.stringify([round, search, areaFilter, page, refresh])
  const result = loaded?.key === requestKey ? loaded.result : null
  const loading = loaded?.key !== requestKey
  const error = exportError || (loaded?.key === requestKey ? loaded.error : '')
  const [exporting, setExporting] = useState(false)
  const exportSelected = async () => {
    setExporting(true); setError('')
    try { await completionService.exportArchive(selected) } catch (e) { setError(getErrorMessage(e)) } finally { setExporting(false) }
  }
  useEffect(() => { let mounted = true
    void researchOperationsService.rounds().then(data => { if (mounted) setRounds(data) }).catch(() => {})
    return () => { mounted = false }
  }, [])
  useEffect(() => {
    let mounted = true
    void researchOperationsService.archive({ roundId: round || undefined, keyword: search, field: areaFilter, page, pageSize: 20 })
      .then(data => { if (mounted) setLoaded({ key: requestKey, result: data, error: '' }) })
      .catch(e => { if (mounted) setLoaded({ key: requestKey, result: null, error: getErrorMessage(e) }) })
    return () => { mounted = false }
  }, [round, search, areaFilter, page, requestKey])
  return <div className="space-y-5"><PageTitle title="Kho lưu trữ & tra cứu" description="UC-46 · Tra cứu metadata đề tài lưu trữ."
    busy={loading} onRefresh={() => setRefresh(x => x + 1)}/>
    <Callout>Kho hiển thị đề tài hoàn tất/lưu trữ và các đề tài kết thúc trước nghiệm thu có nhãn trạng thái. Không đưa đề tài không đạt nghiệm thu vào kho. Sinh viên/GV xem metadata; người liên quan xem hồ sơ theo quyền. Khoa/Admin có thể xem chi tiết chỉ đọc và tải bộ hồ sơ.</Callout>
    <div className="grid gap-3 sm:grid-cols-2"><Metric label="Đề tài trong bộ lọc" value={result?.total ?? '—'}/>
      <Metric label="Trang kết quả" value={page}/></div>
    <form className={`${card} flex flex-wrap items-end gap-3`} onSubmit={e => { e.preventDefault(); setSearch(keyword); setAreaFilter(area); setPage(1); setSelected(0); setError(''); setRefresh(x => x + 1) }}>
      <label className="min-w-48 flex-1 text-sm font-medium">Tìm tên hoặc từ khóa
        <input className={`${field} mt-1`} placeholder="Tên nghiên cứu..." value={keyword} maxLength={100} onChange={e => setKeyword(e.target.value)}/></label>
      <label className="min-w-44 text-sm font-medium">Lĩnh vực<input className={`${field} mt-1`} maxLength={150} value={area} onChange={e => setArea(e.target.value)}/></label>
      <label className="min-w-44 text-sm font-medium">Đợt nghiên cứu
        <select className={`${field} mt-1`} value={round} onChange={e => { setRound(Number(e.target.value)); setPage(1); setSelected(0); setError(''); setRefresh(x => x + 1) }}>
          <option value={0}>Tất cả đợt</option>{rounds.map(x => <option key={x.maDot} value={x.maDot}>{x.tenDot}</option>)}
        </select></label>
      <button className={secondary} type="submit">Tìm kiếm</button>
      <button className={secondary} type="button" onClick={() => { setKeyword(''); setSearch(''); setArea(''); setAreaFilter(''); setRound(0); setPage(1); setSelected(0); setError(''); setRefresh(x => x + 1) }}>Xóa lọc</button>
    </form>
    {error && <p role="alert" className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700">{error}</p>}
    <section className={`${card} overflow-x-auto`}><table className="min-w-[740px] w-full"><thead><tr className="border-b"><th className={th}>Mã / Tên đề tài</th><th className={th}>Đợt</th><th className={th}>Lĩnh vực / từ khóa</th><th className={th}>Trạng thái</th><th className={th}>Tài liệu</th><th className={th}>Ngày lưu trữ</th></tr></thead>
      <tbody className="divide-y divide-slate-100">{result?.items.map(t => <tr key={t.maDeTai}><td className={td}>{user && t.canViewDetail ? <button className="font-semibold text-blue-700 hover:underline text-left" onClick={() => setSelected(t.maDeTai)}>#{t.maDeTai} · {t.tenDeTai}</button> : <span className="font-semibold">#{t.maDeTai} · {t.tenDeTai}</span>}</td>
        <td className={td}>{t.tenDot}</td><td className={td}>{t.linhVuc || '—'}{t.tuKhoa && <p className="text-xs text-slate-500">{t.tuKhoa}</p>}</td><td className={td}><span className={badge}>{topicStatusLabel(t.trangThai)}</span></td>
        <td className={td}>{t.soTaiLieu}</td><td className={td}>{dateTime(t.ngayLuuTru)}</td></tr>)}</tbody></table>
      {!loading && !result?.items.length && <Empty text="Chưa có đề tài hoàn tất và được lưu trữ phù hợp với bộ lọc."/>}</section>
    <div className="flex items-center justify-end gap-3 text-sm text-slate-600"><span>{result?.total ?? 0} kết quả · Trang {page}</span>
      <button className={secondary} disabled={page <= 1 || loading} onClick={() => { setPage(p => Math.max(1, p - 1)); setSelected(0); setRefresh(x => x + 1) }}>Trước</button>
      <button className={secondary} disabled={loading || !result || page * result.pageSize >= result.total} onClick={() => { setPage(p => p + 1); setSelected(0); setRefresh(x => x + 1) }}>Sau</button>
    </div>
    {selected !== 0 && user && <><button className={secondary} onClick={() => setSelected(0)}>Đóng chi tiết hồ sơ</button>{user.role === 3 && <ArchiveIndexPanel key={`index-${selected}`} id={selected} onChange={() => setRefresh(x => x + 1)}/>}{(user.role === 2 || user.role === 3) && <button className={secondary} disabled={exporting} onClick={() => void exportSelected()}>{exporting ? 'Đang chuẩn bị hồ sơ…' : 'Tải bộ hồ sơ ZIP'}</button>}<CompletionWorkflowPage key={selected} mode="admin" initialTopic={selected}/></>}
  </div>
}
