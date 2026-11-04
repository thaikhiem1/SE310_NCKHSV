import { Navigate, Route, Routes } from 'react-router-dom'
import { adminNavItems } from '../components/layout/adminNavItems'
import AdminLayout from '../layouts/AdminLayout'
import MainLayout from '../layouts/MainLayout'
import HomePage from '../pages/HomePage'
import AdminPlaceholderPage from '../pages/admin/AdminPlaceholderPage'
import AuditLogPage from '../pages/admin/AuditLogPage'

const AUDIT_LOG_PATH = '/admin/audit-logs'

export default function AppRoutes() {
  return (
    <Routes>
      <Route element={<MainLayout />}>
        <Route path="/" element={<HomePage />} />
      </Route>

      <Route path="/admin" element={<AdminLayout />}>
        <Route index element={<Navigate to={AUDIT_LOG_PATH} replace />} />
        <Route path="audit-logs" element={<AuditLogPage />} />
        {adminNavItems
          .filter((item) => item.to !== AUDIT_LOG_PATH)
          .map((item) => (
            <Route
              key={item.to}
              path={item.to.replace('/admin/', '')}
              element={<AdminPlaceholderPage />}
            />
          ))}
      </Route>
    </Routes>
  )
}
