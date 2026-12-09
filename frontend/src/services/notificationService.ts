import { getErrorMessage } from '../utils/getErrorMessage'
import axios from 'axios'
import { api } from './api'
import type {
  NotificationItem,
  PagedResult,
  NotificationQuery,
  NotificationRecipient,
  NotificationSendResult,
  NotificationTemplate,
  NotificationUser,
  RenderedNotification,
  TemplateInput,
} from '../types/notification'

// Dùng cùng Axios instance để kế thừa interceptor xác thực của UC01–03 khi tích hợp.
const path = '/v1/notifications'
const config = () => ({
  headers:
    import.meta.env.DEV && import.meta.env.VITE_NOTIFICATION_DEV_USER_ID
      ? { 'X-Dev-User-Id': import.meta.env.VITE_NOTIFICATION_DEV_USER_ID }
      : {},
})

export const notificationService = {
  me: async () =>
    (await api.get<NotificationUser>(`${path}/me`, config())).data,
  list: async (params: NotificationQuery, signal?: AbortSignal) =>
    (
      await api.get<PagedResult<NotificationItem>>(path, {
        ...config(),
        params,
        signal,
      })
    ).data,
  unreadCount: async () =>
    (await api.get<{ count: number }>(`${path}/unread-count`, config())).data
      .count,
  read: async (id: number) => {
    await api.patch(`${path}/${id}/read`, {}, config())
  },
  readAll: async () => {
    await api.patch(`${path}/read-all`, {}, config())
  },
  templates: async (params: NotificationQuery, signal?: AbortSignal) =>
    (
      await api.get<PagedResult<NotificationTemplate>>(`${path}/templates`, {
        ...config(),
        params,
        signal,
      })
    ).data,
  saveTemplate: async (data: TemplateInput, id?: number) =>
    id
      ? (
          await api.put<NotificationTemplate>(
            `${path}/templates/${id}`,
            data,
            config(),
          )
        ).data
      : (
          await api.post<NotificationTemplate>(
            `${path}/templates`,
            data,
            config(),
          )
        ).data,
  deleteTemplate: async (id: number) => {
    await api.delete(`${path}/templates/${id}`, config())
  },
  preview: async (id: number, bien: Record<string, string>) =>
    (
      await api.post<RenderedNotification>(
        `${path}/templates/${id}/preview`,
        { bien },
        config(),
      )
    ).data,
  recipients: async (search: string, signal?: AbortSignal) =>
    (
      await api.get<NotificationRecipient[]>(`${path}/templates/recipients`, {
        ...config(),
        params: { search },
        signal,
      })
    ).data,
  send: async (data: {
    maMau: number
    maNguoiNhan: number[]
    maSuKien: string
    bien: Record<string, string>
  }) =>
    (
      await api.post<NotificationSendResult[]>(
        `${path}/templates/send`,
        data,
        config(),
      )
    ).data,
}

export function notificationError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (error.response?.status === 401)
      return 'Vui lòng đăng nhập để sử dụng thông báo.'
    if (error.response?.status === 403)
      return 'Bạn không có quyền thực hiện thao tác này.'
  }
  return getErrorMessage(error)
}
