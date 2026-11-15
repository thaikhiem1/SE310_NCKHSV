import { Navigate, Route, Routes, useParams } from 'react-router-dom'
import {
  adminNavItems,
  gvNavItems,
  khoaNavItems,
  svNavItems,
} from '../components/layout/NavItems'
import CurrentRoleLayout from '../layouts/CurrentRoleLayout'
import RoleLayout from '../layouts/RoleLayout'
import AuditLogPage from '../pages/admin/AuditLogPage'
import ConfigChangeCreatePage from '../pages/admin/ConfigChangeCreatePage'
import ConfigChangeListPage from '../pages/admin/ConfigChangeListPage'
import PostedTopicsPage from '../pages/giangvien/PostedTopicsPage'
import TopicCataloguePage from '../pages/sinhvien/TopicCataloguePage'
import TopicProposalPage from '../pages/sinhvien/TopicProposalPage'
import ForbiddenPage from '../pages/ForbiddenPage'
import Login from '../pages/LoginPage'
import NotFoundPage from '../pages/NotFoundPage'
import RegistrationListPage from '../pages/registrations/RegistrationListPage'
import RegistrationConfigurationPage from '../pages/registrations/RegistrationConfigurationPage'
import RegistrationConfigurationSelectionPage from '../pages/registrations/RegistrationConfigurationSelectionPage'
import { VaiTroHeThong } from '../types/auth'
import { menuRoutes } from './menuRoutes'
import { adminNotificationRoutes, sharedAccountRoutes } from './notificationRoutes'
import { PATHS } from './paths'
import ProtectedRoute from './ProtectedRoute'
import { GuestRoute, RootRedirect } from './RouteRedirects'

// Giữ bookmark của URL cũ mà không làm sáng sai mục menu.
function LegacyRegistrationConfigurationRedirect() {
  const { id } = useParams()
  return <Navigate to={id ? `/admin/round-config/${id}` : '/admin/round-config'} replace />
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<RootRedirect />} />
      <Route path={PATHS.login} element={<GuestRoute><Login /></GuestRoute>} />

      <Route
        path="/admin"
        element={
          <ProtectedRoute role={VaiTroHeThong.Admin}>
            <RoleLayout role={VaiTroHeThong.Admin} />
          </ProtectedRoute>
        }
      >
        <Route index element={<Navigate to="audit-logs" replace />} />
        {menuRoutes('/admin', adminNavItems, {
          '/admin/audit-logs': <AuditLogPage />,
          '/admin/rounds': <RegistrationListPage />,
          '/admin/round-config': <RegistrationConfigurationSelectionPage />,
          '/admin/config-requests': <ConfigChangeListPage role="Admin" />,
          '/admin/notification-config': null,
        })}
        <Route path="round-config/:id" element={<RegistrationConfigurationPage />} />
        <Route path="rounds/:id/configuration" element={<LegacyRegistrationConfigurationRedirect />} />
        <Route path="config-requests/new" element={<ConfigChangeCreatePage />} />
        {adminNotificationRoutes}
      </Route>

      <Route
        path="/khoa"
        element={
          <ProtectedRoute role={VaiTroHeThong.Khoa}>
            <RoleLayout role={VaiTroHeThong.Khoa} />
          </ProtectedRoute>
        }
      >
        <Route index element={<Navigate to="dashboard" replace />} />
        {menuRoutes('/khoa', khoaNavItems, {
          '/khoa/round-config/config-requests': <ConfigChangeListPage role="Khoa" />,
          '/khoa/audit-logs': <AuditLogPage />,
        })}
      </Route>

      <Route
        path="/giangvien"
        element={
          <ProtectedRoute role={VaiTroHeThong.GiangVien}>
            <RoleLayout role={VaiTroHeThong.GiangVien} />
          </ProtectedRoute>
        }
      >
        <Route index element={<Navigate to="dashboard" replace />} />
        {menuRoutes('/giangvien', gvNavItems, {
          '/giangvien/supervisor/posted-topics': <PostedTopicsPage />,
        })}
      </Route>

      <Route
        path="/sinhvien"
        element={
          <ProtectedRoute role={VaiTroHeThong.SinhVien}>
            <RoleLayout role={VaiTroHeThong.SinhVien} />
          </ProtectedRoute>
        }
      >
        <Route index element={<Navigate to="dashboard" replace />} />
        {menuRoutes('/sinhvien', svNavItems, {
          '/sinhvien/group-topic/topics': <TopicCataloguePage />,
          '/sinhvien/group-topic/proposals': <TopicProposalPage />,
        })}
      </Route>

      {/* Trang dùng chung cho mọi vai trò: chỉ cần đăng nhập, khung theo vai trò hiện tại. */}
      <Route
        element={
          <ProtectedRoute>
            <CurrentRoleLayout />
          </ProtectedRoute>
        }
      >
        {sharedAccountRoutes}
        <Route path={PATHS.forbidden} element={<ForbiddenPage />} />
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  )
}
