import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  groupResearchService,
  type StudentChoice,
} from '../../services/groupResearchService'
import { topicExceptionService } from '../../services/topicExceptionService'
import type {
  CreateTopicExceptionPayload,
  EligibleExceptionTopic,
  MemberChangeAction,
  TopicExceptionDetail,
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
import { isLockedStatus, topicStatusLabel } from '../../utils/topicDisplay'

const EXCEPTION_KINDS: Array<{
  value: TopicExceptionKind
  label: string
  leaderOnly: boolean
  hint: string
}> = [
  {
    value: 'RutNhom',
    label: 'Rút nhóm / Rời nhóm',
    leaderOnly: false,
    hint: 'Thành viên xin rút khỏi nhóm sau khi nhóm đã khóa (đảm bảo số thành viên còn lại vẫn đạt mức tối thiểu).',
  },
  {
    value: 'RutDeTai',
    label: 'Rút đề tài',
    leaderOnly: true,
    hint: 'Xin rút đề tài đã khóa. Khi được Khoa phê duyệt, đề tài chuyển sang trạng thái "Rút", lưu trữ kèm nhãn và KHÔNG phát sinh lệnh cấm đăng ký.',
  },
  {
    value: 'DoiGVHD',
    label: 'Đổi giảng viên hướng dẫn (GVHD)',
    leaderOnly: true,
    hint: 'Đổi sang GVHD mới còn hạn mức hướng dẫn trong đợt và không trùng với GVPB của đề tài.',
  },
  {
    value: 'DoiThanhVien',
    label: 'Đổi thành viên nhóm (Thêm / Bớt / Thay thế)',
    leaderOnly: true,
    hint: 'Thêm, bớt hoặc thay thế thành viên. Thành viên mới phải đủ tín chỉ, chưa thuộc nhóm khác trong đợt và không bị cấm đăng ký.',
  },
  {
    value: 'DoiChuNhiem',
    label: 'Đổi Chủ nhiệm đề tài (CNĐT)',
    leaderOnly: true,
    hint: 'Chuyển quyền Chủ nhiệm đề tài cho một thành viên đang tham gia chính thức trong nhóm.',
  },
  {
    value: 'DoiTenDeTai',
    label: 'Đổi tên & nội dung đề tài',
    leaderOnly: true,
    hint: 'Cập nhật tên đề tài (kiểm tra trùng lặp tự động) và tạo phiên bản đề tài mới sau khi Khoa phê duyệt.',
  },
]

function StatusBadge({ status }: { status: string }) {
  const styles: Record<string, string> = {
    ChoDuyet: 'bg-amber-100 text-amber-900 border-amber-200',
    DaDuyet: 'bg-emerald-100 text-emerald-900 border-emerald-200',
    TuChoi: 'bg-red-100 text-red-800 border-red-200',
    DaHuy: 'bg-slate-100 text-slate-700 border-slate-200',
  }
  const labels: Record<string, string> = {
    ChoDuyet: 'Chờ Khoa duyệt',
    DaDuyet: 'Đã phê duyệt & Khóa lại',
    TuChoi: 'Đã từ chối',
    DaHuy: 'Đã hủy',
  }
  return (
    <span
      className={`inline-flex items-center rounded-full border px-2.5 py-0.5 text-sm font-semibold ${
        styles[status] ?? 'bg-slate-100 text-slate-800 border-slate-200'
      }`}
    >
      {labels[status] ?? status}
    </span>
  )
}

export default function StudentExceptionRequestsPage() {
  const [lockedTopics, setLockedTopics] = useState<EligibleExceptionTopic[]>([])
  const [requests, setRequests] = useState<TopicExceptionItem[]>([])
  const [selectedDetail, setSelectedDetail] = useState<TopicExceptionDetail | null>(null)

  const [filterKind, setFilterKind] = useState('ALL')
  const [filterStatus, setFilterStatus] = useState('ALL')
  const [searchText, setSearchText] = useState('')

  // Form states
  const [selectedTopicId, setSelectedTopicId] = useState<number>(0)
  const [kind, setKind] = useState<TopicExceptionKind>('DoiGVHD')
  const [reason, setReason] = useState('')
  const [newSupervisorId, setNewSupervisorId] = useState<number>(0)
  const [memberAction, setMemberAction] = useState<MemberChangeAction>('ThemThanhVien')
  const [oldMemberStudentId, setOldMemberStudentId] = useState<number>(0)
  const [newMemberCode, setNewMemberCode] = useState('')
  const [studentQuery, setStudentQuery] = useState('')
  const [studentMatches, setStudentMatches] = useState<StudentChoice[]>([])
  const [selectedNewStudent, setSelectedNewStudent] = useState<StudentChoice | null>(null)
  const [newLeaderStudentId, setNewLeaderStudentId] = useState<number>(0)
  const [newTitle, setNewTitle] = useState('')
  const [newDescription, setNewDescription] = useState('')
  const [newObjective, setNewObjective] = useState('')
  const [duplicateExplanation, setDuplicateExplanation] = useState('')

  const [loading, setLoading] = useState(true)
  const [detailLoading, setDetailLoading] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const currentTopic = useMemo(
    () => lockedTopics.find((t) => t.maDeTai === selectedTopicId) ?? lockedTopics[0] ?? null,
    [lockedTopics, selectedTopicId],
  )

  const loadData = useCallback(
    async (preserveRequestId?: number) => {
      setLoading(true)
      try {
        const [myTopics, reqList] = await Promise.all([
          topicExceptionService.myLockedTopics(),
          topicExceptionService.list({
            kind: filterKind !== 'ALL' ? filterKind : undefined,
            status: filterStatus !== 'ALL' ? filterStatus : undefined,
            search: searchText || undefined,
          }),
        ])
        setLockedTopics(myTopics)
        setRequests(reqList)

        if (myTopics.length > 0) {
          const initialTopic =
            myTopics.find((t) => t.maDeTai === selectedTopicId) ?? myTopics[0]
          setSelectedTopicId(initialTopic.maDeTai)
          if (!initialTopic.laTruongNhom) {
            setKind('RutNhom')
          }
          if (!newTitle) {
            setNewTitle(initialTopic.tenDeTai)
            setNewDescription(initialTopic.moTa ?? '')
            setNewObjective(initialTopic.mucTieu ?? '')
          }
        }

        const targetId =
          preserveRequestId ??
          selectedDetail?.yeuCau.maYeuCau ??
          reqList[0]?.maYeuCau
        if (targetId && reqList.some((r) => r.maYeuCau === targetId)) {
          const detail = await topicExceptionService.detail(targetId)
          setSelectedDetail(detail)
        } else if (reqList.length === 0) {
          setSelectedDetail(null)
        }
        setError('')
      } catch (e) {
        setError(problem(e))
      } finally {
        setLoading(false)
      }
    },
    [filterKind, filterStatus, newTitle, searchText, selectedDetail?.yeuCau.maYeuCau, selectedTopicId],
  )

  useEffect(() => {
    void loadData()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterKind, filterStatus])

  const openDetail = async (requestId: number) => {
    setDetailLoading(true)
    setError('')
    try {
      const detail = await topicExceptionService.detail(requestId)
      setSelectedDetail(detail)
    } catch (e) {
      setError(problem(e))
    } finally {
      setDetailLoading(false)
    }
  }

  const handleTopicSelect = (topicId: number) => {
    setSelectedTopicId(topicId)
    const found = lockedTopics.find((t) => t.maDeTai === topicId)
    if (found) {
      if (!found.laTruongNhom) {
        setKind('RutNhom')
      }
      setNewTitle(found.tenDeTai)
      setNewDescription(found.moTa ?? '')
      setNewObjective(found.mucTieu ?? '')
      setOldMemberStudentId(0)
      setNewLeaderStudentId(0)
      setNewSupervisorId(0)
    }
  }

  const handleSearchStudent = async (query: string) => {
    setStudentQuery(query)
    if (query.trim().length < 2) {
      setStudentMatches([])
      return
    }
    try {
      const matches = await groupResearchService.students(query.trim())
      setStudentMatches(matches)
    } catch {
      setStudentMatches([])
    }
  }

  const handleSubmitException = async () => {
    if (!currentTopic) {
      setError('Chưa có đề tài đã khóa để gửi yêu cầu ngoại lệ.')
      return
    }
    if (!reason.trim()) {
      setError('Vui lòng nhập lý do gửi yêu cầu ngoại lệ.')
      return
    }

    const payload: CreateTopicExceptionPayload = {
      maDeTai: currentTopic.maDeTai,
      loaiNgoaiLe: kind,
      lyDo: reason.trim(),
    }

    if (kind === 'RutNhom') {
      if (currentTopic.laTruongNhom && oldMemberStudentId > 0) {
        payload.maSinhVienCu = oldMemberStudentId
      }
    } else if (kind === 'DoiGVHD') {
      if (!newSupervisorId) {
        setError('Vui lòng chọn giảng viên hướng dẫn (GVHD) mới.')
        return
      }
      payload.maGVHDMoi = newSupervisorId
    } else if (kind === 'DoiThanhVien') {
      payload.loaiThayDoiThanhVien = memberAction
      if (memberAction === 'BoThanhVien' || memberAction === 'ThayTheThanhVien') {
        if (!oldMemberStudentId) {
          setError('Vui lòng chọn thành viên hiện tại trong nhóm cần bớt hoặc thay thế.')
          return
        }
        payload.maSinhVienCu = oldMemberStudentId
      }
      if (memberAction === 'ThemThanhVien' || memberAction === 'ThayTheThanhVien') {
        if (selectedNewStudent) {
          payload.maSinhVienMoi = selectedNewStudent.maNguoiDung
          payload.maSoSinhVienMoi = selectedNewStudent.maSo
        } else if (newMemberCode.trim()) {
          payload.maSoSinhVienMoi = newMemberCode.trim().toUpperCase()
        } else {
          setError('Vui lòng nhập MSSV hoặc chọn sinh viên mới cần thêm vào nhóm.')
          return
        }
      }
    } else if (kind === 'DoiChuNhiem') {
      if (!newLeaderStudentId) {
        setError('Vui lòng chọn thành viên nhận vai trò Chủ nhiệm đề tài mới.')
        return
      }
      payload.maChuNhiemMoi = newLeaderStudentId
    } else if (kind === 'DoiTenDeTai') {
      if (!newTitle.trim()) {
        setError('Vui lòng nhập tên đề tài mới.')
        return
      }
      payload.tenDeTaiMoi = newTitle.trim()
      payload.moTaMoi = newDescription.trim() || null
      payload.mucTieuMoi = newObjective.trim() || null
      payload.giaiTrinhTrungLap = duplicateExplanation.trim() || null
    }

    setSubmitting(true)
    setError('')
    setNotice('')
    try {
      const created = await topicExceptionService.create(payload)
      setNotice(
        `Đã gửi yêu cầu ngoại lệ ${created.yeuCau.maYeuCauHienThi} (${created.yeuCau.tenLoaiNgoaiLe}) tới bộ phận Khoa.`,
      )
      setReason('')
      setNewMemberCode('')
      setStudentQuery('')
      setSelectedNewStudent(null)
      setStudentMatches([])
      setDuplicateExplanation('')
      setSelectedDetail(created)
      await loadData(created.yeuCau.maYeuCau)
    } catch (e) {
      setError(problem(e))
    } finally {
      setSubmitting(false)
    }
  }

  const totalCount = requests.length
  const pendingCount = requests.filter((r) => r.trangThai === 'ChoDuyet').length
  const completedCount = requests.filter(
    (r) => r.trangThai === 'DaDuyet' || r.trangThai === 'TuChoi',
  ).length

  const nonLeaderMembers = useMemo(
    () =>
      (currentTopic?.thanhVien ?? []).filter(
        (m) => m.maSinhVien !== currentTopic?.maTruongNhom,
      ),
    [currentTopic],
  )

  const availableSupervisors = useMemo(
    () =>
      (currentTopic?.giangVienHuongDan ?? []).filter(
        (g) => g.maGiangVien !== currentTopic?.maGVHD,
      ),
    [currentTopic],
  )

  return (
    <div className="space-y-5">
      {/* Header */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-slate-900">
            Yêu cầu ngoại lệ sau khi khóa
          </h1>
          <p className="text-sm text-pending">
            Gửi và theo dõi yêu cầu rút nhóm, rút đề tài, đổi GVHD, đổi thành viên, đổi Chủ nhiệm hoặc đổi tên đề tài
          </p>
        </div>
        <button className={secondary} onClick={() => void loadData()}>
          Làm mới dữ liệu
        </button>
      </div>

      {/* KPI Cards */}
      <div className="grid gap-3 sm:grid-cols-3">
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
          <p className="text-sm font-medium uppercase text-slate-500">Tổng yêu cầu đã gửi</p>
          <p className="mt-1 text-2xl font-bold text-slate-900">{totalCount}</p>
        </div>
        <div className="rounded-xl border border-amber-200 bg-amber-50/60 p-4 shadow-xs">
          <p className="text-sm font-medium uppercase text-amber-800">Chờ xử lý</p>
          <p className="mt-1 text-2xl font-bold text-amber-900">{pendingCount}</p>
        </div>
        <div className="rounded-xl border border-emerald-200 bg-emerald-50/60 p-4 shadow-xs">
          <p className="text-sm font-medium uppercase text-emerald-800">Hoàn tất</p>
          <p className="mt-1 text-2xl font-bold text-emerald-900">{completedCount}</p>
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

      {/* Form gửi yêu cầu ngoại lệ */}
      <section className={`${panel} space-y-4`}>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 pb-3">
          <div>
            <h2 className="text-base font-bold text-slate-900">
              Tạo yêu cầu ngoại lệ mới
            </h2>
            <p className="text-sm text-slate-500">
              Mọi thay đổi chỉ có hiệu lực sau khi bộ phận Khoa phê duyệt (mở khóa tạm thời có phạm vi -&gt; áp dụng -&gt; khóa lại).
            </p>
          </div>
          {currentTopic && (
            <Link
              to={`/topics/${currentTopic.maDeTai}`}
              className="text-sm font-semibold text-blue-700 hover:underline"
            >
              Xem trang chi tiết đề tài &rarr;
            </Link>
          )}
        </div>

        {lockedTopics.length === 0 ? (
          <div className="rounded-lg border border-slate-200 bg-slate-50 p-4 text-sm text-slate-600">
            Hiện bạn chưa có đề tài nào ở trạng thái <strong>Đã được Khoa phê duyệt &amp; Khóa Nhóm/GVHD</strong>. Quy trình ngoại lệ chỉ áp dụng cho các đề tài đã khóa sau khi Khoa duyệt chính thức (UC-13).
          </div>
        ) : (
          <div className="space-y-4">
            <div className="grid gap-4 md:grid-cols-2">
              <label className="block text-sm font-medium text-slate-700">
                Đề tài đã khóa <span className="text-red-600">*</span>
                <select
                  aria-label="Chọn đề tài ngoại lệ"
                  className={field}
                  value={currentTopic?.maDeTai ?? 0}
                  onChange={(e) => handleTopicSelect(Number(e.target.value))}
                >
                  {lockedTopics.map((t) => (
                    <option key={t.maDeTai} value={t.maDeTai}>
                      {t.maDeTaiHienThi} — {t.tenDeTai} (Nhóm #{t.maNhom} · {topicStatusLabel(t.trangThai)})
                    </option>
                  ))}
                </select>
              </label>

              <label className="block text-sm font-medium text-slate-700">
                Loại yêu cầu ngoại lệ <span className="text-red-600">*</span>
                <select
                  aria-label="Chọn loại yêu cầu ngoại lệ"
                  className={field}
                  value={kind}
                  onChange={(e) => setKind(e.target.value as TopicExceptionKind)}
                >
                  {EXCEPTION_KINDS.map((item) => {
                    const disabled = item.leaderOnly && !currentTopic?.laTruongNhom
                    return (
                      <option key={item.value} value={item.value} disabled={disabled}>
                        {item.label}
                        {disabled ? ' (Chỉ Chủ nhiệm đề tài)' : ''}
                      </option>
                    )
                  })}
                </select>
              </label>
            </div>

            {currentTopic && (
              <div className="rounded-lg border border-blue-200 bg-blue-50/60 p-3 text-sm text-blue-950">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span>
                    <strong>Đề tài hiện tại:</strong> {currentTopic.maDeTaiHienThi} — {currentTopic.tenDeTai}
                  </span>
                  <span className="rounded bg-blue-100 px-2 py-0.5 font-semibold text-blue-800">
                    {currentTopic.khoaNhomVaGVHD ? 'Đã khóa Nhóm & GVHD' : 'Chưa khóa'}
                  </span>
                </div>
                <p className="mt-1">
                  <strong>Chủ nhiệm:</strong> {currentTopic.tenTruongNhom} ·{' '}
                  <strong>GVHD hiện tại:</strong> {currentTopic.tenGVHD} ·{' '}
                  <strong>Số thành viên:</strong> {currentTopic.thanhVien.length}
                </p>
                <p className="mt-1 text-blue-800">
                  {EXCEPTION_KINDS.find((k) => k.value === kind)?.hint}
                </p>
              </div>
            )}

            {/* Dynamic fields per exception kind */}
            {kind === 'RutNhom' && currentTopic && (
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 space-y-3">
                <p className="text-sm font-semibold text-slate-700">
                  Thông tin thành viên xin rút khỏi nhóm
                </p>
                {currentTopic.laTruongNhom ? (
                  <label className="block text-sm">
                    Chọn thành viên cần rút khỏi nhóm <span className="text-red-600">*</span>
                    <select
                      className={field}
                      value={oldMemberStudentId}
                      onChange={(e) => setOldMemberStudentId(Number(e.target.value))}
                    >
                      <option value={0}>-- Chọn thành viên trong nhóm --</option>
                      {nonLeaderMembers.map((m) => (
                        <option key={m.maSinhVien} value={m.maSinhVien}>
                          {m.hoTen} ({m.maSo})
                        </option>
                      ))}
                    </select>
                  </label>
                ) : (
                  <p className="text-sm text-slate-600">
                    Hệ thống sẽ gửi yêu cầu xin rút chính bạn khỏi Nhóm #{currentTopic.maNhom}.
                  </p>
                )}
              </div>
            )}

            {kind === 'RutDeTai' && (
              <div className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
                <strong>Lưu ý quan trọng khi Rút đề tài:</strong> Khi được Khoa phê duyệt, đề tài sẽ chuyển sang trạng thái <code>Rut</code>, được lưu trữ kèm nhãn và <strong>không phát sinh lệnh cấm đăng ký</strong> ở các đợt tiếp theo.
              </div>
            )}

            {kind === 'DoiGVHD' && currentTopic && (
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 space-y-3">
                <p className="text-sm text-slate-600">
                  <strong>GVHD hiện tại (Giá trị trước):</strong> {currentTopic.tenGVHD}
                </p>
                <label className="block text-sm font-medium">
                  Chọn Giảng viên hướng dẫn mới (Giá trị sau) <span className="text-red-600">*</span>
                  <select
                    aria-label="Chọn GVHD mới"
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
                        {gv.hoTen} — Đã nhận {gv.daNhan}/{gv.gioiHan} (Còn trống: {gv.conLai})
                      </option>
                    ))}
                  </select>
                </label>
              </div>
            )}

            {kind === 'DoiThanhVien' && currentTopic && (
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 space-y-3">
                <label className="block text-sm font-medium">
                  Hình thức thay đổi thành viên <span className="text-red-600">*</span>
                  <select
                    aria-label="Hình thức thay đổi thành viên"
                    className={field}
                    value={memberAction}
                    onChange={(e) => setMemberAction(e.target.value as MemberChangeAction)}
                  >
                    <option value="ThemThanhVien">Thêm thành viên mới vào nhóm</option>
                    <option value="BoThanhVien">Bớt thành viên hiện tại khỏi nhóm</option>
                    <option value="ThayTheThanhVien">Thay thế thành viên hiện tại bằng thành viên mới</option>
                  </select>
                </label>

                {(memberAction === 'BoThanhVien' || memberAction === 'ThayTheThanhVien') && (
                  <label className="block text-sm font-medium">
                    Thành viên hiện tại cần bớt / thay thế <span className="text-red-600">*</span>
                    <select
                      className={field}
                      value={oldMemberStudentId}
                      onChange={(e) => setOldMemberStudentId(Number(e.target.value))}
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

                {(memberAction === 'ThemThanhVien' || memberAction === 'ThayTheThanhVien') && (
                  <div className="space-y-2">
                    <div className="grid gap-3 md:grid-cols-2">
                      <label className="block text-sm font-medium">
                        Mã số sinh viên (MSSV) thành viên mới <span className="text-red-600">*</span>
                        <input
                          className={field}
                          placeholder="Ví dụ: 24520001"
                          value={newMemberCode}
                          onChange={(e) => {
                            setNewMemberCode(e.target.value)
                            setSelectedNewStudent(null)
                          }}
                        />
                      </label>
                      <label className="block text-sm font-medium">
                        Hoặc tìm nhanh sinh viên theo tên / MSSV
                        <input
                          className={field}
                          placeholder="Gõ ít nhất 2 ký tự để tìm..."
                          value={studentQuery}
                          onChange={(e) => void handleSearchStudent(e.target.value)}
                        />
                      </label>
                    </div>
                    {selectedNewStudent && (
                      <p className="text-sm font-medium text-emerald-800">
                        Đã chọn thành viên mới: {selectedNewStudent.hoTen} ({selectedNewStudent.maSo})
                      </p>
                    )}
                    {studentMatches.length > 0 && (
                      <div className="flex flex-wrap gap-1.5 pt-1">
                        {studentMatches.map((st) => (
                          <button
                            key={st.maNguoiDung}
                            type="button"
                            className="rounded border border-blue-200 bg-white px-2.5 py-1 text-sm font-medium text-blue-800 hover:bg-blue-50"
                            onClick={() => {
                              setSelectedNewStudent(st)
                              setNewMemberCode(st.maSo)
                              setStudentMatches([])
                            }}
                          >
                            + Chọn {st.hoTen} ({st.maSo})
                          </button>
                        ))}
                      </div>
                    )}
                  </div>
                )}
              </div>
            )}

            {kind === 'DoiChuNhiem' && currentTopic && (
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 space-y-3">
                <p className="text-sm text-slate-600">
                  <strong>Chủ nhiệm đề tài hiện tại (Giá trị trước):</strong> {currentTopic.tenTruongNhom}
                </p>
                <label className="block text-sm font-medium">
                  Chọn thành viên nhận vai trò Chủ nhiệm mới (Giá trị sau) <span className="text-red-600">*</span>
                  <select
                    aria-label="Chọn Chủ nhiệm mới"
                    className={field}
                    value={newLeaderStudentId}
                    onChange={(e) => setNewLeaderStudentId(Number(e.target.value))}
                  >
                    <option value={0}>-- Chọn thành viên đang tham gia nhóm --</option>
                    {nonLeaderMembers.map((m) => (
                      <option key={m.maSinhVien} value={m.maSinhVien}>
                        {m.hoTen} ({m.maSo})
                      </option>
                    ))}
                  </select>
                </label>
              </div>
            )}

            {kind === 'DoiTenDeTai' && currentTopic && (
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 space-y-3">
                <p className="text-sm text-slate-600">
                  <strong>Tên đề tài hiện tại (Giá trị trước):</strong> {currentTopic.tenDeTai}
                </p>
                <label className="block text-sm font-medium">
                  Tên đề tài mới (Giá trị sau) <span className="text-red-600">*</span>
                  <input
                    className={field}
                    maxLength={300}
                    value={newTitle}
                    onChange={(e) => setNewTitle(e.target.value)}
                    placeholder="Nhập tên đề tài mới..."
                  />
                </label>
                <div className="grid gap-3 md:grid-cols-2">
                  <label className="block text-sm font-medium">
                    Mô tả đề tài cập nhật
                    <textarea
                      className={field}
                      rows={2}
                      maxLength={5000}
                      value={newDescription}
                      onChange={(e) => setNewDescription(e.target.value)}
                    />
                  </label>
                  <label className="block text-sm font-medium">
                    Mục tiêu nghiên cứu cập nhật
                    <textarea
                      className={field}
                      rows={2}
                      maxLength={5000}
                      value={newObjective}
                      onChange={(e) => setNewObjective(e.target.value)}
                    />
                  </label>
                </div>
                <label className="block text-sm font-medium">
                  Giải trình trùng lặp (nếu tên mới có cảnh báo tương đồng)
                  <input
                    className={field}
                    maxLength={2000}
                    value={duplicateExplanation}
                    onChange={(e) => setDuplicateExplanation(e.target.value)}
                    placeholder="Nhập giải trình phạm vi nghiên cứu nếu hệ thống cảnh báo tương đồng..."
                  />
                </label>
              </div>
            )}

            <label className="block text-sm font-medium text-slate-700">
              Lý do gửi yêu cầu ngoại lệ <span className="text-red-600">*</span>
              <textarea
                aria-label="Lý do gửi yêu cầu ngoại lệ"
                className={field}
                rows={3}
                maxLength={2000}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                placeholder="Trình bày rõ lý do cần thay đổi sau khi đề tài đã khóa để Khoa xem xét phê duyệt..."
              />
            </label>

            <div className="flex justify-end">
              <button
                type="button"
                disabled={submitting || !reason.trim() || !isLockedStatus(currentTopic?.trangThai)}
                className={primary}
                onClick={() => void handleSubmitException()}
              >
                {submitting ? 'Đang gửi yêu cầu...' : 'Gửi yêu cầu ngoại lệ lên Khoa'}
              </button>
            </div>
          </div>
        )}
      </section>

      {/* Danh sách và chi tiết yêu cầu đã gửi */}
      <div className="grid gap-4 xl:grid-cols-[minmax(0,1.2fr)_minmax(360px,0.9fr)]">
        <section className={`${panel} space-y-4`}>
          <div className="flex flex-wrap items-center justify-between gap-2">
            <h2 className="text-base font-bold text-slate-900">
              Danh sách &amp; trạng thái yêu cầu đã gửi ({requests.length})
            </h2>
          </div>

          <div className="grid gap-2 sm:grid-cols-3">
            <select
              aria-label="Lọc theo loại ngoại lệ"
              className={field}
              value={filterKind}
              onChange={(e) => setFilterKind(e.target.value)}
            >
              <option value="ALL">Tất cả loại ngoại lệ</option>
              {EXCEPTION_KINDS.map((k) => (
                <option key={k.value} value={k.value}>
                  {k.label}
                </option>
              ))}
            </select>

            <select
              aria-label="Lọc theo trạng thái yêu cầu"
              className={field}
              value={filterStatus}
              onChange={(e) => setFilterStatus(e.target.value)}
            >
              <option value="ALL">Tất cả trạng thái</option>
              <option value="ChoDuyet">Chờ Khoa duyệt</option>
              <option value="DaDuyet">Đã phê duyệt</option>
              <option value="TuChoi">Đã từ chối</option>
            </select>

            <div className="flex gap-2">
              <input
                aria-label="Tìm kiếm yêu cầu ngoại lệ"
                className={field}
                placeholder="Tìm mã YC, đề tài, lý do..."
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
              />
              <button className={secondary} onClick={() => void loadData()}>
                Tìm
              </button>
            </div>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-slate-200 bg-slate-50 text-sm font-semibold uppercase text-slate-600">
                  <th className="px-3 py-2.5">Mã YC</th>
                  <th className="px-3 py-2.5">Đề tài &amp; Loại ngoại lệ</th>
                  <th className="px-3 py-2.5">Tóm tắt Trước &rarr; Sau</th>
                  <th className="px-3 py-2.5">Trạng thái</th>
                  <th className="px-3 py-2.5 text-right">Chi tiết</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {loading && (
                  <tr>
                    <td colSpan={5} className="px-3 py-6 text-center text-slate-500">
                      Đang tải danh sách yêu cầu ngoại lệ...
                    </td>
                  </tr>
                )}
                {!loading && requests.length === 0 && (
                  <tr>
                    <td colSpan={5} className="px-3 py-6 text-center text-slate-500">
                      Chưa có yêu cầu ngoại lệ nào.
                    </td>
                  </tr>
                )}
                {!loading &&
                  requests.map((item) => {
                    const isSelected = selectedDetail?.yeuCau.maYeuCau === item.maYeuCau
                    return (
                      <tr
                        key={item.maYeuCau}
                        className={`transition-colors ${
                          isSelected ? 'bg-blue-50/70' : 'hover:bg-slate-50'
                        }`}
                      >
                        <td className="px-3 py-3 text-sm font-semibold text-slate-700">
                          {item.maYeuCauHienThi}
                          <span className="mt-0.5 block font-sans text-[11px] font-normal text-slate-500">
                            {formatDate(item.ngayGui)}
                          </span>
                        </td>
                        <td className="px-3 py-3">
                          <div className="font-semibold text-slate-900">
                            {item.tenLoaiNgoaiLe}
                          </div>
                          <div className="text-sm text-slate-500">
                            {item.maDeTaiHienThi} · {item.tenDeTai}
                          </div>
                        </td>
                        <td className="px-3 py-3 text-sm">
                          <div className="text-slate-600">
                            <strong>Trước:</strong> {item.tomTatTruoc}
                          </div>
                          <div className="mt-0.5 font-medium text-blue-900">
                            <strong>Sau:</strong> {item.tomTatSau}
                          </div>
                        </td>
                        <td className="px-3 py-3">
                          <StatusBadge status={item.trangThai} />
                        </td>
                        <td className="px-3 py-3 text-right">
                          <button
                            type="button"
                            className="rounded-md border border-slate-300 bg-white px-2.5 py-1 text-sm font-medium text-slate-700 hover:bg-slate-100"
                            onClick={() => void openDetail(item.maYeuCau)}
                          >
                            Xem
                          </button>
                        </td>
                      </tr>
                    )
                  })}
              </tbody>
            </table>
          </div>
        </section>

        {/* Panel chi tiết & so sánh Trước/Sau */}
        <aside className={`${panel} space-y-4`}>
          <h2 className="text-base font-bold text-slate-900">
            Chi tiết yêu cầu &amp; So sánh Trước / Sau
          </h2>
          {detailLoading && (
            <p className="text-sm text-pending">Đang tải chi tiết yêu cầu...</p>
          )}
          {!detailLoading && !selectedDetail && (
            <p className="text-sm text-pending">
              Chọn một yêu cầu ngoại lệ trong bảng để xem chi tiết so sánh giá trị Trước / Sau và kết quả xét duyệt của Khoa.
            </p>
          )}
          {!detailLoading && selectedDetail && (
            <div className="space-y-4 text-sm">
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="text-sm font-bold text-blue-700">
                    {selectedDetail.yeuCau.maYeuCauHienThi} · {selectedDetail.yeuCau.tenLoaiNgoaiLe}
                  </span>
                  <StatusBadge status={selectedDetail.yeuCau.trangThai} />
                </div>
                <p className="mt-1.5 font-semibold text-slate-900">
                  {selectedDetail.yeuCau.maDeTaiHienThi} — {selectedDetail.yeuCau.tenDeTai}
                </p>
                <p className="mt-1 text-sm text-slate-600">
                  Người gửi: <strong>{selectedDetail.yeuCau.tenNguoiGui}</strong> ({selectedDetail.yeuCau.vaiTroNguoiGui}) · Ngày gửi: {formatDate(selectedDetail.yeuCau.ngayGui)}
                </p>
                <p className="mt-2 rounded bg-white p-2 text-sm text-slate-700 border border-slate-200">
                  <strong>Lý do yêu cầu:</strong> {selectedDetail.yeuCau.lyDo}
                </p>
              </div>

              {/* Bảng so sánh Trước và Sau */}
              <div className="space-y-2">
                <h3 className="text-sm font-bold uppercase tracking-wide text-slate-600">
                  Bảng so sánh giá trị Trước và Sau
                </h3>
                <div className="overflow-hidden rounded-lg border border-slate-200">
                  <table className="w-full border-collapse text-left text-sm">
                    <thead>
                      <tr className="border-b border-slate-200 bg-slate-100 font-semibold text-slate-700">
                        <th className="px-2.5 py-2">Trường thông tin</th>
                        <th className="px-2.5 py-2">Giá trị Trước</th>
                        <th className="px-2.5 py-2">Giá trị Sau (Đề xuất)</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-200 bg-white">
                      {selectedDetail.yeuCau.soSanhTruocSau.map((row) => (
                        <tr key={row.truong}>
                          <td className="px-2.5 py-2 font-semibold text-slate-700">
                            {row.nhanHienThi}
                          </td>
                          <td className="px-2.5 py-2 text-slate-600">
                            {row.giaTriTruoc}
                          </td>
                          <td className="px-2.5 py-2 font-medium text-blue-900 bg-blue-50/40">
                            {row.giaTriSau}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              {/* Trạng thái khóa và phản hồi của Khoa */}
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm space-y-1.5">
                <div>
                  <strong>Cơ chế xử lý của Khoa:</strong> {selectedDetail.yeuCau.phamViMoKhoa}
                </div>
                <div>
                  <strong>Trạng thái khóa đề tài hiện tại:</strong>{' '}
                  {selectedDetail.deTai.khoaNhomVaGVHD ? (
                    <span className="font-semibold text-emerald-700">
                      Đang khóa Nhóm &amp; GVHD
                    </span>
                  ) : (
                    <span className="font-semibold text-amber-700">Đang mở khóa</span>
                  )}
                </div>
                {selectedDetail.yeuCau.ghiChuDuyet && (
                  <div className="rounded border border-blue-200 bg-blue-50 p-2 text-blue-950">
                    <strong>Phản hồi / Lý do từ Khoa ({selectedDetail.yeuCau.tenNguoiDuyet ?? 'Khoa'}):</strong>{' '}
                    {selectedDetail.yeuCau.ghiChuDuyet}
                  </div>
                )}
              </div>

              <details className="rounded-lg border border-slate-200 p-3">
                <summary className="cursor-pointer text-sm font-semibold text-slate-700">
                  Nhật ký hệ thống Giá trị Trước &amp; Sau ({selectedDetail.lichSuNhatKy.length})
                </summary>
                <div className="mt-2">
                  <History items={selectedDetail.lichSuNhatKy} />
                </div>
              </details>
            </div>
          )}
        </aside>
      </div>
    </div>
  )
}
