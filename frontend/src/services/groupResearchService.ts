import { api } from './api'

export type RoundChoice = { maDot: number; tenDot: string; ngayBatDau: string; ngayKetThuc: string; dangKyMo?: string | null; dangKyHan?: string | null }
export type GroupMember = { maThanhVien: number; maSinhVien: number; hoTen: string; maSo: string; trangThai: string; ngayMoi: string; ngayThamGia: string | null }
export type Group = { maNhom: number; maDot: number; tenDot: string; maTruongNhom: number; tenTruongNhom: string; maDeTai: number | null; daXoa: boolean; soThanhVien: number; toiThieu: number; toiDa: number; thanhVien: GroupMember[] }
export type Invitation = { maThanhVien: number; maNhom: number; maDot: number; tenDot: string; nguoiMoi: string; ngayMoi: string; trangThai: string }
export type StudentChoice = { maNguoiDung: number; maSo: string; hoTen: string }
export type Eligibility = { maSinhVien: number; hopLe: boolean; soTinChi: number | null; tinChiYeuCau: number; nguonHocVu: string; loi: string[] }
export type Capacity = { maGiangVien: number; hoTen: string; maDot: number; gioiHan: number; daNhan: number; dangChoDuyet: number; conLai: number }
export type PostedTopic = { maDeTai: number; maDot: number; tenDeTai: string; moTa: string | null; mucTieu: string | null; maGiangVien: number; tenGiangVien: string }
export type Proposal = {
  maDeTai: number
  maNhom: number
  maDot: number
  nguonDeXuat: string
  tenDeTai: string
  moTa: string | null
  mucTieu: string | null
  trangThai: string
  maGVHD: number
  tenGVHD: string
  maYeuCau: number | null
  ngayTao: string
  khoaNhomVaGVHD?: boolean
  khoaTenDeTai?: boolean
  daLuuTru?: boolean
  soPhienBan?: number
  tyLeTrungLapCaoNhat?: number | null
  giaiTrinhTrungLap?: string | null
  lyDoGVChapNhan?: string | null
  ghiChuXetDuyet?: string | null
}
export type ProposalVersion = {
  maPhienBan: number
  maDeTai: number
  soPhienBan: number
  tenDeTai: string
  moTa: string | null
  mucTieu: string | null
  lyDoSua: string | null
  tyLeTrungLapCaoNhat: number | null
  chiTietTrungLap: string | null
  giaiTrinhTrungLap: string | null
  lyDoGVChapNhan: string | null
  maNguoiSua: number
  tenNguoiSua: string
  ngaySua: string
}
export type HistoryItem = { thoiGian: string; hanhDong: string; lyDo: string | null; giaTriCu: string | null; giaTriMoi: string | null; nguoiThucHien?: string | null }
export type GroupError = { message?: string }

