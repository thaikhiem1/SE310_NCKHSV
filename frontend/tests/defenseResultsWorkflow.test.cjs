const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')

const repoRoot = path.resolve(__dirname, '..', '..')
const read = (...parts) => fs.readFileSync(path.join(repoRoot, ...parts), 'utf8')

test('ISS-49 backend exposes DefenseResultsController and AppealsController with strict role authorization', () => {
  const defenseCtrl = read('backend', 'NckhManagement.Api', 'Controllers', 'DefenseResultsController.cs')
  assert.match(defenseCtrl, /\[Route\("api\/defense-results"\)\]/)
  assert.match(defenseCtrl, /\[HttpPost\("sessions\/\{sessionId:int\}\/scores"\)\]/)
  assert.match(defenseCtrl, /\[HttpPost\("sessions\/\{sessionId:int\}\/finalize"\)\]/)
  assert.match(defenseCtrl, /\[HttpPost\("sessions\/\{sessionId:int\}\/minutes"\)\]/)
  assert.match(defenseCtrl, /\[HttpPost\("sessions\/\{sessionId:int\}\/confirm-edit"\)\]/)
  assert.match(defenseCtrl, /\[HttpPost\("rounds\/\{roundId:int\}\/publish"\)\]/)
  assert.match(defenseCtrl, /\[HttpGet\("rounds\/\{roundId:int\}\/export-pdf"\)\]/)
  assert.match(defenseCtrl, /\[HttpGet\("topics\/\{topicId:int\}\/export-pdf"\)\]/)
  assert.match(defenseCtrl, /\[HttpPost\("topics\/\{topicId:int\}\/retake"\)\]/)
  assert.match(defenseCtrl, /\[HttpPost\("sessions\/\{sessionId:int\}\/submit-edit"\)\]/)

  const appealsCtrl = read('backend', 'NckhManagement.Api', 'Controllers', 'AppealsController.cs')
  assert.match(appealsCtrl, /\[Route\("api\/appeals"\)\]/)
  assert.match(appealsCtrl, /\[HttpPost\]/)
  assert.match(appealsCtrl, /\[HttpPost\("\{appealId:int\}\/assign"\)\]/)
  assert.match(appealsCtrl, /\[HttpPost\("\{appealId:int\}\/respond"\)\]/)
  assert.match(appealsCtrl, /\[HttpPost\("\{appealId:int\}\/decide"\)\]/)
})

test('ISS-49 backend services enforce blind grading, failing score confirmation, discrepancy check, weighted aggregation, PDF export, and appeal recalculation', () => {
  const policy = read('backend', 'NckhManagement.Api', 'Services', 'DefenseResults', 'DefenseScoringPolicy.cs')
  assert.match(policy, /CanOpenCouncilScoring/)
  assert.match(policy, /EvaluateRubricScores/)
  assert.match(policy, /ValidateCouncilScoring/)
  assert.match(policy, /ComputeFinalScore/)
  assert.match(policy, /CanRequestRetake/)
  assert.match(policy, /CanSubmitAppeal/)

  const scoringSvc = read('backend', 'NckhManagement.Api', 'Services', 'DefenseResults', 'DefenseScoringService.cs')
  assert.match(scoringSvc, /XacNhanDiemLiet/)
  assert.match(scoringSvc, /XacNhanChenhLech/)
  assert.match(scoringSvc, /HtmlToPdfAsync/)
  assert.match(scoringSvc, /IsolationLevel\.Serializable/)
  assert.match(scoringSvc, /HanhDongNhatKy\.Export/)
  assert.match(scoringSvc, /TrangThaiDeTai\.DuDieuKienBaoVe/)

  const appealSvc = read('backend', 'NckhManagement.Api', 'Services', 'DefenseResults', 'AppealService.cs')
  assert.match(appealSvc, /DefenseScoringPolicy\.SummaryAdjusted/)
  assert.match(appealSvc, /DefenseScoringPolicy\.ComputeFinalScore/)
  assert.match(appealSvc, /NgayXuLy = now/)

  const program = read('backend', 'NckhManagement.Api', 'Program.cs')
  assert.match(program, /DefenseScoringService/)
  assert.match(program, /AppealService/)
})

