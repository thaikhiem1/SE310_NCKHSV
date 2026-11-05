import type { RegistrationWizard } from '../types/registrations'
import { milestoneName } from './wizardDiff'

/**
 * Kiểm tra sơ bộ phía trình duyệt cho màn gửi yêu cầu. Bản thật vẫn do server kiểm tra lại
 */
export function preCheck(w: RegistrationWizard, startIso: string, endIso: string): string[] {
  const errors: string[] = []
  const start = new Date(startIso).getTime()
  const end = new Date(endIso).getTime()
  const r = w.quyTac
  const s = w.chamDiem

  if (r.soTVToiThieu === null || r.soTVToiDa === null || r.soTVToiThieu < 1 || r.soTVToiDa < r.soTVToiThieu)
    errors.push('Số thành viên phải thỏa 1 ≤ tối thiểu ≤ tối đa.')
  if (r.nguongTrungLapCanhBao === null || r.nguongTrungLapChan === null ||
      r.nguongTrungLapCanhBao < 0 || r.nguongTrungLapChan > 100 || r.nguongTrungLapCanhBao >= r.nguongTrungLapChan)
    errors.push('Ngưỡng trùng lặp phải thỏa 0 ≤ cảnh báo < chặn ≤ 100.')
  if (r.soDeTaiToiDaGVHD === null || r.soDeTaiToiDaGVHD < 1) errors.push('Giới hạn đề tài / GVHD phải ≥ 1.')
  if (r.soTVHoiDongToiThieu === null || r.soTVHoiDongToiThieu < 1) errors.push('Hội đồng phải có ít nhất 1 thành viên.')
  if (r.nguongChenhLechDiem === null || r.nguongChenhLechDiem < 0 || r.nguongChenhLechDiem > 10)
    errors.push('Ngưỡng chênh lệch điểm phải nằm trong 0–10.')

  const sources = [s.trongSoGVHD, s.trongSoGVPB, s.trongSoHoiDong]
  if (sources.some(v => v === null) || sources.reduce<number>((sum, v) => sum + (v ?? 0), 0) !== 100)
    errors.push('Tổng trọng số GVHD / GVPB / Hội đồng phải bằng 100%.')
  if (s.diemDat === null || s.diemDat < 0 || s.diemDat > 10) errors.push('Điểm đạt phải nằm trong 0–10.')
  if (s.rubric.some(x => x.trongSo === null) || s.rubric.reduce((sum, x) => sum + (x.trongSo ?? 0), 0) !== 100)
    errors.push('Tổng trọng số ba tiêu chí phải bằng 100%.')

  const grades = [...s.thangXepLoai].sort((a, b) => a.tu - b.tu)
  if (s.thangXepLoai.some(g => Number.isNaN(g.tu) || Number.isNaN(g.den)))
    errors.push('Thang xếp loại: nhập đủ điểm "Từ" và "Đến" cho mọi xếp loại.')
  else if (grades.length === 0 || grades[0].tu !== 0 || grades[grades.length - 1].den !== 10 ||
      grades.some((g, i) => g.tu >= g.den || (i > 0 && grades[i - 1].den !== g.tu)))
    errors.push('Thang xếp loại phải phủ liên tục từ 0 đến 10, không chồng lấn.')

  for (const m of w.mocThoiGian) {
    const name = milestoneName(m.loaiMoc)
    if (!m.hanChot) { errors.push(`${name}: cần nhập hạn chót.`); continue }
    const due = new Date(m.hanChot).getTime()
    if (due < start || due > end) errors.push(`${name}: hạn chót phải nằm trong thời gian của đợt.`)
    if (m.thoiGianBatDau && new Date(m.thoiGianBatDau).getTime() >= due)
      errors.push(`${name}: thời điểm mở phải trước hạn chót.`)
  }
  const due = (code: string) => {
    const m = w.mocThoiGian.find(x => x.loaiMoc === code)
    return m?.hanChot ? new Date(m.hanChot).getTime() : null
  }
  for (const [first, second] of [['PhucKhao', 'HoSoLuuTru'], ['HoSoLuuTru', 'NghiemThu']] as const) {
    const a = due(first)
    const b = due(second)
    if (a !== null && b !== null && a >= b) errors.push(`${milestoneName(second)} phải sau ${milestoneName(first)}.`)
  }
  if (w.module.batBaoCaoGiuaKy && !w.mocThoiGian.some(m => m.loaiMoc === 'BaoCaoGiuaKy'))
    errors.push('Đang bật báo cáo giữa kỳ nên cần có mốc Báo cáo giữa kỳ.')
  if (w.module.danhMucHoSoBatBuoc.length === 0) errors.push('Danh mục hồ sơ bắt buộc không được rỗng.')

  return errors
}
