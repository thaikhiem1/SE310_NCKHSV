const scheduleStatusLabels: Record<string, string> = {
  DuKien: 'Dự kiến',
  ChinhThuc: 'Chính thức',
  DaBaoVe: 'Đã bảo vệ',
  DaHuy: 'Đã hủy',
}

const councilStatusLabels: Record<string, string> = {
  Nhap: 'Nháp',
  SanSang: 'Sẵn sàng',
  DaXepLich: 'Đã xếp lịch',
}

const requestStatusLabels: Record<string, string> = {
  ChoDuyet: 'Chờ Khoa duyệt',
  DaDuyet: 'Đã duyệt',
  TuChoi: 'Đã từ chối',
}

export const defenseScheduleStatusLabel = (status: string | null | undefined) =>
  status ? scheduleStatusLabels[status] ?? 'Trạng thái khác' : 'Chưa xác định'

export const defenseCouncilStatusLabel = (status: string | null | undefined) =>
  status ? councilStatusLabels[status] ?? 'Trạng thái khác' : 'Chưa xác định'

export const defenseRequestStatusLabel = (status: string | null | undefined) =>
  status ? requestStatusLabels[status] ?? 'Trạng thái khác' : 'Chưa xác định'
