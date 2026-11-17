import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { researchOperationsService, type EligibilityResponse, type ProgressResponse } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, RoundFilter, badge, card, field, td, th, useRounds } from './OperationsUI'

export default function FacultyProgressPage({ mode }: { mode: 'progress' | 'eligibility' }) {
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const [progress, setProgress] = useState<ProgressResponse | null>(null)
  const [eligibility, setEligibility] = useState<EligibilityResponse | null>(null)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  const [search, setSearch] = useState('')
  const [refresh, setRefresh] = useState(0)

  useEffect(() => {
    if (!roundId) return
    let active = true
    const load = async () => {
      setPending(true); setError('')
      try {
        if (mode === 'progress') { const data = await researchOperationsService.progress(roundId); if (active) setProgress(data) }
        else { const data = await researchOperationsService.eligibility(roundId); if (active) setEligibility(data) }
      } catch (err) { if (active) setError(getErrorMessage(err)) }
      finally { if (active) setPending(false) }
    }
    void load()
    return () => { active = false }
  }, [mode, roundId, refresh])

  const progressRows = useMemo(() => progress?.items.filter(i =>
    `${i.maDeTai} ${i.tenDeTai} ${i.trangThai}`.toLowerCase().includes(search.toLowerCase())) ?? [], [progress, search])
  const eligibilityRows = useMemo(() => eligibility?.items.filter(i =>
    `${i.maDeTai} ${i.tenDeTai} ${i.trangThai}`.toLowerCase().includes(search.toLowerCase())) ?? [], [eligibility, search])
  const isProgress = mode === 'progress'
  const itemCount = isProgress ? progress?.items.length ?? 0 : eligibility?.items.length ?? 0
  const heading = isProgress ? 'Tiến độ & giữa kỳ' : 'Điều kiện bảo vệ'

  return <div className="space-y-5">
    <PageTitle title={heading} description={isProgress ? 'K07 · Theo dõi công việc, tiến độ nghiên cứu và tài liệu giữa kỳ.' :
      'K08 · Kiểm tra tín hiệu hồ sơ và trạng thái; không tự động kết luận khi thiếu điểm đánh giá.'}
      busy={pending} onRefresh={() => setRefresh(n => n + 1)} />
    <div className="flex flex-wrap items-end gap-3"><RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId}/>
      <label className="block min-w-52 flex-1 text-sm font-medium text-slate-700">Tìm kiếm đề tài
        <input className={`${field} mt-1`} placeholder="Tên hoặc mã đề tài" value={search} onChange={e => setSearch(e.target.value)}/>
      </label>
    </div>
    {(error || roundError) && <p role="alert" className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700">{error || roundError}</p>}
    {isProgress ? <>
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Metric label="Đề tài trong danh sách" value={itemCount}/>
        <Metric label="Có công việc Kanban" value={progress?.items.filter(x => x.tongCongViec > 0).length ?? '—'}/>
        <Metric label="Có công việc quá hạn" value={progress?.items.filter(x => x.treHan > 0).length ?? '—'}/>
        <Metric label="Đã có bản giữa kỳ" value={progress?.midtermEnabled ? progress.items.filter(x => x.coBaoCaoGiuaKy).length : 'Tắt'}
          note={progress?.midtermEnabled ? 'Chỉ dựa trên tài liệu ghi nhận' : 'Module báo cáo giữa kỳ không bật trong đợt'}/>
      </div>
      <Callout>Tiến độ chỉ có phần trăm khi đề tài thực sự có Task trong bảng <strong>CONGVIEC</strong>. Chưa có Task không đồng nghĩa tiến độ bằng 0%.
        {progress?.limited ? ' Danh sách chỉ hiển thị 200 bản ghi đầu.' : ''}</Callout>
      <div className={`${card} overflow-x-auto`}><table className="min-w-[820px] w-full"><thead><tr className="border-b border-slate-200">
        <th className={th}>Đề tài</th><th className={th}>Trạng thái</th><th className={th}>Kanban</th><th className={th}>Quá hạn</th><th className={th}>Giữa kỳ</th></tr></thead>
        <tbody className="divide-y divide-slate-100">{progressRows.map(x => <tr key={x.maDeTai}>
          <td className={td}><Link className="font-semibold text-blue-700 hover:underline" to={`/topics/${x.maDeTai}`}>#{x.maDeTai} · {x.tenDeTai}</Link></td>
          <td className={td}><span className={badge}>{topicStatusLabel(x.trangThai)}</span></td>
          <td className={td}>{x.tongCongViec ? <div className="min-w-28"><div className="mb-1 text-xs text-slate-600">{x.hoanThanh}/{x.tongCongViec} · {Math.round(x.hoanThanh / x.tongCongViec * 100)}%</div>
            <div className="h-2 rounded-full bg-slate-100"><div className="h-2 rounded-full bg-blue-600" style={{ width: `${Math.round(x.hoanThanh / x.tongCongViec * 100)}%` }}/></div></div> : <span className="text-slate-400">Chưa có Task</span>}</td>
          <td className={td}><span className={x.treHan ? 'font-semibold text-rose-700' : 'text-slate-500'}>{x.treHan}</span></td>
          <td className={td}>{!progress?.midtermEnabled ? 'Không áp dụng' : x.coBaoCaoGiuaKy ? 'Đã có tài liệu' : 'Chưa ghi nhận'}</td>
        </tr>)}</tbody></table>
        {!pending && progressRows.length === 0 && <Empty text="Không có đề tài phù hợp trong đợt và bộ lọc này."/>}
      </div>
    </> : <>
      <div className="grid gap-3 sm:grid-cols-3">
        <Metric label="Đề tài đang theo dõi" value={itemCount}/>
        <Metric label="Có bản báo cáo cuối kỳ" value={eligibility?.items.filter(x => x.coBaoCaoCuoiKy).length ?? '—'}/>
        <Metric label="Trạng thái đã xác nhận đủ điều kiện" value={eligibility?.items.filter(x => x.dieuKien === 'DaDuocXacNhan').length ?? '—'}/>
      </div>
      <Callout>{eligibility?.explanation || 'Chưa có dữ liệu để tự động đánh giá đủ điều kiện bảo vệ.'} Chỉ trạng thái nghiệp vụ đã được xác nhận mới được hiển thị là đủ điều kiện.
        {eligibility?.limited ? ' Danh sách chỉ hiển thị 200 bản ghi đầu.' : ''}</Callout>
      <div className={`${card} overflow-x-auto`}><table className="min-w-[740px] w-full"><thead><tr className="border-b border-slate-200"><th className={th}>Đề tài</th><th className={th}>Trạng thái</th><th className={th}>Báo cáo cuối kỳ</th><th className={th}>Điều kiện bảo vệ</th></tr></thead>
        <tbody className="divide-y divide-slate-100">{eligibilityRows.map(x => <tr key={x.maDeTai}>
          <td className={td}><Link className="font-semibold text-blue-700 hover:underline" to={`/topics/${x.maDeTai}`}>#{x.maDeTai} · {x.tenDeTai}</Link></td>
          <td className={td}><span className={badge}>{topicStatusLabel(x.trangThai)}</span></td>
          <td className={td}>{x.coBaoCaoCuoiKy ? 'Đã có tài liệu' : 'Chưa ghi nhận'}</td>
          <td className={td}>{x.dieuKien === 'DaDuocXacNhan' ? <span className="font-semibold text-emerald-700">Đã xác nhận</span> : <span className="text-amber-700">Chưa đủ cơ sở xác minh</span>}</td>
        </tr>)}</tbody></table>{!pending && eligibilityRows.length === 0 && <Empty text="Chưa có dữ liệu điều kiện bảo vệ phù hợp."/>}</div>
    </>}
  </div>
}
