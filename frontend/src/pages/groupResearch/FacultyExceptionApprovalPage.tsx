import { toast } from '../../utils/toast'
import { useCallback, useEffect, useState } from 'react'
import {
  groupResearchService,
  type RoundChoice,
} from '../../services/groupResearchService'
import { topicExceptionService } from '../../services/topicExceptionService'
import type {
  TopicExceptionDetail,
  TopicExceptionItem,
} from '../../types/topicException'
import {
  danger,
  field,
  formatDate,
  History,
  panel,
  primary,
  problem,
  secondary,
} from './shared'
import { memberStatusLabel } from '../../utils/topicDisplay'

const KIND_FILTER_OPTIONS = [
  { value: 'ALL', label: 'Tất cả loại ngoại lệ' },
  { value: 'RutNhom', label: 'Rút nhóm / Rời nhóm' },
  { value: 'RutDeTai', label: 'Rút đề tài' },
  { value: 'DoiGVHD', label: 'Đổi GVHD' },
  { value: 'DoiThanhVien', label: 'Đổi thành viên nhóm' },
  { value: 'DoiChuNhiem', label: 'Đổi Chủ nhiệm đề tài' },
  { value: 'DoiTenDeTai', label: 'Đổi tên & nội dung đề tài' },
]

const STATUS_FILTER_OPTIONS = [
  { value: 'ALL', label: 'Tất cả trạng thái' },
  { value: 'ChoDuyet', label: 'Chờ Khoa duyệt' },
  { value: 'DaDuyet', label: 'Đã phê duyệt & Khóa lại' },
  { value: 'TuChoi', label: 'Đã từ chối' },
]

