import { useEffect, useState } from 'react'
import DuplicateCheckPanel from '../../components/duplicateCheck/DuplicateCheckPanel'
import { useDuplicateCheck } from '../../hooks/useDuplicateCheck'
import { isDuplicateBlocking, toCheckRequest } from '../../utils/duplicateCheck'
import TopicProposalVersionHistory from '../../components/topics/TopicProposalVersionHistory'
import { studentGroupService } from '../../services/studentGroupService'
import { studentTopicProposalService } from '../../services/studentTopicProposalService'
import { topicApiError, topicService } from '../../services/topicService'
import { resolveActiveLeaderGroup } from '../../utils/topicRegistrationGroup'
import type {
  StudentLeaderGroup,
  TopicStudentSupervisor,
  TopicSubmission,
  TopicVersion,
  TopicVersionComparison,
} from '../../types/studentTopic'

type ProposalDraft = {
  tenDeTai: string
  moTa: string
  mucTieu: string
  maGiangVienBaoTro: number | ''
  lyDoSua: string
}

const emptyDraft: ProposalDraft = {
  tenDeTai: '',
  moTa: '',
  mucTieu: '',
  maGiangVienBaoTro: '',
  lyDoSua: '',
}

export default function TopicProposalPage() {
  const [activeGroup, setActiveGroup] = useState<StudentLeaderGroup | null>(null)
  const [groupProblem, setGroupProblem] = useState<string | null>(null)
  const [supervisors, setSupervisors] = useState<TopicStudentSupervisor[]>([])
  const [current, setCurrent] = useState<TopicSubmission | null>(null)
  const [versions, setVersions] = useState<TopicVersion[]>([])
  const [fromVersion, setFromVersion] = useState(1)
  const [toVersion, setToVersion] = useState(1)
  const [comparison, setComparison] = useState<TopicVersionComparison | null>(null)
  const [draft, setDraft] = useState(emptyDraft)
  const [loading, setLoading] = useState(true)
  const [pending, setPending] = useState(false)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [compareError, setCompareError] = useState<string | null>(null)
  const [giaiTrinh, setGiaiTrinh] = useState('')

  useEffect(() => {
    let cancelled = false
    async function load() {
      try {
        const [leaderGroups, periods] = await Promise.all([
          studentGroupService.getLeaderGroups(), topicService.periods(),
        ])
        if (cancelled) return
        const resolved = resolveActiveLeaderGroup(leaderGroups, periods)
        if (resolved.kind !== 'found') {
          setGroupProblem(resolved.kind === 'ambiguous'
            ? 'Có nhiều nhóm trưởng hoặc nhiều đợt đang hoạt động. Vui lòng liên hệ quản trị viên để kiểm tra.'
            : 'Bạn chưa là Chủ nhiệm của nhóm nào trong đợt đang hoạt động.')
          return
        }
        const group = resolved.group
        setActiveGroup(group)
        if (!group.maDeTai) {
          if (group.duDieuKien) {
            const activeSupervisors = await studentGroupService.getSupervisors()
            if (!cancelled) setSupervisors(activeSupervisors)
          }
          return
        }
        const submission = await studentTopicProposalService.current(group.maNhom)
        if (cancelled) return
        setCurrent(submission)
        setDraft({
          tenDeTai: submission.tenDeTai,
          moTa: submission.moTa ?? '',
          mucTieu: submission.mucTieu ?? '',
          maGiangVienBaoTro: submission.giangVienBaoTro?.ma ?? '',
          lyDoSua: '',
        })
        if (submission.nguonDeXuat === 'SV_DeXuat') {
          const history = await studentTopicProposalService.versions(group.maNhom, submission.maDeTai)
          if (cancelled) return
          setVersions(history)
          if (history.length > 0) {
            setFromVersion(history[0].soPhienBan)
            setToVersion(history[history.length - 1].soPhienBan)
          }
        }
      } catch (requestError) {
        if (!cancelled) setLoadError(topicApiError(requestError).message)
      } finally {
        if (!cancelled) setLoading(false)
      }
    }
    void load()
    return () => { cancelled = true }
  }, [])

  const selectedGroup = activeGroup
  const canEdit = current?.nguonDeXuat === 'SV_DeXuat' && current.trangThai === 'ChoGVHD'
  const canCreate = selectedGroup?.duDieuKien === true && selectedGroup.maDeTai === null
  const isReadOnly = Boolean(current && !canEdit)

  // Mỗi lần gửi hoặc sửa đều được backend kiểm tra trùng, nên luôn kiểm tra thử khi đang soạn.
  const duplicate = useDuplicateCheck(selectedGroup && (canCreate || canEdit)
    ? toCheckRequest({
      maDot: selectedGroup.maDot,
      tenDeTai: draft.tenDeTai,
      moTa: draft.moTa,
      mucTieu: draft.mucTieu,
      maDeTai: canEdit ? current?.maDeTai : undefined,
    })
    : null)
  const duplicateBlocking = isDuplicateBlocking(duplicate.result, giaiTrinh)
  const giaiTrinhValue = duplicate.result?.canGiaiTrinh ? giaiTrinh.trim() : undefined

  const updateDraft = (field: keyof ProposalDraft, value: string) => {
    setDraft(previous => ({ ...previous, [field]: value }))
    setFieldErrors(previous => ({ ...previous, [field]: '' }))
  }

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!selectedGroup || pending) return
    setPending(true)
    setError(null)
    setFieldErrors({})
    try {
      if (canEdit && current) {
        const updated = await studentTopicProposalService.update(selectedGroup.maNhom, current.maDeTai, {
          tenDeTai: draft.tenDeTai,
          moTa: draft.moTa,
          mucTieu: draft.mucTieu,
          lyDoSua: draft.lyDoSua,
          giaiTrinh: giaiTrinhValue,
        })
        setCurrent(updated)
        setGiaiTrinh('')
        setDraft(previous => ({ ...previous, lyDoSua: '' }))
        const history = await studentTopicProposalService.versions(selectedGroup.maNhom, updated.maDeTai)
        setVersions(history)
        if (history.length > 1) {
          setFromVersion(history[history.length - 2].soPhienBan)
          setToVersion(history[history.length - 1].soPhienBan)
        }
        setComparison(null)
      } else if (canCreate && typeof draft.maGiangVienBaoTro === 'number') {
        const created = await studentTopicProposalService.create(selectedGroup.maNhom, {
          tenDeTai: draft.tenDeTai,
          moTa: draft.moTa,
          mucTieu: draft.mucTieu,
          maGiangVienBaoTro: draft.maGiangVienBaoTro,
          giaiTrinh: giaiTrinhValue,
        })
        setGiaiTrinh('')
        setCurrent(created)
        const history = await studentTopicProposalService.versions(selectedGroup.maNhom, created.maDeTai)
        setVersions(history)
        if (history.length > 0) {
          setFromVersion(history[0].soPhienBan)
          setToVersion(history[history.length - 1].soPhienBan)
        }
      }
    } catch (requestError) {
      const parsed = topicApiError(requestError)
      setError(parsed.message)
      setFieldErrors(parsed.fieldErrors)
    } finally {
      setPending(false)
    }
  }

  const handleCompare = async () => {
    if (!selectedGroup || !current || fromVersion === toVersion) return
    setCompareError(null)
    try {
      setComparison(await studentTopicProposalService.compare(
        selectedGroup.maNhom, current.maDeTai, fromVersion, toVersion,
      ))
    } catch (requestError) {
      setCompareError(topicApiError(requestError).message)
    }
  }

  const inputClass = 'w-full rounded-lg border border-gray-300 px-3 py-2'

  return (
    <section className="mx-auto max-w-4xl space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6">
      <header>
        <h1 className="text-xl font-bold">Đề xuất đề tài mới</h1>
        <p className="mt-1 text-pending">Nhập nội dung đề xuất và chọn giảng viên bảo trợ cho nhóm của bạn.</p>
      </header>

      {(loadError || error) && <p role="alert" className="rounded-lg bg-danger/10 p-3 text-danger">{loadError || error}</p>}
      {loading && <p aria-live="polite">Đang tải dữ liệu…</p>}
      {!loading && !loadError && groupProblem && <p className="rounded-lg bg-page p-4">{groupProblem}</p>}

      {!loading && selectedGroup && (
        <>
          {!current && !canCreate && !loadError && (
            <div className="rounded-lg bg-danger/10 p-3 text-danger">
              <p>Nhóm hiện chưa đủ điều kiện gửi đề xuất.</p>
              <ul className="list-disc pl-5">
                {selectedGroup.lyDoChuaDuDieuKien.map(reason => <li key={reason}>{reason}</li>)}
              </ul>
            </div>
          )}

          {current && (
            <div className="rounded-lg bg-page p-3">
              <p><strong>Trạng thái:</strong> {current.trangThai === 'ChoGVHD' ? 'Chờ giảng viên duyệt' : current.trangThai}</p>
              <p><strong>Giảng viên bảo trợ:</strong> {current.giangVienBaoTro?.hoTen ?? 'Chưa phân công'}</p>
              {isReadOnly && <p className="mt-1">Đề tài này chỉ được xem; đề xuất không ở trạng thái ChoGVHD hoặc không do nhóm tạo.</p>}
            </div>
          )}

          {((canCreate && !current && !loadError) || canEdit) && (
            <form onSubmit={event => void handleSubmit(event)} className="space-y-4">
              <label className="grid gap-1 font-semibold" htmlFor="proposal-title">
                Tên đề tài
                <input id="proposal-title" required maxLength={300} value={draft.tenDeTai}
                  disabled={pending} onChange={event => updateDraft('tenDeTai', event.target.value)}
                  aria-invalid={Boolean(fieldErrors.tenDeTai)} className={inputClass} />
                {fieldErrors.tenDeTai && <span className="text-sm font-normal text-danger">{fieldErrors.tenDeTai}</span>}
              </label>
              <label className="grid gap-1 font-semibold" htmlFor="proposal-description">
                Mô tả
                <textarea id="proposal-description" required rows={4} value={draft.moTa}
                  disabled={pending} onChange={event => updateDraft('moTa', event.target.value)}
                  aria-invalid={Boolean(fieldErrors.moTa)} className={inputClass} />
                {fieldErrors.moTa && <span className="text-sm font-normal text-danger">{fieldErrors.moTa}</span>}
              </label>
              <label className="grid gap-1 font-semibold" htmlFor="proposal-objective">
                Mục tiêu
                <textarea id="proposal-objective" required rows={3} value={draft.mucTieu}
                  disabled={pending} onChange={event => updateDraft('mucTieu', event.target.value)}
                  aria-invalid={Boolean(fieldErrors.mucTieu)} className={inputClass} />
                {fieldErrors.mucTieu && <span className="text-sm font-normal text-danger">{fieldErrors.mucTieu}</span>}
              </label>

              <DuplicateCheckPanel
                result={duplicate.result}
                loading={duplicate.loading}
                error={duplicate.error}
                giaiTrinh={giaiTrinh}
                onGiaiTrinhChange={setGiaiTrinh}
                giaiTrinhError={fieldErrors.giaiTrinh}
                disabled={pending}
              />

              {canEdit
                ? <p><strong>Giảng viên bảo trợ:</strong> {current?.giangVienBaoTro?.hoTen ?? '–'}</p>
                : <label className="grid gap-1 font-semibold" htmlFor="proposal-supervisor">
                    Giảng viên bảo trợ
                    <select id="proposal-supervisor" required value={draft.maGiangVienBaoTro}
                      disabled={pending} onChange={event => setDraft(previous => ({
                        ...previous, maGiangVienBaoTro: event.target.value ? Number(event.target.value) : '',
                      }))} className={inputClass}>
                      <option value="">Chọn giảng viên</option>
                      {supervisors.map(supervisor => (
                        <option key={supervisor.ma} value={supervisor.ma}>{supervisor.hoTen}</option>
                      ))}
                    </select>
                    {fieldErrors.maGiangVienBaoTro && (
                      <span className="text-sm font-normal text-danger">{fieldErrors.maGiangVienBaoTro}</span>
                    )}
                  </label>}

              {canEdit && (
                <label className="grid gap-1 font-semibold" htmlFor="proposal-edit-reason">
                  Lý do sửa
                  <textarea id="proposal-edit-reason" required rows={2} value={draft.lyDoSua}
                    disabled={pending} onChange={event => updateDraft('lyDoSua', event.target.value)}
                    aria-invalid={Boolean(fieldErrors.lyDoSua)} className={inputClass} />
                  {fieldErrors.lyDoSua && <span className="text-sm font-normal text-danger">{fieldErrors.lyDoSua}</span>}
                </label>
              )}
              <button type="submit" disabled={pending || (!canEdit && !canCreate) || duplicateBlocking}
                className="rounded-lg bg-primary px-5 py-2 font-semibold text-white disabled:opacity-50">
                {pending ? 'Đang gửi…' : canEdit ? 'Lưu phiên bản mới' : 'Gửi đề xuất'}
              </button>
            </form>
          )}

          {versions.length > 0 && current?.nguonDeXuat === 'SV_DeXuat' && (
            <TopicProposalVersionHistory
              versions={versions}
              from={fromVersion}
              to={toVersion}
              comparison={comparison}
              compareError={compareError}
              onFromChange={version => { setFromVersion(version); setComparison(null) }}
              onToChange={version => { setToVersion(version); setComparison(null) }}
              onCompare={() => void handleCompare()}
            />
          )}
        </>
      )}
    </section>
  )
}
