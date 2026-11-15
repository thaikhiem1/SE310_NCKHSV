// Nhãn hiển thị cho người dùng. Giá trị trong DB (mã viết tắt) không bao giờ hiện trực tiếp lên giao diện.

export type Tone = 'neutral' | 'info' | 'warning' | 'success' | 'danger'

type StatusInfo = { label: string; short: string; hint: string; tone: Tone }

const STATUS: Record<string, StatusInfo> = {
  NhapDeXuat: { label: 'Bản nháp', short: 'Bản nháp', hint: 'Nhóm đang soạn đề xuất, chưa gửi giảng viên.', tone: 'neutral' },
  GVDang: { label: 'Đang mở đăng ký', short: 'Đang mở', hint: 'Giảng viên đã đăng, chưa có nhóm đăng ký.', tone: 'info' },
  ChoGVHD: { label: 'Chờ GVHD xác nhận', short: 'Chờ GVHD', hint: 'Đang chờ giảng viên hướng dẫn xác nhận.', tone: 'warning' },
  ChoKhoa: { label: 'Chờ Khoa duyệt', short: 'Chờ Khoa', hint: 'GVHD đã đồng ý, đang chờ Khoa phê duyệt.', tone: 'warning' },
  CanSuaDeXuat: { label: 'Cần chỉnh sửa', short: 'Cần sửa', hint: 'Khoa yêu cầu chỉnh sửa đề xuất rồi nộp lại.', tone: 'warning' },
  ChoNopDeCuong: { label: 'Đã duyệt, chờ nộp đề cương', short: 'Chờ đề cương', hint: 'Khoa đã duyệt, nhóm và GVHD đã khóa. Bước tiếp theo là nộp đề cương.', tone: 'success' },
  BiTuChoi: { label: 'Bị từ chối', short: 'Từ chối', hint: 'Đề tài không được chấp nhận.', tone: 'danger' },
  Rut: { label: 'Đã rút', short: 'Đã rút', hint: 'Đề tài đã được rút sau khi Khoa chấp thuận.', tone: 'danger' },
  DaHuy: { label: 'Đã hủy', short: 'Đã hủy', hint: 'Đề tài đã bị hủy.', tone: 'danger' },
}

export const statusInfo = (status: string | null | undefined): StatusInfo =>
  STATUS[status ?? ''] ?? { label: status ?? '—', short: status ?? '—', hint: '', tone: 'neutral' }

export const topicStatusLabel = (status: string | null | undefined) => statusInfo(status).label

/** Nhãn ngắn cho ô trong bảng, đầy đủ hơn nằm ở chú thích khi rê chuột và ở trang chi tiết. */
export const topicStatusShort = (status: string | null | undefined) => statusInfo(status).short

export const TONE_CLASS: Record<Tone, string> = {
  neutral: 'border-slate-200 bg-slate-100 text-slate-700',
  info: 'border-sky-200 bg-sky-50 text-sky-800',
  warning: 'border-amber-200 bg-amber-50 text-amber-800',
  success: 'border-emerald-200 bg-emerald-50 text-emerald-800',
  danger: 'border-rose-200 bg-rose-50 text-rose-700',
}

const SOURCE: Record<string, string> = {
  GV_DeXuat: 'Giảng viên đăng',
  SV_DeXuat: 'Sinh viên đề xuất',
}
export const sourceLabel = (source: string | null | undefined) => SOURCE[source ?? ''] ?? source ?? '—'

const MEMBER_STATUS: Record<string, string> = {
  DaVao: 'Đã tham gia',
  ChoXacNhan: 'Chờ xác nhận',
  TuChoi: 'Đã từ chối',
  DaRoi: 'Đã rời nhóm',
  DaHuy: 'Đã hủy lời mời',
}
export const memberStatusLabel = (status: string | null | undefined) => MEMBER_STATUS[status ?? ''] ?? status ?? '—'

const REQUEST_STATUS: Record<string, { label: string; tone: Tone }> = {
  ChoDuyet: { label: 'Chờ duyệt', tone: 'warning' },
  DaDuyet: { label: 'Đã phê duyệt', tone: 'success' },
  TuChoi: { label: 'Đã từ chối', tone: 'danger' },
  DaHuy: { label: 'Đã hủy', tone: 'neutral' },
}
export const requestStatusInfo = (status: string | null | undefined) =>
  REQUEST_STATUS[status ?? ''] ?? { label: status ?? '—', tone: 'neutral' as Tone }

/** Tên hành động trong nhật ký của đề tài, viết cho người đọc. */
const ACTION: Record<string, string> = {
  TaoDeXuat: 'Nhóm tạo đề xuất',
  SuaDeXuat: 'Nhóm sửa đề xuất',
  GuiGVHDDuyet: 'Nhóm nộp đề xuất cho GVHD',
  DangKyDeTaiGV: 'Nhóm đăng ký đề tài của giảng viên',
  HuyDangKyDeTai: 'Nhóm hủy đăng ký đề tài',
  GVHDChapNhan: 'GVHD chấp nhận hướng dẫn',
  GVHDTuChoi: 'GVHD từ chối',
  NopLaiKhoaDuyet: 'Nộp lại cho Khoa duyệt',
  KhoaDuyetDeTai: 'Khoa duyệt đề tài',
  KhoaDuyetHangLoat: 'Khoa duyệt hàng loạt',
  KhoaYeuCauSua: 'Khoa yêu cầu chỉnh sửa',
  KhoaTuChoiDeTai: 'Khoa từ chối đề tài',
  TaoNhom: 'Tạo nhóm',
  MoiThanhVien: 'Mời thành viên',
  NhanLoiMoi: 'Thành viên chấp nhận lời mời',
  TuChoiLoiMoi: 'Thành viên từ chối lời mời',
  HuyLoiMoi: 'Hủy lời mời',
  YeuCauDoiNhom: 'Yêu cầu đổi thành viên nhóm',
  XoaNhom: 'Xóa nhóm',
  Add: 'Tạo mới',
  Update: 'Cập nhật',
  Cancel: 'Hủy',
  // Mã hành động chung của nhật ký hệ thống
  ADD: 'Tạo mới',
  UPDATE: 'Cập nhật thông tin',
  CANCEL: 'Hủy',
  DELETE: 'Xóa',
  APPROVE: 'Phê duyệt',
  REJECT: 'Từ chối',
  LOCK: 'Khóa',
  UNLOCK: 'Mở khóa',
  AUTO_LOCK: 'Tự động khóa',
}
export const actionLabel = (action: string | null | undefined) => ACTION[action ?? ''] ?? action ?? '—'

