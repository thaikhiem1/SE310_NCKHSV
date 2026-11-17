import { toast } from '../../utils/toast'
import { useCallback, useEffect, useMemo, useState } from 'react'
import {
  groupResearchService,
  type RoundChoice,
} from '../../services/groupResearchService'
import { topicApprovalService } from '../../services/topicApprovalService'
import type {
  FacultyBatchApproveResponse,
  FacultyTopicDetail,
  FacultyTopicSummary,
} from '../../types/topicApproval'
import {
  danger,
  field,
  formatDate,
  History,
  panel,
  primary,
  problem,
  secondary,
  statusBadgeClass,
  statusLabel,
  warning,
} from './shared'
import { isLockedStatus, memberStatusLabel, topicStatusShort } from '../../utils/topicDisplay'

const isPendingFaculty = (status: string) => status === 'ChoKhoa'

export default function FacultyTopicApprovalPage() {
  const [rounds, setRounds] = useState<RoundChoice[]>([])
  const [roundId, setRoundId] = useState(0)
  const [statusFilter, setStatusFilter] = useState('ALL')
  const [search, setSearch] = useState('')
  const [topics, setTopics] = useState<FacultyTopicSummary[]>([])
  const [selectedId, setSelectedId] = useState<number | null>(null)
  const [detail, setDetail] = useState<FacultyTopicDetail | null>(null)
  const [checkedIds, setCheckedIds] = useState<number[]>([])
  const [batchNote, setBatchNote] = useState('')
  const [batchResult, setBatchResult] = useState<FacultyBatchApproveResponse | null>(null)
  const [reason, setReason] = useState('')
  const [loading, setLoading] = useState(true)
  const [detailLoading, setDetailLoading] = useState(false)
  const [working, setWorking] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const loadDetail = useCallback(async (topicId: number) => {
    setDetailLoading(true)
    try {
      const data = await topicApprovalService.detail(topicId)
      setDetail(data)
    } catch (e) {
      setError(problem(e))
    } finally {
      setDetailLoading(false)
    }
  }, [])

  const load = useCallback(async () => {
    setLoading(true)
    try {
      const allRounds = await groupResearchService.rounds(true)
      setRounds(allRounds)
      const effectiveRound = roundId || allRounds[0]?.maDot || 0
      if (!roundId && effectiveRound) setRoundId(effectiveRound)

      const list = await topicApprovalService.list({
        roundId: effectiveRound || undefined,
      })
      setTopics(list)
      setCheckedIds(prev =>
        prev.filter(id =>
          list.some(t => t.maDeTai === id && isPendingFaculty(t.trangThai)),
        ),
      )
      if (selectedId && list.some(t => t.maDeTai === selectedId)) {
        void loadDetail(selectedId)
      }
      setError('')
    } catch (e) {
      setError(problem(e))
    } finally {
      setLoading(false)
    }
  }, [roundId, selectedId, loadDetail])

  useEffect(() => {
    void load()
  }, [load])

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase()
    return topics.filter(item => {
      if (statusFilter !== 'ALL' && !(statusFilter === 'LOCKED' ? isLockedStatus(item.trangThai) : item.trangThai === statusFilter)) return false
      if (!q) return true
      return (
        item.maDeTaiHienThi.toLowerCase().includes(q) ||
        String(item.maDeTai).includes(q) ||
        String(item.maNhom).includes(q) ||
        item.tenDeTai.toLowerCase().includes(q) ||
        item.tenTruongNhom.toLowerCase().includes(q) ||
        item.tenGVHD.toLowerCase().includes(q)
      )
    })
  }, [topics, statusFilter, search])

  const counts = useMemo(
    () => ({
      total: topics.length,
      pendingFaculty: topics.filter(t => isPendingFaculty(t.trangThai)).length,
      revision: topics.filter(t => t.trangThai === 'CanSuaDeXuat').length,
      approved: topics.filter(t => isLockedStatus(t.trangThai)).length,
      rejected: topics.filter(t => t.trangThai === 'BiTuChoi').length,
    }),
    [topics],
  )

  const pendingInFiltered = useMemo(
    () => filtered.filter(t => isPendingFaculty(t.trangThai)).map(t => t.maDeTai),
    [filtered],
  )

  const choose = async (item: FacultyTopicSummary) => {
    setSelectedId(item.maDeTai)
    setReason('')
    setError('')
    await loadDetail(item.maDeTai)
  }

  const toggleCheck = (topicId: number) => {
    setCheckedIds(prev =>
      prev.includes(topicId) ? prev.filter(id => id !== topicId) : [...prev, topicId],
    )
  }

  const toggleCheckAll = () => {
    const allChecked =
      pendingInFiltered.length > 0 && pendingInFiltered.every(id => checkedIds.includes(id))
    if (allChecked) {
      setCheckedIds(prev => prev.filter(id => !pendingInFiltered.includes(id)))
    } else {
      setCheckedIds(prev => Array.from(new Set([...prev, ...pendingInFiltered])))
    }
  }

  const decide = async (ketQua: 'Duyet' | 'YeuCauSua' | 'TuChoi') => {
    const selected = detail?.deTai
    if (!selected) return
    if ((ketQua === 'YeuCauSua' || ketQua === 'TuChoi') && !reason.trim()) {
      setError('Yêu cầu chỉnh sửa hoặc từ chối đề tài bắt buộc phải nhập lý do.')
      return
    }
    const confirmText =
      ketQua === 'Duyet'
        ? `Xác nhận phê duyệt chính thức đề tài ${selected.maDeTaiHienThi}, khóa Nhóm & GVHD và khởi tạo không gian tài liệu/bình luận?`
        : ketQua === 'YeuCauSua'
          ? `Xác nhận yêu cầu nhóm/GVHD chỉnh sửa đề tài ${selected.maDeTaiHienThi}?`
          : `Xác nhận từ chối đề tài ${selected.maDeTaiHienThi}? Đề tài sẽ kết thúc ở trạng thái Bị từ chối và lưu trữ kèm nhãn.`
    if (!await toast.confirm(confirmText, { danger: ketQua !== 'Duyet' && ketQua !== 'YeuCauSua' })) return

    setWorking(true)
    setError('')
    setNotice('')
    try {
      const updated =
        ketQua === 'Duyet'
          ? await topicApprovalService.approve(selected.maDeTai, reason)
          : ketQua === 'YeuCauSua'
            ? await topicApprovalService.requestRevision(selected.maDeTai, reason)
            : await topicApprovalService.reject(selected.maDeTai, reason)
      setDetail(updated)
      setReason('')
      setNotice(
        ketQua === 'Duyet'
          ? `Đã phê duyệt chính thức ${updated.deTai.maDeTaiHienThi}. Nhóm & GVHD đã được khóa, không gian tài liệu và bình luận đã được khởi tạo.`
          : ketQua === 'YeuCauSua'
            ? `Đã gửi yêu cầu chỉnh sửa cho ${updated.deTai.maDeTaiHienThi}.`
            : `Đã từ chối và lưu trữ kèm nhãn đề tài ${updated.deTai.maDeTaiHienThi} (không phát sinh lệnh cấm).`,
      )
      await load()
    } catch (e) {
      setError(problem(e))
    } finally {
      setWorking(false)
    }
  }

  const batchApprove = async () => {
    if (checkedIds.length === 0) return
    if (
      !await toast.confirm(
        `Xác nhận phê duyệt hàng loạt ${checkedIds.length} đề tài đã chọn? Mỗi đề tài sẽ được xử lý độc lập và trả kết quả chi tiết.`,
      )
    )
      return

    setWorking(true)
    setError('')
    setNotice('')
    try {
      const response = await topicApprovalService.batchApprove(checkedIds, batchNote)
      setBatchResult(response)
      setCheckedIds([])
      setBatchNote('')
      setNotice(
        `Hoàn tất duyệt hàng loạt ${response.tongSo} đề tài: ${response.soThanhCong} thành công, ${response.soThatBai} thất bại.`,
      )
      await load()
    } catch (e) {
      setError(problem(e))
    } finally {
      setWorking(false)
    }
  }

  const selected = detail?.deTai ?? null

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold">Duyệt đề tài</h1>
          <p className="text-sm text-pending">
            Khoa xét duyệt đề tài chính thức theo đợt, duyệt hàng loạt độc lập từng đề tài, khóa
            Nhóm & GVHD và khởi tạo không gian tài liệu/bình luận
          </p>
        </div>
        <button className={secondary} onClick={() => void load()}>
          Làm mới
        </button>
      </div>

      {error && (
        <div role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">
          {error}
        </div>
      )}
      {notice && (
        <div role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">
          {notice}
        </div>
      )}

      {/* Bảng kết quả chi tiết từng đề tài sau khi duyệt hàng loạt */}
      {batchResult && (
        <div className={`${panel} space-y-3 border-blue-200 bg-blue-50/40`}>
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h2 className="font-semibold text-slate-900">
                Kết quả duyệt hàng loạt từng đề tài ({batchResult.soThanhCong}/
                {batchResult.tongSo} thành công)
              </h2>
              <p className="text-sm text-slate-600">
                Mỗi đề tài được xử lý độc lập; đề tài gặp lỗi không làm ảnh hưởng đến các đề tài
                hợp lệ khác.
              </p>
            </div>
            <button
              type="button"
              className={secondary}
              onClick={() => setBatchResult(null)}
            >
              Đóng kết quả
            </button>
          </div>
          <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 uppercase text-slate-600">
                <tr>
                  <th className="p-2.5">Mã đề tài</th>
                  <th className="p-2.5">Tên đề tài</th>
                  <th className="p-2.5">Nhóm</th>
                  <th className="p-2.5">Kết quả</th>
                  <th className="p-2.5">Khóa & Không gian</th>
                  <th className="p-2.5">Chi tiết xử lý</th>
                </tr>
              </thead>
              <tbody>
                {batchResult.ketQua.map(item => (
                  <tr key={item.maDeTai} className="border-t">
                    <td className="p-2.5 font-semibold">{item.maDeTaiHienThi}</td>
                    <td className="p-2.5 font-medium text-slate-900">{item.tenDeTai}</td>
                    <td className="p-2.5">#{item.maNhom}</td>
                    <td className="p-2.5">
                      <span
                        className={`inline-block rounded-full border px-2 py-0.5 font-semibold ${
                          item.thanhCong
                            ? 'border-emerald-200 bg-emerald-50 text-emerald-700'
                            : 'border-rose-200 bg-rose-50 text-rose-700'
                        }`}
                      >
                        {item.thanhCong ? 'Thành công' : 'Không thành công'}
                      </span>
                    </td>
                    <td className="p-2.5 text-slate-600">
                      {item.thanhCong
                        ? 'Đã khóa Nhóm/GVHD · Mở Tài liệu & Bình luận'
                        : statusLabel(item.trangThai)}
                    </td>
                    <td className="p-2.5 text-slate-700">{item.thongDiep}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Thống kê theo đợt */}
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
          <p className="text-sm font-medium uppercase text-slate-500">Tổng đề tài trong đợt</p>
          <p className="mt-1 text-2xl font-bold text-slate-900">{counts.total}</p>
        </div>
        <div className="rounded-xl border border-blue-200 bg-blue-50/60 p-4 shadow-sm">
          <p className="text-sm font-medium uppercase text-blue-700">Chờ Khoa duyệt</p>
          <p className="mt-1 text-2xl font-bold text-blue-800">{counts.pendingFaculty}</p>
        </div>
        <div className="rounded-xl border border-amber-200 bg-amber-50/60 p-4 shadow-sm">
          <p className="text-sm font-medium uppercase text-amber-800">Yêu cầu chỉnh sửa</p>
          <p className="mt-1 text-2xl font-bold text-amber-900">{counts.revision}</p>
        </div>
        <div className="rounded-xl border border-emerald-200 bg-emerald-50/60 p-4 shadow-sm">
          <p className="text-sm font-medium uppercase text-emerald-700">Đã duyệt & khóa</p>
          <p className="mt-1 text-2xl font-bold text-emerald-800">{counts.approved}</p>
        </div>
        <div className="rounded-xl border border-rose-200 bg-rose-50/60 p-4 shadow-sm">
          <p className="text-sm font-medium uppercase text-rose-700">Bị từ chối</p>
          <p className="mt-1 text-2xl font-bold text-rose-800">{counts.rejected}</p>
        </div>
      </div>

      {/* Bộ lọc và Thanh duyệt hàng loạt */}
      <div className={`${panel} space-y-4`}>
        <div className="grid gap-3 md:grid-cols-3">
          <label className="block text-sm font-medium text-slate-700">
            Đợt nghiên cứu
            <select
              className={field}
              value={roundId}
              onChange={e => {
                setRoundId(Number(e.target.value))
                setCheckedIds([])
              }}
            >
              <option value={0}>Tất cả các đợt</option>
              {rounds.map(r => (
                <option key={r.maDot} value={r.maDot}>
                  {r.tenDot}
                </option>
              ))}
            </select>
          </label>

          <label className="block text-sm font-medium text-slate-700">
            Trạng thái xét duyệt
            <select
              className={field}
              value={statusFilter}
              onChange={e => setStatusFilter(e.target.value)}
            >
              <option value="ALL">Tất cả trạng thái</option>
              <option value="ChoKhoa">Chờ Khoa duyệt</option>
              <option value="CanSuaDeXuat">Khoa yêu cầu chỉnh sửa</option>
              <option value="LOCKED">Đã duyệt chính thức</option>
              <option value="BiTuChoi">Bị từ chối</option>
              <option value="ChoGVHD">Đang chờ GVHD xác nhận</option>
            </select>
          </label>

          <label className="block text-sm font-medium text-slate-700">
            Tìm kiếm đề tài / nhóm / GVHD
            <input
              className={field}
              value={search}
              onChange={e => setSearch(e.target.value)}
              placeholder="Nhập mã DT-xxx, tên đề tài, chủ nhiệm, nhóm hoặc GVHD..."
            />
          </label>
        </div>

        {(pendingInFiltered.length > 0 || checkedIds.length > 0) && (
          <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-blue-200 bg-blue-50/70 p-3">
            <div className="flex flex-wrap items-center gap-3 text-sm">
              <label className="inline-flex cursor-pointer items-center gap-2 font-medium text-slate-800">
                <input
                  type="checkbox"
                  className="h-4 w-4 rounded border-slate-300"
                  checked={
                    pendingInFiltered.length > 0 &&
                    pendingInFiltered.every(id => checkedIds.includes(id))
                  }
                  onChange={toggleCheckAll}
                />
                Chọn tất cả đề tài chờ Khoa duyệt ({pendingInFiltered.length})
              </label>
              <span className="text-slate-600">
                Đã chọn: <strong>{checkedIds.length}</strong> đề tài
              </span>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <input
                className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm outline-none focus:border-blue-600"
                placeholder="Ghi chú duyệt hàng loạt (tùy chọn)..."
                value={batchNote}
                onChange={e => setBatchNote(e.target.value)}
              />
              <button
                type="button"
                disabled={working || checkedIds.length === 0}
                className={primary}
                onClick={() => void batchApprove()}
              >
                Duyệt hàng loạt ({checkedIds.length})
              </button>
            </div>
          </div>
        )}
      </div>

      {/* Danh sách đề tài và Panel chi tiết */}
      <div className="grid gap-4 lg:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
        <section className={`${panel} space-y-3`}>
          <div className="flex items-center justify-between">
            <h2 className="font-semibold">Danh sách đề tài ({filtered.length})</h2>
            <span className="text-sm text-pending">Nhấn vào một dòng để xem hồ sơ chi tiết</span>
          </div>

          {loading ? (
            <p className="text-sm text-pending">Đang tải danh sách đề tài...</p>
          ) : filtered.length === 0 ? (
            <p className="text-sm text-pending">Không có đề tài nào khớp bộ lọc hiện tại.</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-sm uppercase text-slate-600">
                  <tr>
                    <th className="w-10 p-3">Chọn</th>
                    <th className="p-3">Mã</th>
                    <th className="p-3">Đề tài & Nhóm</th>
                    <th className="p-3">GVHD</th>
                    <th className="p-3">Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {filtered.map(item => {
                    const isSelected = selectedId === item.maDeTai
                    const canCheck = isPendingFaculty(item.trangThai)
                    return (
                      <tr
                        key={item.maDeTai}
                        onClick={() => void choose(item)}
                        className={`cursor-pointer border-t transition-colors ${
                          isSelected ? 'bg-blue-50/80' : 'hover:bg-slate-50'
                        }`}
                      >
                        <td
                          className="p-3"
                          onClick={e => {
                            e.stopPropagation()
                          }}
                        >
                          <input
                            type="checkbox"
                            disabled={!canCheck}
                            checked={checkedIds.includes(item.maDeTai)}
                            onChange={() => toggleCheck(item.maDeTai)}
                            className="h-4 w-4 rounded border-slate-300 disabled:opacity-40"
                          />
                        </td>
                        <td className="whitespace-nowrap p-3 text-sm font-semibold text-slate-700">
                          {item.maDeTaiHienThi}
                        </td>
                        <td className="p-3">
                          <div className="font-semibold text-slate-900">{item.tenDeTai}</div>
                          <div className="mt-0.5 flex flex-wrap items-center gap-2 text-sm text-slate-500">
                            <span>
                              Nhóm #{item.maNhom} ({item.tenTruongNhom} · {item.soThanhVien} TV)
                            </span>
                            <span>·</span>
                            <span>
                              {item.nguonDeXuat === 'GV_DeXuat' ? 'GV công bố' : 'SV đề xuất'}
                            </span>
                            <span>·</span>
                            <span>v{item.soPhienBan}</span>
                            {item.tyLeTrungLapCaoNhat != null && item.tyLeTrungLapCaoNhat > 0 && (
                              <span className="rounded bg-amber-100 px-1.5 py-0.5 font-medium text-amber-800">
                                Trùng lặp: {item.tyLeTrungLapCaoNhat}%
                              </span>
                            )}
                          </div>
                        </td>
                        <td className="p-3 text-slate-700">{item.tenGVHD}</td>
                        <td className="p-3">
                          <span
                            title={statusLabel(item.trangThai)}
                            className={`inline-block whitespace-nowrap rounded-full border px-2.5 py-0.5 text-sm font-semibold ${statusBadgeClass(
                              item.trangThai,
                            )}`}
                          >
                            {topicStatusShort(item.trangThai)}
                          </span>
                          {item.khoaNhomVaGVHD && (
                            <span className="mt-1 block text-sm font-medium text-emerald-700">
                              Đã khóa Nhóm & GVHD
                            </span>
                          )}
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}
        </section>

        <section className={`${panel} space-y-4`}>
          {detailLoading ? (
            <p className="text-sm text-pending">Đang tải hồ sơ chi tiết đề tài...</p>
          ) : !selected || !detail ? (
            <p className="text-sm text-pending">
              Chọn một đề tài ở bảng bên trái để kiểm tra hồ sơ, đối chiếu tương đồng, thành viên
              nhóm, giới hạn GVHD và ra quyết định xét duyệt.
            </p>
          ) : (
            <>
              <div className="flex flex-wrap items-start justify-between gap-2 border-b pb-3">
                <div>
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="rounded bg-slate-100 px-2 py-0.5 text-sm font-semibold text-slate-700">
                      {selected.maDeTaiHienThi}
                    </span>
                    <span
                      className={`rounded-full border px-2.5 py-0.5 text-sm font-semibold ${statusBadgeClass(
                        selected.trangThai,
                      )}`}
                    >
                      {statusLabel(selected.trangThai)}
                    </span>
                    <span className="text-sm text-pending">Phiên bản v{selected.soPhienBan}</span>
                  </div>
                  <h2 className="mt-2 text-lg font-bold text-slate-900">{selected.tenDeTai}</h2>
                  <p className="mt-0.5 text-sm text-pending">
                    Nhóm #{selected.maNhom} · {selected.tenDot} · Nguồn:{' '}
                    {selected.nguonDeXuat === 'GV_DeXuat'
                      ? 'Giảng viên công bố'
                      : 'Sinh viên đề xuất'}{' '}
                    · Cập nhật: {formatDate(selected.ngayCapNhat)}
                  </p>
                </div>
              </div>

              {/* Trạng thái Khóa & Không gian làm việc */}
              <div className="grid gap-2 sm:grid-cols-3">
                <div
                  className={`rounded-lg border p-3 text-sm ${
                    selected.khoaNhomVaGVHD
                      ? 'border-emerald-200 bg-emerald-50 text-emerald-900'
                      : 'border-slate-200 bg-slate-50 text-slate-700'
                  }`}
                >
                  <span className="block font-semibold">Khóa Nhóm & GVHD</span>
                  <span>
                    {selected.khoaNhomVaGVHD
                      ? 'Đã khóa chính thức (sửa phải qua ngoại lệ)'
                      : 'Chưa khóa'}
                  </span>
                </div>
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm text-slate-700">
                  <span className="block font-semibold">Khóa Tên đề tài</span>
                  <span>
                    {selected.khoaTenDeTai
                      ? 'Đã khóa'
                      : 'Chưa khóa (chỉ khóa ở bước xác nhận thực hiện)'}
                  </span>
                </div>
                <div
                  className={`rounded-lg border p-3 text-sm ${
                    detail.khongGianLamViec.daKhoiTaoTaiLieu &&
                    detail.khongGianLamViec.daKhoiTaoBinhLuan
                      ? 'border-blue-200 bg-blue-50 text-blue-900'
                      : 'border-slate-200 bg-slate-50 text-slate-700'
                  }`}
                >
                  <span className="block font-semibold">Không gian Tài liệu & Bình luận</span>
                  <span>
                    {detail.khongGianLamViec.daKhoiTaoTaiLieu &&
                    detail.khongGianLamViec.daKhoiTaoBinhLuan
                      ? `Đã khởi tạo (${detail.khongGianLamViec.soTaiLieu} tài liệu · ${detail.khongGianLamViec.soBinhLuan} bình luận)`
                      : 'Khởi tạo tự động khi Khoa phê duyệt'}
                  </span>
                </div>
              </div>

              {selected.daLuuTru && (
                <div className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
                  <strong>Trạng thái lưu trữ:</strong> Hồ sơ đề tài đã được lưu trữ kèm nhãn trạng
                  thái ({statusLabel(selected.trangThai)}) lúc {formatDate(selected.ngayLuuTru)},
                  không phát sinh lệnh cấm đăng ký.
                </div>
              )}

              {/* Nội dung đề tài */}
              <div className="space-y-2 text-sm">
                <div>
                  <span className="font-semibold text-slate-800">Mô tả đề tài:</span>
                  <p className="mt-1 whitespace-pre-wrap rounded-lg bg-slate-50 p-3 text-slate-700">
                    {selected.moTa || 'Chưa có mô tả chi tiết.'}
                  </p>
                </div>
                <div>
                  <span className="font-semibold text-slate-800">Mục tiêu nghiên cứu:</span>
                  <p className="mt-1 whitespace-pre-wrap rounded-lg bg-slate-50 p-3 text-slate-700">
                    {selected.mucTieu || 'Chưa có mục tiêu chi tiết.'}
                  </p>
                </div>
              </div>

              {/* Kiểm tra tương đồng & Giải trình */}
              <div className="space-y-1.5 rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm">
                <h3 className="font-semibold text-slate-800">
                  Đối chiếu trùng lặp & Giải trình hồ sơ
                </h3>
                <p>
                  Tỷ lệ tương đồng cao nhất:{' '}
                  <strong>
                    {selected.tyLeTrungLapCaoNhat != null
                      ? `${selected.tyLeTrungLapCaoNhat}%`
                      : 'Chưa kiểm tra / 0%'}
                  </strong>
                </p>
                {selected.giaiTrinhTrungLap && (
                  <p>
                    <span className="font-medium">Giải trình của nhóm SV:</span>{' '}
                    {selected.giaiTrinhTrungLap}
                  </p>
                )}
                {selected.lyDoGVChapNhan && (
                  <p>
                    <span className="font-medium">Lý do chấp nhận của GVHD:</span>{' '}
                    {selected.lyDoGVChapNhan}
                  </p>
                )}
                {selected.ghiChuXetDuyet && (
                  <p>
                    <span className="font-medium">Ghi chú xét duyệt gần nhất:</span>{' '}
                    {selected.ghiChuXetDuyet}
                  </p>
                )}
              </div>

              {/* Thành viên nhóm */}
              <div className="border-t pt-3 text-sm">
                <h3 className="mb-2 font-semibold">
                  Thành viên nhóm #{detail.nhom.maNhom} ({detail.nhom.soThanhVien}/
                  {detail.nhom.toiDa}, tối thiểu {detail.nhom.toiThieu})
                </h3>
                <p className="mb-2 text-sm text-pending">
                  Chủ nhiệm đề tài: <strong>{detail.nhom.tenTruongNhom}</strong>
                </p>
                <ul className="space-y-1">
                  {detail.nhom.thanhVien.map(m => (
                    <li
                      key={m.maThanhVien}
                      className="flex items-center justify-between rounded bg-slate-50 px-3 py-1.5 text-sm"
                    >
                      <span>
                        <strong>{m.hoTen}</strong> · {m.maSo}
                      </span>
                      <span className="text-slate-600">{memberStatusLabel(m.trangThai)}</span>
                    </li>
                  ))}
                </ul>
              </div>

              {/* Giới hạn hướng dẫn GVHD */}
              {detail.taiGVHD && (
                <div className="rounded-lg bg-slate-50 p-3 text-sm">
                  <div>
                    GVHD: <strong>{detail.taiGVHD.hoTen}</strong>
                  </div>
                  <div className="mt-1 text-sm text-slate-600">
                    Giới hạn hướng dẫn trong đợt: <strong>{detail.taiGVHD.gioiHan}</strong> · Đã
                    nhận: <strong>{detail.taiGVHD.daNhan}</strong> · Đang chờ GVHD duyệt:{' '}
                    <strong>{detail.taiGVHD.dangChoDuyet}</strong> · Còn lại:{' '}
                    <strong>{detail.taiGVHD.conLai}</strong>
                  </div>
                </div>
              )}

              {/* Khu vực quyết định xét duyệt của Khoa */}
              {isPendingFaculty(selected.trangThai) && (
                <div className="space-y-3 border-t pt-4">
                  <h3 className="font-semibold text-slate-900">Quyết định xét duyệt của Khoa</h3>
                  <label className="block text-sm">
                    Lý do / Ghi chú xét duyệt (bắt buộc khi Yêu cầu chỉnh sửa hoặc Từ chối)
                    <textarea
                      className={field}
                      rows={3}
                      maxLength={2000}
                      value={reason}
                      onChange={e => setReason(e.target.value)}
                      placeholder="Nhập nhận xét, nội dung yêu cầu chỉnh sửa hoặc lý do từ chối..."
                    />
                  </label>
                  <div className="flex flex-wrap gap-2">
                    <button
                      type="button"
                      disabled={working}
                      className={primary}
                      onClick={() => void decide('Duyet')}
                    >
                      Phê duyệt & Khóa Nhóm/GVHD
                    </button>
                    <button
                      type="button"
                      disabled={working || !reason.trim()}
                      className={warning}
                      onClick={() => void decide('YeuCauSua')}
                    >
                      Yêu cầu chỉnh sửa
                    </button>
                    <button
                      type="button"
                      disabled={working || !reason.trim()}
                      className={danger}
                      onClick={() => void decide('TuChoi')}
                    >
                      Từ chối đề tài
                    </button>
                  </div>
                </div>
              )}

              {/* Lịch sử phiên bản đề tài */}
              <details className="border-t pt-3">
                <summary className="cursor-pointer text-sm font-semibold">
                  Lịch sử phiên bản đề tài ({detail.phienBan.length})
                </summary>
                <div className="mt-3 space-y-2">
                  {detail.phienBan.length === 0 ? (
                    <p className="text-sm text-pending">Chưa có bản ghi phiên bản.</p>
                  ) : (
                    detail.phienBan.map(v => (
                      <div
                        key={v.maPhienBan}
                        className="space-y-1 rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm"
                      >
                        <div className="flex flex-wrap justify-between gap-2 font-semibold text-slate-800">
                          <span>
                            Phiên bản v{v.soPhienBan}: {v.tenDeTai}
                          </span>
                          <span className="text-pending">
                            {v.tenNguoiSua} · {formatDate(v.ngaySua)}
                          </span>
                        </div>
                        {v.lyDoSua && <p className="text-slate-600">Lý do sửa: {v.lyDoSua}</p>}
                        {v.tyLeTrungLapCaoNhat != null && (
                          <p className="text-slate-600">
                            Tỷ lệ trùng lặp: <strong>{v.tyLeTrungLapCaoNhat}%</strong>
                          </p>
                        )}
                        {v.giaiTrinhTrungLap && (
                          <p className="text-slate-600">Giải trình SV: {v.giaiTrinhTrungLap}</p>
                        )}
                        {v.lyDoGVChapNhan && (
                          <p className="text-slate-600">Lý do GVHD chấp nhận: {v.lyDoGVChapNhan}</p>
                        )}
                      </div>
                    ))
                  )}
                </div>
              </details>

              {/* Nhật ký xét duyệt */}
              <details className="border-t pt-3">
                <summary className="cursor-pointer text-sm font-semibold">
                  Lịch sử xét duyệt ({detail.lichSuXetDuyet.length})
                </summary>
                <div className="mt-3">
                  <History items={detail.lichSuXetDuyet} />
                </div>
              </details>
            </>
          )}
        </section>
      </div>
    </div>
  )
}
