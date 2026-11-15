export type MucTrungLap = 'KhongTrung' | 'CanhBao' | 'Chan'

/** Một đề tài đang chạy song song bị coi là trùng. Các tỷ lệ theo thang 0–100. */
export type DuplicateMatch = {
  maDeTai: number
  tenDeTai: string
  maDot: number
  tyLe: number
  tyLeTen: number
  tyLeNoiDung: number | null
}

export type DuplicateCheckResult = {
  mucTrung: MucTrungLap
  tyLeCaoNhat: number
  nguongCanhBao: number
  nguongChan: number
  choPhepDiTiep: boolean
  canGiaiTrinh: boolean
  deTaiTrung: DuplicateMatch[]
}

/** Thân yêu cầu kiểm tra thử. Nguồn đề xuất do backend suy ra từ vai trò người gọi. */
export type DuplicateCheckRequest = {
  maDot: number
  tenDeTai: string
  moTa?: string
  mucTieu?: string
  /** Chỉ có khi sửa hoặc gửi lại, để loại chính đề tài đó khỏi kho so khớp. */
  maDeTai?: number
}

/** Phong bì lưu trong phienbandetai.chitiettrunglap. */
export type DuplicateEnvelope = {
  muc: MucTrungLap
  nguongCanhBao: number
  nguongChan: number
  phienBanThuatToan: number
  deTaiTrung: DuplicateMatch[]
}

/** Kết quả đã lưu của một phiên bản đề tài. */
export type StoredDuplicateResult = {
  maPhienBan: number
  maDeTai: number
  soPhienBan: number
  tyLeTrungLapCaoNhat: number | null
  giaiTrinhTrungLap: string | null
  lyDoGVChapNhan: string | null
  chiTiet: DuplicateEnvelope | null
}
