const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')

const readFrontend = (file) => fs.readFileSync(path.resolve(__dirname, '../src', file), 'utf8')
const readBackend = (file) =>
  fs.readFileSync(path.resolve(__dirname, '../../backend/NckhManagement.Api', file), 'utf8')
const readRoot = (file) => fs.readFileSync(path.resolve(__dirname, '../..', file), 'utf8')

test('ISS-28 backend controller exposes exception submission, list, detail, and Khoa-only approve/reject endpoints', () => {
  const controller = readBackend('Controllers/TopicExceptionsController.cs')
  assert.match(controller, /\[HttpGet\("topic-exception-requests"\)\]/)
  assert.match(controller, /\[HttpGet\("topic-exception-requests\/\{requestId:int\}"\)\]/)
  assert.match(controller, /\[HttpPost\("topics\/\{topicId:int\}\/exception-requests"\)\]/)
  assert.match(controller, /\[HttpPost\("topics\/\{topicId:int\}\/withdrawal-requests"\)\]/)
  assert.match(controller, /\[Authorize\(Roles = "Khoa"\)\]\s*\[HttpPost\("topic-exception-requests\/\{requestId:int\}\/approve"\)\]/)
  assert.match(controller, /\[Authorize\(Roles = "Khoa"\)\]\s*\[HttpPost\("topic-exception-requests\/\{requestId:int\}\/reject"\)\]/)
})

test('ISS-28 policy and service support all 6 exception types, temporary unlock -> apply -> relock, and before/after audit logging', () => {
  const policy = readBackend('Services/TopicExceptions/TopicExceptionPolicy.cs')
  const service = readBackend('Services/TopicExceptions/TopicExceptionService.cs')

  for (const kind of ['RutNhom', 'RutDeTai', 'DoiGVHD', 'DoiThanhVien', 'DoiChuNhiem', 'DoiTenDeTai']) {
    assert.ok(policy.includes(`"${kind}"`), `Missing exception kind ${kind} in TopicExceptionPolicy`)
  }

  assert.match(policy, /NextTopicStatus:\s*"Rut"/)
  assert.match(policy, /CreateAcademicBan:\s*false/)
  assert.match(policy, /RelockGroupAndSupervisor:\s*true/)

  assert.match(service, /HanhDongNhatKy\.Unlock/)
  assert.match(service, /HanhDongNhatKy\.Approve/)
  assert.match(service, /HanhDongNhatKy\.Lock/)
  assert.match(service, /HanhDongNhatKy\.Reject/)
  assert.match(service, /GiaTriCu\s*=/)
  assert.match(service, /GiaTriMoi\s*=/)
})

test('ISS-28 SV15, K03, and S04 frontend pages are wired in AppRoutes and render exception workflows', () => {
  const routes = readFrontend('routes/AppRoutes.tsx')
  const sv15 = readFrontend('pages/groupResearch/StudentExceptionRequestsPage.tsx')
  const k03 = readFrontend('pages/groupResearch/FacultyExceptionApprovalPage.tsx')
  const s04 = readFrontend('pages/groupResearch/TopicDetailPage.tsx')
  const gvPage = readFrontend('pages/groupResearch/SupervisorApprovalPage.tsx')

  assert.match(routes, /\/sinhvien\/exception-requests/)
  assert.match(routes, /\/khoa\/approvals\/registration-restrictions/)
  assert.match(routes, /\/topics\/:topicId/)

  assert.match(sv15, /Yêu cầu ngoại lệ sau khi khóa \(SV15\)/)
  assert.match(sv15, /Bảng so sánh giá trị Trước và Sau/)

  assert.match(k03, /Xử lý ngoại lệ &amp; Hạn chế đăng ký \(K03\)/)
  assert.match(k03, /So sánh giá trị Trước và Sau khi áp dụng/)
  assert.match(k03, /Phê duyệt &amp; Khóa lại/)
  assert.match(k03, /Từ chối yêu cầu/)

  assert.match(s04, /Chi tiết đề tài nghiên cứu \(S04\)/)
  assert.match(s04, /Gửi yêu cầu ngoại lệ cho đề tài \(S04\)/)
  assert.match(gvPage, /Gửi yêu cầu ngoại lệ sau khi đề tài đã khóa/)
})

test('ISS-28 seed script populates yeucau, detai, thanhviennhom, vaitrogiangvien, nhomsinhvien, and nhatkyhethong', () => {
  const seed = readRoot('scripts/seed_xu_ly_ngoai_le.sql')
  for (const table of ['yeucau', 'detai', 'thanhviennhom', 'vaitrogiangvien', 'nhomsinhvien', 'nhatkyhethong']) {
    assert.ok(seed.includes(table), `Missing table ${table} in seed_xu_ly_ngoai_le.sql`)
  }
  for (const kind of ['RutNhom', 'RutDeTai', 'DoiGVHD', 'DoiThanhVien', 'DoiChuNhiem', 'DoiTenDeTai']) {
    assert.ok(seed.includes(`'${kind}'`), `Missing exception kind ${kind} in seed_xu_ly_ngoai_le.sql`)
  }
})
