import CompletionWorkflowPage from '../pages/operations/CompletionWorkflowPage'
import RegistrationBansPanel from '../pages/operations/RegistrationBansPanel'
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
import RoleDashboardPage from '../pages/dashboard/RoleDashboardPage'
import StudentArchiveOutputsPage from '../pages/operations/StudentArchiveOutputsPage'
import ArchiveLookupPage from '../pages/operations/ArchiveLookupPage'
import LecturerAvailabilityPage from '../pages/operations/LecturerAvailabilityPage'
import FacultyAcceptancePage from '../pages/operations/FacultyAcceptancePage'
import FacultyDefensePage from '../pages/operations/FacultyDefensePage'
import FacultyEligibilityPage from '../pages/operations/FacultyEligibilityPage'
import FacultyRoomsPage from '../pages/operations/FacultyRoomsPage'
import CouncilScoringPage from '../pages/defenseResults/CouncilScoringPage'
import CouncilFinalizePage from '../pages/defenseResults/CouncilFinalizePage'
import DefenseMinutesPage from '../pages/defenseResults/DefenseMinutesPage'
import LecturerAppealResponsePage from '../pages/defenseResults/LecturerAppealResponsePage'
import FacultyScorePublicationPage from '../pages/defenseResults/FacultyScorePublicationPage'
import FacultyAppealsPage from '../pages/defenseResults/FacultyAppealsPage'
import StudentResultsPage from '../pages/defenseResults/StudentResultsPage'
import StudentDefenseSchedulePage from '../pages/sinhvien/StudentDefenseSchedulePage'
import StudentPostDefenseEditsPage from '../pages/defenseResults/StudentPostDefenseEditsPage'
import StudentAppealsPage from '../pages/defenseResults/StudentAppealsPage'
import BudgetManagementPage from '../pages/budget/BudgetManagementPage'
import AccountsPage from '../pages/admin/AccountsPage'
import BusinessAssignmentsPage from '../pages/admin/BusinessAssignmentsPage'
import ConfigChangeCreatePage from '../pages/admin/ConfigChangeCreatePage'
import ConfigChangeListPage from '../pages/admin/ConfigChangeListPage'
import LecturerPostedTopicsPage from '../pages/giangvien/PostedTopicsPage'
import TopicCataloguePage from '../pages/sinhvien/TopicCataloguePage'
import OutlineSubmissionPage from '../pages/sinhvien/OutlineSubmissionPage'
import OutlineCheckPage from '../pages/giangvien/OutlineCheckPage'
import OutlineReviewPage from '../pages/giangvien/OutlineReviewPage'
import ReviewerAssignmentPage from '../pages/groupResearch/ReviewerAssignmentPage'
import OutlineResultPage from '../pages/groupResearch/OutlineResultPage'
import ExecutionConfirmationPage from '../pages/groupResearch/ExecutionConfirmationPage'
import ExecutionTrackingPage from '../pages/groupResearch/ExecutionTrackingPage'
import KanbanPage from '../pages/sinhvien/KanbanPage'
import MidtermReportPage from '../pages/sinhvien/MidtermReportPage'
import MidtermApprovalPage from '../pages/giangvien/MidtermApprovalPage'
import ProcessGradingPage from '../pages/giangvien/ProcessGradingPage'
import FinalReviewGradingPage from '../pages/giangvien/FinalReviewGradingPage'
import FinalDocumentsPage from '../pages/sinhvien/FinalDocumentsPage'
import KanbanProgressPage from '../pages/groupResearch/KanbanProgressPage'
import TeamProgressPage from '../pages/giangvien/TeamProgressPage'
import ForbiddenPage from '../pages/ForbiddenPage'
import Login from '../pages/LoginPage'
import ChangePasswordPage from '../pages/ChangePasswordPage'
import NotFoundPage from '../pages/NotFoundPage'
import RegistrationListPage from '../pages/registrations/RegistrationListPage'
import RegistrationConfigurationPage from '../pages/registrations/RegistrationConfigurationPage'
import RegistrationConfigurationSelectionPage from '../pages/registrations/RegistrationConfigurationSelectionPage'
import KhoaRegistrationConfigurationSelectionPage from '../pages/registrations/KhoaRegistrationConfigurationSelectionPage'
import { VaiTroHeThong } from '../types/auth'
import { menuRoutes } from './menuRoutes'
import { adminNotificationRoutes, sharedAccountRoutes } from './notificationRoutes'
import { PATHS } from './paths'
import GroupManagementPage from '../pages/groupResearch/GroupManagementPage'
import GroupInvitationsPage from '../pages/groupResearch/GroupInvitationsPage'
import SupervisorApprovalPage from '../pages/groupResearch/SupervisorApprovalPage'
import FacultyTopicApprovalPage from '../pages/groupResearch/FacultyTopicApprovalPage'
import FacultyExceptionApprovalPage from '../pages/groupResearch/FacultyExceptionApprovalPage'
import StudentExceptionRequestsPage from '../pages/groupResearch/StudentExceptionRequestsPage'
import TopicProposalPage from '../pages/groupResearch/TopicProposalPage'
import TopicDetailPage from '../pages/groupResearch/TopicDetailPage'
import GroupMonitoringPage from '../pages/groupResearch/GroupMonitoringPage'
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
        path={PATHS.changePassword}
        element={
          <ProtectedRoute>
            <ChangePasswordPage />
          </ProtectedRoute>
        }
      />

      <Route
        path="/admin"
        element={
          <ProtectedRoute role={VaiTroHeThong.Admin}>
            <RoleLayout role={VaiTroHeThong.Admin} />
          </ProtectedRoute>
        }
      >
        <Route index element={<Navigate to="dashboard" replace />} />
        {menuRoutes('/admin', adminNavItems, {
          '/admin/dashboard': <RoleDashboardPage />,
          '/admin/accounts': <AccountsPage />,
          '/admin/role-assignments': <BusinessAssignmentsPage />,
          '/admin/audit-logs': <AuditLogPage />,
          '/admin/groups-overview': <GroupMonitoringPage />,
          '/admin/rounds': <RegistrationListPage />,
          '/admin/round-config': <RegistrationConfigurationSelectionPage />,
          '/admin/budget-config': <BudgetManagementPage audience="admin" />,
          '/admin/config-requests': <ConfigChangeListPage role="Admin" />,
          '/admin/notification-config': null,
          '/admin/archive': <div className="space-y-5"><ArchiveLookupPage /><RegistrationBansPanel mode="admin"/></div>,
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
          '/khoa/dashboard': <RoleDashboardPage />,
          '/khoa/round-config/config-requests': <ConfigChangeListPage role="Khoa" />,
          '/khoa/approvals/topic-approval': <FacultyTopicApprovalPage />,
          '/khoa/approvals/registration-restrictions': <div className="space-y-5"><FacultyExceptionApprovalPage /><RegistrationBansPanel mode="faculty"/></div>,
          '/khoa/approvals/reviewer-assignment': <ReviewerAssignmentPage />,
          '/khoa/approvals/outline-results': <OutlineResultPage />,
          '/khoa/progress/progress-midterm': <KanbanProgressPage />,
          '/khoa/approvals/execution-confirmations': <ExecutionTrackingPage />,
          '/khoa/audit-logs': <AuditLogPage />,
          '/khoa/round-config/view': <KhoaRegistrationConfigurationSelectionPage />,
          '/khoa/groups-overview': <GroupMonitoringPage />,
          '/khoa/progress/defense-eligibility': <FacultyEligibilityPage />,
          '/khoa/defense/council-formation': <FacultyDefensePage mode="committees" />,
          '/khoa/defense/rooms': <FacultyRoomsPage />,
          '/khoa/defense/scheduling': <FacultyDefensePage mode="scheduling" />,
          '/khoa/defense/schedule-exceptions': <FacultyDefensePage mode="exceptions" />,
          '/khoa/scoring/score-publication': <FacultyScorePublicationPage />,
          '/khoa/scoring/appeals': <FacultyAppealsPage />,
          '/khoa/archive-acceptance': <FacultyAcceptancePage />,
          '/khoa/budget': <BudgetManagementPage audience="khoa" />,
          '/khoa/archive': <ArchiveLookupPage />,
        })}
        <Route path="round-config/view/:id" element={<RegistrationConfigurationPage viewOnly />} />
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
          '/giangvien/dashboard': <RoleDashboardPage />,
          '/giangvien/supervisor/group-proposals': <SupervisorApprovalPage />,
          '/giangvien/supervisor/posted-topics': <LecturerPostedTopicsPage />,
          '/giangvien/supervisor/outline-check': <OutlineCheckPage />,
          '/giangvien/supervisor/execution-confirmation': <ExecutionConfirmationPage audience="giangvien" />,
          '/giangvien/reviewer/outline-review': <OutlineReviewPage />,
          '/giangvien/supervisor/progress': <TeamProgressPage />,
          '/giangvien/supervisor/midterm-approval': <MidtermApprovalPage />,
          '/giangvien/supervisor/process-grading': <ProcessGradingPage />,
          '/giangvien/reviewer/final-review-grading': <FinalReviewGradingPage />,
          '/giangvien/supervisor/output-confirmation': <CompletionWorkflowPage mode="supervisor" />,
          '/giangvien/supervisor/budget': <BudgetManagementPage audience="giangvien" />,
          '/giangvien/council/council-scoring': <CouncilScoringPage />,
          '/giangvien/council/council-finalize': <CouncilFinalizePage />,
          '/giangvien/council/defense-minutes': <DefenseMinutesPage />,
          '/giangvien/appeal-responses': <LecturerAppealResponsePage />,
          '/giangvien/availability-schedule': <LecturerAvailabilityPage />,
          '/giangvien/archive': <ArchiveLookupPage />,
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
          '/sinhvien/dashboard': <RoleDashboardPage />,
          '/sinhvien/group-topic/topics': <TopicCataloguePage />,
          '/sinhvien/group-topic/my-group': <GroupManagementPage />,
          '/sinhvien/group-topic/invitations': <GroupInvitationsPage />,
          '/sinhvien/group-topic/proposals': <TopicProposalPage />,
          '/sinhvien/outline/submission': <OutlineSubmissionPage />,
          '/sinhvien/outline/execution-confirmation': <ExecutionConfirmationPage audience="sinhvien" />,
          '/sinhvien/kanban': <KanbanPage />,
          '/sinhvien/budget': <BudgetManagementPage audience="sinhvien" />,
          '/sinhvien/reports/midterm-report': <MidtermReportPage />,
          '/sinhvien/reports/final-documents': <FinalDocumentsPage />,
          '/sinhvien/defense/schedule': <StudentDefenseSchedulePage />,
          '/sinhvien/defense/results': <StudentResultsPage />,
          '/sinhvien/defense/post-defense-edits': <StudentPostDefenseEditsPage />,
          '/sinhvien/defense/appeals': <StudentAppealsPage />,
          '/sinhvien/exception-requests': <StudentExceptionRequestsPage />,
          '/sinhvien/archive-outputs': <StudentArchiveOutputsPage />,
          '/sinhvien/archive': <ArchiveLookupPage />,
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
        <Route path="/topics/:topicId" element={<TopicDetailPage />} />
        <Route path={PATHS.forbidden} element={<ForbiddenPage />} />
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  )
}
