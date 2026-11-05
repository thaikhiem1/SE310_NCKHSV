import { useState } from 'react'
import {
  CHANGE_GROUPS, type ChangeGroup,
} from '../../types/configChangeRequest'
import {
  MILESTONES, RUBRIC_NAMES, type Milestone, type RegistrationWizard, type Rules,
} from '../../types/registrations'
import { localInputValue } from '../../pages/registrations/uiHelpers'
import { RULE_LABELS, WEIGHT_LABELS, diffWizard, fmtDate } from '../../utils/wizardDiff'

type WizardChangeEditorProps = {
  /** Cấu hình đang áp dụng (đã khóa) — làm mốc so sánh. */
  base: RegistrationWizard
  /** Bản đang soạn. */
  value: RegistrationWizard
  onChange: (next: RegistrationWizard) => void
  /** Thời điểm hiện tại (ms); mốc có hạn chót trước thời điểm này bị khóa không cho sửa. */
  now: number
}

const inputClass =
  'w-full rounded-lg border border-gray-200 bg-white px-3 py-2.5 text-base text-ink focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20 disabled:bg-page disabled:text-pending'

const same = (a: unknown, b: unknown) => JSON.stringify(a) === JSON.stringify(b)
const toIsoOrNull = (value: string): string | null => {
  const date = new Date(value)
  return value && !Number.isNaN(date.getTime()) ? date.toISOString() : null
}

type FieldProps = {
  label: string
  hint: string
  changed: boolean
  onRevert: () => void
  children: React.ReactNode
}

/** Một trường: hiện giá trị hiện tại bên dưới, tô nổi khi đã sửa và cho hoàn tác. */
function Field({ label, hint, changed, onRevert, children }: FieldProps) {
  return (
    <div className={`rounded-xl border p-3 ${changed ? 'border-warning bg-warning/10' : 'border-transparent'}`}>
      <div className="mb-1 flex items-center justify-between gap-2">
        <span className="text-sm font-semibold text-pending">{label}</span>
        {changed && (
          <span className="flex items-center gap-2 text-sm">
            <span className="rounded-full bg-warning/30 px-2 py-0.5 font-bold">Đã sửa</span>
            <button type="button" onClick={onRevert} className="font-semibold text-primary underline">Hoàn tác</button>
          </span>
        )}
      </div>
      {children}
      <p className="mt-1 text-sm text-pending">Hiện tại: {hint}</p>
    </div>
  )
}

