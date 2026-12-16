import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { groupResearchService, type Invitation } from '../../services/groupResearchService'
import { panel, primary, secondary, problem, formatDate } from './shared'
import { useStudentActiveRound } from './StudentActiveRound'

export default function GroupInvitationsPage() {
  const { round } = useStudentActiveRound()
  const [hasGroup, setHasGroup] = useState(false)
  const [items, setItems] = useState<Invitation[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const load = useCallback(async () => {
    setLoading(true)
    try {
      const [groups, invitations] = await Promise.all([groupResearchService.groups(round?.maDot), groupResearchService.invitations()])
      const joined = Boolean(round && groups.some(group => group.maDot === round.maDot))
      setHasGroup(joined)
      setItems(joined ? [] : invitations.filter(inv => inv.maDot === round?.maDot))
      setError('')
    }
    catch (e) { setError(problem(e)) }
    finally { setLoading(false) }
  }, [round?.maDot])
  useEffect(() => { void load() }, [load])
  const decide = async (item: Invitation, accept: boolean) => {
    setBusy(true); setError(''); setNotice('')
    try {
      await groupResearchService.decideInvite(item.maThanhVien, accept)
      setNotice(accept ? 'Đã chấp nhận lời mời.' : 'Đã từ chối lời mời.')
      await load()
      window.dispatchEvent(new Event('group-research-updated'))
    } catch (e) { setError(problem(e)) }
    finally { setBusy(false) }
  }
  return <div className="space-y-4">
    <div className="flex items-center justify-between">
      <div>
        <h1 className="text-xl font-bold">Lời mời tham gia nhóm</h1>
      </div>
      <button className={secondary} onClick={() => void load()}>Làm mới</button>
    </div>
    {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
    {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-700">{notice}</p>}
    {loading ? <p>Đang tải...</p> : hasGroup ? <div className={panel}>Bạn đã tham gia một nhóm trong đợt hiện tại. <Link className="text-primary underline" to="/sinhvien/group-topic/my-group">Xem nhóm của tôi</Link></div> : items.length === 0 ? <div className={panel}>Không có lời mời đang chờ xác nhận.</div> : items.map(item =>
      <article key={item.maThanhVien} className={`${panel} flex flex-wrap items-center justify-between gap-3`}>
        <div><h2 className="font-semibold">Nhóm #{item.maNhom} · {item.tenDot}</h2><p className="text-sm text-pending">Người mời: {item.nguoiMoi} · {formatDate(item.ngayMoi)}</p></div>
        <div className="flex gap-2"><button disabled={busy} className={primary} onClick={() => void decide(item, true)}>Chấp nhận</button><button disabled={busy} className={secondary} onClick={() => void decide(item, false)}>Từ chối</button></div>
      </article>)}
  </div>
}
