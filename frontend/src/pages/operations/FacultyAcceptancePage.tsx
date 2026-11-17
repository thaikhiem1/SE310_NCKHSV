import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { researchOperationsService, type AcceptanceResponse } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, RoundFilter, badge, card, dateTime,
  field, td, th, useRounds } from './OperationsUI'

export default function FacultyAcceptancePage() {
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const [result, setResult] = useState<AcceptanceResponse | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const [search, setSearch] = useState('')
  const [refresh, setRefresh] = useState(0)
  useEffect(() => {
    if (!roundId) return
    let active = true
    setLoading(true)
    void researchOperationsService.acceptance(roundId).then(data => { if (active) { setResult(data); setError('') } })
      .catch(err => { if (active) setError(getErrorMessage(err)) })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [roundId, refresh])
  const filtered = useMemo(() => result?.items.filter(i =>
    `${i.maDeTai} ${i.tenDeTai} ${i.trangThai}`.toLowerCase().includes(search.toLowerCase())) ?? [], [result, search])
  return <div className="space-y-5">
    <PageTitle title="Hồ sơ & nghiệm thu" description="K14 · Theo dõi tài liệu, lịch sử nghiệm thu và tình trạng lưu trữ theo đợt."
      onRefresh={() => setRefresh(v => v + 1)} busy={loading}/>
    <div className="flex flex-wrap items-end gap-3"><RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId}/>
      <label className="min-w-52 flex-1 text-sm font-medium">Tìm đề tài
        <input className={`${field} mt-1`} value={search} placeholder="Tên hoặc mã đề tài" onChange={e => setSearch(e.target.value)}/></label></div>
    {(error || roundError) && <p role="alert" className="rounded-lg bg-rose-50 p-4 text-sm text-rose-700">{error || roundError}</p>}
    <div className="grid gap-3 sm:grid-cols-3"><Metric label="Đề tài theo dõi" value={result?.items.length ?? '—'}/>
      <Metric label="Đã có bản ghi nghiệm thu" value={result?.items.filter(x => x.soLanNghiemThu > 0).length ?? '—'}/>
      <Metric label="Đã đánh dấu lưu trữ" value={result?.items.filter(x => x.daLuuTru).length ?? '—'}/></div>
    <Callout>{result?.explanation || 'Chưa tích hợp bộ hồ sơ lưu trữ và sản phẩm đầu ra đầy đủ.'} Vì vậy trang này chỉ đọc, không cung cấp nút nghiệm thu đạt/không đạt hay cấp chứng nhận. Những đề tài chưa đến giai đoạn nghiệm thu vẫn được hiển thị để Khoa theo dõi.
      {result?.limited ? ' Danh sách giới hạn 200 bản ghi đầu.' : ''}</Callout>
    <section className={`${card} overflow-x-auto`}>
      <table className="min-w-[870px] w-full"><thead><tr className="border-b border-slate-200"><th className={th}>Đề tài</th><th className={th}>Trạng thái đề tài</th><th className={th}>Tài liệu</th><th className={th}>Nghiệm thu</th><th className={th}>Lưu trữ</th></tr></thead>
        <tbody className="divide-y divide-slate-100">{filtered.map(i => <tr key={i.maDeTai}>
          <td className={td}><Link to={`/topics/${i.maDeTai}`} className="font-semibold text-blue-700 hover:underline">#{i.maDeTai} · {i.tenDeTai}</Link></td>
          <td className={td}><span className={badge}>{topicStatusLabel(i.trangThai)}</span></td>
          <td className={td}>{i.soTaiLieu} tài liệu ghi nhận</td>
          <td className={td}>{i.soLanNghiemThu ? `${i.soLanNghiemThu} lần · ${i.ketQuaGanNhat || 'Chưa có kết quả'}` : 'Chưa có bản ghi'}</td>
          <td className={td}>{i.daLuuTru ? <span className="text-emerald-700">Đã lưu · {dateTime(i.ngayLuuTru)}</span> : <span className="text-slate-500">Chưa lưu trữ</span>}</td>
        </tr>)}</tbody></table>{!loading && filtered.length === 0 && <Empty text="Không có hồ sơ phù hợp với đợt và bộ lọc."/>}</section>
  </div>
}
