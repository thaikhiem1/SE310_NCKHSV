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
  ChoGVHDKiemTra: { label: 'Chờ GVHD kiểm tra đề cương', short: 'GVHD kiểm tra', hint: 'Nhóm đã nộp đề cương, đang chờ GVHD kiểm tra.', tone: 'warning' },
  DeCuongCanSua: { label: 'Đề cương cần chỉnh sửa', short: 'Cần sửa đề cương', hint: 'Đề cương bị trả về, nhóm chỉnh sửa và nộp lại.', tone: 'warning' },
  ChoPhanCongGVPB: { label: 'Chờ phân công phản biện', short: 'Chờ phân công', hint: 'GVHD đã xác nhận đề cương, chờ Khoa phân công giảng viên phản biện.', tone: 'warning' },
  ChoPhanBien: { label: 'Đang phản biện đề cương', short: 'Đang phản biện', hint: 'Giảng viên phản biện đang xem xét đề cương.', tone: 'warning' },
  ChoKhoaXacNhanDeCuong: { label: 'Chờ Khoa xác nhận đề cương', short: 'Khoa xác nhận', hint: 'Đã có kết quả phản biện, chờ Khoa xác nhận.', tone: 'warning' },
  ChoXacNhanThucHien: { label: 'Đề cương đạt, chờ xác nhận thực hiện', short: 'Chờ xác nhận', hint: 'Đề cương đạt, chờ chủ nhiệm và GVHD xác nhận thực hiện.', tone: 'success' },
  DangThucHien: { label: 'Đang thực hiện', short: 'Đang thực hiện', hint: 'Đề tài đang được thực hiện.', tone: 'success' },
  ChoGVHDDuyetBaoCaoCuoiKy: { label: 'Chờ GVHD duyệt báo cáo cuối kỳ', short: 'GVHD duyệt BC', hint: 'Nhóm đã nộp báo cáo cuối kỳ, chờ GVHD duyệt hoặc yêu cầu nộp lại.', tone: 'warning' },
  ChoChamBaoCaoCuoiKy: { label: 'Chờ chấm báo cáo cuối kỳ', short: 'Chờ chấm BC', hint: 'GVHD đã duyệt báo cáo cuối kỳ, chờ GVHD và GVPB chấm điểm, sau đó chờ Khoa duyệt cho bảo vệ.', tone: 'warning' },
  DuDieuKienBaoVe: { label: 'Đủ điều kiện bảo vệ', short: 'Đủ điều kiện bảo vệ', hint: 'Đã có đủ điểm GVHD và GVPB, Khoa đã duyệt cho bảo vệ, chờ xếp lịch và bảo vệ.', tone: 'info' },
  DaXepLichBaoVe: { label: 'Đã xếp lịch bảo vệ', short: 'Đã xếp lịch bảo vệ', hint: 'Khoa đã duyệt lịch bảo vệ chính thức. Chờ đến ngày bảo vệ trước Hội đồng.', tone: 'info' },
  DaBaoVe: { label: 'Đã bảo vệ, chờ công bố', short: 'Đã bảo vệ', hint: 'Hội đồng đã chốt điểm, chờ Khoa tổng hợp và công bố.', tone: 'warning' },
  DaCongBoKetQua: { label: 'Đã công bố kết quả', short: 'Đã công bố KQ', hint: 'Khoa đã công bố điểm tổng và xếp loại chính thức.', tone: 'success' },
  ChoChinhSuaSauBaoVe: { label: 'Chờ chỉnh sửa sau bảo vệ', short: 'Chờ chỉnh sửa sau bảo vệ', hint: 'Đạt có chỉnh sửa; nhóm nộp bản sửa để Hội đồng xác nhận.', tone: 'warning' },
  KhongDuDieuKienBaoVe: { label: 'Không đủ điều kiện bảo vệ', short: 'Không đủ điều kiện bảo vệ', hint: 'Khoa xác định đề tài không đủ điều kiện bảo vệ, đề tài kết thúc.', tone: 'danger' },
  ChoNopHoSoLuuTru: { label: 'Chờ nộp hồ sơ lưu trữ', short: 'Chờ hồ sơ', hint: 'Chủ nhiệm nộp hồ sơ và sản phẩm đầu ra.', tone: 'warning' },
  ChoNghiemThu: { label: 'Chờ nghiệm thu', short: 'Chờ nghiệm thu', hint: 'Khoa đã kiểm tra hồ sơ.', tone: 'warning' },
  NghiemThuDat: { label: 'Nghiệm thu đạt', short: 'Nghiệm thu đạt', hint: 'Chờ xác nhận hoàn tất.', tone: 'success' },
  KhongDatNghiemThu: { label: 'Không đạt nghiệm thu', short: 'Không đạt NT', hint: 'Đề tài kết thúc, không cấp chứng nhận.', tone: 'danger' },
  HoanTat: { label: 'Hoàn tất', short: 'Hoàn tất', hint: 'Đề tài đã bảo vệ, nghiệm thu và hoàn tất.', tone: 'success' },
  LuuTru: { label: 'Đã lưu trữ', short: 'Đã lưu trữ', hint: 'Hồ sơ đề tài đã được lưu trữ.', tone: 'neutral' },
  DeCuongKhongDat: { label: 'Đề cương không đạt', short: 'Không đạt', hint: 'Đề cương không đạt, đề tài kết thúc.', tone: 'danger' },
  BiTuChoi: { label: 'Bị từ chối', short: 'Từ chối', hint: 'Đề tài không được chấp nhận.', tone: 'danger' },
  Rut: { label: 'Đã rút', short: 'Đã rút', hint: 'Đề tài đã được rút sau khi Khoa chấp thuận.', tone: 'danger' },
  DaHuy: { label: 'Đã hủy', short: 'Đã hủy', hint: 'Đề tài đã bị hủy.', tone: 'danger' },
}