/** Mã đề tài dạng DT-001. */
export const topicCode = (id: number) => `DT-${String(id).padStart(3, '0')}`

// ---- Tiến trình tổng quan ----
export type StageState = 'done' | 'current' | 'upcoming' | 'failed'
export type Stage = { key: string; label: string; detail: string; state: StageState }

const STAGES = [
  { key: 'deXuat', label: 'Đề xuất', detail: 'Soạn và gửi đề xuất' },
  { key: 'gvhd', label: 'GVHD xác nhận', detail: 'Giảng viên hướng dẫn đồng ý' },
  { key: 'khoa', label: 'Khoa duyệt', detail: 'Khoa phê duyệt, khóa nhóm và GVHD' },
  { key: 'deCuong', label: 'Đề cương', detail: 'Nộp và phản biện đề cương' },
  { key: 'thucHien', label: 'Thực hiện', detail: 'Làm đề tài, báo cáo tiến độ' },
  { key: 'nghiemThu', label: 'Nghiệm thu', detail: 'Báo cáo cuối kỳ và bảo vệ' },
] as const

/**
 * Vị trí hiện tại trên 6 giai đoạn. Ba giai đoạn cuối chưa có trạng thái trong hệ thống nên luôn hiện là sắp tới.
 * Trạng thái kết thúc (từ chối, rút, hủy) đánh dấu giai đoạn mà đề tài dừng lại.
 */
export function buildStages(status: string, opts: { passedSupervisor: boolean; locked: boolean }): Stage[] {
  let current = 0
  let failedAt: number | null = null
  switch (status) {
    case 'NhapDeXuat':
    case 'GVDang':
      current = 0
      break
    case 'ChoGVHD':
      current = 1
      break
    case 'ChoKhoa':
    case 'CanSuaDeXuat':
      current = 2
      break
    case 'ChoNopDeCuong':
      current = 3
      break
    case 'BiTuChoi':
      failedAt = opts.passedSupervisor ? 2 : 1
      break
    case 'Rut':
    case 'DaHuy':
      failedAt = opts.locked || opts.passedSupervisor ? 3 : 0
      break
    default:
      current = 0
  }
  return STAGES.map((stage, index) => {
    let state: StageState
    if (failedAt !== null) state = index < failedAt ? 'done' : index === failedAt ? 'failed' : 'upcoming'
    else state = index < current ? 'done' : index === current ? 'current' : 'upcoming'
    return { ...stage, state }
  })
}

/** Câu mô tả ai đang cần làm gì tiếp theo. */
export function nextAction(status: string, supervisorName?: string): string {
  switch (status) {
    case 'NhapDeXuat': return 'Nhóm trưởng hoàn thiện đề xuất, chọn giảng viên hướng dẫn (nếu bị từ chối, chọn giảng viên khác) rồi nộp.'
    case 'GVDang': return 'Chờ nhóm sinh viên đăng ký đề tài này.'
    case 'ChoGVHD': return `Chờ ${supervisorName ? `GVHD ${supervisorName}` : 'giảng viên hướng dẫn'} xác nhận.`
    case 'ChoKhoa': return 'Chờ Khoa xem xét và phê duyệt.'
    case 'CanSuaDeXuat': return 'Nhóm chỉnh sửa theo yêu cầu của Khoa và nộp lại.'
    case 'ChoNopDeCuong': return 'Nhóm nộp đề cương để GVHD kiểm tra và chuyển phản biện.'
    case 'BiTuChoi': return 'Đề tài không được chấp nhận. Nhóm trưởng chọn đề tài khác để tiếp tục.'
    case 'Rut': return 'Đề tài đã được rút. Không còn bước tiếp theo.'
    case 'DaHuy': return 'Đề tài đã bị hủy. Không còn bước tiếp theo.'
    default: return ''
  }
}

/**
 * Chuyển một dòng nhật ký thành câu cho người đọc.
 * Nhật ký lưu "MãHànhĐộng" hoặc "MãHànhĐộng: lý do"; một số dòng đã là câu hoàn chỉnh thì giữ nguyên.
 */
export function describeHistory(item: { hanhDong: string; lyDo: string | null }): { title: string; reason: string | null } {
  const raw = (item.lyDo ?? '').trim()
  const coded = /^([A-Za-z][A-Za-z0-9_]*):?\s*([\s\S]*)$/.exec(raw)
  if (coded && ACTION[coded[1]]) {
    const reason = coded[2].trim()
    return { title: ACTION[coded[1]], reason: reason || null }
  }
  if (raw && !/^[A-Za-z0-9_]+$/.test(raw)) return { title: raw, reason: null }
  return { title: actionLabel(item.hanhDong), reason: null }
}
