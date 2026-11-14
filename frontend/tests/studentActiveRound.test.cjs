const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const read = file => fs.readFileSync(path.resolve(__dirname, '../src', file), 'utf8')
const backend = fs.readFileSync(path.resolve(__dirname, '../../backend/NckhManagement.Api/Services/GroupResearch/GroupResearchService.cs'), 'utf8')

test('active round is selected by activation state, not by total round dates', () => {
  const section = backend.split('public Task<RoundChoice[]> ActiveRoundsAsync')[1].split('public async Task<GroupView[]>')[0]
  assert.match(section, /TrangThaiDotDangKy\.DaKichHoat/)
  assert.doesNotMatch(section, /NgayBatDau\s*[<>=]/)
  assert.doesNotMatch(section, /NgayKetThuc\s*[<>=]/)
  assert.match(backend, /EnsureRegistrationWindowAsync/)
})

test('student group tabs show one active round or a clear absence/error', () => {
  const tab = read('components/layout/TabbedLayout.tsx')
  const banner = read('pages/groupResearch/StudentActiveRound.tsx')
  assert.match(tab, /base === '\/sinhvien\/group-topic'/)
  assert.match(tab, /StudentActiveRoundProvider/)
  assert.match(banner, /groupResearchService\.rounds\(\)/)
  assert.match(banner, /active\[0\] \?\? null/)
  assert.match(banner, /Hiện không có đợt nghiên cứu nào đang kích hoạt/)
  assert.match(banner, /Không thể xác định đợt đang kích hoạt/)
})

test('group creation and posted topics use current active round without round selector', () => {
  const groups = read('pages/groupResearch/GroupManagementPage.tsx')
  const topics = read('pages/groupResearch/PostedTopicsPage.tsx')
  for (const source of [groups, topics]) {
    assert.match(source, /activeRound\?\.maDot \?\? 0/)
    assert.doesNotMatch(source, /setRoundId/)
    assert.doesNotMatch(source, /rounds\.map/)
  }
  assert.match(groups, /createGroup\(roundId\)/)
  assert.match(topics, /postedTopics\(roundId\)/)
  assert.match(topics, /g\.maDot === roundId/)
})

test('new proposals only offer groups in the active round', () => {
  const proposals = read('pages/groupResearch/TopicProposalPage.tsx')
  assert.match(proposals, /g\.maDot === currentRoundId/)
  assert.match(proposals, /disabled=\{working \|\| roundLoading \|\| !withinRoundDates/)
})