/** Từ khi Khoa duyệt đến khi đang thực hiện: nhóm và GVHD đã khóa, ngoại lệ được phép (khớp TrangThaiDeTai.LockedStatuses ở backend). */
export const LOCKED_STATUSES = [
  'ChoNopDeCuong', 'ChoGVHDKiemTra', 'DeCuongCanSua', 'ChoPhanCongGVPB', 'ChoPhanBien',
  'ChoKhoaXacNhanDeCuong', 'ChoXacNhanThucHien', 'DangThucHien', 'ChoGVHDDuyetBaoCaoCuoiKy', 'ChoChamBaoCaoCuoiKy', 'DuDieuKienBaoVe',
] as const
export const TERMINAL_STATUSES = ['BiTuChoi', 'DeCuongKhongDat', 'Rut', 'DaHuy', 'KhongDuDieuKienBaoVe', 'KhongDatNghiemThu', 'HoanTat', 'LuuTru'] as const

/** Từ khi đề tài đang thực hiện trở đi: có tài liệu dự án và báo cáo cuối kỳ để xem (khớp TrangThaiDeTai.ExecutionStartedStatuses). */
export const EXECUTION_STARTED_STATUSES = [
  'DangThucHien', 'ChoGVHDDuyetBaoCaoCuoiKy', 'ChoChamBaoCaoCuoiKy', 'DuDieuKienBaoVe', 'DaXepLichBaoVe',
  'DaBaoVe', 'DaCongBoKetQua', 'ChoChinhSuaSauBaoVe', 'KhongDuDieuKienBaoVe',
  'ChoNopHoSoLuuTru', 'ChoNghiemThu', 'NghiemThuDat', 'KhongDatNghiemThu', 'HoanTat', 'LuuTru',
] as const
export const hasStartedExecution = (status: string | null | undefined) =>
  (EXECUTION_STARTED_STATUSES as readonly string[]).includes(status ?? '')

export const isLockedStatus = (status: string | null | undefined) =>
  (LOCKED_STATUSES as readonly string[]).includes(status ?? '')
