import {
  MILESTONES, RUBRIC_NAMES,
  type GradeBand, type Milestone, type RegistrationWizard, type Rules,
} from '../types/registrations'
import type { ChangeGroup, ChangeItem } from '../types/configChangeRequest'

export const RULE_LABELS: Record<keyof Rules, string> = {
  soTVToiThieu: 'Số thành viên tối thiểu',
  soTVToiDa: 'Số thành viên tối đa',
  dieuKienTinChi: 'Tín chỉ tối thiểu',
  soDeTaiToiDaGVHD: 'Số đề tài tối đa / GVHD',
  nguongTrungLapCanhBao: 'Ngưỡng cảnh báo trùng lặp (%)',
  nguongTrungLapChan: 'Ngưỡng chặn trùng lặp (%)',
  soLanNopLaiBaoCao: 'Số lần nộp lại báo cáo',
  soVongSuaDeCuong: 'Số vòng sửa đề cương',
  soTVHoiDongToiThieu: 'Thành viên hội đồng tối thiểu',
  nguongChenhLechDiem: 'Ngưỡng chênh lệch điểm (0–10)',
  soLanBaoVeLaiToiDa: 'Số lần bảo vệ lại tối đa',
  soLanGiaHanHoSo: 'Số lần gia hạn hồ sơ',
  soDotCamDangKy: 'Số đợt bị cấm đăng ký',
}

export const WEIGHT_LABELS = {
  trongSoGVHD: 'Trọng số GVHD (%)',
  trongSoGVPB: 'Trọng số GVPB (%)',
  trongSoHoiDong: 'Trọng số Hội đồng (%)',
  diemDat: 'Điểm đạt (0–10)',
} as const

const DASH = '—'

const dateFormat = new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh', day: '2-digit', month: '2-digit', year: 'numeric',
  hour: '2-digit', minute: '2-digit', hour12: false,
})

/** ISO 8601 -> dd/MM/yyyy HH:mm (giờ Việt Nam). */
export const fmtDate = (iso: string | null): string => {
  if (!iso) return DASH
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  const parts = dateFormat.formatToParts(date)
  const part = (type: Intl.DateTimeFormatPartTypes) => parts.find(p => p.type === type)?.value ?? ''
  return `${part('day')}/${part('month')}/${part('year')} ${part('hour')}:${part('minute')}`
}
const fmtNum = (value: number | null): string => (value === null || value === undefined ? DASH : String(value))
const fmtBool = (value: boolean | null): string => (value === null ? DASH : value ? 'Bật' : 'Tắt')
const fmtBatBuoc = (value: boolean): string => (value ? 'Bắt buộc' : 'Không bắt buộc')
const gradeNum = (value: number): string => (Number.isNaN(value) ? '…' : String(value))
const fmtGrades = (grades: GradeBand[]): string =>
  grades.map(g => `${g.ten} ${gradeNum(g.tu)}–${gradeNum(g.den)}`).join(' · ')

export const milestoneName = (code: string): string =>
  MILESTONES.find(([c]) => c === code)?.[1] ?? code

/** So sánh hai cấu hình wizard, trả về các dòng thay đổi để hiển thị cho Admin và Khoa. */
export function diffWizard(before: RegistrationWizard, after: RegistrationWizard): ChangeItem[] {
  const out: ChangeItem[] = []
  const push = (nhom: ChangeGroup, truong: string, nhan: string, x: string, y: string) => {
    if (x !== y) out.push({ nhom, truong, nhan, giaTriHienTai: x, giaTriDeXuat: y })
  }

  for (const [code, name] of MILESTONES) {
    const x: Milestone | undefined = before.mocThoiGian.find(m => m.loaiMoc === code)
    const y: Milestone | undefined = after.mocThoiGian.find(m => m.loaiMoc === code)
    if (!x && !y) continue
    const show = (m: Milestone | undefined, f: (m: Milestone) => string) => (m ? f(m) : 'Chưa có mốc')
    push('mocThoiGian', `${code}.thoiGianBatDau`, `${name} · thời điểm mở`,
      show(x, m => fmtDate(m.thoiGianBatDau)), show(y, m => fmtDate(m.thoiGianBatDau)))
    push('mocThoiGian', `${code}.hanChot`, `${name} · hạn chót`,
      show(x, m => fmtDate(m.hanChot)), show(y, m => fmtDate(m.hanChot)))
    push('mocThoiGian', `${code}.batBuoc`, `${name} · tính bắt buộc`,
      show(x, m => fmtBatBuoc(m.batBuoc)), show(y, m => fmtBatBuoc(m.batBuoc)))
  }

  for (const key of Object.keys(RULE_LABELS) as (keyof Rules)[])
    push('quyTac', key, RULE_LABELS[key], fmtNum(before.quyTac[key]), fmtNum(after.quyTac[key]))

  for (const key of Object.keys(WEIGHT_LABELS) as (keyof typeof WEIGHT_LABELS)[])
    push('chamDiem', key, WEIGHT_LABELS[key], fmtNum(before.chamDiem[key]), fmtNum(after.chamDiem[key]))
  for (const x of before.chamDiem.rubric) {
    const y = after.chamDiem.rubric.find(r => r.thuTu === x.thuTu)
    if (!y) continue
    const name = RUBRIC_NAMES[x.thuTu - 1]
    push('chamDiem', `rubric.${x.thuTu}.trongSo`, `Tiêu chí «${name}» · trọng số (%)`, fmtNum(x.trongSo), fmtNum(y.trongSo))
    push('chamDiem', `rubric.${x.thuTu}.nguongDiemLiet`, `Tiêu chí «${name}» · điểm liệt`, fmtNum(x.nguongDiemLiet), fmtNum(y.nguongDiemLiet))
  }
  push('chamDiem', 'thangXepLoai', 'Thang xếp loại', fmtGrades(before.chamDiem.thangXepLoai), fmtGrades(after.chamDiem.thangXepLoai))

  push('module', 'batBaoCaoGiuaKy', 'Báo cáo giữa kỳ', fmtBool(before.module.batBaoCaoGiuaKy), fmtBool(after.module.batBaoCaoGiuaKy))
  push('module', 'danhMucHoSoBatBuoc', 'Danh mục hồ sơ bắt buộc',
    before.module.danhMucHoSoBatBuoc.join(', ') || DASH, after.module.danhMucHoSoBatBuoc.join(', ') || DASH)

  return out
}
