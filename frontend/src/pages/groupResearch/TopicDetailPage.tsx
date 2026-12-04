import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import {
  groupResearchService,
  type Group,
  type HistoryItem,
  type Proposal,
  type ProposalVersion,
} from '../../services/groupResearchService'
import { topicExceptionService } from '../../services/topicExceptionService'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { TopicResultDetail } from '../../types/defenseResults'
import { conclusionLabel, conclusionTone, councilRoleLabel, formatScore, scoreSourceLabel, summaryStatusLabel, summaryStatusTone } from '../defenseResults/defenseResultHelpers'
import TopicProgress from '../../components/topics/TopicProgress'
import TopicStatusBadge from '../../components/topics/TopicStatusBadge'
import FinalReportSection from '../../components/finalReport/FinalReportSection'
import { hasStartedExecution, isLockedStatus, memberStatusLabel, requestStatusInfo, sourceLabel, statusInfo, topicCode } from '../../utils/topicDisplay'
import type {
  CreateTopicExceptionPayload,
  EligibleExceptionTopic,
  MemberChangeAction,
  TopicExceptionItem,
  TopicExceptionKind,
} from '../../types/topicException'
import {
  field,
  formatDate,
  History,
  panel,
  primary,
  problem,
  secondary,
} from './shared'

type DetailTab = 'overview' | 'members' | 'versions' | 'scores' | 'exceptions' | 'history' | 'documents'