const unwrap = async <T>(request: Promise<{ data: T }>) => (await request).data
export const groupResearchService = {
  students: (query: string) => unwrap(api.get<StudentChoice[]>('/students', { params: { query } })),
  rounds: (includeAll = false) => unwrap(api.get<RoundChoice[]>('/groups/rounds', { params: { includeAll } })),
  groups: (roundId?: number) => unwrap(api.get<Group[]>('/groups', { params: roundId ? { roundId } : {} })),
  group: (id: number) => unwrap(api.get<Group>(`/groups/${id}`)),
  createGroup: (maDot: number) => unwrap(api.post<Group>('/groups', { maDot })),
  deleteGroup: (id: number) => unwrap(api.delete(`/groups/${id}`)),
  invite: (groupId: number, maSinhVien: number) => unwrap(api.post(`/groups/${groupId}/invitations`, { maSinhVien })),
  inviteByCode: (groupId: number, maSo: string) => unwrap(api.post(`/groups/${groupId}/invitations/by-student-code`, { maSo })),
  cancelInvitation: (groupId: number, invitationId: number) => unwrap(api.delete(`/groups/${groupId}/invitations/${invitationId}`)),
  eligibility: (groupId: number, maSinhVien: number) => unwrap(api.post<Eligibility>(`/groups/${groupId}/validate-eligibility`, { maSinhVien })),
  invitations: () => unwrap(api.get<Invitation[]>('/group-invitations')),
  decideInvite: (invitationId: number, accept: boolean) => unwrap(api.post(`/group-invitations/${invitationId}/${accept ? 'accept' : 'reject'}`)),
  leave: (groupId: number, lyDo: string) => unwrap(api.post(`/groups/${groupId}/leave-requests`, { lyDo })),
  change: (groupId: number, loaiThayDoi: string, maSinhVien: number, lyDo: string) => unwrap(api.post(`/groups/${groupId}/member-change-requests`, { loaiThayDoi, maSinhVien, lyDo })),
  groupHistory: (groupId: number) => unwrap(api.get<HistoryItem[]>(`/groups/${groupId}/history`)),
  supervisors: (roundId: number) => unwrap(api.get<Capacity[]>('/supervisors', { params: { roundId } })),
  capacity: (lecturerId: number, roundId: number) => unwrap(api.get<Capacity>(`/supervisors/${lecturerId}/capacity`, { params: { roundId } })),
  postedTopics: (roundId?: number) => unwrap(api.get<PostedTopic[]>('/topics/posted', { params: roundId ? { roundId } : {} })),
  registerPosted: (topicId: number, maNhom: number) => unwrap(api.post<Proposal>(`/topics/posted/${topicId}/registrations`, { maNhom })),
  proposals: () => unwrap(api.get<Proposal[]>('/topic-proposals')),
  proposal: (topicId: number) => unwrap(api.get<Proposal>(`/topic-proposals/${topicId}`)),
  createProposal: (data: { maNhom: number; tenDeTai: string; moTa: string; mucTieu: string }) => unwrap(api.post<Proposal>('/topic-proposals', data)),
  releaseTopic: (topicId: number) => unwrap(api.post(`/topic-proposals/${topicId}/release`)),
  cancelRejectedPosted: (topicId: number) => unwrap(api.post(`/topic-proposals/${topicId}/cancel-rejected-registration`)),
  revise: (topicId: number, data: { tenDeTai: string; moTa: string; mucTieu: string; lyDoSua: string }) => unwrap(api.patch<Proposal>(`/topic-proposals/${topicId}`, data)),
  submit: (topicId: number, maGVHD: number, giaiTrinhTrungLap: string) => unwrap(api.post<Proposal>(`/topic-proposals/${topicId}/submit`, { maGVHD, giaiTrinhTrungLap })),
  decideSupervisor: (topicId: number, chapNhan: boolean, lyDo: string) => unwrap(api.post<Proposal>(`/topic-proposals/${topicId}/supervisor-decision`, { chapNhan, lyDo })),
  decideFaculty: (topicId: number, ketQua: 'Duyet' | 'YeuCauSua' | 'TuChoi', lyDo?: string) =>
    unwrap(api.post<Proposal>(`/topic-proposals/${topicId}/faculty-decision`, { ketQua, lyDo: lyDo || null })),
  batchApproveFaculty: (maDeTais: number[], ghiChu?: string) =>
    unwrap(api.post<Proposal[]>('/topic-proposals/faculty-batch-approve', { maDeTais, ghiChu: ghiChu || null })),
  resubmitFaculty: (
    topicId: number,
    data: { tenDeTai: string; moTa: string; mucTieu: string; lyDoSua?: string; giaiTrinhTrungLap?: string },
  ) => unwrap(api.post<Proposal>(`/topic-proposals/${topicId}/resubmissions`, data)),
  proposalVersions: (topicId: number) => unwrap(api.get<ProposalVersion[]>(`/topic-proposals/${topicId}/versions`)),
  proposalHistory: (topicId: number) => unwrap(api.get<HistoryItem[]>(`/topic-proposals/${topicId}/history`)),
}
