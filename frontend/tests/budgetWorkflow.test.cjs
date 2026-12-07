const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')

const root = path.resolve(__dirname, '..')
const read = (rel) => fs.readFileSync(path.join(root, rel), 'utf8')

test('Budget routes and navigation items are wired for all 4 roles', () => {
  const routes = read('src/routes/AppRoutes.tsx')
  const nav = read('src/components/layout/NavItems.ts')
  const page = read('src/pages/budget/BudgetManagementPage.tsx')
  const service = read('src/services/budgetService.ts')

  assert.match(routes, /\/admin\/budget-config/)
  assert.match(routes, /\/khoa\/budget/)
  assert.match(routes, /\/giangvien\/supervisor\/budget/)
  assert.match(routes, /\/sinhvien\/budget/)

  assert.match(nav, /budget-config/)
  assert.match(nav, /GV15/)
  assert.match(nav, /\/sinhvien\/budget/)
  assert.match(nav, /\/khoa\/budget/)

  assert.match(page, /Cấu hình định mức kinh phí/)
  assert.match(page, /Lịch sử tạm ứng/)
  assert.match(page, /Xuất báo cáo kinh phí Đợt/)
  assert.match(page, /Tải bảng quyết toán PDF/)
  assert.match(service, /const root = '\/budget'/)
  assert.match(service, /\$\{root\}\/topics/)
  assert.match(service, /export-pdf/)
  assert.match(service, /disburse/)
})
