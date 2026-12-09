export type NotificationChannel = 'TrongHeThong' | 'Email' | 'ZaloZNS'
export type NotificationItem = {
  maThongBao: number
  loaiThongBao: string
  kenhGui: NotificationChannel
  tieuDe: string
  noiDung: string
  daDoc: boolean
  trangThaiGui: 'ChoGui' | 'DaGui' | 'Loi'
  ngayTao: string
  ngayGui: string | null
  loaiDoiTuong: string | null
  maDoiTuong: number | null
  loiGui: string | null
}
export type NotificationTemplate = {
  maMau: number
  loaiThongBao: string
  kenhGui: NotificationChannel
  tieuDeMau: string
  noiDungMau: string
  bat: boolean
  ngayCapNhat: string
  bien: string[]
}
export type TemplateInput = Pick<
  NotificationTemplate,
  'loaiThongBao' | 'kenhGui' | 'tieuDeMau' | 'noiDungMau' | 'bat'
>
export type PagedResult<T> = {
  items: T[]
  totalItems: number
  totalPages: number
  page: number
  pageSize: number
}
export type NotificationQuery = {
  page: number
  pageSize?: number
  search?: string
  daDoc?: boolean
  kenhGui?: string
  bat?: boolean
}
export type NotificationUser = {
  maNguoiDung: number
  hoTen: string
  vaiTro: string
}
export type NotificationRecipient = {
  maNguoiDung: number
  maSo: string
  hoTen: string
}
export type RenderedNotification = { tieuDe: string; noiDung: string }
export type NotificationSendResult = {
  maThongBao: number
  maNguoiDung: number
  daTonTai: boolean
  trangThaiGui: string
  loiGui: string | null
}
