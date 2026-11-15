const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const ts = require('typescript')

const read = (name) => fs.readFileSync(path.join(__dirname, '../src', name), 'utf8')

test('changed TSX files have no syntax errors', () => {
  for (const name of [
    'routes/AppRoutes.tsx',
    'layouts/AdminLayout.tsx',
    'components/layout/AdminSidebar.tsx',
    'pages/registrations/RegistrationListPage.tsx',
    'pages/registrations/RegistrationConfigurationSelectionPage.tsx',
  ]) {
    const parsed = ts.createSourceFile(name, read(name), ts.ScriptTarget.Latest, true, ts.ScriptKind.TSX)
    assert.equal(parsed.parseDiagnostics.length, 0, `${name}: ${parsed.parseDiagnostics.map(d => d.messageText).join('; ')}`)
  }
})

test('configuration menu shows its own selection page, not the registration table', () => {
  const routes = read('routes/AppRoutes.tsx')
  const select = read('pages/registrations/RegistrationConfigurationSelectionPage.tsx')
  assert.match(routes, /path="round-config" element=\{<RegistrationConfigurationSelectionPage \/>\}/)
  assert.match(select, /Vui lòng chọn đợt cần cấu hình/)
  assert.match(select, /to="\/admin\/rounds"/)
  assert.doesNotMatch(select, /registrationService|<table/)
})

test('registration list opens the configuration flow under the configuration menu', () => {
  const list = read('pages/registrations/RegistrationListPage.tsx')
  const routes = read('routes/AppRoutes.tsx')
  assert.match(list, /to=\{`\/admin\/round-config\/\$\{item\.maDot\}`\}/)
  assert.match(routes, /path="round-config\/:id" element=\{<RegistrationConfigurationPage \/>\}/)
  assert.doesNotMatch(list, /configurationMode/)
})

test('old configuration bookmarks redirect and keep the selected registration ID', () => {
  const routes = read('routes/AppRoutes.tsx')
  assert.match(routes, /path="rounds\/:id\/configuration" element=\{<LegacyRegistrationConfigurationRedirect \/>\}/)
  assert.match(routes, /`\/admin\/round-config\/\$\{id\}`/)
  assert.match(routes, /replace\s*\/>/)
})

test('navigation highlights only the applicable menu entry', () => {
  const sidebar = read('components/layout/AdminSidebar.tsx')
  const layout = read('layouts/AdminLayout.tsx')
  assert.match(sidebar, /end=\{item\.to === '\/admin\/rounds'\}/)
  assert.match(layout, /pathname === item\.to \|\| pathname\.startsWith\(`\$\{item\.to\}\/`\)/)
})
