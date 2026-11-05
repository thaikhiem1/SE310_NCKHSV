const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const ts = require('typescript')

function loadWithResponse(getResponse) {
  const source = fs.readFileSync(path.join(__dirname, '../src/services/registrationService.ts'), 'utf8')
  const output = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 },
  }).outputText
  const api = { get: async () => ({ data: getResponse() }), post: async () => ({ data: getResponse() }),
    patch: async () => ({ data: getResponse() }), put: async () => ({}), delete: async () => ({}) }
  const module = { exports: {} }
  vm.runInNewContext(output, { require: name => {
    if (name === './api') return { api }
    throw new Error(`Unexpected dependency ${name}`)
  }, module, exports: module.exports })
  return module.exports.registrationService
}

const registration = {
  maDot: 2, tenDot: 'Nghiên cứu 2026', trangThai: 'Nhap', daKhoaCauHinh: false,
  ngayBatDau: '2026-11-04T00:00:00Z', ngayKetThuc: '2026-12-04T00:00:00Z',
}

test('loads a valid registration list', async () => {
  const service = loadWithResponse(() => ({ items: [registration], total: 1, page: 1 }))
  const result = await service.list()
  assert.equal(result.items[0].maDot, 2)
})

test('rejects an HTML fallback instead of crashing the registration list', async () => {
  const service = loadWithResponse(() => '<html>Vite fallback</html>')
  await assert.rejects(service.list(), /không đúng định dạng/)
})

test('rejects a malformed registration item', async () => {
  const service = loadWithResponse(() => ({ items: [{ invalid: true }], total: 1 }))
  await assert.rejects(service.list(), /không đúng định dạng/)
})

test('accepts an empty configuration before editing', async () => {
  const service = loadWithResponse(() => ({ duLieu: null, daKhoaCauHinh: false, trangThai: 'Nhap' }))
  assert.equal((await service.wizard(2)).duLieu, null)
})

test('rejects malformed configuration responses', async () => {
  const service = loadWithResponse(() => '<html>not found</html>')
  await assert.rejects(service.wizard(2), /cấu hình đợt/)
})

test('accepts a valid configuration validation result', async () => {
  const service = loadWithResponse(() => ({ hopLe: true, loi: {} }))
  assert.equal((await service.validate(2)).hopLe, true)
})

test('rejects malformed configuration validation results', async () => {
  const service = loadWithResponse(() => ({ unexpected: 'broken' }))
  await assert.rejects(service.validate(2), /kết quả kiểm tra/)
})
