const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const read = file => fs.readFileSync(path.resolve(__dirname, '../src', file), 'utf8')
test('completion routes connect existing role navigation', () => {
  const routes = read('routes/AppRoutes.tsx')
  for (const route of ['/sinhvien/archive-outputs', '/giangvien/supervisor/output-confirmation', '/khoa/archive-acceptance', '/khoa/approvals/registration-restrictions', '/admin/archive']) assert.ok(routes.includes(route), route)
})
test('completion UI wires actions to backend and uploads multipart', () => {
  const page = read('pages/operations/CompletionWorkflowPage.tsx')
  const service = read('services/completionService.ts')
  for (const action of ['supervisor-review', 'faculty-review', 'accept', 'return-for-supplement', 'fail-overdue']) { assert.ok(page.includes(action)); assert.ok(service.includes(action)) }
  assert.match(page, /new FormData\(/); assert.match(service, /api\.post/); assert.match(page, /completionService\.complete/); assert.match(page, /completionService\.extend/)
})
test('ban exemption and downloads use authenticated API', () => {
  assert.match(read('pages/operations/RegistrationBansPanel.tsx'), /completionService\.exempt/)
  assert.match(read('services/completionService.ts'), /responseType: 'blob'/)
})
test('archive technical index UI and API client are connected', () => {
  const page = read('pages/operations/ArchiveLookupPage.tsx')
  const panel = read('pages/operations/ArchiveIndexPanel.tsx')
  const client = read('services/completionService.ts')
  assert.match(page, /user\.role === 3 && <ArchiveIndexPanel/)
  for (const method of ['archiveIndex', 'saveArchiveIndex', 'deleteArchiveIndex']) {
    assert.ok(panel.includes(`completionService.${method}`)); assert.ok(client.includes(method))
  }
  assert.match(page, /field: areaFilter/)
})
test('archive details and export honor permission flags', () => {
  const page = read('pages/operations/ArchiveLookupPage.tsx')
  assert.match(page, /user && t\.canViewDetail/)
  assert.match(page, /user\.role === 2 \|\| user\.role === 3/)
  assert.match(page, /completionService\.exportArchive/)
  assert.match(read('pages/operations/CompletionWorkflowPage.tsx'), /mode !== 'admin' && detail\.actions\.complete/)
})
test('resubmission preserves evidence and accepts legacy aliases', () => {
  const page = read('pages/operations/CompletionWorkflowPage.tsx')
  assert.match(page, /outputEvidence\(p\.minhChung\)\.loaiHoSo/)
  assert.match(page, /bao_cao_cuoi_ky/)
  assert.match(page, /source_code/)
  assert.match(page, /detail\.maDeTai === selected/)
})
test('backend archive index and export routes are restricted', () => {
  const backend = file => fs.readFileSync(path.resolve(__dirname, '../../backend/NckhManagement.Api', file), 'utf8')
  const index = backend('Controllers/ArchiveIndexController.cs')
  assert.match(index, /\[Authorize\(Roles = "Admin"\)\]/)
  assert.match(index, /HttpPut/); assert.match(index, /HttpDelete/)
  assert.match(index, /db\.ChiMucLuuTrus\.Remove\(row\)/)
  assert.doesNotMatch(index, /db\.DeTais\.Remove/)
  const ctrl = backend('Controllers/CompletionController.cs')
  assert.match(ctrl, /HttpGet\("topics\/\{id:int\}\/export"\)\]\s*\[Authorize\(Roles = "Khoa,Admin"\)\]/)
  assert.match(backend('Services/Completion/CompletionArchiveExport.cs'), /FileOptions\.DeleteOnClose/)
})
