import { Route } from 'react-router-dom'
import {
  NotificationAdminGuard,
  NotificationSession,
} from '../components/notifications/NotificationSession'
import NotificationsPage from '../pages/notifications/NotificationsPage'
import NotificationTemplatesPage from '../pages/notifications/NotificationTemplatesPage'
import ProfilePage from '../pages/ProfilePage'
import '../styles/notifications.css'

// Thông báo và hồ sơ cá nhân dùng chung cho mọi vai trò: một URL, dữ liệu theo người đăng nhập.
export const sharedAccountRoutes = (
  <>
    <Route element={<NotificationSession />}>
      <Route path="/notifications" element={<NotificationsPage />} />
    </Route>
    <Route path="/profile" element={<ProfilePage />} />
  </>
)

// Trang riêng của Admin, cần phiên thông báo và quyền Admin.
export const adminNotificationRoutes = (
  <Route element={<NotificationSession />}>
    <Route element={<NotificationAdminGuard />}>
      <Route path="notification-config" element={<NotificationTemplatesPage />} />
    </Route>
  </Route>
)
