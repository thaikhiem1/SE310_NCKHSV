export type CostCategory = 'VatTuThietBi' | 'DuLieuCloud' | 'InAnKhaoSat' | 'CongBoKhoaHoc' | 'Khac'
export type BudgetTxType = 'TamUng' | 'ThanhToan' | 'HoanUng'

export interface RoundBudgetConfig {
  maDot: number
  tenDot: string
  hanMucToiDaMoiDeTai: number
  tyLeTamUngToiDa: number
  batBuocQuyetToanTruocNghiemThu: boolean
  choPhepBoSungDuToan: boolean
  ghiChu: string | null
  ngayCapNhat: string | null
}

export interface UpsertRoundBudgetConfigPayload {
  hanMucToiDaMoiDeTai: number
  tyLeTamUngToiDa: number
  batBuocQuyetToanTruocNghiemThu: boolean
  choPhepBoSungDuToan: boolean
  ghiChu: string | null
}

export interface BudgetItem {
  maHangMuc: number
  loaiChiPhi: CostCategory
  tenKhoanMuc: string
  soTienDuKien: number
  ghiChu: string | null
}

export interface BudgetEstimate {
  maDuToan: number
  maDeTai: number
  phienBan: number
  tongDuToan: number
  hanMucDuocCap: number | null
  trangThai: string
  lyDo: string | null
  tenNguoiTao: string
  ngayXacNhanGVHD: string | null
  ngayDuyetKhoa: string | null
  ngayTao: string
  hangMucs: BudgetItem[]
}

export interface BudgetExpense {
  maKhoanChi: number
  maDeTai: number
  maDuToan: number
  maHangMuc: number | null
  tenHangMuc: string | null
  loaiGiaoDich: BudgetTxType
  soTienDeNghi: number
  soTienDuyet: number | null
  noiDung: string
  maTaiLieuChungTu: number | null
  tenChungTu: string | null
  trangThai: string
  maThamChieuGiaiNgan: string | null
  lyDoTuChoi: string | null
  tenNguoiDeNghi: string
  ngayXacNhanGVHD: string | null
  ngayDuyetKhoa: string | null
  ngayGiaiNgan: string | null
  ngayTao: string
}

export interface BudgetLedgerSummary {
  hanMucDuocCap: number
  tongTamUngDaGiaiNgan: number
  tongThanhToanDaGiaiNgan: number
  tongHoanUngDaGiaiNgan: number
  tongDangChoDuyet: number
  tongDaChiThucTe: number
  conLaiKhaDung: number
  tamUngChuaQuyetToan: number
  tamUngDangCho: number
  hoanUngDangCho?: number
}

export interface TopicBudgetDetail {
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  maDot: number
  tenDot: string
  coTheChinhSua: boolean
  cauHinhDot: RoundBudgetConfig
  soCai: BudgetLedgerSummary
  duToanHienTai: BudgetEstimate | null
  lichSuDuToan: BudgetEstimate[]
  khoanChis: BudgetExpense[]
  lyDoChanQuyetToan: string[]
}

export interface TopicBudgetListItem {
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  tenGVHD: string | null
  tongDuToan: number | null
  hanMucDuocCap: number | null
  tongDaChiThucTe: number
  tongDangChoDuyet: number
  conLaiKhaDung: number
  tamUngChuaQuyetToan: number
  trangThaiDuToan: string | null
  soKhoanChoDuyet: number
}

export interface SaveEstimatePayload {
  guiDuyetNgay: boolean
  lyDo: string | null
  hangMucs: Array<{
    loaiChiPhi: CostCategory
    tenKhoanMuc: string
    soTienDuKien: number
    ghiChu: string | null
  }>
}

export interface BudgetDecisionPayload {
  chapNhan: boolean
  hanMucDuocCap?: number | null
  soTienDuyet?: number | null
  lyDo?: string | null
}

export interface CreateExpensePayload {
  maHangMuc: number | null
  loaiGiaoDich: BudgetTxType
  soTienDeNghi: number
  noiDung: string
  linkChungTu: string | null
}

export interface DisburseExpensePayload {
  maThamChieuGiaiNgan: string
  ghiChu: string | null
}