export default function TopicDetailPage() {
  const { topicId: rawTopicId } = useParams<{ topicId: string }>()
  const topicId = Number(rawTopicId ?? 0)
  const navigate = useNavigate()
  const location = useLocation()
  // Quay về trang trước; nếu mở thẳng bằng đường dẫn (không có trang trước) thì về trang chủ của vai trò.
  const goBack = () => (location.key !== 'default' ? navigate(-1) : navigate('/', { replace: true }))

  const [proposal, setProposal] = useState<Proposal | null>(null)
  const [group, setGroup] = useState<Group | null>(null)
  const [versions, setVersions] = useState<ProposalVersion[]>([])
  const [history, setHistory] = useState<HistoryItem[]>([])
  const [exceptions, setExceptions] = useState<TopicExceptionItem[]>([])
  const [eligibleTopic, setEligibleTopic] = useState<EligibleExceptionTopic | null>(null)
  const [topicScoreResult, setTopicScoreResult] = useState<TopicResultDetail | null>(null)

  const [activeTab, setActiveTab] = useState<DetailTab>('overview')

  // Exception request form states (S04 Lecturer / Student exception submission)
  const [kind, setKind] = useState<TopicExceptionKind>('DoiGVHD')
  const [reason, setReason] = useState('')
  const [newSupervisorId, setNewSupervisorId] = useState<number>(0)
  const [memberAction, setMemberAction] = useState<MemberChangeAction>('ThemThanhVien')
  const [oldMemberStudentId, setOldMemberStudentId] = useState<number>(0)
  const [newMemberCode, setNewMemberCode] = useState('')
  const [newLeaderStudentId, setNewLeaderStudentId] = useState<number>(0)
  const [newTitle, setNewTitle] = useState('')
  const [newDescription, setNewDescription] = useState('')
  const [newObjective, setNewObjective] = useState('')
  const [duplicateExplanation, setDuplicateExplanation] = useState('')

  const [loading, setLoading] = useState(true)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const loadAll = useCallback(async () => {
    if (!topicId || Number.isNaN(topicId)) {
      setError('Mã đề tài không hợp lệ.')
      setLoading(false)
      return
    }
    setLoading(true)
    try {
      const p = await groupResearchService.proposal(topicId)
      setProposal(p)
      setNewTitle((prev) => prev || p.tenDeTai)
      setNewDescription((prev) => prev || (p.moTa ?? ''))
      setNewObjective((prev) => prev || (p.mucTieu ?? ''))

      const [g, v, h, exList, myTopics, scoreRes] = await Promise.all([
        groupResearchService.group(p.maNhom),
        groupResearchService.proposalVersions(topicId),
        groupResearchService.proposalHistory(topicId),
        topicExceptionService.list({ topicId }),
        topicExceptionService.myLockedTopics(p.maDot).catch(() => [] as EligibleExceptionTopic[]),
        defenseResultsService.topicResult(topicId).catch(() => null),
      ])
      setGroup(g)
      setVersions(v)
      setHistory(h)
      setExceptions(exList)
      setEligibleTopic(myTopics.find((t) => t.maDeTai === topicId) ?? null)
      setTopicScoreResult(scoreRes)
      setError('')
    } catch (e) {
      setError(problem(e))
    } finally {
      setLoading(false)
    }
  }, [topicId])

  useEffect(() => {
    void loadAll()
  }, [loadAll])

  const availableSupervisors = useMemo(
    () =>
      (eligibleTopic?.giangVienHuongDan ?? []).filter(
        (gv) => gv.maGiangVien !== proposal?.maGVHD,
      ),
    [eligibleTopic, proposal?.maGVHD],
  )

  const nonLeaderMembers = useMemo(
    () =>
      (group?.thanhVien ?? []).filter(
        (m) => m.trangThai === 'DaVao' && m.maSinhVien !== group?.maTruongNhom,
      ),
    [group],
  )

  const handleSubmitException = async () => {
    if (!proposal) return
    if (!reason.trim()) {
      setError('Vui lòng nhập lý do gửi yêu cầu ngoại lệ.')
      return
    }

    const payload: CreateTopicExceptionPayload = {
      maDeTai: proposal.maDeTai,
      loaiNgoaiLe: kind,
      lyDo: reason.trim(),
    }

    if (kind === 'DoiGVHD') {
      if (!newSupervisorId) {
        setError('Vui lòng chọn giảng viên hướng dẫn (GVHD) mới.')
        return
      }
      payload.maGVHDMoi = newSupervisorId
    } else if (kind === 'DoiTenDeTai') {
      if (!newTitle.trim()) {
        setError('Vui lòng nhập tên đề tài mới.')
        return
      }
      payload.tenDeTaiMoi = newTitle.trim()
      payload.moTaMoi = newDescription.trim() || null
      payload.mucTieuMoi = newObjective.trim() || null
      payload.giaiTrinhTrungLap = duplicateExplanation.trim() || null
    } else if (kind === 'DoiThanhVien') {
      payload.loaiThayDoiThanhVien = memberAction
      if (memberAction === 'BoThanhVien' || memberAction === 'ThayTheThanhVien') {
        if (!oldMemberStudentId) {
          setError('Vui lòng chọn thành viên cần bớt/thay thế.')
          return
        }
        payload.maSinhVienCu = oldMemberStudentId
      }
      if (memberAction === 'ThemThanhVien' || memberAction === 'ThayTheThanhVien') {
        if (!newMemberCode.trim()) {
          setError('Vui lòng nhập MSSV của thành viên mới.')
          return
        }
        payload.maSoSinhVienMoi = newMemberCode.trim().toUpperCase()
      }
    } else if (kind === 'DoiChuNhiem') {
      if (!newLeaderStudentId) {
        setError('Vui lòng chọn thành viên nhận vai trò Chủ nhiệm đề tài mới.')
        return
      }
      payload.maChuNhiemMoi = newLeaderStudentId
    } else if (kind === 'RutNhom' && oldMemberStudentId > 0) {
      payload.maSinhVienCu = oldMemberStudentId
    }

    setSubmitting(true)
    setError('')
    setNotice('')
    try {
      const created = await topicExceptionService.create(payload)
      setNotice(
        `Đã gửi yêu cầu ngoại lệ ${created.yeuCau.maYeuCauHienThi} (${created.yeuCau.tenLoaiNgoaiLe}) tới Khoa xét duyệt.`,
      )
      setReason('')
      setNewMemberCode('')
      setDuplicateExplanation('')
      await loadAll()
      setActiveTab('exceptions')
    } catch (e) {
      setError(problem(e))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="space-y-5">
      {/* Header */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <button type="button" onClick={goBack} className="mb-1 text-base font-medium text-primary hover:underline">
            &larr; Quay lại
          </button>
          <p className="text-base text-pending">
            Tiến trình, thành viên nhóm, các phiên bản, yêu cầu ngoại lệ sau khóa và lịch sử xét duyệt
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <button className={secondary} onClick={() => void loadAll()}>
            Làm mới
          </button>
        </div>
      </div>

      {error && (
        <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">
          {error}
        </p>
      )}
      {notice && (
        <p role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-800">
          {notice}
        </p>
      )}

      {loading && (
        <div className={panel}>
          <p className="text-sm text-pending">Đang tải thông tin chi tiết đề tài...</p>
        </div>
      )}

      {!loading && proposal && (
        <>
          {/* Summary Banner */}
          <section className={`${panel} space-y-3`}>
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex flex-wrap items-center gap-2">
                <span className="rounded bg-blue-100 px-3 py-1 text-sm font-bold text-blue-800">
                  Mã đề tài {topicCode(proposal.maDeTai)}
                </span>
                <TopicStatusBadge status={proposal.trangThai} />
                <span className="rounded-full border border-slate-200 bg-white px-3 py-0.5 text-sm font-medium text-slate-700">
                  {sourceLabel(proposal.nguonDeXuat)}
                </span>
                <span
                  className={`rounded-full px-3 py-0.5 text-sm font-semibold ${
                    proposal.khoaNhomVaGVHD
                      ? 'bg-emerald-100 text-emerald-900'
                      : 'bg-amber-100 text-amber-900'
                  }`}
                >
                  {proposal.khoaNhomVaGVHD
                    ? 'Đã khóa Nhóm & GVHD'
                    : 'Chưa khóa Nhóm & GVHD'}
                </span>
              </div>
              {proposal.khoaNhomVaGVHD && isLockedStatus(proposal.trangThai) && eligibleTopic && (
                <button
                  type="button"
                  className={primary}
                  onClick={() => setActiveTab('exceptions')}
                >
                  Gửi yêu cầu ngoại lệ sau khóa
                </button>
              )}
            </div>

            <h2 className="text-xl font-bold text-slate-900">{proposal.tenDeTai}</h2>

            <div className="grid gap-4 rounded-lg bg-slate-50 p-4 text-sm sm:grid-cols-2 lg:grid-cols-4">
              <div>
                <span className="text-slate-500 block">Nhóm nghiên cứu</span>
                <strong className="text-slate-900">
                  Nhóm #{proposal.maNhom} ({group?.soThanhVien ?? 0}/{group?.toiDa ?? 0} thành viên)
                </strong>
              </div>
              <div>
                <span className="text-slate-500 block">Chủ nhiệm đề tài (CNĐT)</span>
                <strong className="text-slate-900">{group?.tenTruongNhom ?? '—'}</strong>
              </div>
              <div>
                <span className="text-slate-500 block">Giảng viên hướng dẫn (GVHD)</span>
                <strong className="text-slate-900">{proposal.tenGVHD}</strong>
              </div>
              <div>
                <span className="text-slate-500 block">Phiên bản và mức trùng lặp</span>
                <strong className="text-slate-900">
                  Phiên bản {proposal.soPhienBan} · trùng lặp {proposal.tyLeTrungLapCaoNhat ?? 0}%
                </strong>
              </div>
            </div>
          </section>

          <TopicProgress
            status={proposal.trangThai}
            supervisorName={proposal.tenGVHD}
            passedSupervisor={history.some((h) => h.hanhDong === 'GVHDChapNhan')}
            locked={Boolean(proposal.khoaNhomVaGVHD)}
          />

          {/* Navigation Tabs (S04) */}
          <div className="flex flex-wrap gap-2 border-b border-slate-200 pb-2">
            {(
              [
                ['overview', 'Mô tả đề tài'],
                ['members', `Thành viên (${group?.thanhVien.length ?? 0})`],
                ['versions', `Phiên bản (${versions.length})`],
                ['scores', 'Điểm & kết quả'],
                ['exceptions', `Yêu cầu ngoại lệ (${exceptions.length})`],
                ['history', `Lịch sử hoạt động (${history.length})`],
                ...(hasStartedExecution(proposal.trangThai) ? [['documents', 'Báo cáo cuối kỳ & tài liệu'] as [DetailTab, string]] : []),
              ] as Array<[DetailTab, string]>
            ).map(([key, label]) => (
              <button
                key={key}
                type="button"
                onClick={() => setActiveTab(key)}
                className={`rounded-lg px-4 py-2.5 text-base font-semibold transition-colors ${
                  activeTab === key
                    ? 'bg-primary text-white shadow-xs'
                    : 'bg-white text-slate-700 border border-slate-200 hover:bg-slate-100'
                }`}
              >
                {label}
              </button>
            ))}
          </div>

          {/* Tab 1: Overview */}
          {activeTab === 'overview' && (
            <section className={`${panel} space-y-4 text-sm`}>
              <div>
                <h3 className="font-semibold text-slate-900">Mô tả đề tài</h3>
                <p className="mt-1 whitespace-pre-wrap text-slate-700">
                  {proposal.moTa || 'Chưa có mô tả chi tiết.'}
                </p>
              </div>
              <div>
                <h3 className="font-semibold text-slate-900">Mục tiêu nghiên cứu</h3>
                <p className="mt-1 whitespace-pre-wrap text-slate-700">
                  {proposal.mucTieu || 'Chưa cập nhật mục tiêu.'}
                </p>
              </div>
              {proposal.khoaNhomVaGVHD && (
                <div className="rounded-lg border border-blue-200 bg-blue-50 p-3 text-sm text-blue-950">
                  <strong>Quy định sau khi khóa đề tài:</strong> Nhóm nghiên cứu và GVHD đã được khóa sau khi Khoa phê duyệt chính thức. Sinh viên hoặc Giảng viên hướng dẫn muốn thay đổi GVHD, đổi tên đề tài, đổi thành viên, đổi Chủ nhiệm hoặc rút đề tài cần gửi{' '}
                  <button
                    type="button"
                    className="font-bold underline"
                    onClick={() => setActiveTab('exceptions')}
                  >
                    Yêu cầu ngoại lệ tại tab Yêu cầu ngoại lệ
                  </button>{' '}
                  để Khoa xét duyệt.
                </div>
              )}
            </section>
          )}

          {/* Tab 2: Members */}
          {activeTab === 'members' && group && (
            <section className={`${panel} space-y-3`}>
              <h3 className="font-semibold text-slate-900">
                Danh sách thành viên Nhóm #{group.maNhom} ({group.soThanhVien}/{group.toiDa})
              </h3>
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left text-sm">
                  <thead>
                    <tr className="border-b border-slate-200 bg-slate-50 text-sm font-semibold uppercase text-slate-600">
                      <th className="px-3 py-2">Họ tên</th>
                      <th className="px-3 py-2">MSSV</th>
                      <th className="px-3 py-2">Vai trò</th>
                      <th className="px-3 py-2">Trạng thái</th>
                      <th className="px-3 py-2">Ngày tham gia</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200">
                    {group.thanhVien.map((m) => (
                      <tr key={m.maThanhVien}>
                        <td className="px-3 py-2.5 font-medium text-slate-900">{m.hoTen}</td>
                        <td className="px-3 py-2.5 text-sm">{m.maSo}</td>
                        <td className="px-3 py-2.5 text-sm">
                          {m.maSinhVien === group.maTruongNhom ? (
                            <span className="rounded bg-blue-100 px-2 py-0.5 font-semibold text-blue-800">
                              Chủ nhiệm đề tài
                            </span>
                          ) : (
                            'Thành viên'
                          )}
                        </td>
                        <td className="px-3 py-2.5 text-sm">{memberStatusLabel(m.trangThai)}</td>
                        <td className="px-3 py-2.5 text-sm text-slate-500">
                          {formatDate(m.ngayThamGia ?? m.ngayMoi)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </section>
          )}

          {/* Tab 3: Versions */}
          {activeTab === 'versions' && (
            <section className={`${panel} space-y-3`}>
              <h3 className="font-semibold text-slate-900">
                Lịch sử phiên bản đề tài ({versions.length})
              </h3>
              <div className="space-y-2">
                {versions.map((v) => (
                  <div
                    key={v.maPhienBan}
                    className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm space-y-1"
                  >
                    <div className="flex items-center justify-between font-semibold text-slate-900">
                      <span>
                        Phiên bản v{v.soPhienBan}: {v.tenDeTai}
                      </span>
                      <span className="text-slate-500">{formatDate(v.ngaySua)}</span>
                    </div>
                    <p className="text-slate-600">
                      Người cập nhật: <strong>{v.tenNguoiSua}</strong> · Độ tương đồng:{' '}
                      <strong>{v.tyLeTrungLapCaoNhat ?? 0}%</strong>
                    </p>
                    {v.lyDoSua && (
                      <p className="text-slate-700">
                        <strong>Lý do cập nhật:</strong> {v.lyDoSua}
                      </p>
                    )}
                  </div>
                ))}
              </div>
            </section>
          )}

          {/* Tab 4: Exception Requests (Gửi yêu cầu ngoại lệ từ trang chi tiết đề tài S04) */}
          {activeTab === 'exceptions' && (
            <div className="grid gap-4 lg:grid-cols-2">
              <section className={`${panel} space-y-4`}>
                <div>
                  <h3 className="text-base font-bold text-slate-900">
                    Gửi yêu cầu ngoại lệ cho đề tài
                  </h3>
                  <p className="text-sm text-slate-500">
                    Giảng viên hướng dẫn hoặc Chủ nhiệm đề tài gửi yêu cầu thay đổi sau khi đề tài đã khóa để Khoa phê duyệt.
                  </p>
                </div>

                {!proposal.khoaNhomVaGVHD || !isLockedStatus(proposal.trangThai) ? (
                  <p className="rounded-lg bg-amber-50 p-3 text-sm text-amber-900 border border-amber-200">
                    Đề tài hiện ở trạng thái <strong>{statusInfo(proposal.trangThai).label}</strong>. Yêu cầu ngoại lệ chỉ áp dụng cho đề tài đã được Khoa duyệt và đã khóa nhóm, GVHD.
                  </p>
                ) : !eligibleTopic ? (
                  <p className="rounded-lg bg-slate-50 p-3 text-sm text-slate-700 border border-slate-200">
                    Bạn chỉ có thể xem đề tài này. Yêu cầu ngoại lệ do nhóm trưởng, thành viên nhóm hoặc giảng viên hướng dẫn hiện tại gửi.
                  </p>
                ) : (
                  <div className="space-y-3">
                    <label className="block text-sm font-medium text-slate-700">
                      Loại yêu cầu ngoại lệ <span className="text-red-600">*</span>
                      <select
                        aria-label="Chọn loại yêu cầu ngoại lệ"
                        className={field}
                        value={kind}
                        onChange={(e) => setKind(e.target.value as TopicExceptionKind)}
                      >
                        <option value="DoiGVHD">Đổi giảng viên hướng dẫn (GVHD)</option>
                        <option value="DoiTenDeTai">Đổi tên &amp; nội dung đề tài</option>
                        <option value="RutDeTai">Rút đề tài (chuyển Rút, không cấm đăng ký)</option>
                        <option value="DoiThanhVien">Đổi thành viên nhóm</option>
                        <option value="DoiChuNhiem">Đổi Chủ nhiệm đề tài (CNĐT)</option>
                        <option value="RutNhom">Rút nhóm / Rời nhóm</option>
                      </select>
                    </label>

                    {kind === 'DoiGVHD' && (
                      <label className="block text-sm font-medium">
                        Chọn GVHD mới thay thế <span className="text-red-600">*</span>
                        <select
                          className={field}
                          value={newSupervisorId}
                          onChange={(e) => setNewSupervisorId(Number(e.target.value))}
                        >
                          <option value={0}>-- Chọn giảng viên hướng dẫn mới --</option>
                          {availableSupervisors.map((gv) => (
                            <option
                              key={gv.maGiangVien}
                              value={gv.maGiangVien}
                              disabled={gv.conLai <= 0}
                            >
                              {gv.hoTen} — Đã nhận {gv.daNhan}/{gv.gioiHan} (Còn lại: {gv.conLai})
                            </option>
                          ))}
                        </select>
                      </label>
                    )}

                    {kind === 'DoiTenDeTai' && (
                      <div className="space-y-2">
                        <label className="block text-sm font-medium">
                          Tên đề tài mới <span className="text-red-600">*</span>
                          <input
                            className={field}
                            maxLength={300}
                            value={newTitle}
                            onChange={(e) => setNewTitle(e.target.value)}
                          />
                        </label>
                        <label className="block text-sm font-medium">
                          Mô tả cập nhật
                          <textarea
                            className={field}
                            rows={2}
                            value={newDescription}
                            onChange={(e) => setNewDescription(e.target.value)}
                          />
                        </label>
                        <label className="block text-sm font-medium">
                          Mục tiêu cập nhật
                          <textarea
                            className={field}
                            rows={2}
                            value={newObjective}
                            onChange={(e) => setNewObjective(e.target.value)}
                          />
                        </label>
                        <label className="block text-sm font-medium">
                          Giải trình trùng lặp (nếu có)
                          <input
                            className={field}
                            value={duplicateExplanation}
                            onChange={(e) => setDuplicateExplanation(e.target.value)}
                          />
                        </label>
                      </div>
                    )}

                    {kind === 'DoiThanhVien' && (
                      <div className="space-y-2">
                        <label className="block text-sm font-medium">
                          Hình thức thay đổi thành viên
                          <select
                            className={field}
                            value={memberAction}
                            onChange={(e) =>
                              setMemberAction(e.target.value as MemberChangeAction)
                            }
                          >
                            <option value="ThemThanhVien">Thêm thành viên mới</option>
                            <option value="BoThanhVien">Bớt thành viên hiện tại</option>
                            <option value="ThayTheThanhVien">Thay thế thành viên</option>
                          </select>
                        </label>
                        {(memberAction === 'BoThanhVien' ||
                          memberAction === 'ThayTheThanhVien') && (
                          <label className="block text-sm font-medium">
                            Thành viên hiện tại cần bớt/thay thế
                            <select
                              className={field}
                              value={oldMemberStudentId}
                              onChange={(e) =>
                                setOldMemberStudentId(Number(e.target.value))
                              }
                            >
                              <option value={0}>-- Chọn thành viên --</option>
                              {nonLeaderMembers.map((m) => (
                                <option key={m.maSinhVien} value={m.maSinhVien}>
                                  {m.hoTen} ({m.maSo})
                                </option>
                              ))}
                            </select>
                          </label>
                        )}
                        {(memberAction === 'ThemThanhVien' ||
                          memberAction === 'ThayTheThanhVien') && (
                          <label className="block text-sm font-medium">
                            MSSV của thành viên mới
                            <input
                              className={field}
                              placeholder="Nhập MSSV..."
                              value={newMemberCode}
                              onChange={(e) => setNewMemberCode(e.target.value)}
                            />
                          </label>
                        )}
                      </div>
                    )}

                    {kind === 'DoiChuNhiem' && (
                      <label className="block text-sm font-medium">
                        Chọn thành viên làm Chủ nhiệm mới <span className="text-red-600">*</span>
                        <select
                          className={field}
                          value={newLeaderStudentId}
                          onChange={(e) => setNewLeaderStudentId(Number(e.target.value))}
                        >
                          <option value={0}>-- Chọn thành viên trong nhóm --</option>
                          {nonLeaderMembers.map((m) => (
                            <option key={m.maSinhVien} value={m.maSinhVien}>
                              {m.hoTen} ({m.maSo})
                            </option>
                          ))}
                        </select>
                      </label>
                    )}

                    {kind === 'RutNhom' && (
                      <label className="block text-sm font-medium">
                        Thành viên rút nhóm
                        <select
                          className={field}
                          value={oldMemberStudentId}
                          onChange={(e) => setOldMemberStudentId(Number(e.target.value))}
                        >
                          <option value={0}>-- Tự rút hoặc chọn thành viên --</option>
                          {nonLeaderMembers.map((m) => (
                            <option key={m.maSinhVien} value={m.maSinhVien}>
                              {m.hoTen} ({m.maSo})
                            </option>
                          ))}
                        </select>
                      </label>
                    )}

                    <label className="block text-sm font-medium">
                      Lý do gửi yêu cầu ngoại lệ <span className="text-red-600">*</span>
                      <textarea
                        className={field}
                        rows={3}
                        maxLength={2000}
                        value={reason}
                        onChange={(e) => setReason(e.target.value)}
                        placeholder="Nhập lý do chi tiết gửi tới bộ phận Khoa..."
                      />
                    </label>

                    <button
                      type="button"
                      disabled={submitting || !reason.trim()}
                      className={primary}
                      onClick={() => void handleSubmitException()}
                    >
                      {submitting ? 'Đang gửi...' : 'Gửi yêu cầu ngoại lệ cho Khoa'}
                    </button>
                  </div>
                )}
              </section>

              <section className={`${panel} space-y-3`}>
                <div className="flex items-center justify-between">
                  <h3 className="text-base font-bold text-slate-900">
                    Lịch sử yêu cầu ngoại lệ của đề tài ({exceptions.length})
                  </h3>
                  <Link
                    to="/sinhvien/exception-requests"
                    className="text-sm font-medium text-blue-700 hover:underline"
                  >
                    Xem tất cả yêu cầu ngoại lệ
                  </Link>
                </div>
                {exceptions.length === 0 ? (
                  <p className="text-sm text-pending">
                    Đề tài này chưa có yêu cầu ngoại lệ nào.
                  </p>
                ) : (
                  <div className="space-y-2.5">
                    {exceptions.map((ex) => (
                      <div
                        key={ex.maYeuCau}
                        className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm space-y-1.5"
                      >
                        <div className="flex items-center justify-between">
                          <span className="font-bold text-blue-800">
                            {ex.maYeuCauHienThi} · {ex.tenLoaiNgoaiLe}
                          </span>
                          <span className="rounded-full bg-white px-2 py-0.5 font-semibold border border-slate-200">
                            {requestStatusInfo(ex.trangThai).label}
                          </span>
                        </div>
                        <p className="text-slate-600">
                          Người gửi: <strong>{ex.tenNguoiGui}</strong> ({ex.vaiTroNguoiGui}) ·{' '}
                          {formatDate(ex.ngayGui)}
                        </p>
                        <p className="text-slate-700">
                          <strong>Trước:</strong> {ex.tomTatTruoc}
                        </p>
                        <p className="text-blue-900 font-medium">
                          <strong>Sau:</strong> {ex.tomTatSau}
                        </p>
                        <p className="text-slate-700">
                          <strong>Lý do:</strong> {ex.lyDo}
                        </p>
                        {ex.ghiChuDuyet && (
                          <p className="rounded bg-blue-50 p-1.5 text-blue-950 border border-blue-200">
                            <strong>Phản hồi Khoa:</strong> {ex.ghiChuDuyet}
                          </p>
                        )}
                      </div>
                    ))}
                  </div>
                )}
              </section>
            </div>
          )}

          {/* Tab 5: Scores & Results (S04) */}
          {activeTab === 'scores' && (
            <section className={`${panel} space-y-4`}>
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h3 className="font-semibold text-slate-900">Điểm bảo vệ &amp; kết quả tổng hợp</h3>
                {topicScoreResult?.ketQuaHienTai?.diemTong !== null && topicScoreResult?.ketQuaHienTai?.diemTong !== undefined && (
                  <button
                    type="button"
                    className={secondary}
                    onClick={() => void defenseResultsService.exportTopicPdf(proposal.maDeTai).catch((err) => setError(problem(err)))}
                  >
                    Tải phiếu điểm PDF
                  </button>
                )}
              </div>
              {!topicScoreResult || !topicScoreResult.ketQuaHienTai ? (
                <p className="rounded-lg bg-slate-50 p-4 text-sm text-slate-600">
                  {topicScoreResult && !topicScoreResult.daCongBo
                    ? 'Kết quả và bảng điểm chưa được Khoa công bố.'
                    : 'Đề tài chưa có dữ liệu điểm bảo vệ.'}
                </p>
              ) : (
                <div className="space-y-4">
                  <div className="grid gap-3 sm:grid-cols-5">
                    <div className="rounded-lg bg-slate-50 p-3">
                      <span className="block text-xs text-slate-500">GVHD ({topicScoreResult.trongSoGVHD}%)</span>
                      <strong className="text-xl tabular-nums text-slate-900">{formatScore(topicScoreResult.ketQuaHienTai.diemGVHD)}</strong>
                    </div>
                    <div className="rounded-lg bg-slate-50 p-3">
                      <span className="block text-xs text-slate-500">GVPB ({topicScoreResult.trongSoGVPB}%)</span>
                      <strong className="text-xl tabular-nums text-slate-900">{formatScore(topicScoreResult.ketQuaHienTai.diemGVPB)}</strong>
                    </div>
                    <div className="rounded-lg bg-slate-50 p-3">
                      <span className="block text-xs text-slate-500">Hội đồng ({topicScoreResult.trongSoHoiDong}%)</span>
                      <strong className="text-xl tabular-nums text-slate-900">{formatScore(topicScoreResult.ketQuaHienTai.diemHoiDong)}</strong>
                    </div>
                    <div className="rounded-lg bg-blue-50 p-3">
                      <span className="block text-xs font-semibold text-blue-700">Điểm tổng</span>
                      <strong className="text-2xl tabular-nums text-blue-800">{formatScore(topicScoreResult.ketQuaHienTai.diemTong)}</strong>
                    </div>
                    <div className="rounded-lg bg-slate-50 p-3">
                      <span className="block text-xs text-slate-500">Xếp loại</span>
                      <strong className="text-lg text-slate-900">{topicScoreResult.ketQuaHienTai.xepLoai ?? '—'}</strong>
                    </div>
                  </div>
                  <div className="flex flex-wrap items-center gap-2 text-xs">
                    <span className={`inline-flex rounded-full border px-2.5 py-0.5 font-medium ${summaryStatusTone(topicScoreResult.ketQuaHienTai.trangThaiTongHop)}`}>
                      {summaryStatusLabel(topicScoreResult.ketQuaHienTai.trangThaiTongHop)}
                    </span>
                    <span className={`inline-flex rounded-full border px-2.5 py-0.5 font-medium ${conclusionTone(topicScoreResult.ketQuaHienTai.ketLuanHD)}`}>
                      HĐ: {conclusionLabel(topicScoreResult.ketQuaHienTai.ketLuanHD)}
                    </span>
                  </div>
                  {topicScoreResult.nguonDiem.length > 0 && (
                    <div className="overflow-x-auto">
                      <table className="w-full border-collapse text-left text-sm">
                        <thead>
                          <tr className="border-b border-slate-200 bg-slate-50 text-xs font-semibold uppercase text-slate-600">
                            <th className="px-3 py-2">Nguồn chấm</th>
                            <th className="px-3 py-2">Người chấm</th>
                            <th className="px-3 py-2 text-right">Điểm</th>
                            <th className="px-3 py-2">Nhận xét</th>
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-200">
                          {topicScoreResult.nguonDiem.map((src) => (
                            <tr key={src.maDiem}>
                              <td className="px-3 py-2 font-medium text-slate-900">
                                {scoreSourceLabel(src.loaiDiem)}
                                {src.vaiTroHoiDong ? ` (${councilRoleLabel(src.vaiTroHoiDong)})` : ''}
                              </td>
                              <td className="px-3 py-2">{src.tenNguoiCham}</td>
                              <td className="px-3 py-2 text-right font-semibold tabular-nums">{formatScore(src.diemSo)}</td>
                              <td className="px-3 py-2 text-slate-600">{src.nhanXet ?? '—'}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  )}
                </div>
              )}
            </section>
          )}

          {/* Tab 6: Final Report & Documents */}
          {activeTab === 'documents' && hasStartedExecution(proposal.trangThai) && <FinalReportSection topicId={proposal.maDeTai} />}

          {/* Tab 7: History */}
          {activeTab === 'history' && (
            <section className={`${panel} space-y-3`}>
              <h3 className="font-semibold text-slate-900">
                Nhật ký hệ thống &amp; Lịch sử xét duyệt ({history.length})
              </h3>
              <History items={history} />
            </section>
          )}
        </>
      )}
    </div>
  )
}
