const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const read = (file) => fs.readFileSync(path.resolve(__dirname, '../src', file), 'utf8')

test('student routes separate groups, invitations and topic proposals', () => {
  const routes = read('routes/AppRoutes.tsx')
  for (const page of ['group-topic/my-group', 'group-topic/invitations', 'group-topic/proposals', 'group-topic/topics']) {
    assert.ok(routes.includes(page), `${page} was not wired`)
  }
})

test('lecturer approval and faculty/admin monitoring are role-scoped', () => {
  const routes = read('routes/AppRoutes.tsx')
  assert.match(routes, /giangvien\/supervisor\/group-proposals/)
  assert.match(routes, /khoa\/approvals\/topic-approval/)
  assert.match(routes, /khoa\/groups-overview/)
  assert.match(routes, /admin\/groups-overview/)
})

test('faculty topic approval page supports single and batch approval, revision request, rejection, and lock status', () => {
  const page = read('pages/groupResearch/FacultyTopicApprovalPage.tsx')
  assert.match(page, /topicApprovalService\.approve/)
  assert.match(page, /topicApprovalService\.batchApprove/)
  assert.match(page, /topicApprovalService\.requestRevision/)
  assert.match(page, /topicApprovalService\.reject/)
  assert.match(page, /khoaNhomVaGVHD/)
  assert.match(page, /khoaTenDeTai/)
})

test('student and lecturer requests use shared authenticated API', () => {
  const service = read('services/groupResearchService.ts')
  assert.match(service, /import \{ api \} from '\.\/api'/)
  for (const url of [
    '/group-invitations',
    '/topic-proposals',
    '/supervisors',
    '/groups',
    '/faculty-decision',
    '/faculty-batch-approve',
    '/resubmissions',
  ]) {
    assert.ok(service.includes(url), `Missing API ${url}`)
  }
  assert.doesNotMatch(service, /localStorage\.getItem\('admin'/)
})
