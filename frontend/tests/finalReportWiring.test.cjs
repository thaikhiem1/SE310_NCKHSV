const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const read = (file) => fs.readFileSync(path.resolve(__dirname, '../src', file), 'utf8')

test('final report screens are mapped to their menu routes', () => {
  const routes = read('routes/AppRoutes.tsx')
  const nav = read('components/layout/NavItems.ts')
  const pairs = [
    ['/sinhvien/reports/final-documents', 'FinalDocumentsPage', 'final-documents'],
    ['/giangvien/supervisor/process-grading', 'ProcessGradingPage', 'process-grading'],
    ['/giangvien/reviewer/final-review-grading', 'FinalReviewGradingPage', 'final-review-grading'],
    ['/khoa/approvals/reviewer-assignment', 'ReviewerAssignmentPage', 'reviewer-assignment'],
    ['/khoa/progress/defense-eligibility', 'FacultyEligibilityPage', 'defense-eligibility'],
  ]
  for (const [route, page, navPath] of pairs) {
    assert.ok(routes.includes(`'${route}': <${page}`), `${route} is not wired to ${page}`)
    assert.ok(nav.includes(`path: '${navPath}'`), `${navPath} is missing from the menu`)
  }
})

test('the superseded eligibility endpoint is gone from the frontend', () => {
  assert.ok(!fs.existsSync(path.resolve(__dirname, '../src/pages/operations/FacultyProgressPage.tsx')))
  assert.doesNotMatch(read('services/researchOperationsService.ts'), /faculty\/eligibility/)
})

test('final report service calls the final-reports API with the expected verbs', () => {
  const service = read('services/finalReportService.ts')
  assert.match(service, /const ROOT = '\/final-reports'/)
  for (const fragment of [
    '/mine', '/submit', '/review', '/project-documents', '/comments', '/hide', '/grading/supervisor', '/grading/reviewer',
    '/grading`', 'faculty/reviewer-assignments', '/assign-reviewer', 'faculty/eligibility', '/extend', '/declare-ineligible',
    '/approve-defense', '/reopen-score',
  ]) assert.ok(service.includes(fragment), `${fragment} is not called`)
  assert.match(service, /api\.put<\{ view: GradingView/)
})

test('scoring is one score plus a required comment, with draft and lock', () => {
  const form = read('components/finalReport/ScoreForm.tsx')
  assert.match(form, /type="number"/)
  assert.match(form, /min=\{0\}/)
  assert.match(form, /max=\{10\}/)
  assert.match(form, /Lưu nháp/)
  assert.match(form, /Chốt điểm/)
  assert.match(form, /saveScore\(view\.maDeTai, value, comment\.trim\(\), lock\)/)
})

test('the topic never advances by itself: Khoa approves or reopens a score from the eligibility page', () => {
  const page = read('pages/operations/FacultyEligibilityPage.tsx')
  assert.match(page, /approveDefense/)
  assert.match(page, /reopenScore/)
  assert.match(page, /ketLuan/)
  assert.match(page, /canLyDo/)
  for (const verdict of ['DongThuan', 'LechLon', 'BatDongKetLuan', 'CungKhongDat']) {
    assert.ok(read('services/finalReportService.ts').includes(verdict), `${verdict} is missing`)
  }
  assert.match(page, /Duyệt cho bảo vệ/)
  assert.match(page, /Mở khóa điểm/)
  assert.doesNotMatch(read('components/finalReport/ScoreForm.tsx'), /duDieuKienBaoVe/)
})

test('comments cannot be deleted from the UI, only hidden by the supervisor with a reason', () => {
  const comments = read('components/finalReport/DocumentComments.tsx')
  assert.doesNotMatch(comments, />\s*Xóa|Xóa bình luận|deleteComment|onDelete/)
  assert.ok(!/deleteComment|removeComment/.test(read('services/finalReportService.ts')), 'service exposes a delete')
  assert.match(comments, /coTheAn/)
  assert.match(comments, /ReasonDialog/)
})

test('topic detail shows the documents tab only after execution starts', () => {
  const page = read('pages/groupResearch/TopicDetailPage.tsx')
  assert.match(page, /hasStartedExecution\(proposal\.trangThai\)/)
  const display = read('utils/topicDisplay.ts')
  for (const status of ['ChoGVHDDuyetBaoCaoCuoiKy', 'ChoChamBaoCaoCuoiKy', 'DuDieuKienBaoVe', 'KhongDuDieuKienBaoVe']) {
    assert.ok(display.includes(`'${status}'`), `${status} has no label`)
  }
})

test('every new topic status has a display label', () => {
  const display = read('utils/topicDisplay.ts')
  for (const status of ['ChoGVHDDuyetBaoCaoCuoiKy', 'ChoChamBaoCaoCuoiKy', 'DaXepLichBaoVe', 'KhongDuDieuKienBaoVe']) {
    assert.match(display, new RegExp(`${status}: \\{ label:`))
  }
})

test('a scheduled topic keeps its Kanban board and documents visible', () => {
  const display = read('utils/topicDisplay.ts')
  const list = display.slice(display.indexOf('EXECUTION_STARTED_STATUSES'), display.indexOf('export const hasStartedExecution'))
  assert.match(list, /'DaXepLichBaoVe'/)
  assert.doesNotMatch(display.slice(display.indexOf('LOCKED_STATUSES'), display.indexOf('TERMINAL_STATUSES')), /DaXepLichBaoVe/)
})
