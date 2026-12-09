const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const jsxRuntime = require('react/jsx-runtime')

async function renderPanel() {
  const source = fs.readFileSync(path.join(__dirname, '../src/components/topics/TopicDetailPanel.tsx'), 'utf8')
  const { transformWithOxc } = await import('vite')
  const transformed = await transformWithOxc(source, 'TopicDetailPanel.tsx', { jsx: { runtime: 'automatic' } })
  const code = transformed.code
    .replace('import { useEffect, useRef } from "react";', 'const { useEffect, useRef } = require("react");')
    .replace('import { TopicStatusBadges } from "./TopicTable";', 'const { TopicStatusBadges } = require("./TopicTable");')
    .replace('import { jsx as _jsx, jsxs as _jsxs } from "react/jsx-runtime";', 'const { jsx: _jsx, jsxs: _jsxs } = require("react/jsx-runtime");')
    .replace('export default function TopicDetailPanel', 'exports.default = function TopicDetailPanel')
  const dialog = { open: false, showModal() { this.open = true } }
  const effects = []
  const module = { exports: {} }
  const localRequire = (name) => {
    if (name === 'react') return { useRef: () => ({ current: dialog }), useEffect: effect => effects.push(effect) }
    if (name === './TopicTable') return { TopicStatusBadges: () => null }
    if (name === 'react/jsx-runtime') return jsxRuntime
    throw new Error(`Unexpected import: ${name}`)
  }
  vm.runInNewContext(code, { exports: module.exports, require: localRequire })
  let closed = 0
  const footer = jsxRuntime.jsx('button', { disabled: true, children: 'Đăng ký đề tài' })
  const element = module.exports.default({
    topic: { tenDeTai: 'Đề tài thử', maDot: 1, moTa: 'Mô tả', mucTieu: 'Mục tiêu' },
    periodName: 'Đợt thử',
    onClose: () => { closed += 1 },
    footer,
  })
  return { element, dialog, effects, footer, closed: () => closed }
}

test('opens a modal with topic content and preserves the footer', async () => {
  const { element, dialog, effects, footer } = await renderPanel()
  assert.equal(element.type, 'dialog')
  assert.equal(element.props['aria-label'], 'Chi tiết đề tài')
  effects[0]()
  assert.equal(dialog.open, true)
  const children = element.props.children.props.children
  assert.equal(children[0].props.children[0].props.children, 'Đề tài thử')
  assert.equal(children[3], footer)
})

test('closes on backdrop, Escape, or close button, but not on an inside click', async () => {
  const { element, closed } = await renderPanel()
  const backdrop = { getBoundingClientRect: () => ({ left: 100, right: 400, top: 100, bottom: 400 }) }
  element.props.onClick({ target: {}, currentTarget: backdrop })
  assert.equal(closed(), 0)
  element.props.onClick({ target: backdrop, currentTarget: backdrop, clientX: 200, clientY: 200 })
  assert.equal(closed(), 0)
  element.props.onClick({ target: backdrop, currentTarget: backdrop, clientX: 50, clientY: 200 })
  assert.equal(closed(), 1)
  let prevented = false
  element.props.onCancel({ preventDefault: () => { prevented = true } })
  assert.equal(prevented, true)
  assert.equal(closed(), 2)
  element.props.children.props.children[0].props.children[1].props.onClick()
  assert.equal(closed(), 3)
})
