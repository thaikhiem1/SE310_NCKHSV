/**
 * Route + menu installer for Research Operations, lecturer councils, student archive.
 * Does not replace complete AppRoutes.tsx or NavItems.ts; detects conflicting mappings.
 * Usage: node scripts/apply-research-operations-routes.cjs [--check]
 */
const fs = require('node:fs')
const path = require('node:path')
const root = process.cwd()
const routeFile = path.join(root, 'frontend/src/routes/AppRoutes.tsx')
const navFile = path.join(root, 'frontend/src/components/layout/NavItems.ts')
const check = process.argv.includes('--check')
const read = file => { if (!fs.existsSync(file)) throw new Error(`Thiếu file: ${file}. Chạy từ root repository.`); return fs.readFileSync(file, 'utf8') }
let source = read(routeFile)
let nav = read(navFile)

const imports = [
  'FacultyProgressPage', 'FacultyDefensePage', 'FacultyAcceptancePage',
  'LecturerAvailabilityPage', 'ArchiveLookupPage',
  'LecturerCouncilPage', 'StudentArchiveOutputsPage',
].map(name => `import ${name} from '../pages/operations/${name}'`)

const mappings = [
  ['admin', '/admin/archive', '<ArchiveLookupPage />'],
  ['khoa', '/khoa/progress/progress-midterm', '<FacultyProgressPage mode="progress" />'],
  ['khoa', '/khoa/progress/defense-eligibility', '<FacultyProgressPage mode="eligibility" />'],
  ['khoa', '/khoa/defense/council-formation', '<FacultyDefensePage mode="committees" />'],
  ['khoa', '/khoa/defense/scheduling', '<FacultyDefensePage mode="scheduling" />'],
  ['khoa', '/khoa/defense/schedule-exceptions', '<FacultyDefensePage mode="exceptions" />'],
  ['khoa', '/khoa/archive-acceptance', '<FacultyAcceptancePage />'],
  ['giangvien', '/giangvien/council/council-scoring', '<LecturerCouncilPage mode="scoring" />'],
  ['giangvien', '/giangvien/council/council-finalize', '<LecturerCouncilPage mode="finalize" />'],
  ['giangvien', '/giangvien/council/defense-minutes', '<LecturerCouncilPage mode="minutes" />'],
  ['giangvien', '/giangvien/availability-schedule', '<LecturerAvailabilityPage />'],
  ['sinhvien', '/sinhvien/archive-outputs', '<StudentArchiveOutputsPage />'],
]

const navBlocks = [
  { role: 'admin', path: '/admin/archive', anchor: "  { label: 'Cấu hình kênh & template thông báo'", text: "  { label: 'Kho lưu trữ & tra cứu', to: '/admin/archive' },\n" },
  { role: 'khoa', path: '/khoa/progress', anchor: "  { label: 'Điểm & phúc khảo'", text: `  { label: 'Tiến độ & điều kiện bảo vệ', to: '/khoa/progress',
    tabs: [
      { code: 'K07', label: 'Tiến độ & giữa kỳ', path: 'progress-midterm' },
      { code: 'K08', label: 'Điều kiện bảo vệ', path: 'defense-eligibility' },
    ],
  },\n` },
  { role: 'khoa', path: '/khoa/defense', anchor: "  { label: 'Điểm & phúc khảo'", text: `  { label: 'Hội đồng & lịch bảo vệ', to: '/khoa/defense',
    tabs: [
      { code: 'K09', label: 'Thành lập Hội đồng', path: 'council-formation' },
      { code: 'K10', label: 'Lịch dự kiến & xếp lịch', path: 'scheduling' },
      { code: 'K11', label: 'Ngoại lệ lịch', path: 'schedule-exceptions' },
    ],
  },\n` },
  { role: 'khoa', path: '/khoa/archive-acceptance', anchor: "  { label: 'Cấu hình Đợt'", text: "  { label: 'Hồ sơ & nghiệm thu', to: '/khoa/archive-acceptance' },\n" },
  { role: 'giangvien', path: '/giangvien/council', anchor: "  { label: 'Phúc khảo'", text: `  { label: 'Hội đồng', to: '/giangvien/council',
    tabs: [
      { code: 'GV10', label: 'Nhập điểm', path: 'council-scoring' },
      { code: 'GV11', label: 'Chốt điểm', path: 'council-finalize' },
      { code: 'GV12', label: 'Biên bản & chỉnh sửa sau BV', path: 'defense-minutes' },
    ],
  },\n` },
  { role: 'giangvien', path: '/giangvien/availability-schedule', anchor: "  { label: 'Phúc khảo'", text: "  { label: 'Lịch rảnh & đổi lịch', to: '/giangvien/availability-schedule' },\n" },
  { role: 'sinhvien', path: '/sinhvien/archive-outputs', anchor: "  { label: 'Yêu cầu ngoại lệ'", text: "  { label: 'Hồ sơ lưu trữ', to: '/sinhvien/archive-outputs', title: 'Hồ sơ lưu trữ & sản phẩm đầu ra' },\n" },
]

