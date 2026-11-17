import { toast } from '../../utils/toast'
import { useCallback, useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import DuplicateCheckPanel from '../../components/duplicateCheck/DuplicateCheckPanel'
import TopicStatusBadge from '../../components/topics/TopicStatusBadge'
import { useAuthSession } from '../../hooks/useAuthSession'
import { useDuplicateCheck } from '../../hooks/useDuplicateCheck'
import { groupResearchService, type Capacity, type Group, type Proposal } from '../../services/groupResearchService'
import { isDuplicateBlocking, toCheckRequest } from '../../utils/duplicateCheck'
import { nextAction, sourceLabel, topicCode } from '../../utils/topicDisplay'
import { field, formatDate, panel, primary, problem, secondary } from './shared'
import { useStudentActiveRound } from './StudentActiveRound'

const empty = { tenDeTai: '', moTa: '', mucTieu: '' }

function Notice({ title, children, action }: { title: string; children: ReactNode; action?: ReactNode }) {
  return (
    <section className={`${panel} space-y-2`}>
      <h2 className="text-lg font-semibold text-slate-900">{title}</h2>
      <div className="text-base text-slate-700">{children}</div>
      {action && <div className="pt-1">{action}</div>}
    </section>
  )
}

/** SV: đề xuất đề tài mới cho nhóm, chọn GVHD, nộp và theo dõi kết quả. Mỗi nhóm chỉ có một đề tài trong đợt. */
export default function TopicProposalPage() {
  const { user } = useAuthSession()
  const { round, loading: roundLoading, refresh: refreshRound } = useStudentActiveRound()
  const roundId = round?.maDot ?? 0
  const withinDates = round !== null && Date.now() >= Date.parse(round.ngayBatDau) && Date.now() <= Date.parse(round.ngayKetThuc)

  const [groups, setGroups] = useState<Group[]>([])
  const [items, setItems] = useState<Proposal[]>([])
  const [loaded, setLoaded] = useState(false)
  const [form, setForm] = useState(empty)
  const [lecturers, setLecturers] = useState<Capacity[]>([])
  const [supervisorId, setSupervisorId] = useState(0)
  const [giaiTrinh, setGiaiTrinh] = useState('')
  const [revisionReason, setRevisionReason] = useState('')
  const [working, setWorking] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const load = useCallback(async () => {
    try {
      const [g, p] = await Promise.all([groupResearchService.groups(), groupResearchService.proposals()])
      setGroups(g)
      setItems(p)
      setError('')
    } catch (e) {
      setError(problem(e))
    } finally {
      setLoaded(true)
    }
  }, [])
  useEffect(() => { void load() }, [load])

  const myGroups = useMemo(() => groups.filter(g => g.maDot === roundId), [groups, roundId])
  const leaderGroup = myGroups.find(g => g.maTruongNhom === user?.userId)
  const freeLeaderGroup = leaderGroup && !leaderGroup.maDeTai ? leaderGroup : undefined
  const proposal = items.find(p => p.maDot === roundId) ?? null
  const isOwner = Boolean(proposal && leaderGroup && leaderGroup.maNhom === proposal.maNhom)

  const mayEdit = isOwner && proposal?.nguonDeXuat === 'SV_DeXuat' && proposal.trangThai === 'NhapDeXuat'
  const mayResubmit = isOwner && proposal?.trangThai === 'CanSuaDeXuat'
  const editing = mayEdit || mayResubmit
  const creating = !proposal && Boolean(freeLeaderGroup) && withinDates

  // Khi đổi sang đề xuất khác: nạp lại nội dung form.
  const proposalId = proposal?.maDeTai
  useEffect(() => {
    if (!proposal) return
    setForm({ tenDeTai: proposal.tenDeTai, moTa: proposal.moTa ?? '', mucTieu: proposal.mucTieu ?? '' })
    setSupervisorId(proposal.maGVHD)
    setGiaiTrinh(proposal.giaiTrinhTrungLap ?? '')
    setRevisionReason('')
  }, [proposalId]) // eslint-disable-line react-hooks/exhaustive-deps
  useEffect(() => {
    if (!roundId || !(creating || mayEdit)) { setLecturers([]); return }
    void groupResearchService.supervisors(roundId).then(setLecturers).catch(e => setError(problem(e)))
  }, [roundId, creating, mayEdit])

  const duplicate = useDuplicateCheck(creating || editing
    ? toCheckRequest({ maDot: roundId, tenDeTai: form.tenDeTai, moTa: form.moTa, mucTieu: form.mucTieu, maDeTai: proposal?.maDeTai })
    : null)
  const blocked = isDuplicateBlocking(duplicate.result, giaiTrinh)
  const explanation = duplicate.result?.canGiaiTrinh ? giaiTrinh.trim() : ''

  const run = async (operation: () => Promise<unknown>, message: string) => {
    setWorking(true); setError(''); setNotice('')
    try { await operation(); setNotice(message); await load() }
    catch (e) { setError(problem(e)) }
    finally { setWorking(false) }
  }

  const releaseTopic = async (topicId: number) => {
    if (!await toast.confirm('Nhóm sẽ rời khỏi đề tài này để chọn hướng khác. Đề tài vẫn được lưu để xem lịch sử. Tiếp tục?', { danger: true, confirmLabel: 'Rời đề tài', cancelLabel: 'Ở lại' })) return
    void run(() => groupResearchService.releaseTopic(topicId),
      'Đã bỏ đề tài. Nhóm có thể đăng ký đề tài của giảng viên hoặc tạo đề xuất mới.')
  }

  const create = (e: FormEvent) => {
    e.preventDefault()
    if (!freeLeaderGroup || !form.tenDeTai.trim()) return
    void run(() => groupResearchService.createProposal({ maNhom: freeLeaderGroup.maNhom, ...form }),
      'Đã lưu bản nháp. Chọn giảng viên hướng dẫn rồi gửi để được xét duyệt.')
  }

  const refresh = () => { void refreshRound(); void load() }

  // ----- Nội dung chính theo từng tình huống -----
  let body: ReactNode
  if (roundLoading || !loaded) {
    body = <p className="text-base text-pending">Đang tải...</p>
  } else if (!round || !withinDates) {
    body = <Notice title="Chưa trong thời gian đề xuất">
      {round ? 'Đợt hiện tại chưa mở hoặc đã hết thời gian đăng ký đề tài.' : 'Hiện chưa có đợt nghiên cứu nào đang mở.'}
    </Notice>
  } else if (proposal) {
    body = <div className="space-y-5">
      {/* Chỉ tóm tắt tình trạng; tiến trình đầy đủ, thành viên, phiên bản và lịch sử nằm ở trang chi tiết đề tài. */}
      <section className={`${panel} space-y-3`}>
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-sm text-pending">{topicCode(proposal.maDeTai)} · {sourceLabel(proposal.nguonDeXuat)} · tạo {formatDate(proposal.ngayTao)}</p>
            <h2 className="mt-1 text-xl font-bold text-slate-900">{proposal.tenDeTai}</h2>
          </div>
          <TopicStatusBadge status={proposal.trangThai} size="lg" />
        </div>
        <p className="text-base text-slate-700">{nextAction(proposal.trangThai, proposal.tenGVHD)}</p>
        <p className="text-base text-slate-700"><span className="font-medium">Giảng viên hướng dẫn:</span> {proposal.tenGVHD || 'Chưa chọn'}</p>
        {proposal.ghiChuXetDuyet && (
          <p className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-base text-amber-900">
            <strong>Ý kiến xét duyệt gần nhất:</strong> {proposal.ghiChuXetDuyet}
          </p>
        )}
        <div className="flex flex-wrap gap-2">
          <Link to={`/topics/${proposal.maDeTai}`} className={primary}>Xem tiến trình chi tiết</Link>
          {proposal.khoaNhomVaGVHD && <Link to="/sinhvien/exception-requests" className={secondary}>Gửi yêu cầu ngoại lệ</Link>}
        </div>
        {proposal.khoaNhomVaGVHD && (
          <p className="text-sm text-pending">Khoa đã duyệt, nhóm và GVHD đã khóa. Mọi thay đổi cần gửi yêu cầu ngoại lệ để Khoa xét duyệt.</p>
        )}
        {!editing && (
          <div className="space-y-3 border-t border-slate-200 pt-4 text-base">
            <div><h3 className="font-semibold">Mô tả</h3><p className="mt-1 whitespace-pre-wrap text-slate-700">{proposal.moTa || 'Chưa có mô tả.'}</p></div>
            <div><h3 className="font-semibold">Mục tiêu</h3><p className="mt-1 whitespace-pre-wrap text-slate-700">{proposal.mucTieu || 'Chưa có mục tiêu.'}</p></div>
          </div>
        )}
        {!isOwner && <p className="text-sm text-pending">Chỉ nhóm trưởng được chỉnh sửa và gửi đề xuất.</p>}
      </section>

      {editing && (
        <section className={`${panel} space-y-4`}>
          <h2 className="text-lg font-semibold text-slate-900">{mayEdit ? 'Soạn đề xuất' : 'Chỉnh sửa theo yêu cầu của Khoa'}</h2>
          {ContentFields()}
          <label className="block text-base">Lý do chỉnh sửa
            <input className={field} maxLength={2000} value={revisionReason} onChange={e => setRevisionReason(e.target.value)} />
          </label>
          <DuplicateCheckPanel result={duplicate.result} loading={duplicate.loading} error={duplicate.error}
            giaiTrinh={giaiTrinh} onGiaiTrinhChange={setGiaiTrinh} disabled={working} />
          <div className="flex flex-wrap gap-2">
            {mayEdit && <button type="button" className={secondary} disabled={working || !form.tenDeTai.trim()}
              onClick={() => void run(() => groupResearchService.revise(proposal.maDeTai, { ...form, lyDoSua: revisionReason }), 'Đã lưu bản chỉnh sửa.')}>
              Lưu bản nháp</button>}
            {mayResubmit && <button type="button" className={primary} disabled={working || !form.tenDeTai.trim() || blocked}
              onClick={() => void run(() => groupResearchService.resubmitFaculty(proposal.maDeTai, { ...form, lyDoSua: revisionReason, giaiTrinhTrungLap: explanation }),
                'Đã nộp lại cho Khoa xét duyệt.')}>Nộp lại cho Khoa duyệt</button>}
          </div>
        </section>
      )}

      {isOwner && (proposal.trangThai === 'BiTuChoi' || proposal.trangThai === 'Rut' || proposal.trangThai === 'DeCuongKhongDat') && (
        <section className={`${panel} space-y-3`}>
          <h2 className="text-lg font-semibold text-slate-900">Chọn đề tài khác</h2>
          <p className="text-base text-slate-700">
            Đề tài này đã kết thúc nên không gửi lại được. Bạn có thể chọn đề tài khác: đăng ký đề tài do giảng viên đăng hoặc tự đề xuất đề tài mới.
            Đề tài hiện tại vẫn được lưu để xem lịch sử.
          </p>
          <button type="button" className={primary} disabled={working} onClick={() => void releaseTopic(proposal.maDeTai)}>
            Chọn đề tài khác
          </button>
        </section>
      )}

      {mayEdit && (
        <section className={`${panel} space-y-3`}>
          <h2 className="text-lg font-semibold text-slate-900">Gửi giảng viên hướng dẫn</h2>
          <p className="text-base text-pending">Lưu bản nháp trước nếu bạn vừa sửa nội dung, sau đó chọn giảng viên và gửi.</p>
          <label className="block text-base">Giảng viên hướng dẫn
            <select className={field} value={supervisorId} onChange={e => setSupervisorId(Number(e.target.value))}>
              <option value={0}>Chọn giảng viên...</option>
              {lecturers.map(l => (
                <option key={l.maGiangVien} value={l.maGiangVien} disabled={l.conLai <= 0}>
                  {l.hoTen} - {l.conLai > 0 ? `còn ${l.conLai} chỗ` : 'đã hết chỗ'} (đã nhận {l.daNhan}/{l.gioiHan})
                </option>
              ))}
            </select>
          </label>
          <button type="button" className={primary} disabled={working || !supervisorId || blocked}
            onClick={() => void run(() => groupResearchService.submit(proposal.maDeTai, supervisorId, explanation), 'Đã gửi giảng viên hướng dẫn xem xét.')}>
            Gửi GVHD duyệt
          </button>
          <button type="button" className={`${secondary} ml-2`} disabled={working} onClick={() => void releaseTopic(proposal.maDeTai)}>
            Hủy đề xuất, chọn hướng khác
          </button>
          <p className="text-sm text-pending">Hệ thống kiểm tra lại tín chỉ, lệnh cấm, số thành viên, giới hạn của giảng viên và mức trùng lặp trước khi gửi.</p>
        </section>
      )}
    </div>
  } else if (creating) {
    body = <div className="space-y-5">
      <Notice title="Cách thức đề xuất">
        <ol className="list-decimal space-y-1 pl-5">
          <li>Nhóm trưởng soạn đề xuất và lưu bản nháp (hệ thống kiểm tra trùng lặp ngay khi bạn nhập).</li>
          <li>Chọn giảng viên hướng dẫn và gửi để giảng viên xác nhận.</li>
          <li>Sau khi giảng viên đồng ý, Khoa xem xét và duyệt chính thức.</li>
        </ol>
      </Notice>
      <form onSubmit={create} className={`${panel} space-y-4`}>
        <h2 className="text-lg font-semibold text-slate-900">Đề xuất đề tài mới</h2>
        <p className="text-base text-pending">Nhóm của bạn: <strong className="text-slate-900">Nhóm {freeLeaderGroup?.maNhom}</strong> ({freeLeaderGroup?.soThanhVien}/{freeLeaderGroup?.toiDa} thành viên)</p>
        {ContentFields()}
        {/* Lưu nháp chưa cần giải trình; giải trình nhập ở bước gửi GVHD. */}
        <DuplicateCheckPanel result={duplicate.result ? { ...duplicate.result, canGiaiTrinh: false } : null}
          loading={duplicate.loading} error={duplicate.error} giaiTrinh={giaiTrinh} onGiaiTrinhChange={setGiaiTrinh} disabled={working} />
        <button type="submit" disabled={working || !form.tenDeTai.trim() || (duplicate.result !== null && !duplicate.result.choPhepDiTiep)} className={primary}>
          Lưu bản nháp
        </button>
      </form>
    </div>
  } else if (leaderGroup?.maDeTai) {
    body = <Notice title="Nhóm của bạn đã có đề tài" action={<Link to="/sinhvien/exception-requests" className={secondary}>Gửi yêu cầu ngoại lệ</Link>}>
      Mỗi nhóm chỉ có một đề tài trong đợt. Muốn thay đổi, hãy gửi yêu cầu ngoại lệ để Khoa xét duyệt.
    </Notice>
  } else if (myGroups.length > 0) {
    body = <Notice title="Chỉ nhóm trưởng được đề xuất">
      Bạn đang ở Nhóm {myGroups[0].maNhom} nhưng không phải nhóm trưởng. Hãy nhờ nhóm trưởng ({myGroups[0].tenTruongNhom}) tạo đề xuất.
    </Notice>
  } else {
    body = <Notice title="Bạn chưa có nhóm trong đợt này"
      action={<Link to="/sinhvien/group-topic/my-group" className={primary}>Tạo nhóm</Link>}>
      Cần có nhóm hợp lệ trước khi đề xuất hoặc đăng ký đề tài.
    </Notice>
  }

  function ContentFields() {
    return <>
      <label className="block text-base">Tên đề tài <span className="text-red-600">*</span>
        <input className={field} maxLength={300} required value={form.tenDeTai} onChange={e => setForm(f => ({ ...f, tenDeTai: e.target.value }))} />
      </label>
      <label className="block text-base">Mô tả
        <textarea className={field} rows={4} maxLength={5000} value={form.moTa} onChange={e => setForm(f => ({ ...f, moTa: e.target.value }))} />
      </label>
      <label className="block text-base">Mục tiêu
        <textarea className={field} rows={4} maxLength={5000} value={form.mucTieu} onChange={e => setForm(f => ({ ...f, mucTieu: e.target.value }))} />
      </label>
    </>
  }

  return <div className="space-y-5">
    <div className="flex flex-wrap items-start justify-between gap-3">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">{!loaded || leaderGroup || myGroups.length === 0 ? 'Đề xuất đề tài nghiên cứu' : 'Đề tài của nhóm'}</h1>
        <p className="text-base text-pending">{proposal ? nextAction(proposal.trangThai, proposal.tenGVHD) : 'Soạn đề xuất cho nhóm, chọn giảng viên hướng dẫn và theo dõi kết quả'}</p>
      </div>
      <button className={secondary} onClick={refresh}>Làm mới</button>
    </div>
    {error && <div role="alert" className="rounded-lg border border-red-200 bg-red-50 p-3 text-base text-red-700">{error}</div>}
    {notice && <div role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 p-3 text-base text-emerald-800">{notice}</div>}
    {body}
  </div>
}