export default function WizardChangeEditor({ base, value, onChange, now }: WizardChangeEditorProps) {
  const [tab, setTab] = useState<ChangeGroup>('mocThoiGian')
  const [docsText, setDocsText] = useState(value.module.danhMucHoSoBatBuoc.join(', '))

  const diff = diffWizard(base, value)
  const countOf = (group: ChangeGroup) => diff.filter(item => item.nhom === group).length
  const update = (recipe: (draft: RegistrationWizard) => RegistrationWizard) => onChange(recipe(value))

  const setRule = (key: keyof Rules, next: number | null) =>
    update(w => ({ ...w, quyTac: { ...w.quyTac, [key]: next } }))
  const numberInput = (current: number | null, set: (v: number | null) => void, extra?: { min?: number; max?: number }) => (
    <input
      type="number" step="0.01" min={extra?.min ?? 0} max={extra?.max} className={inputClass}
      value={current ?? ''} onChange={e => set(e.target.value === '' ? null : Number(e.target.value))}
    />
  )

  const setMilestone = (code: string, patch: Partial<Milestone>) =>
    update(w => ({ ...w, mocThoiGian: w.mocThoiGian.map(m => (m.loaiMoc === code ? { ...m, ...patch } : m)) }))
  const revertMilestone = (code: string) => {
    const original = base.mocThoiGian.find(m => m.loaiMoc === code)
    if (original) setMilestone(code, original)
  }

  return (
    <section className="rounded-2xl border border-gray-200 bg-white shadow-sm">
      <div role="tablist" aria-label="Nhóm cấu hình" className="grid grid-cols-2 gap-2 border-b border-gray-200 p-3 lg:grid-cols-4">
        {CHANGE_GROUPS.map((group, index) => (
          <button
            key={group.key}
            type="button"
            role="tab"
            aria-selected={tab === group.key}
            onClick={() => setTab(group.key)}
            className={`flex items-center justify-between gap-2 rounded-xl border p-3 text-left transition-colors ${
              tab === group.key ? 'border-primary bg-primary text-white' : 'border-gray-200 bg-white hover:border-primary'
            }`}
          >
            <span>
              <span className="block text-sm opacity-80">Bước {index + 1}</span>
              <span className="text-base font-semibold">{group.label}</span>
            </span>
            {countOf(group.key) > 0 && (
              <span className={`rounded-full px-2.5 py-0.5 text-sm font-bold ${tab === group.key ? 'bg-white text-primary' : 'bg-warning text-ink'}`}>
                {countOf(group.key)}
              </span>
            )}
          </button>
        ))}
      </div>

      <div className="p-4 sm:p-6">
        {tab === 'mocThoiGian' && (
          <div className="space-y-4">
            <p className="text-base text-pending">
              Mốc đã qua hạn chót bị khóa để không làm sai lệch dữ liệu đã phát sinh. Chỉ sửa được mốc chưa đến hạn.
            </p>
            <div className="overflow-x-auto">
              <table className="w-full min-w-[760px] text-left text-base">
                <thead>
                  <tr className="bg-page text-sm font-semibold text-pending">
                    <th className="rounded-l-lg px-3 py-3">Mốc nghiệp vụ</th>
                    <th className="px-3 py-3">Thời điểm mở (nếu có)</th>
                    <th className="px-3 py-3">Hạn chót</th>
                    <th className="px-3 py-3">Bắt buộc</th>
                    <th className="rounded-r-lg px-3 py-3">Hiện tại</th>
                  </tr>
                </thead>
                <tbody>
                  {value.mocThoiGian.map(m => {
                    const original = base.mocThoiGian.find(x => x.loaiMoc === m.loaiMoc)
                    const locked = !!original && !!original.hanChot && new Date(original.hanChot).getTime() < now
                    const changed = !same(original, m)
                    const name = MILESTONES.find(([code]) => code === m.loaiMoc)?.[1] ?? m.loaiMoc
                    return (
                      <tr key={m.loaiMoc} className={`border-b border-gray-200 ${changed ? 'bg-warning/10' : ''}`}>
                        <td className="px-3 py-3 font-medium">
                          {name}
                          {locked && <span className="ml-2 rounded-full bg-pending/15 px-2 py-0.5 text-sm text-pending">Đã qua</span>}
                          {!original && <span className="ml-2 rounded-full bg-primary-soft px-2 py-0.5 text-sm text-primary">Mới</span>}
                          {changed && original && (
                            <button type="button" onClick={() => revertMilestone(m.loaiMoc)} className="ml-2 text-sm font-semibold text-primary underline">
                              Hoàn tác
                            </button>
                          )}
                        </td>
                        <td className="px-3 py-3">
                          <input
                            type="datetime-local" className={inputClass} disabled={locked}
                            aria-label={`Mở ${name}`} value={localInputValue(m.thoiGianBatDau)}
                            onChange={e => setMilestone(m.loaiMoc, { thoiGianBatDau: toIsoOrNull(e.target.value) })}
                          />
                        </td>
                        <td className="px-3 py-3">
                          <input
                            type="datetime-local" className={inputClass} disabled={locked}
                            aria-label={`Hạn chót ${name}`} value={localInputValue(m.hanChot)}
                            onChange={e => setMilestone(m.loaiMoc, { hanChot: toIsoOrNull(e.target.value) })}
                          />
                        </td>
                        <td className="px-3 py-3">
                          <input
                            type="checkbox" className="size-5 accent-primary" aria-label={`Bắt buộc ${name}`}
                            checked={m.batBuoc} disabled={locked || m.loaiMoc === 'DangKyDeTai'}
                            onChange={e => setMilestone(m.loaiMoc, { batBuoc: e.target.checked })}
                          />
                        </td>
                        <td className="px-3 py-3 text-sm text-pending">{original ? fmtDate(original.hanChot) : 'Chưa có mốc'}</td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {tab === 'quyTac' && (
          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
            {(Object.keys(RULE_LABELS) as (keyof Rules)[]).map(key => (
              <Field
                key={key} label={RULE_LABELS[key]} hint={String(base.quyTac[key] ?? '—')}
                changed={value.quyTac[key] !== base.quyTac[key]} onRevert={() => setRule(key, base.quyTac[key])}
              >
                {numberInput(value.quyTac[key], next => setRule(key, next))}
              </Field>
            ))}
          </div>
        )}

        {tab === 'chamDiem' && (
          <div className="space-y-6">
            <div>
              <h3 className="mb-2 text-base font-semibold">Trọng số ba nguồn chấm (tổng 100%)</h3>
              <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                {(Object.keys(WEIGHT_LABELS) as (keyof typeof WEIGHT_LABELS)[]).map(key => (
                  <Field
                    key={key} label={WEIGHT_LABELS[key]} hint={String(base.chamDiem[key] ?? '—')}
                    changed={value.chamDiem[key] !== base.chamDiem[key]}
                    onRevert={() => update(w => ({ ...w, chamDiem: { ...w.chamDiem, [key]: base.chamDiem[key] } }))}
                  >
                    {numberInput(value.chamDiem[key], next => update(w => ({ ...w, chamDiem: { ...w.chamDiem, [key]: next } })),
                      { max: key === 'diemDat' ? 10 : 100 })}
                  </Field>
                ))}
              </div>
            </div>

            <div>
              <h3 className="mb-2 text-base font-semibold">Tiêu chí đánh giá của Hội đồng (tổng 100%)</h3>
              <div className="grid gap-3 lg:grid-cols-3">
                {value.chamDiem.rubric.map((r, i) => {
                  const original = base.chamDiem.rubric[i]
                  const setRubric = (patch: Partial<typeof r>) =>
                    update(w => ({ ...w, chamDiem: { ...w.chamDiem, rubric: w.chamDiem.rubric.map((x, j) => (i === j ? { ...x, ...patch } : x)) } }))
                  return (
                    <div key={r.thuTu} className="space-y-2 rounded-xl border border-gray-200 p-3">
                      <h4 className="text-base font-semibold">{RUBRIC_NAMES[r.thuTu - 1]}</h4>
                      <Field label="Trọng số (%)" hint={String(original.trongSo ?? '—')} changed={r.trongSo !== original.trongSo}
                        onRevert={() => setRubric({ trongSo: original.trongSo })}>
                        {numberInput(r.trongSo, next => setRubric({ trongSo: next }), { max: 100 })}
                      </Field>
                      <Field label="Điểm liệt (trống nếu không áp dụng)" hint={String(original.nguongDiemLiet ?? '—')}
                        changed={r.nguongDiemLiet !== original.nguongDiemLiet}
                        onRevert={() => setRubric({ nguongDiemLiet: original.nguongDiemLiet })}>
                        {numberInput(r.nguongDiemLiet, next => setRubric({ nguongDiemLiet: next }), { max: 10 })}
                      </Field>
                    </div>
                  )
                })}
              </div>
            </div>

            <div>
              <div className="mb-2 flex items-center justify-between gap-2">
                <h3 className="text-base font-semibold">Thang xếp loại (khoảng liên tục từ 0 đến 10)</h3>
                {!same(base.chamDiem.thangXepLoai, value.chamDiem.thangXepLoai) && (
                  <button type="button" className="text-sm font-semibold text-primary underline"
                    onClick={() => update(w => ({ ...w, chamDiem: { ...w.chamDiem, thangXepLoai: base.chamDiem.thangXepLoai } }))}>
                    Hoàn tác thang xếp loại
                  </button>
                )}
              </div>
              <div className="space-y-2">
                {value.chamDiem.thangXepLoai.map((grade, index) => (
                  <div key={index} className="grid gap-2 sm:grid-cols-3">
                    <input className={inputClass} aria-label="Xếp loại" value={grade.ten}
                      onChange={e => update(w => ({ ...w, chamDiem: { ...w.chamDiem,
                        thangXepLoai: w.chamDiem.thangXepLoai.map((g, i) => (i === index ? { ...g, ten: e.target.value } : g)) } }))} />
                    {(['tu', 'den'] as const).map(key => (
                      <input key={key} type="number" step="0.01" min="0" max="10" className={inputClass}
                        aria-label={key === 'tu' ? 'Từ điểm' : 'Đến điểm'} value={Number.isNaN(grade[key]) ? '' : grade[key]}
                        onChange={e => update(w => ({ ...w, chamDiem: { ...w.chamDiem,
                          thangXepLoai: w.chamDiem.thangXepLoai.map((g, i) => (i === index ? { ...g, [key]: e.target.value === '' ? Number.NaN : Number(e.target.value) } : g)) } }))} />
                    ))}
                  </div>
                ))}
              </div>
            </div>
          </div>
        )}

        {tab === 'module' && (
          <div className="max-w-3xl space-y-5">
            <Field
              label="Báo cáo giữa kỳ" hint={base.module.batBaoCaoGiuaKy ? 'Bật' : 'Tắt'}
              changed={value.module.batBaoCaoGiuaKy !== base.module.batBaoCaoGiuaKy}
              onRevert={() => update(w => ({ ...w, module: { ...w.module, batBaoCaoGiuaKy: base.module.batBaoCaoGiuaKy },
                mocThoiGian: [...w.mocThoiGian.filter(m => m.loaiMoc !== 'BaoCaoGiuaKy'), ...base.mocThoiGian.filter(m => m.loaiMoc === 'BaoCaoGiuaKy')] }))}
            >
              <div className="flex gap-6 py-1">
                <label className="flex items-center gap-2 text-base">
                  <input type="radio" className="size-5 accent-primary" checked={value.module.batBaoCaoGiuaKy === true}
                    onChange={() => update(w => ({ ...w, module: { ...w.module, batBaoCaoGiuaKy: true },
                      mocThoiGian: w.mocThoiGian.some(m => m.loaiMoc === 'BaoCaoGiuaKy') ? w.mocThoiGian
                        : [...w.mocThoiGian, { loaiMoc: 'BaoCaoGiuaKy', thoiGianBatDau: null, hanChot: null, batBuoc: true }] }))} />
                  Bật
                </label>
                <label className="flex items-center gap-2 text-base">
                  <input type="radio" className="size-5 accent-primary" checked={value.module.batBaoCaoGiuaKy === false}
                    onChange={() => update(w => ({ ...w, module: { ...w.module, batBaoCaoGiuaKy: false },
                      mocThoiGian: w.mocThoiGian.filter(m => m.loaiMoc !== 'BaoCaoGiuaKy') }))} />
                  Tắt
                </label>
              </div>
              {value.module.batBaoCaoGiuaKy && !base.module.batBaoCaoGiuaKy && (
                <p className="mt-1 text-base text-warning">Quay lại bước 1 để nhập hạn chót cho mốc Báo cáo giữa kỳ vừa thêm.</p>
              )}
            </Field>

            <Field
              label="Danh mục hồ sơ bắt buộc (mã, phân cách bằng dấu phẩy)" hint={base.module.danhMucHoSoBatBuoc.join(', ') || '—'}
              changed={!same(value.module.danhMucHoSoBatBuoc, base.module.danhMucHoSoBatBuoc)}
              onRevert={() => {
                setDocsText(base.module.danhMucHoSoBatBuoc.join(', '))
                update(w => ({ ...w, module: { ...w.module, danhMucHoSoBatBuoc: base.module.danhMucHoSoBatBuoc } }))
              }}
            >
              <textarea
                rows={3} className={inputClass} value={docsText} placeholder="BaoCaoCuoiKy, SourceCode, BienBanBaoVe"
                onChange={e => {
                  setDocsText(e.target.value)
                  update(w => ({ ...w, module: { ...w.module,
                    danhMucHoSoBatBuoc: e.target.value.split(',').map(x => x.trim()).filter(Boolean) } }))
                }}
              />
            </Field>
          </div>
        )}
      </div>
    </section>
  )
}
