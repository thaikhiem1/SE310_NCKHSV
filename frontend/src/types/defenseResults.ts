export type RubricCriterion = {
  maTieuChi: number
  thuTu: number
  tenTieuChi: string
  trongSo: number
  nguongDiemLiet: number | null
}

export type CouncilScoreDetail = {
  maTieuChi: number
  thuTu: number
  tenTieuChi: string
  trongSo: number
  nguongDiemLiet: number | null
  diem: number
  nhanXet: string | null
  vuotNguongLiet: boolean
}

export type MyCouncilScore = {
  maDiem: number
  diemSo: number
  diemLiet: boolean
  lyDoDiemLiet: string | null
  nhanXet: string | null
  thoiGianNhap: string
  thoiGianChot: string | null
  chiTiet: CouncilScoreDetail[]
}

export type CouncilMemberStatus = {
  maGiangVien: number
  maSo: string
  hoTen: string
  vaiTro: string
  daCham: boolean
  thoiGianNhap: string | null
  diemSo: number | null
  diemLiet: boolean | null
  lyDoDiemLiet: string | null
  nhanXet: string | null
  chiTiet: CouncilScoreDetail[] | null
}

export type CouncilValidation = {
  coTheChot: boolean
  chuTichDaCham: boolean
  thuKyDaCham: boolean
  soThanhVienDaCham: number
  soThanhVienToiThieu: number
  diemThapNhat: number | null
  diemCaoNhat: number | null
  doLechDiem: number | null
  nguongChenhLechDiem: number
  canhBaoChenhLech: boolean
  coDiemLiet: boolean
  thanhVienChuaCham: string[]
  lyDoChan: string[]
}

export type DefenseDocument = {
  maTaiLieu: number
  loaiTaiLieu: string
  kieuNguon: string
  phienBan: number
  trangThai: string
  ghiChu: string | null
  snapshot: string | null
  nguoiNop: string
  ngayNop: string
}

export type DefenseSessionItem = {
  maLich: number
  maHoiDong: number
  tenHoiDong: string
  maDot: number
  tenDot: string
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  lanBaoVe: number
  phongBaoVe: string
  thoiGianBatDau: string
  thoiGianKetThuc: string
  trangThaiLich: string
  vaiTroCuaToi: string
  daDenGioCham: boolean
  coTheNhapDiem: boolean
  daChotDiem: boolean
  ngayChotDiem: string | null
  ketLuan: string | null
  noiDungCanChinhSua: string | null
  hanChinhSua: string | null
  ngayXacNhanChinhSua: string | null
  nguoiXacNhanChinhSua: string | null
  toiDaCham: boolean
  diemCuaToi: number | null
  soThanhVienDaCham: number
  tongThanhVienHoiDong: number
  soThanhVienToiThieu: number
  coDiemGVHD: boolean
  coDiemGVPB: boolean
  thanhVienNhom: string[]
  tenGVHD: string | null
}

export type DefenseSessionDetail = {
  phien: DefenseSessionItem
  rubric: RubricCriterion[]
  diemCuaToi: MyCouncilScore | null
  thanhVienHoiDong: CouncilMemberStatus[]
  kiemTraChot: CouncilValidation
  diemGVHD: number | null
  diemGVPB: number | null
  diemHoiDongDuKien: number | null
  trongSoGVHD: number
  trongSoGVPB: number
  trongSoHoiDong: number
  diemDat: number
  bienBanBaoVe: DefenseDocument[]
  banChinhSua: DefenseDocument[]
}

export type ScoreSummaryRow = {
  maTongHop: number | null
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  maDot: number
  tenDot: string
  lanBaoVe: number
  maLich: number | null
  tenHoiDong: string | null
  ngayChotDiem: string | null
  diemGVHD: number | null
  diemGVPB: number | null
  diemHoiDong: number | null
  diemTong: number | null
  xepLoai: string | null
  ketLuanHD: string | null
  ketQuaCuoi: string | null
  trangThaiTongHop: string
  ngayTinh: string | null
  ngayCongBo: string | null
  nguoiCongBo: string | null
  nguonThieu: string[]
  thanhVienNhom: string[]
  tenGVHD: string | null
  coTheCongBo: boolean
  coTheBaoVeLai: boolean
  dangCoPhucKhao: boolean
  soLanBaoVeLaiToiDa: number
}

