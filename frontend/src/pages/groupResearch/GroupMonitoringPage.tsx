import { useCallback, useEffect, useState } from 'react'
import { groupResearchService, type Group, type Proposal, type Capacity, type RoundChoice } from '../../services/groupResearchService'
import { field, secondary, panel, problem } from './shared'
import { topicStatusLabel } from '../../utils/topicDisplay'

export default function GroupMonitoringPage() {
  const [rounds, setRounds] = useState<RoundChoice[]>([])
  const [roundId, setRoundId] = useState(0)
  const [groups, setGroups] = useState<Group[]>([])
  const [proposals, setProposals] = useState<Proposal[]>([])
  const [capacities, setCapacities] = useState<Capacity[]>([])
  const [error, setError] = useState('')
  const load = useCallback(async () => {
    try {
      const active = await groupResearchService.rounds(true)
      setRounds(active)
      const round = roundId || active[0]?.maDot || 0
      if (!roundId) setRoundId(round)
      const [g, p, c] = await Promise.all([
        groupResearchService.groups(round || undefined),
        groupResearchService.proposals(),
        round ? groupResearchService.supervisors(round) : Promise.resolve([]),
      ])
      setGroups(g); setProposals(p.filter(x => !round || x.maDot === round)); setCapacities(c); setError('')
    } catch (e) { setError(problem(e)) }
  }, [roundId])
  useEffect(() => { void load() }, [load])
  return <div className="space-y-5">
    <div className="flex flex-wrap items-center justify-between gap-2"><div><h1 className="text-xl font-bold">Theo dõi nhóm & GVHD</h1><p className="text-sm text-pending">Tra cứu nhóm, đề xuất và giới hạn hướng dẫn theo đợt (chỉ đọc)</p></div><button className={secondary} onClick={() => void load()}>Làm mới</button></div>
    {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
    <label className="block max-w-md text-sm">Đợt nghiên cứu<select className={field} value={roundId} onChange={e => setRoundId(Number(e.target.value))}><option value={0}>Chọn đợt</option>{rounds.map(r => <option key={r.maDot} value={r.maDot}>{r.tenDot}</option>)}</select></label>
    <div className={panel}><h2 className="mb-3 font-semibold">Danh sách nhóm</h2>
      <div className="overflow-x-auto"><table className="w-full text-left text-sm"><thead className="bg-slate-50"><tr><th className="p-3">Nhóm</th><th className="p-3">Chủ nhiệm</th><th className="p-3">Thành viên</th><th className="p-3">Đề tài</th></tr></thead><tbody>{groups.map(g => <tr key={g.maNhom} className="border-t"><td className="p-3">#{g.maNhom}</td><td className="p-3">{g.tenTruongNhom}</td><td className="p-3">{g.soThanhVien}/{g.toiDa}</td><td className="p-3">{g.maDeTai ?? 'Chưa có'}</td></tr>)}</tbody></table></div>
      {groups.length === 0 && <p className="p-3 text-sm text-pending">Chưa có nhóm.</p>}
    </div>
    <div className={panel}><h2 className="mb-3 font-semibold">Giới hạn hướng dẫn</h2>
      <div className="overflow-x-auto"><table className="w-full text-left text-sm"><thead className="bg-slate-50"><tr><th className="p-3">Giảng viên</th><th className="p-3">Giới hạn</th><th className="p-3">Đã nhận</th><th className="p-3">Chờ duyệt</th><th className="p-3">Còn lại</th></tr></thead><tbody>{capacities.map(c => <tr key={c.maGiangVien} className="border-t"><td className="p-3">{c.hoTen}</td><td className="p-3">{c.gioiHan}</td><td className="p-3">{c.daNhan}</td><td className="p-3">{c.dangChoDuyet}</td><td className="p-3">{c.conLai}</td></tr>)}</tbody></table></div>
    </div>
    <div className={panel}><h2 className="mb-3 font-semibold">Đề xuất</h2>
      <ul className="divide-y text-sm">{proposals.map(p => <li key={p.maDeTai} className="flex flex-wrap justify-between gap-2 py-2"><span>{p.tenDeTai} · Nhóm #{p.maNhom}</span><span className="text-pending">{topicStatusLabel(p.trangThai)} · {p.tenGVHD}</span></li>)}</ul>
      {proposals.length === 0 && <p className="text-sm text-pending">Chưa có đề xuất.</p>}
    </div>
  </div>
}