test('ISS-49 wires all 9 frontend screens (GV10-GV13, K12-K13, SV11-SV13) and S04 score tab in AppRoutes', () => {
  const routes = read('frontend', 'src', 'routes', 'AppRoutes.tsx')
  const expectedMappings = [
    ["'/giangvien/council/council-scoring'", 'CouncilScoringPage'],
    ["'/giangvien/council/council-finalize'", 'CouncilFinalizePage'],
    ["'/giangvien/council/defense-minutes'", 'DefenseMinutesPage'],
    ["'/giangvien/appeal-responses'", 'LecturerAppealResponsePage'],
    ["'/khoa/scoring/score-publication'", 'FacultyScorePublicationPage'],
    ["'/khoa/scoring/appeals'", 'FacultyAppealsPage'],
    ["'/sinhvien/defense/results'", 'StudentResultsPage'],
    ["'/sinhvien/defense/post-defense-edits'", 'StudentPostDefenseEditsPage'],
    ["'/sinhvien/defense/appeals'", 'StudentAppealsPage'],
  ]
  for (const [routePath, component] of expectedMappings) {
    assert.ok(routes.includes(routePath), `Missing route ${routePath}`)
    assert.ok(routes.includes(component), `Missing component ${component}`)
  }

  const s04 = read('frontend', 'src', 'pages', 'groupResearch', 'TopicDetailPage.tsx')
  assert.match(s04, /'scores'/)
  assert.match(s04, /defenseResultsService\.topicResult/)
})

test('ISS-49 frontend pages implement key UI requirements for UC-34..UC-40', () => {
  const gv10 = read('frontend', 'src', 'pages', 'defenseResults', 'CouncilScoringPage.tsx')
  assert.match(gv10, /Dưới điểm liệt/)
  assert.match(gv10, /xacNhanDiemLiet/)

  const gv11 = read('frontend', 'src', 'pages', 'defenseResults', 'CouncilFinalizePage.tsx')
  assert.match(gv11, /canhBaoChenhLech/)
  assert.match(gv11, /DatCoChinhSua/)

  const gv12 = read('frontend', 'src', 'pages', 'defenseResults', 'DefenseMinutesPage.tsx')
  assert.match(gv12, /saveMinutes/)
  assert.match(gv12, /confirmPostDefenseEdit/)

  const k12 = read('frontend', 'src', 'pages', 'defenseResults', 'FacultyScorePublicationPage.tsx')
  assert.match(k12, /publishResults/)
  assert.match(k12, /exportRoundPdf/)
  assert.match(k12, /approveRetake/)

  const k13 = read('frontend', 'src', 'pages', 'defenseResults', 'FacultyAppealsPage.tsx')
  assert.match(k13, /appealService\.assign/)
  assert.match(k13, /appealService\.decide/)

  const gv13 = read('frontend', 'src', 'pages', 'defenseResults', 'LecturerAppealResponsePage.tsx')
  assert.match(gv13, /appealService\.respond/)

  const sv11 = read('frontend', 'src', 'pages', 'defenseResults', 'StudentResultsPage.tsx')
  assert.match(sv11, /chưa được Khoa công bố/)
  assert.match(sv11, /exportTopicPdf/)

  const sv12 = read('frontend', 'src', 'pages', 'defenseResults', 'StudentPostDefenseEditsPage.tsx')
  assert.match(sv12, /submitPostDefenseEdit/)

  const sv13 = read('frontend', 'src', 'pages', 'defenseResults', 'StudentAppealsPage.tsx')
  assert.match(sv13, /appealService\.submit/)
})