export type RoundScoreboard = {
  maDot: number
  tenDot: string
  trongSoGVHD: number
  trongSoGVPB: number
  trongSoHoiDong: number
  diemDat: number
  soLanBaoVeLaiToiDa: number
  hanPhucKhao: string | null
  danhSach: ScoreSummaryRow[]
}

export type ScoreSourceItem = {
  maDiem: number
  loaiDiem: string
  tenNguoiCham: string
  vaiTroHoiDong: string | null
  diemSo: number
  diemLiet: boolean
  lyDoDiemLiet: string | null
  nhanXet: string | null
  thoiGianChot: string | null
  chiTiet: CouncilScoreDetail[]
}

export type DefenseAttemptHistory = {
  lanBaoVe: number
  maLich: number | null
  tenHoiDong: string | null
  phongBaoVe: string | null
  thoiGianBatDau: string | null
  ngayChotDiem: string | null
  ketLuanHD: string | null
  noiDungCanChinhSua: string | null
  hanChinhSua: string | null
  ngayXacNhanChinhSua: string | null
  maTongHop: number | null
  diemGVHD: number | null
  diemGVPB: number | null
  diemHoiDong: number | null
  diemTong: number | null
  xepLoai: string | null
  ketQuaCuoi: string | null
  trangThaiTongHop: string
  ngayCongBo: string | null
}

export type TopicResultDetail = {
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  maDot: number
  tenDot: string
  daCongBo: boolean
  ngayCongBo: string | null
  trongSoGVHD: number
  trongSoGVPB: number
  trongSoHoiDong: number
  diemDat: number
  hanPhucKhao: string | null
  coTheGuiPhucKhao: boolean
  canChinhSuaSauBaoVe: boolean
  daXacNhanChinhSua: boolean
  hanChinhSua: string | null
  noiDungCanChinhSua: string | null
  maLichHienTai: number | null
  ketQuaHienTai: DefenseAttemptHistory | null
  lichSuBaoVe: DefenseAttemptHistory[]
  nguonDiem: ScoreSourceItem[]
  bienBanBaoVe: DefenseDocument[]
  banChinhSua: DefenseDocument[]
}

export type PostDefenseEditItem = {
  maLich: number
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  lanBaoVe: number
  tenHoiDong: string
  ketLuan: string | null
  noiDungCanChinhSua: string | null
  hanChinhSua: string | null
  quaHan: boolean
  soNgayConLai: number | null
  ngayXacNhanChinhSua: string | null
  nguoiXacNhanChinhSua: string | null
  coTheNop: boolean
  bienBanBaoVe: DefenseDocument[]
  banChinhSua: DefenseDocument[]
}

export type AppealReviewerOption = {
  maNguoiDung: number
  maSo: string
  hoTen: string
  vaiTroLienQuan: string
}

export type AppealAuditItem = {
  maNhatKy: number
  hanhDong: string
  nguoiThucHien: string | null
  giaTriCu: string | null
  giaTriMoi: string | null
  lyDo: string | null
  thoiGian: string
}

export type AppealItem = {
  maPhucKhao: number
  maDeTai: number
  tenDeTai: string
  maDot: number
  tenDot: string
  maDiem: number | null
  loaiDiemPhucKhao: string | null
  maTongHop: number | null
  maNguoiGui: number
  tenNguoiGui: string
  maSoNguoiGui: string
  lyDo: string
  minhChung: string | null
  minhChungLaTep: boolean
  trangThai: string
  maNguoiDuocChuyen: number | null
  tenNguoiDuocChuyen: string | null
  phanHoi: string | null
  ketQua: string | null
  maNguoiXuLy: number | null
  tenNguoiXuLy: string | null
  ngayGui: string
  ngayXuLy: string | null
  diemCu: number
  diemMoi: number | null
}

export type AppealDetail = {
  phucKhao: AppealItem
  giangVienLienQuan: AppealReviewerOption[]
  lichSuXuLy: AppealAuditItem[]
  bangDiemHienTai: DefenseAttemptHistory | null
}

export type SubmitCouncilScorePayload = {
  chiTiet: { maTieuChi: number; diem: number; nhanXet?: string | null }[]
  nhanXet: string
  xacNhanDiemLiet: boolean
  lyDoDiemLiet?: string | null
}

export type FinalizeCouncilScorePayload = {
  ketLuan: 'Dat' | 'DatCoChinhSua' | 'KhongDat'
  noiDungCanChinhSua?: string | null
  hanChinhSua?: string | null
  xacNhanChenhLech: boolean
  ghiChuChot?: string | null
}
