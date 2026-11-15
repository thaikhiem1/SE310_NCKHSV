export type StudentLeaderGroup = {
  maNhom: number
  maDot: number
  tenDot: string
  maDeTai: number | null
  tenDeTai: string | null
  trangThaiDeTai: string | null
  soThanhVien: number
  soTVToiThieu: number | null
  duDieuKien: boolean
  lyDoChuaDuDieuKien: string[]
}

export type StudentTopicRequest = {
  maDeTai: number
}

export type StudentTopicProposalPayload = {
  tenDeTai: string
  moTa: string
  mucTieu: string
  maGiangVienBaoTro: number
  /** Chỉ cần khi đề xuất trùng lặp ở mức cảnh báo với đề tài khác. */
  giaiTrinh?: string
}

export type StudentTopicProposalUpdate = Omit<StudentTopicProposalPayload, 'maGiangVienBaoTro'> & {
  lyDoSua: string
}

export type TopicSubmission = {
  maNhom: number
  maDeTai: number
  nguonDeXuat: 'GV_DeXuat' | 'SV_DeXuat'
  tenDeTai: string
  moTa: string | null
  mucTieu: string | null
  trangThai: 'ChoGVHD' | string
  giangVienBaoTro: { ma: number; hoTen: string } | null
  ngayCapNhat: string
}

export type TopicVersion = {
  soPhienBan: number
  tenDeTai: string
  moTa: string | null
  mucTieu: string | null
  lyDoSua: string | null
  nguoiSua: { ma: number; hoTen: string }
  ngaySua: string
}

export type TopicVersionComparison = {
  from: TopicVersion
  to: TopicVersion
  changedFields: string[]
}

export type TopicStudentSupervisor = { ma: number; hoTen: string }
