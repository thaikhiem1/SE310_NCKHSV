import { useCallback, useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { registrationService } from '../../services/registrationService'
import {
  MILESTONES, RUBRIC_NAMES, emptyWizard,
  type Registration, type RegistrationWizard, type Rules, type ValidationResult,
} from '../../types/registrations'
import { errorMessage, localInputValue, toIso } from './uiHelpers'

const STEPS = ['Mốc thời gian', 'Quy định', 'Tiêu chí & trọng số', 'Hồ sơ & quy trình', 'Xác nhận']
const ruleFields: { key: keyof Rules; label: string; step?: string }[] = [
  { key: 'soTVToiThieu', label: 'Số thành viên tối thiểu' },
  { key: 'soTVToiDa', label: 'Số thành viên tối đa' },
  { key: 'dieuKienTinChi', label: 'Tín chỉ tối thiểu' },
  { key: 'soDeTaiToiDaGVHD', label: 'Số đề tài tối đa / GVHD' },
  { key: 'nguongTrungLapCanhBao', label: 'Ngưỡng cảnh báo trùng lặp (%)' },
  { key: 'nguongTrungLapChan', label: 'Ngưỡng chặn trùng lặp (%)' },
  { key: 'soLanNopLaiBaoCao', label: 'Số lần nộp lại báo cáo' },
  { key: 'soVongSuaDeCuong', label: 'Số vòng sửa đề cương' },
  { key: 'soTVHoiDongToiThieu', label: 'Thành viên hội đồng tối thiểu' },
  { key: 'nguongChenhLechDiem', label: 'Ngưỡng chênh lệch điểm (0–10)' },
  { key: 'soLanBaoVeLaiToiDa', label: 'Số lần bảo vệ lại tối đa' },
  { key: 'soLanGiaHanHoSo', label: 'Số lần gia hạn hồ sơ' },
  { key: 'soDotCamDangKy', label: 'Số đợt bị cấm đăng ký' },
]

const inputClass = 'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-slate-900 disabled:bg-slate-100 disabled:text-slate-500'
const buttonClass = 'rounded-lg bg-blue-800 px-5 py-2.5 font-medium text-white disabled:cursor-not-allowed disabled:opacity-40'

function NumberField({ label, value, onChange, min, max, disabled }: {
  label: string; value: number | null; onChange: (v: number | null) => void;
  min?: number; max?: number; disabled?: boolean;
}) {
  return <label className="block space-y-1.5 text-sm font-medium text-slate-700">
    <span>{label}</span>
    <input className={inputClass} type="number" step="0.01" min={min} max={max} disabled={disabled}
      value={value ?? ''} onChange={e => onChange(e.target.value === '' ? null : Number(e.target.value))} />
  </label>
}

export default function RegistrationConfigurationPage() {
  const { id } = useParams()
  const registrationId = Number(id)
  const [registration, setRegistration] = useState<Registration | null>(null)
  const [wizard, setWizard] = useState<RegistrationWizard>(emptyWizard)
  const [step, setStep] = useState(0)
  const [busy, setBusy] = useState(false)
  const [loading, setLoading] = useState(true)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [validation, setValidation] = useState<ValidationResult | null>(null)
  const readOnly = !!registration && (registration.daKhoaCauHinh || registration.trangThai !== 'Nhap')

  const reload = useCallback(async () => {
    if (!Number.isSafeInteger(registrationId) || registrationId < 1) { setError('Mã đợt không hợp lệ.'); setLoading(false); return }
    try {
      const [c, w] = await Promise.all([registrationService.get(registrationId), registrationService.wizard(registrationId)])
      setRegistration(c); setWizard(w.duLieu ?? emptyWizard()); setError('')
    } catch (e) { setRegistration(null); setError(errorMessage(e)) }
    finally { setLoading(false) }
  }, [registrationId])
  useEffect(() => { void reload() }, [reload])

  const edit = (update: (current: RegistrationWizard) => RegistrationWizard) => {
    if (readOnly) return
    setWizard(current => update(current)); setValidation(null); setMessage('')
  }
  // Ô điểm để trống được lưu tạm là NaN (không ép về 0) nên phải chặn trước khi gửi lên máy chủ.
  const blankGradeMessage = 'Thang xếp loại: nhập đủ điểm "Từ" và "Đến" cho mọi xếp loại.'
  const hasBlankGrade = () => wizard.chamDiem.thangXepLoai.some(g => Number.isNaN(g.tu) || Number.isNaN(g.den))
  const save = async () => {
    if (hasBlankGrade()) { setError(blankGradeMessage); return }
    setBusy(true); setError(''); setMessage('')
    try {
      await registrationService.saveWizard(registrationId, wizard)
      setMessage('Đã lưu cấu hình thành công.')
    } catch (e) { setError(errorMessage(e)) }
    finally { setBusy(false) }
  }
  const check = async (activate = false) => {
    if (!readOnly && hasBlankGrade()) { setError(blankGradeMessage); return }
    setBusy(true); setError(''); setMessage(''); setValidation(null)
    try {
      if (!readOnly) await registrationService.saveWizard(registrationId, wizard)
      const result = await registrationService.validate(registrationId)
      setValidation(result)
      if (!result.hopLe) { setError('Có cấu hình chưa hợp lệ. Vui lòng sửa các lỗi bên dưới.'); return }
      if (!activate) { setMessage('Cấu hình hợp lệ. Có thể kích hoạt đợt.'); return }
      if (!window.confirm('Khóa cấu hình và kích hoạt đợt? Sau thao tác này không thể sửa trực tiếp.')) return
      await registrationService.activate(registrationId)
      setMessage('Đợt đã được kích hoạt và cấu hình đã khóa.')
      await reload()
    } catch (e) { setError(errorMessage(e)) }
    finally { setBusy(false) }
  }

  if (loading) return <p className="p-6">Đang tải cấu hình đợt...</p>
  if (!registration) return <div className="mx-auto max-w-3xl space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
    <h1 className="text-xl font-bold text-slate-900">Không thể tải cấu hình đợt</h1>
    <p role="alert" className="text-sm text-red-700">{error || 'Không tìm thấy đợt.'}</p>
    <div className="flex flex-wrap gap-3">
      <button type="button" onClick={() => { setLoading(true); void reload() }} className="rounded-lg bg-blue-800 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-900">Thử tải lại</button>
      <Link to="/admin/rounds" className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">Về danh sách đợt</Link>
    </div>
  </div>

  return (
    <div className="space-y-5 pb-8">
      <div><Link to="/admin/rounds" className="text-sm font-medium text-blue-700 hover:underline">← Danh sách đợt</Link>
        <p className="mt-3 text-sm font-medium text-pending">Quản trị / Cấu hình đợt</p>
        <h1 className="mt-2 text-xl font-bold">Thiết lập cấu hình đợt nghiên cứu</h1>
        <p className="mt-2 text-slate-600">{registration.tenDot} · #{registration.maDot} · {readOnly ? 'Cấu hình đã khóa' : 'Đang cấu hình'}</p>
        <p className="mt-1 text-sm text-slate-500">Thời gian đợt: {new Date(registration.ngayBatDau).toLocaleString('vi-VN')} – {new Date(registration.ngayKetThuc).toLocaleString('vi-VN')}</p>
      </div>
      <div className="grid grid-cols-2 gap-2 lg:grid-cols-5" aria-label="Các bước cấu hình">
        {STEPS.map((name, index) => <button type="button" key={name} onClick={() => setStep(index)}
          aria-current={step === index ? 'step' : undefined}
          className={`rounded-xl border p-3 text-left text-sm transition ${step === index ? 'border-primary bg-primary text-white' : 'border-gray-200 bg-white text-ink hover:border-primary'}`}>
          <span className="block text-xs opacity-80">Bước {index + 1}</span><span className="font-semibold">{name}</span></button>)}
      </div>
      <section className="rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <div className="mb-6 border-b border-slate-100 pb-4"><h2 className="text-xl font-semibold">{step + 1}. {STEPS[step]}</h2>
          <p className="mt-1 text-sm text-slate-500">{readOnly ? 'Cấu hình đã được kích hoạt và chỉ có thể xem.' : 'Thiết lập thông tin và lưu thay đổi trong từng bước.'}</p></div>
        <fieldset disabled={readOnly || busy}>
          {step === 0 && <div className="space-y-5">
            <p className="text-sm text-slate-600">Đăng ký đề tài phải có giờ mở và giờ đóng; các mốc còn lại là hạn chót. Một số giai đoạn có thể song song.</p>
            <div className="overflow-x-auto"><table className="w-full min-w-[680px] text-left text-sm"><thead><tr className="bg-slate-100"><th className="p-3">Mốc nghiệp vụ</th><th className="p-3">Thời điểm mở (nếu có)</th><th className="p-3">Hạn chót</th><th className="p-3">Bắt buộc</th></tr></thead>
              <tbody className="divide-y divide-slate-100">{wizard.mocThoiGian.map((moc, index) => <tr key={moc.loaiMoc}>
                <td className="p-3 font-medium">{MILESTONES.find(([code]) => code === moc.loaiMoc)?.[1] ?? moc.loaiMoc}</td>
                <td className="p-3"><input aria-label={`Mở ${moc.loaiMoc}`} type="datetime-local" className={inputClass} value={localInputValue(moc.thoiGianBatDau)} onChange={e =>
                  edit(w => ({ ...w, mocThoiGian: w.mocThoiGian.map((x, i) => i === index ? { ...x, thoiGianBatDau: e.target.value ? toIso(e.target.value) : null } : x) }))} /></td>
                <td className="p-3"><input aria-label={`Hạn chót ${moc.loaiMoc}`} type="datetime-local" className={inputClass} value={localInputValue(moc.hanChot)} onChange={e =>
                  edit(w => ({ ...w, mocThoiGian: w.mocThoiGian.map((x, i) => i === index ? { ...x, hanChot: e.target.value ? toIso(e.target.value) : null } : x) }))} /></td>
                <td className="p-3"><input aria-label={`Bắt buộc ${moc.loaiMoc}`} type="checkbox" checked={moc.batBuoc} disabled={moc.loaiMoc === 'DangKyDeTai'}
                  onChange={e => edit(w => ({ ...w, mocThoiGian: w.mocThoiGian.map((x, i) => i === index ? { ...x, batBuoc: e.target.checked } : x) }))} /></td>
              </tr>)}</tbody></table></div>
          </div>}
          {step === 1 && <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {ruleFields.map(field => <NumberField key={field.key} label={field.label} value={wizard.quyTac[field.key]} min={0}
              onChange={value => edit(w => ({ ...w, quyTac: { ...w.quyTac, [field.key]: value } }))} />)}
          </div>}
          {step === 2 && <div className="space-y-7">
            <div><h3 className="mb-4 font-semibold">Trọng số ba nguồn chấm (tổng 100%)</h3>
              <div className="grid gap-4 md:grid-cols-4">
                {(['trongSoGVHD', 'trongSoGVPB', 'trongSoHoiDong', 'diemDat'] as const).map((key, i) =>
                  <NumberField key={key} label={['GVHD (%)', 'GVPB (%)', 'Hội đồng (%)', 'Điểm đạt (0–10)'][i]}
                    min={0} max={i === 3 ? 10 : 100} value={wizard.chamDiem[key]}
                    onChange={value => edit(w => ({ ...w, chamDiem: { ...w.chamDiem, [key]: value } }))} />)}
              </div></div>
            <div><h3 className="mb-3 font-semibold">Tiêu chí đánh giá của Hội đồng (tổng 100%)</h3>
              <div className="grid gap-4 md:grid-cols-3">{wizard.chamDiem.rubric.map((r, i) => <div className="space-y-3 rounded-lg border border-slate-200 p-4" key={r.thuTu}>
                <h4 className="font-semibold">{RUBRIC_NAMES[r.thuTu - 1]}</h4>
                <NumberField label="Trọng số (%)" value={r.trongSo} min={0} max={100} onChange={value => edit(w => ({ ...w, chamDiem: { ...w.chamDiem,
                  rubric: w.chamDiem.rubric.map((x, j) => i === j ? { ...x, trongSo: value } : x) } }))} />
                <NumberField label="Điểm liệt (để trống nếu không áp dụng)" value={r.nguongDiemLiet} min={0} max={10} onChange={value => edit(w => ({ ...w, chamDiem: { ...w.chamDiem,
                  rubric: w.chamDiem.rubric.map((x, j) => i === j ? { ...x, nguongDiemLiet: value } : x) } }))} />
              </div>)}</div>
            </div>
            <div><h3 className="mb-3 font-semibold">Thang xếp loại (các khoảng liên tục từ 0 đến 10)</h3>
              <div className="space-y-3">{wizard.chamDiem.thangXepLoai.map((grade, index) => <div key={index} className="grid gap-3 sm:grid-cols-3">
                <label className="text-sm">Xếp loại<input className={inputClass} value={grade.ten} onChange={e => edit(w => ({ ...w, chamDiem: { ...w.chamDiem,
                  thangXepLoai: w.chamDiem.thangXepLoai.map((g, i) => i === index ? { ...g, ten: e.target.value } : g) } }))} /></label>
                {(['tu', 'den'] as const).map(key => <label className="text-sm" key={key}>{key === 'tu' ? 'Từ điểm' : 'Đến điểm'}
                  <input type="number" step="0.01" min="0" max="10" className={inputClass} value={Number.isNaN(grade[key]) ? '' : grade[key]}
                    onChange={e => edit(w => ({ ...w, chamDiem: { ...w.chamDiem, thangXepLoai: w.chamDiem.thangXepLoai.map((g, i) =>
                      i === index ? { ...g, [key]: e.target.value === '' ? Number.NaN : Number(e.target.value) } : g) } }))} /></label>)}
              </div>)}</div></div>
          </div>}
          {step === 3 && <div className="max-w-3xl space-y-6">
            <div><h3 className="font-semibold">Báo cáo giữa kỳ</h3><p className="mt-1 text-sm text-slate-500">Bật mới yêu cầu mốc Báo cáo giữa kỳ.</p>
              <div className="mt-3 flex gap-6"><label><input type="radio" checked={wizard.module.batBaoCaoGiuaKy === true} onChange={() => edit(w => ({ ...w,
                module: { ...w.module, batBaoCaoGiuaKy: true },
                mocThoiGian: w.mocThoiGian.some(m => m.loaiMoc === 'BaoCaoGiuaKy') ? w.mocThoiGian : [...w.mocThoiGian, { loaiMoc: 'BaoCaoGiuaKy', thoiGianBatDau: null, hanChot: null, batBuoc: true }],
              }))} /> Bật</label><label><input type="radio" checked={wizard.module.batBaoCaoGiuaKy === false} onChange={() => edit(w => ({ ...w,
                module: { ...w.module, batBaoCaoGiuaKy: false }, mocThoiGian: w.mocThoiGian.filter(m => m.loaiMoc !== 'BaoCaoGiuaKy'),
              }))} /> Tắt</label></div>
              {wizard.module.batBaoCaoGiuaKy && <p className="mt-2 text-sm text-amber-800">Quay lại bước 1 để điền hạn chót của Báo cáo giữa kỳ.</p>}
            </div>
            <div><label className="font-semibold" htmlFor="document-codes">Danh mục hồ sơ bắt buộc</label>
              <p className="mt-1 text-sm text-slate-500">Nhập các mã loại hồ sơ, phân cách bằng dấu phẩy. Danh mục được sử dụng khi kiểm tra điều kiện lưu trữ.</p>
              <textarea id="document-codes" rows={3} className={`${inputClass} mt-3`} placeholder="BaoCaoCuoiKy, SourceCode, BienBanBaoVe"
                value={wizard.module.danhMucHoSoBatBuoc.join(', ')} onChange={e => edit(w => ({ ...w, module: { ...w.module,
                  danhMucHoSoBatBuoc: e.target.value.split(',').map(x => x.trim()).filter(Boolean),
                } }))} /></div>
          </div>}
          {step === 4 && <div className="grid gap-4 md:grid-cols-2">
            {STEPS.slice(0, 4).map((name, index) => <div key={name} className="rounded-xl border border-slate-200 p-4">
              <h3 className="font-semibold">{index + 1}. {name}</h3>
              <p className="mt-2 text-sm text-slate-600">{[
                `${wizard.mocThoiGian.filter(m => m.hanChot).length}/${wizard.mocThoiGian.length} mốc có hạn chót`,
                `${Object.values(wizard.quyTac).filter(x => x !== null).length}/${Object.keys(wizard.quyTac).length} quy tắc đã nhập`,
                `Nguồn chấm: ${[wizard.chamDiem.trongSoGVHD, wizard.chamDiem.trongSoGVPB, wizard.chamDiem.trongSoHoiDong].map(x => x ?? '–').join(' / ')}%`,
                `Báo cáo giữa kỳ: ${wizard.module.batBaoCaoGiuaKy ? 'Bật' : 'Tắt'} · ${wizard.module.danhMucHoSoBatBuoc.length} mã hồ sơ`,
              ][index]}</p>
              <button type="button" onClick={() => setStep(index)} className="mt-3 text-sm font-medium text-blue-800 underline">Xem bước này</button>
            </div>)}
            <div className="md:col-span-2 rounded-lg bg-amber-50 p-4 text-sm text-amber-900">Cấu hình sẽ có hiệu lực sau khi bạn xác nhận kích hoạt đợt.</div>
          </div>}
        </fieldset>
      </section>
      {validation && <section className="rounded-xl border border-slate-200 bg-white p-5" aria-live="polite">
        <h3 className={`font-semibold ${validation.hopLe ? 'text-green-700' : 'text-red-700'}`}>
          {validation.hopLe ? 'Kiểm tra thành công' : 'Cấu hình cần điều chỉnh'}</h3>
        {!validation.hopLe && <ul className="mt-3 list-disc space-y-2 pl-5 text-sm text-red-700">
          {Object.entries(validation.loi).flatMap(([field, messages]) => messages.map((msg, i) => <li key={`${field}-${i}`}><strong>{field}:</strong> {msg}</li>))}
        </ul>}
      </section>}
      {error && <p role="alert" className="rounded-lg bg-red-50 p-4 text-red-800">{error}</p>}
      {message && <p role="status" className="rounded-lg bg-green-50 p-4 text-green-800">{message}</p>}
      <div className="flex flex-wrap items-center justify-between gap-3 pb-8">
        <div className="flex gap-3"><button type="button" onClick={() => setStep(s => Math.max(0, s - 1))} disabled={step === 0} className="rounded-lg border border-slate-300 px-5 py-2.5 disabled:opacity-40">Quay lại</button>
          <button type="button" onClick={() => setStep(s => Math.min(4, s + 1))} disabled={step === 4} className="rounded-lg border border-slate-300 px-5 py-2.5 disabled:opacity-40">Tiếp theo</button></div>
        {!readOnly && <div className="flex flex-wrap gap-3"><button type="button" disabled={busy} onClick={() => void save()} className="rounded-lg border border-blue-800 px-5 py-2.5 font-medium text-blue-900 disabled:opacity-40">Lưu cấu hình</button>
          <button type="button" disabled={busy} onClick={() => { setStep(4); void check(false) }} className={buttonClass}>Kiểm tra hợp lệ</button>
          {step === 4 && <button type="button" disabled={busy} onClick={() => void check(true)} className="rounded-lg bg-green-800 px-5 py-2.5 font-medium text-white disabled:opacity-40">Khóa và kích hoạt</button>}
        </div>}
      </div>
      {readOnly && <p className="text-sm text-slate-600">Cấu hình đã khóa. Nếu cần điều chỉnh, vui lòng gửi yêu cầu thay đổi cấu hình để Khoa xem xét.</p>}
    </div>
  )
}
