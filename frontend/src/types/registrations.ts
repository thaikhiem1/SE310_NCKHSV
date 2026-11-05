// Registration-specific frontend API contracts.
export interface Registration {
  maDot: number
  tenDot: string
  ngayBatDau: string
  ngayKetThuc: string
  trangThai: 'Nhap' | 'DaKichHoat' | 'KetThuc'
  daKhoaCauHinh: boolean
  maNguoiTao: number
  nguoiTao: string
  ngayTao: string
  ngayKichHoat: string | null
  thuTuKichHoat: number | null
}
export interface Milestone {
  loaiMoc: string
  thoiGianBatDau: string | null
  hanChot: string | null
  batBuoc: boolean
}
export interface Rules {
  soTVToiThieu: number | null
  soTVToiDa: number | null
  dieuKienTinChi: number | null
  soDeTaiToiDaGVHD: number | null
  nguongTrungLapCanhBao: number | null
  nguongTrungLapChan: number | null
  soLanNopLaiBaoCao: number | null
  soVongSuaDeCuong: number | null
  soTVHoiDongToiThieu: number | null
  nguongChenhLechDiem: number | null
  soLanBaoVeLaiToiDa: number | null
  soLanGiaHanHoSo: number | null
  soDotCamDangKy: number | null
}
export interface Rubric {
  thuTu: number
  trongSo: number | null
  nguongDiemLiet: number | null
}
export interface GradeBand { ten: string; tu: number; den: number }
export interface Scoring {
  trongSoGVHD: number | null
  trongSoGVPB: number | null
  trongSoHoiDong: number | null
  diemDat: number | null
  rubric: Rubric[]
  thangXepLoai: GradeBand[]
}
export interface Modules { batBaoCaoGiuaKy: boolean | null; danhMucHoSoBatBuoc: string[] }
export interface RegistrationWizard {
  mocThoiGian: Milestone[]
  quyTac: Rules
  chamDiem: Scoring
  module: Modules
}
export interface RegistrationWizardView {
  duLieu: RegistrationWizard | null
  daKhoaCauHinh: boolean
  trangThai: string
}
export interface ValidationResult { hopLe: boolean; loi: Record<string, string[]> }
export const MILESTONES = [
  ['DangKyDeTai', 'Đăng ký đề tài'], ['NopDeCuong', 'Nộp đề cương'],
  ['PhanBienDeCuong', 'Phản biện đề cương'], ['XacNhanThucHien', 'Xác nhận thực hiện'],
  ['BaoCaoGiuaKy', 'Báo cáo giữa kỳ'], ['BaoCaoCuoiKy', 'Báo cáo cuối kỳ'],
  ['ChamGVHD', 'Chấm GVHD'], ['ChamGVPB', 'Chấm GVPB'], ['BaoVe', 'Bảo vệ'],
  ['SuaSauBaoVe', 'Sửa sau bảo vệ'], ['PhucKhao', 'Phúc khảo'],
  ['HoSoLuuTru', 'Hồ sơ lưu trữ'], ['NghiemThu', 'Nghiệm thu'],
] as const
export const RUBRIC_NAMES = ['Báo cáo', 'Source code', 'Thuyết trình'] as const
export const emptyWizard = (): RegistrationWizard => ({
  mocThoiGian: MILESTONES.filter(([code]) => code !== 'BaoCaoGiuaKy').map(([loaiMoc]) => ({
    loaiMoc, thoiGianBatDau: null, hanChot: null, batBuoc: true,
  })),
  quyTac: {
    soTVToiThieu: null, soTVToiDa: null, dieuKienTinChi: null,
    soDeTaiToiDaGVHD: null, nguongTrungLapCanhBao: null, nguongTrungLapChan: null,
    soLanNopLaiBaoCao: 0, soVongSuaDeCuong: 0, soTVHoiDongToiThieu: null,
    nguongChenhLechDiem: null, soLanBaoVeLaiToiDa: 0, soLanGiaHanHoSo: 1, soDotCamDangKy: 1,
  },
  chamDiem: {
    trongSoGVHD: null, trongSoGVPB: null, trongSoHoiDong: null, diemDat: null,
    rubric: [1, 2, 3].map(thuTu => ({ thuTu, trongSo: null, nguongDiemLiet: null })),
    thangXepLoai: [
      { ten: 'Không đạt', tu: 0, den: 5 }, { ten: 'Đạt', tu: 5, den: 6.5 },
      { ten: 'Khá', tu: 6.5, den: 8 }, { ten: 'Giỏi', tu: 8, den: 9 },
      { ten: 'Xuất sắc', tu: 9, den: 10 },
    ],
  },
  module: { batBaoCaoGiuaKy: false, danhMucHoSoBatBuoc: [] },
})
