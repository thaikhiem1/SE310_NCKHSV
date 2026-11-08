import { Route } from 'react-router-dom'
import AdminLayout from '../layouts/AdminLayout'
import NotificationLayout from '../layouts/NotificationLayout'
import {
  NotificationAdminGuard,
  NotificationSession,
} from '../components/notifications/NotificationSession'
import NotificationsPage from '../pages/notifications/NotificationsPage'
import NotificationTemplatesPage from '../pages/notifications/NotificationTemplatesPage'
import ProfilePage from '../pages/ProfilePage'
import '../styles/notifications.css'

// Route elements để ghép vào AppRoutes của dev, cấu hình đợt hoặc audit.
export const notificationRoutes = (
  <Route element={<NotificationSession />}>
    <Route element={<NotificationLayout />}>
      <Route path="/notifications" element={<NotificationsPage />} />
    </Route>
    <Route element={<NotificationLayout />}>
      <Route path="/profile" element={<ProfilePage />} />
    </Route>
    <Route element={<NotificationAdminGuard />}>
      <Route element={<AdminLayout />}>
        <Route
          path="/admin/notification-config"
          element={<NotificationTemplatesPage />}
        />
      </Route>
    </Route>
  </Route>
)