function RequestStatusBadge({ status }: { status: string }) {
  const styles: Record<string, string> = {
    ChoDuyet: 'bg-amber-100 text-amber-900 border-amber-200',
    DaDuyet: 'bg-emerald-100 text-emerald-900 border-emerald-200',
    TuChoi: 'bg-red-100 text-red-800 border-red-200',
  }
  const labels: Record<string, string> = {
    ChoDuyet: 'Chờ Khoa duyệt',
    DaDuyet: 'Đã phê duyệt & Khóa lại',
    TuChoi: 'Đã từ chối',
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

export default function FacultyExceptionApprovalPage() {
  const [rounds, setRounds] = useState<RoundChoice[]>([])
  const [roundId, setRoundId] = useState<number>(0)
  const [kindFilter, setKindFilter] = useState<string>('ALL')
  const [statusFilter, setStatusFilter] = useState<string>('ALL')
  const [searchText, setSearchText] = useState<string>('')

  const [items, setItems] = useState<TopicExceptionItem[]>([])
  const [selectedDetail, setSelectedDetail] = useState<TopicExceptionDetail | null>(null)
  const [decisionReason, setDecisionReason] = useState<string>('')

  const [loading, setLoading] = useState<boolean>(true)
  const [detailLoading, setDetailLoading] = useState<boolean>(false)
  const [working, setWorking] = useState<boolean>(false)
  const [error, setError] = useState<string>('')
  const [notice, setNotice] = useState<string>('')

  const loadList = useCallback(
    async (
      targetRoundId = roundId,
      targetKind = kindFilter,
      targetStatus = statusFilter,
      targetSearch = searchText,
      preserveId?: number,
    ) => {
      setLoading(true)
      try {
        const list = await topicExceptionService.list({
          roundId: targetRoundId > 0 ? targetRoundId : undefined,
          kind: targetKind !== 'ALL' ? targetKind : undefined,
          status: targetStatus !== 'ALL' ? targetStatus : undefined,
          search: targetSearch || undefined,
        })
        setItems(list)

        const idToOpen =
          preserveId ??
          selectedDetail?.yeuCau.maYeuCau ??
          list[0]?.maYeuCau
        if (idToOpen && list.some((x) => x.maYeuCau === idToOpen)) {
          const detail = await topicExceptionService.detail(idToOpen)
          setSelectedDetail(detail)
        } else if (list.length === 0) {
          setSelectedDetail(null)
        }
        setError('')
      } catch (e) {
        setError(problem(e))
      } finally {
        setLoading(false)
      }
    },
    [kindFilter, roundId, searchText, selectedDetail?.yeuCau.maYeuCau, statusFilter],
  )

  useEffect(() => {
    let mounted = true
    const init = async () => {
      try {
        const allRounds = await groupResearchService.rounds(true)
        if (!mounted) return
        setRounds(allRounds)
        await loadList(0, 'ALL', 'ALL', '')
      } catch (e) {
        if (mounted) setError(problem(e))
      }
    }
    void init()
    return () => {
      mounted = false
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  const openDetail = async (requestId: number) => {
    setDetailLoading(true)
    setError('')
    setDecisionReason('')
    try {
      const detail = await topicExceptionService.detail(requestId)
      setSelectedDetail(detail)
    } catch (e) {
      setError(problem(e))
    } finally {
      setDetailLoading(false)
    }
  }

  const handleApprove = async () => {
    if (!selectedDetail) return
    const req = selectedDetail.yeuCau
    if (
      !await toast.confirm(
        `Phê duyệt yêu cầu ngoại lệ ${req.maYeuCauHienThi} (${req.tenLoaiNgoaiLe}) cho đề tài ${req.maDeTaiHienThi}?\n\nHệ thống sẽ mở khóa tạm thời có phạm vi, áp dụng thay đổi, ghi log giá trị Trước/Sau và khóa lại đề tài.`,
      )
    ) {
      return
    }

    setWorking(true)
    setError('')
    setNotice('')
    try {
      const updated = await topicExceptionService.approve(
        req.maYeuCau,
        decisionReason.trim() || undefined,
      )
      setSelectedDetail(updated)
      setDecisionReason('')
      setNotice(
        `Đã phê duyệt yêu cầu ${req.maYeuCauHienThi} (${req.tenLoaiNgoaiLe}). Hệ thống đã mở khóa tạm, áp dụng thay đổi, ghi nhật ký Trước/Sau và khóa lại đề tài.`,
      )
      await loadList(roundId, kindFilter, statusFilter, searchText, req.maYeuCau)
    } catch (e) {
      setError(problem(e))
    } finally {
      setWorking(false)
    }
  }

  const handleReject = async () => {
    if (!selectedDetail) return
    const req = selectedDetail.yeuCau
    if (!decisionReason.trim()) {
      setError('Từ chối yêu cầu ngoại lệ bắt buộc phải nhập lý do.')
      return
    }
    if (
      !await toast.confirm(
        `Xác nhận TỪ CHỐI yêu cầu ngoại lệ ${req.maYeuCauHienThi} (${req.tenLoaiNgoaiLe})?\nĐề tài sẽ giữ nguyên dữ liệu hiện tại và tiếp tục ở trạng thái khóa.`,
      )
    ) {
      return
    }

    setWorking(true)
    setError('')
    setNotice('')
    try {
      const updated = await topicExceptionService.reject(
        req.maYeuCau,
        decisionReason.trim(),
      )
      setSelectedDetail(updated)
      setDecisionReason('')
      setNotice(
        `Đã từ chối yêu cầu ngoại lệ ${req.maYeuCauHienThi}. Đề tài giữ nguyên trạng thái khóa.`,
      )
      await loadList(roundId, kindFilter, statusFilter, searchText, req.maYeuCau)
    } catch (e) {
      setError(problem(e))
    } finally {
      setWorking(false)
    }
  }

  const totalCount = items.length
  const pendingCount = items.filter((x) => x.trangThai === 'ChoDuyet').length
  const completedCount = items.filter(
    (x) => x.trangThai === 'DaDuyet' || x.trangThai === 'TuChoi',
  ).length

  return (
    <div className="space-y-5">
      {/* Header */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-slate-900">
            Xử lý ngoại lệ &amp; Hạn chế đăng ký
          </h1>
          <p className="text-sm text-pending">
            Khoa xét duyệt yêu cầu ngoại lệ sau khóa: mở khóa tạm thời có phạm vi, áp dụng thay đổi, ghi log Trước/Sau và khóa lại đề tài
          </p>
        </div>
        <button
          className={secondary}
          onClick={() => void loadList(roundId, kindFilter, statusFilter, searchText)}
        >
          Làm mới danh sách
        </button>
      </div>

      {/* KPI Cards */}
      <div className="grid gap-3 sm:grid-cols-3">
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
          <p className="text-sm font-medium uppercase text-slate-500">Tổng yêu cầu ngoại lệ</p>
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

      {/* Filter Bar */}
      <section className={`${panel} space-y-3`}>
        <div className="grid gap-3 md:grid-cols-4">
          <label className="block text-sm font-semibold uppercase text-slate-600">
            Đợt nghiên cứu
            <select
              aria-label="Lọc theo đợt nghiên cứu"
              className={field}
              value={roundId}
              onChange={(e) => {
                const nextRound = Number(e.target.value)
                setRoundId(nextRound)
                void loadList(nextRound, kindFilter, statusFilter, searchText)
              }}
            >
              <option value={0}>Tất cả đợt nghiên cứu</option>
              {rounds.map((r) => (
                <option key={r.maDot} value={r.maDot}>
                  {r.tenDot} (#{r.maDot})
                </option>
              ))}
            </select>
          </label>

          <label className="block text-sm font-semibold uppercase text-slate-600">
            Loại yêu cầu ngoại lệ
            <select
              aria-label="Lọc theo loại ngoại lệ"
              className={field}
              value={kindFilter}
              onChange={(e) => {
                const nextKind = e.target.value
                setKindFilter(nextKind)
                void loadList(roundId, nextKind, statusFilter, searchText)
              }}
            >
              {KIND_FILTER_OPTIONS.map((opt) => (
                <option key={opt.value} value={opt.value}>
                  {opt.label}
                </option>
              ))}
            </select>
          </label>

          <label className="block text-sm font-semibold uppercase text-slate-600">
            Trạng thái xét duyệt
            <select
              aria-label="Lọc theo trạng thái"
              className={field}
              value={statusFilter}
              onChange={(e) => {
                const nextStatus = e.target.value
                setStatusFilter(nextStatus)
                void loadList(roundId, kindFilter, nextStatus, searchText)
              }}
            >
              {STATUS_FILTER_OPTIONS.map((opt) => (
                <option key={opt.value} value={opt.value}>
                  {opt.label}
                </option>
              ))}
            </select>
          </label>

          <label className="block text-sm font-semibold uppercase text-slate-600">
            Tìm kiếm
            <div className="mt-1 flex gap-2">
              <input
                aria-label="Tìm kiếm yêu cầu ngoại lệ"
                className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-primary focus:outline-none"
                placeholder="Mã YC, mã đề tài, người gửi, lý do..."
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter')
                    void loadList(roundId, kindFilter, statusFilter, searchText)
                }}
              />
              <button
                type="button"
                className={secondary}
                onClick={() =>
                  void loadList(roundId, kindFilter, statusFilter, searchText)
                }
              >
                Lọc
              </button>
            </div>
          </label>
        </div>
      </section>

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

      {/* Main Content: Table + Detail Panel */}
      <div className="grid gap-4 xl:grid-cols-[minmax(0,1.25fr)_minmax(400px,0.95fr)]">
        {/* Table */}
        <section className={`${panel} overflow-hidden p-0`}>
          <div className="border-b border-slate-200 px-4 py-3 flex items-center justify-between">
            <h2 className="font-semibold text-slate-900">
              Danh sách yêu cầu ngoại lệ ({items.length})
            </h2>
            <span className="text-sm text-slate-500">
              Chọn một dòng để so sánh Trước / Sau và xét duyệt
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-slate-200 bg-slate-50 text-sm font-semibold uppercase text-slate-600">
                  <th className="px-3 py-3">Mã YC</th>
                  <th className="px-3 py-3">Đề tài &amp; Loại ngoại lệ</th>
                  <th className="px-3 py-3">Người gửi</th>
                  <th className="px-3 py-3">So sánh Trước &rarr; Sau</th>
                  <th className="px-3 py-3">Trạng thái</th>
                  <th className="px-3 py-3 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {loading && (
                  <tr>
                    <td colSpan={6} className="px-4 py-8 text-center text-slate-500">
                      Đang tải danh sách yêu cầu ngoại lệ...
                    </td>
                  </tr>
                )}
                {!loading && items.length === 0 && (
                  <tr>
                    <td colSpan={6} className="px-4 py-8 text-center text-slate-500">
                      Không có yêu cầu ngoại lệ nào khớp với bộ lọc hiện tại.
                    </td>
                  </tr>
                )}
                {!loading &&
                  items.map((item) => {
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
                            {item.maDeTaiHienThi} · Nhóm #{item.maNhom} · {item.tenDeTai}
                          </div>
                        </td>
                        <td className="px-3 py-3 text-sm">
                          <div className="font-medium text-slate-900">
                            {item.tenNguoiGui}
                          </div>
                          <div className="text-slate-500">
                            {item.maSoNguoiGui} ({item.vaiTroNguoiGui})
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
                          <RequestStatusBadge status={item.trangThai} />
                        </td>
                        <td className="px-3 py-3 text-right">
                          <button
                            type="button"
                            className="rounded-md border border-slate-300 bg-white px-2.5 py-1 text-sm font-medium text-slate-700 hover:bg-slate-100"
                            onClick={() => void openDetail(item.maYeuCau)}
                          >
                            Chi tiết
                          </button>
                        </td>
                      </tr>
                    )
                  })}
              </tbody>
            </table>
          </div>
        </section>

        {/* Detail & Comparison & Decision Panel */}
        <aside className={`${panel} space-y-4`}>
          {detailLoading && (
            <p className="text-sm text-pending">Đang tải chi tiết yêu cầu ngoại lệ...</p>
          )}
          {!detailLoading && !selectedDetail && (
            <p className="text-sm text-pending">
              Chọn một yêu cầu ngoại lệ ở bảng bên trái để đối chiếu giá trị Trước / Sau và thực hiện phê duyệt hoặc từ chối.
            </p>
          )}
          {!detailLoading && selectedDetail && (
            <>
              <div className="space-y-2 border-b border-slate-200 pb-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="text-sm font-bold text-blue-700">
                    {selectedDetail.yeuCau.maYeuCauHienThi} · {selectedDetail.yeuCau.tenLoaiNgoaiLe}
                  </span>
                  <RequestStatusBadge status={selectedDetail.yeuCau.trangThai} />
                </div>
                <h2 className="text-base font-bold text-slate-900">
                  {selectedDetail.yeuCau.maDeTaiHienThi} — {selectedDetail.yeuCau.tenDeTai}
                </h2>
                <p className="text-sm text-slate-500">
                  Nhóm #{selectedDetail.yeuCau.maNhom} · CNĐT:{' '}
                  <strong>{selectedDetail.yeuCau.tenTruongNhom}</strong> · GVHD:{' '}
                  <strong>{selectedDetail.yeuCau.tenGVHD}</strong>
                </p>
                <div className="flex flex-wrap gap-1.5 pt-1">
                  <span
                    className={`rounded px-2 py-0.5 text-sm font-medium ${
                      selectedDetail.deTai.khoaNhomVaGVHD
                        ? 'bg-emerald-50 text-emerald-800 border border-emerald-200'
                        : 'bg-slate-100 text-slate-600'
                    }`}
                  >
                    Nhóm &amp; GVHD: {selectedDetail.deTai.khoaNhomVaGVHD ? 'Đang khóa' : 'Mở khóa'}
                  </span>
                  <span className="rounded bg-blue-50 px-2 py-0.5 text-sm font-medium text-blue-800 border border-blue-200">
                    Không phát sinh lệnh cấm học vụ
                  </span>
                </div>
              </div>

              <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm space-y-1.5">
                <div>
                  <strong>Người gửi yêu cầu:</strong> {selectedDetail.yeuCau.tenNguoiGui} (
                  {selectedDetail.yeuCau.maSoNguoiGui} · {selectedDetail.yeuCau.vaiTroNguoiGui})
                </div>
                <div>
                  <strong>Thời gian gửi:</strong> {formatDate(selectedDetail.yeuCau.ngayGui)}
                </div>
                <div>
                  <strong>Lý do yêu cầu ngoại lệ:</strong>{' '}
                  <span className="text-slate-900 font-medium">{selectedDetail.yeuCau.lyDo}</span>
                </div>
                <div className="pt-1 text-blue-900">
                  <strong>Quy trình áp dụng khi duyệt:</strong>{' '}
                  {selectedDetail.yeuCau.phamViMoKhoa}
                </div>
              </div>

              {/* Bảng So sánh giá trị Trước và Sau */}
              <div className="space-y-2">
                <h3 className="text-sm font-bold uppercase tracking-wide text-slate-600">
                  So sánh giá trị Trước và Sau khi áp dụng
                </h3>
                <div className="overflow-hidden rounded-lg border border-slate-200">
                  <table className="w-full border-collapse text-left text-sm">
                    <thead>
                      <tr className="border-b border-slate-200 bg-slate-100 font-semibold text-slate-700">
                        <th className="px-2.5 py-2">Hạng mục</th>
                        <th className="px-2.5 py-2">Giá trị Trước (Hiện tại)</th>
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
                          <td className="px-2.5 py-2 font-medium text-blue-950 bg-blue-50/50">
                            {row.giaTriSau}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              {/* Thành viên nhóm hiện tại */}
              <div className="rounded-lg border border-slate-200 p-3 text-sm space-y-1.5">
                <h3 className="font-semibold text-slate-900">
                  Thành viên nhóm hiện tại ({selectedDetail.nhom.soThanhVien}/
                  {selectedDetail.nhom.toiDa} — tối thiểu {selectedDetail.nhom.toiThieu})
                </h3>
                <ul className="space-y-1 text-slate-700">
                  {selectedDetail.nhom.thanhVien.map((m) => (
                    <li
                      key={m.maThanhVien}
                      className="flex items-center justify-between rounded bg-slate-50 px-2 py-1"
                    >
                      <span>
                        {m.hoTen} ({m.maSo})
                        {m.maSinhVien === selectedDetail.nhom.maTruongNhom && (
                          <strong className="ml-1 text-blue-700">[Chủ nhiệm]</strong>
                        )}
                      </span>
                      <span className="text-slate-500">{memberStatusLabel(m.trangThai)}</span>
                    </li>
                  ))}
                </ul>
              </div>

              {/* Form Xét duyệt của Khoa */}
              {selectedDetail.yeuCau.trangThai === 'ChoDuyet' ? (
                <div className="space-y-3 rounded-lg border border-blue-200 bg-blue-50/40 p-3">
                  <h3 className="text-sm font-semibold text-slate-900">
                    Quyết định xét duyệt ngoại lệ của Khoa
                  </h3>
                  <label className="block text-sm font-medium text-slate-700">
                    Lý do từ chối / Ghi chú phê duyệt (bắt buộc khi Từ chối)
                    <textarea
                      aria-label="Lý do hoặc ghi chú xét duyệt ngoại lệ"
                      className={field}
                      rows={3}
                      maxLength={2000}
                      value={decisionReason}
                      onChange={(e) => setDecisionReason(e.target.value)}
                      placeholder="Nhập ghi chú phê duyệt hoặc lý do từ chối yêu cầu ngoại lệ..."
                    />
                  </label>
                  <div className="flex flex-wrap gap-2">
                    <button
                      type="button"
                      disabled={working}
                      className={primary}
                      onClick={() => void handleApprove()}
                    >
                      Phê duyệt &amp; Khóa lại
                    </button>
                    <button
                      type="button"
                      disabled={working}
                      className={danger}
                      onClick={() => void handleReject()}
                    >
                      Từ chối yêu cầu
                    </button>
                  </div>
                </div>
              ) : (
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm space-y-1">
                  <div>
                    <strong>Người xét duyệt:</strong>{' '}
                    {selectedDetail.yeuCau.tenNguoiDuyet ?? 'Bộ phận Khoa'}
                  </div>
                  {selectedDetail.yeuCau.ngayDuyet && (
                    <div>
                      <strong>Thời gian xử lý:</strong> {formatDate(selectedDetail.yeuCau.ngayDuyet)}
                    </div>
                  )}
                  {selectedDetail.yeuCau.ghiChuDuyet && (
                    <div>
                      <strong>Ghi chú / Lý do của Khoa:</strong>{' '}
                      {selectedDetail.yeuCau.ghiChuDuyet}
                    </div>
                  )}
                </div>
              )}

              {/* Nhật ký hệ thống Trước & Sau */}
              <details className="rounded-lg border border-slate-200 p-3" open>
                <summary className="cursor-pointer text-sm font-semibold text-slate-800">
                  Nhật ký Audit Giá trị Trước &amp; Sau ({selectedDetail.lichSuNhatKy.length})
                </summary>
                <div className="mt-2">
                  <History items={selectedDetail.lichSuNhatKy} />
                </div>
              </details>
            </>
          )}
        </aside>
      </div>
    </div>
  )
}