export const isTerminalStatus = (status: string | null | undefined) =>
  (TERMINAL_STATUSES as readonly string[]).includes(status ?? '')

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
  NopDeCuong: 'Nhóm nộp đề cương',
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
  { key: 'baoVe', label: 'Bảo vệ', detail: 'Báo cáo cuối kỳ và bảo vệ' },
  { key: 'nghiemThu', label: 'Nghiệm thu', detail: 'Khoa nghiệm thu kết quả' },
  { key: 'hoanTat', label: 'Hoàn tất', detail: 'Lưu trữ hồ sơ và công bố kết quả' },
] as const

/**
 * Vị trí hiện tại trên 8 giai đoạn. Các giai đoạn Bảo vệ, Nghiệm thu và Hoàn tất chưa có trạng thái trong hệ thống nên luôn hiện là sắp tới.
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
    case 'ChoGVHDKiemTra':
    case 'DeCuongCanSua':
    case 'ChoPhanCongGVPB':
    case 'ChoPhanBien':
    case 'ChoKhoaXacNhanDeCuong':
    case 'ChoXacNhanThucHien':
      current = 3
      break
    case 'DangThucHien':
      current = 4
      break
    case 'ChoGVHDDuyetBaoCaoCuoiKy':
    case 'ChoChamBaoCaoCuoiKy':
      // Giai đoạn Bảo vệ bắt đầu từ báo cáo cuối kỳ (xem STAGES).
      current = 5
      break
    case 'DuDieuKienBaoVe':
    case 'DaXepLichBaoVe':
    case 'DaBaoVe':
    case 'DaCongBoKetQua':
    case 'ChoChinhSuaSauBaoVe':
      // Khoa đã xác nhận đủ điều kiện, duyệt lịch hoặc đang trong giai đoạn chấm/công bố kết quả bảo vệ.
      current = 5
      break
    case 'ChoNopHoSoLuuTru':
    case 'ChoNghiemThu':
    case 'NghiemThuDat':
      current = 6
      break
    case 'KhongDatNghiemThu':
      failedAt = 6
      break
    case 'HoanTat':
    case 'LuuTru':
      // Đã bảo vệ, nghiệm thu và lưu trữ: mọi giai đoạn đã xong.
      current = STAGES.length
      break
    case 'DeCuongKhongDat':
      failedAt = 3
      break
    case 'BiTuChoi':
      failedAt = opts.passedSupervisor ? 2 : 1
      break
    case 'KhongDuDieuKienBaoVe':
      failedAt = 5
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
    case 'ChoGVHDKiemTra': return `Chờ ${supervisorName ? `GVHD ${supervisorName}` : 'giảng viên hướng dẫn'} kiểm tra đề cương.`
    case 'DeCuongCanSua': return 'Nhóm chỉnh sửa đề cương theo ý kiến nhận xét và nộp lại.'
    case 'ChoPhanCongGVPB': return 'Chờ Khoa phân công giảng viên phản biện.'
    case 'ChoPhanBien': return 'Chờ giảng viên phản biện nhận xét đề cương.'
    case 'ChoKhoaXacNhanDeCuong': return 'Chờ Khoa xác nhận kết quả đề cương.'
    case 'ChoXacNhanThucHien': return 'Chờ chủ nhiệm và GVHD lần lượt xác nhận thực hiện đề tài.'
    case 'DangThucHien': return 'Đề tài đang được thực hiện.'
    case 'ChoGVHDDuyetBaoCaoCuoiKy': return 'Đã nộp báo cáo cuối kỳ. Chờ GVHD duyệt hoặc yêu cầu nộp lại.'
    case 'ChoChamBaoCaoCuoiKy': return 'GVHD đã duyệt báo cáo cuối kỳ. Chờ GVHD và GVPB chấm điểm, rồi chờ Khoa duyệt cho bảo vệ.'
    case 'DuDieuKienBaoVe': return 'Đề tài đủ điều kiện bảo vệ. Chờ Khoa xếp lịch và Hội đồng chấm.'
    case 'DaXepLichBaoVe': return 'Đã có lịch bảo vệ chính thức. Chờ đến ngày bảo vệ để Hội đồng chấm.'
    case 'DaBaoVe': return 'Hội đồng đã chốt điểm. Chờ Khoa kiểm tra tổng hợp và công bố kết quả.'
    case 'DaCongBoKetQua': return 'Đã công bố kết quả. Sinh viên có thể xem bảng điểm hoặc gửi phúc khảo trong hạn.'
    case 'ChoChinhSuaSauBaoVe': return 'Nhóm nộp bản chỉnh sửa sau bảo vệ trong hạn để Chủ tịch/Thư ký Hội đồng xác nhận.'
    case 'KhongDuDieuKienBaoVe': return 'Đề tài không đủ điều kiện bảo vệ. Không còn bước tiếp theo.'
    case 'HoanTat': return 'Đề tài đã hoàn tất. Hồ sơ sẽ được lưu trữ.'
    case 'LuuTru': return 'Đề tài đã hoàn tất và được lưu trữ. Không còn bước tiếp theo.'
    case 'DeCuongKhongDat': return 'Đề cương không đạt, đề tài kết thúc. Nhóm trưởng chọn đề tài khác để tiếp tục.'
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

export type OutlineStep = { key: string; label: string; state: StageState }

const OUTLINE_STEPS = [
  { key: 'nop', label: 'Nộp đề cương' },
  { key: 'gvhd', label: 'GVHD kiểm tra' },
  { key: 'phanCong', label: 'Phân công GVPB' },
  { key: 'phanBien', label: 'Phản biện' },
  { key: 'khoa', label: 'Khoa xác nhận' },
  { key: 'thucHien', label: 'Xác nhận thực hiện' },
] as const

/**
 * Các bước nhỏ của giai đoạn Đề cương. Trả về rỗng nếu đề tài không ở giai đoạn này (kể cả đã sang Thực hiện).
 * Đề cương bị trả về (DeCuongCanSua) quay lại bước nộp; dùng nguồn trả về để biết bước kế tiếp.
 */