function findBlock(text, regex, name) {
  const match = regex.exec(text)
  if (!match) throw new Error(`Không tìm thấy cấu trúc ${name} trong branch hiện tại. Chưa ghi đè; hãy merge router thủ công.`)
  return { start: match.index, end: regex.lastIndex, body: match[0] }
}
function hasRouteMap(text, role, route) {
  const re = new RegExp(`menuRoutes\\('/${role}',\\s*\\w+NavItems,\\s*\\{[\\s\\S]*?\\}\\)\\}`,'g')
  const block = findBlock(text, re, `menuRoutes(${role})`).body
  const pattern = new RegExp(`['\"]${route.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}['\"]\\s*:`)
  return { present: pattern.test(block), body: block }
}
function requireTab(text, parent, paths) {
  const p = text.indexOf(`to: '${parent}'`)
  if (p < 0) throw new Error(`Menu ${parent} không tồn tại sau khi ghép.`)
  const next = text.indexOf('  },', p)
  const segment = text.slice(p, next < 0 ? text.length : next + 4)
  for (const tab of paths) if (!segment.includes(`path: '${tab}'`))
    throw new Error(`Menu ${parent} thiếu tab '${tab}'. Cấu trúc đã tùy chỉnh: cần merge thủ công.`)
}

// Stage menu modifications in-memory, only write after validating both files.
for (const entry of navBlocks) {
  if (nav.includes(`to: '${entry.path}'`)) continue
  if (!nav.includes(entry.anchor)) throw new Error(`Thiếu mốc menu an toàn: ${entry.anchor}`)
  if (check) continue
  nav = nav.replace(entry.anchor, `${entry.text}${entry.anchor}`)
}
if (!check) {
  const k10Old = "{ code: 'K10', label: 'Xếp lịch tự động', path: 'scheduling' }"
  if (nav.includes(k10Old)) nav = nav.replace(k10Old, "{ code: 'K10', label: 'Lịch dự kiến & xếp lịch', path: 'scheduling' }")
  for (const [parent, paths] of [
    ['/khoa/progress', ['progress-midterm', 'defense-eligibility']],
    ['/khoa/defense', ['council-formation', 'scheduling', 'schedule-exceptions']],
    ['/giangvien/council', ['council-scoring', 'council-finalize', 'defense-minutes']],
  ]) requireTab(nav, parent, paths)
}

const anchor = "import RoleDashboardPage from '../pages/dashboard/RoleDashboardPage'"
if (!source.includes(anchor)) throw new Error('Không tìm thấy import RoleDashboardPage. Không thể ghép an toàn.')
for (const line of imports) {
  if (source.includes(line)) continue
  const file = path.join(root, 'frontend/src/pages/operations', line.match(/operations\/([^']+)/)[1] + '.tsx')
  if (!fs.existsSync(file)) throw new Error(`Thiếu trang ${file}. Giải nén đầy đủ ZIP trước khi ghép routes.`)
  if (!check) source = source.replace(anchor, `${anchor}\n${line}`)
}

for (const [role, route, jsx] of mappings) {
  const re = new RegExp(`menuRoutes\\('/${role}',\\s*\\w+NavItems,\\s*\\{[\\s\\S]*?\\}\\)\\}`,'g')
  const block = findBlock(source, re, `menuRoutes(${role})`)
  const line = `'${route}': ${jsx}`
  const generic = new RegExp(`['\"]${route.replace(/[.*+?^${}()|[\]\\]/g,'\\$&')}['\"]\\s*:`)
  if (generic.test(block.body)) {
    if (!block.body.includes(line)) throw new Error(`Route ${route} đã tồn tại nhưng đang ánh xạ khác. Không ghi đè.`)
    continue
  }
  if (check) continue
  const insertAt = block.start + block.body.lastIndexOf('})}')
  source = source.slice(0, insertAt) + `  ${line},\n        ` + source.slice(insertAt)
}
if (check) {
  const missingRoutes = mappings.filter(([r,p]) => !hasRouteMap(source,r,p).present).map(x=>x[1])
  const missingMenus = navBlocks.filter(e => !nav.includes(`to: '${e.path}'`)).map(e=>e.path)
  if (missingRoutes.length || missingMenus.length || imports.some(i=>!source.includes(i))) {
    console.error('Thiếu wiring: ', { missingRoutes, missingMenus, missingImports: imports.filter(i=>!source.includes(i)) })
    process.exitCode = 2
  } else console.log(`OK — Đã kết nối đủ ${mappings.length} routes và ${navBlocks.length} menu nhóm/mục.`)
} else {
  // Re-check after generating all the changes, before touching the repository.
  for (const [r,p] of mappings) if (!hasRouteMap(source,r,p).present) throw new Error(`Không thể ghép route ${p}`)
  if (source !== read(routeFile)) fs.writeFileSync(routeFile, source, 'utf8')
  if (nav !== read(navFile)) fs.writeFileSync(navFile, nav, 'utf8')
  console.log(`Đã kết nối ${mappings.length} routes cho Admin/Khoa/GV/SV; không thay Dashboard/Tài khoản.`)
}
