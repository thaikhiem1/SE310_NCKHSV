import { Navigate, Route, Routes, useParams } from 'react-router-dom'
import { adminNavItems } from '../components/layout/adminNavItems'
import AdminLayout from '../layouts/AdminLayout'
import KhoaLayout from '../layouts/KhoaLayout'
import MainLayout from '../layouts/MainLayout'
import HomePage from '../pages/HomePage'
import { notificationRoutes } from './notificationRoutes'
import AdminPlaceholderPage from '../pages/admin/AdminPlaceholderPage'
import AuditLogPage from '../pages/admin/AuditLogPage'
import ConfigChangeCreatePage from '../pages/admin/ConfigChangeCreatePage'
import ConfigChangeListPage from '../pages/admin/ConfigChangeListPage'
import RegistrationListPage from '../pages/registrations/RegistrationListPage'
import RegistrationConfigurationPage from '../pages/registrations/RegistrationConfigurationPage'
import RegistrationConfigurationSelectionPage from '../pages/registrations/RegistrationConfigurationSelectionPage'

const AUDIT_LOG_PATH = '/admin/audit-logs'

// Preserve bookmarks created with the previous URL without keeping the old menu highlight.
function LegacyRegistrationConfigurationRedirect() {
  const { id } = useParams()
  return <Navigate to={id ? `/admin/round-config/${id}` : '/admin/round-config'} replace />
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route element={<MainLayout />}>
        <Route path="/" element={<HomePage />} />
      </Route>

      <Route path="/admin" element={<AdminLayout />}>
        <Route index element={<Navigate to={AUDIT_LOG_PATH} replace />} />
        <Route path="audit-logs" element={<AuditLogPage />} />
        <Route path="rounds" element={<RegistrationListPage />} />
        <Route path="round-config" element={<RegistrationConfigurationSelectionPage />} />
        <Route path="round-config/:id" element={<RegistrationConfigurationPage />} />
        <Route path="rounds/:id/configuration" element={<LegacyRegistrationConfigurationRedirect />} />
        <Route path="config-requests" element={<ConfigChangeListPage role="Admin" />} />
        <Route path="config-requests/new" element={<ConfigChangeCreatePage />} />
        {adminNavItems
          .filter((item) => ![AUDIT_LOG_PATH, '/admin/rounds', '/admin/round-config', '/admin/config-requests', '/admin/notification-config'].includes(item.to))
          .map((item) => (
            <Route
              key={item.to}
              path={item.to.replace('/admin/', '')}
              element={<AdminPlaceholderPage />}
            />
          ))}
      </Route>

      <Route path="/khoa" element={<KhoaLayout />}>
        <Route index element={<Navigate to="/khoa/config-requests" replace />} />
        <Route path="config-requests" element={<ConfigChangeListPage role="Khoa" />} />
        <Route path="audit-logs" element={<AuditLogPage />} />
      </Route>
      {notificationRoutes}
    </Routes>
  )
}