export function buildOutlineSteps(status: string, returnedBy?: 'GVHD' | 'GVPB' | null): OutlineStep[] {
  const index: Record<string, number> = {
    ChoNopDeCuong: 0,
    ChoGVHDKiemTra: 1,
    DeCuongCanSua: 0,
    ChoPhanCongGVPB: 2,
    ChoPhanBien: 3,
    ChoKhoaXacNhanDeCuong: 4,
    ChoXacNhanThucHien: 5,
  }
  // Đã sang giai đoạn Thực hiện thì đề cương đã xong: ẩn hàng bước, thanh giai đoạn phía trên đã đánh dấu Đề cương hoàn thành.
  if (['DangThucHien', 'ChoGVHDDuyetBaoCaoCuoiKy', 'ChoChamBaoCaoCuoiKy', 'DuDieuKienBaoVe', 'DaXepLichBaoVe', 'DaBaoVe', 'DaCongBoKetQua', 'ChoChinhSuaSauBaoVe'].includes(status)) return []
  if (status === 'DeCuongKhongDat') {
    return OUTLINE_STEPS.map((s, i) => ({ ...s, state: (i < 4 ? 'done' : i === 4 ? 'failed' : 'upcoming') as StageState }))
  }
  const current = index[status]
  if (current === undefined) return []
  // Đề cương bị GVPB trả về thì các bước trước phản biện đã xong; nhóm nộp lại rồi quay về phản biện.
  const reached = status === 'DeCuongCanSua' && returnedBy === 'GVPB' ? 3 : current
  return OUTLINE_STEPS.map((s, i) => ({
    ...s,
    state: (i < reached ? 'done' : i === current ? 'current' : 'upcoming') as StageState,
  }))
}
