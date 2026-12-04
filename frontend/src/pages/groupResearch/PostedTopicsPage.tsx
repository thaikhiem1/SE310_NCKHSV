import { toast } from '../../utils/toast'
import { useCallback, useEffect, useRef, useState } from 'react'
import { useAuthSession } from '../../hooks/useAuthSession'
import { groupResearchService, type Group, type PostedTopic } from '../../services/groupResearchService'
import { primary, secondary, panel, problem } from './shared'
import { useStudentActiveRound } from './StudentActiveRound'

export default function PostedTopicsPage() {
  const { user } = useAuthSession()
  const [groups, setGroups] = useState<Group[]>([])
  const [topics, setTopics] = useState<PostedTopic[]>([])
  const { round: activeRound, loading: roundLoading, refresh: refreshRound } = useStudentActiveRound()
  const roundId = activeRound?.maDot ?? 0
  const withinRoundDates = activeRound !== null && Date.now() >= Date.parse(activeRound.ngayBatDau) && Date.now() <= Date.parse(activeRound.ngayKetThuc)
  const groupId = groups.find(g => g.maTruongNhom === user?.userId && !g.maDeTai && g.maDot === roundId)?.maNhom ?? 0
  const [busy, setBusy] = useState(false)
  const [refreshVersion, setRefreshVersion] = useState(0)
  const requestVersion = useRef(0)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const load = useCallback(async () => {
    const version = ++requestVersion.current
    try {
      const [g, t] = await Promise.all([groupResearchService.groups(), roundId ? groupResearchService.postedTopics(roundId) : Promise.resolve([])])
      if (version !== requestVersion.current) return
      setGroups(g); setTopics(t); setError('')
    } catch (e) { if (version === requestVersion.current) setError(problem(e)) }
  }, [roundId])
  useEffect(() => { void load(); return () => { requestVersion.current++ } }, [load, refreshVersion])
  const refresh = async () => {
    requestVersion.current++
    await refreshRound()
    setRefreshVersion(v => v + 1)
  }
  const register = async (topicId: number) => {
    if (!groupId || !await toast.confirm('Gửi đăng ký đề tài này cho GVHD xét duyệt?')) return
    setBusy(true); setNotice(''); setError('')
    try {
      await groupResearchService.registerPosted(topicId, groupId)
      setNotice('Đã gửi yêu cầu đến GVHD. Bạn có thể theo dõi trong mục Đề xuất đề tài mới.')
      await load()
    } catch (e) { setError(problem(e)) }
    finally { setBusy(false) }
  }
  return <div className="space-y-5">
    <div className="flex items-center justify-between gap-3"><div><h1 className="text-xl font-bold">Đề tài giảng viên công bố</h1><p className="text-sm text-pending">Chọn đề tài có sẵn và gửi GVHD xem xét cho nhóm</p></div><button className={secondary} disabled={busy || roundLoading} onClick={() => void refresh()}>{roundLoading ? 'Đang tải…' : '↻ Làm mới'}</button></div>
    {error && <div role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</div>}
    {notice && <div role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-700">{notice}</div>}
    <div className={panel}>
      {groupId ? <p className="text-sm">Nhóm đăng ký: <strong>#{groupId}</strong> (tự động chọn)</p> :
        <p className="text-sm text-pending">{activeRound ? 'Bạn phải là chủ nhiệm của một nhóm chưa có đề tài trong đợt hiện tại để đăng ký.' : 'Chưa có đợt đang kích hoạt.'}</p>}
    </div>
    {topics.length === 0 ? <div className={panel}><p className="text-sm text-pending">Chưa có đề tài được công bố hoặc còn nhận đăng ký trong đợt này.</p></div> :
      <div className="grid gap-4 md:grid-cols-2">{topics.map(t => <article key={t.maDeTai} className={`${panel} space-y-3`}>
        <h2 className="text-lg font-semibold">{t.tenDeTai}</h2>
        <p className="text-sm text-pending">Giảng viên: {t.tenGiangVien}</p>
        <p className="whitespace-pre-wrap text-sm">{t.moTa || 'Không có mô tả'}</p>
        <p className="whitespace-pre-wrap text-sm"><strong>Mục tiêu:</strong> {t.mucTieu || 'Chưa cập nhật'}</p>
        <button className={primary} disabled={busy || roundLoading || !withinRoundDates || !groupId} onClick={() => void register(t.maDeTai)}>Đăng ký đề tài</button>
      </article>)}</div>}
  </div>
}
