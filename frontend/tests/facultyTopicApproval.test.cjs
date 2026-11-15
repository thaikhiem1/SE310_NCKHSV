const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')

const readFrontend = (file) => fs.readFileSync(path.resolve(__dirname, '../src', file), 'utf8')
const readBackend = (file) =>
  fs.readFileSync(path.resolve(__dirname, '../../backend/NckhManagement.Api', file), 'utf8')
const readRoot = (file) => fs.readFileSync(path.resolve(__dirname, '../..', file), 'utf8')

test('ISS-27 backend controller is restricted to Khoa role and exposes list, single, and batch endpoints', () => {
  const controller = readBackend('Controllers/FacultyTopicApprovalsController.cs')
  assert.match(controller, /\[Route\("api\/faculty\/topic-approvals"\)\]/)
  assert.match(controller, /\[Authorize\(Roles = "Khoa"\)\]/)
  assert.match(controller, /\[HttpPost\("\{topicId:int\}\/approve"\)\]/)
  assert.match(controller, /\[HttpPost\("\{topicId:int\}\/request-revision"\)\]/)
  assert.match(controller, /\[HttpPost\("\{topicId:int\}\/reject"\)\]/)
  assert.match(controller, /\[HttpPost\("batch-approve"\)\]/)
})

test('ISS-27 approval locks group and supervisor without locking title, and initializes document & comment workspace', () => {
  const policy = readBackend('Services/TopicApprovals/TopicApprovalPolicy.cs')
  const service = readBackend('Services/TopicApprovals/TopicApprovalService.cs')

  assert.match(policy, /LockGroupAndSupervisor:\s*true/)
  assert.match(policy, /LockTopicTitle:\s*false/)
  assert.match(policy, /InitializeWorkspace:\s*true/)
  assert.match(policy, /CreateAcademicRestriction:\s*false/)

  assert.match(service, /InitializeWorkspaceAsync/)
  assert.match(service, /db\.TaiLieus\.Add/)
  assert.match(service, /db\.BinhLuans\.Add/)
})

test('ISS-27 batch approval processes each topic independently so one failure does not break others', () => {
  const service = readBackend('Services/TopicApprovals/TopicApprovalService.cs')
  assert.match(service, /foreach\s*\(var topicId in ids\)/)
  assert.match(service, /await tx\.RollbackAsync\(ct\)/)
  assert.match(service, /ThanhCong:\s*true/)
  assert.match(service, /ThanhCong:\s*false/)
})

test('ISS-27 K02 screen renders per-topic batch approval results, workspace state, and reason validation', () => {
  const page = readFrontend('pages/groupResearch/FacultyTopicApprovalPage.tsx')
  const service = readFrontend('services/topicApprovalService.ts')

  assert.match(service, /\/faculty\/topic-approvals/)
  assert.match(service, /\/faculty\/topic-approvals\/batch-approve/)

  assert.match(page, /batchResult/)
  assert.match(page, /Kết quả duyệt hàng loạt từng đề tài/)
  assert.match(page, /Không gian Tài liệu & Bình luận/)
  assert.match(page, /Phê duyệt & Khóa Nhóm\/GVHD/)
  assert.match(page, /Yêu cầu chỉnh sửa/)
  assert.match(page, /Từ chối đề tài/)
})

test('ISS-27 seed script seeds multiple topics in ChoKhoaDuyet state across detai, nhomsinhvien, vaitrogiangvien, thanhviennhom', () => {
  const seed = readRoot('scripts/seed_khoa_duyet_de_tai.sql')
  for (const table of ['detai', 'nhomsinhvien', 'vaitrogiangvien', 'thanhviennhom']) {
    assert.ok(seed.includes(table), `Missing table ${table} in seed script`)
  }
  assert.match(seed, /'ChoKhoaDuyet'/)
})
