import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { completionService, outputEvidence, type CompletionDetail, type CompletionTopic, type Dossier } from '../../services/completionService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field, primary, secondary, td, th } from './OperationsUI'
import RegistrationBansPanel from './RegistrationBansPanel'

type Mode = 'student' | 'supervisor' | 'faculty' | 'admin'
type DraftDoc = { loaiHoSo: string; mode: 'existing' | 'link' | 'file'; maTaiLieu: string; link: string; snapshot: string; file: File | null }
type DraftOutput = { tenSanPham: string; loaiSanPham: string; moTa: string; loaiHoSo: string }
const documentKey = (value: string) => value.toLowerCase().replace(/^bao_cao_cuoi_ky$/, 'baocaocuoiky').replace(/^source_code$/, 'sourcecode')
const blankDoc = (loaiHoSo = ''): DraftDoc => ({ loaiHoSo, mode: 'link', maTaiLieu: '', link: '', snapshot: '', file: null })
const blankOutput = (): DraftOutput => ({ tenSanPham: '', loaiSanPham: 'BaoCao', moTa: '', loaiHoSo: '' })
const status: Record<string, string> = { ChoNop: 'Chờ nộp', DaNop: 'Chờ GVHD xác nhận', CanBoSung: 'Cần bổ sung', DaXacNhanGVHD: 'Chờ Khoa kiểm tra', DaKiemTra: 'Đã kiểm tra', QuaHan: 'Quá hạn', HoanTat: 'Hoàn tất' }
const emptyTopics: CompletionTopic[] = []
const labels: Record<Mode, string> = { student: 'Hồ sơ lưu trữ & sản phẩm đầu ra', supervisor: 'Xác nhận kết quả & sản phẩm đầu ra', faculty: 'Hồ sơ lưu trữ, nghiệm thu & hoàn tất', admin: 'Chi tiết hồ sơ lưu trữ' }

function DossierForm({ detail, dossier, busy, onSubmit }: { detail: CompletionDetail; dossier: Dossier; busy: boolean; onSubmit: (form: FormData) => Promise<void> }) {
  const [summary, setSummary] = useState(dossier.tomTatKetQua ?? '')
  const [docs, setDocs] = useState<DraftDoc[]>(() => {
    const kinds = Array.from(new Map([...dossier.taiLieu.map(d => d.loaiHoSo), ...detail.required].map(k => [documentKey(k), k])).values())
    return (kinds.length ? kinds : ['BaoCaoCuoiKy']).map(kind => {
      const previous = dossier.taiLieu.find(d => documentKey(d.loaiHoSo) === documentKey(kind))
      return previous ? { ...blankDoc(kind), mode: 'existing', maTaiLieu: String(previous.maTaiLieu) } : blankDoc(kind)
    })
  })
  const [outputs, setOutputs] = useState<DraftOutput[]>(() => dossier.sanPham.length ? dossier.sanPham.map(p => ({ tenSanPham: p.tenSanPham, loaiSanPham: p.loaiSanPham, moTa: p.moTa ?? '', loaiHoSo: outputEvidence(p.minhChung).loaiHoSo ?? '' })) : [blankOutput()])
  const updateDoc = (i: number, value: Partial<DraftDoc>) => setDocs(prev => prev.map((d, index) => index === i ? { ...d, ...value } : d))
  const updateOutput = (i: number, value: Partial<DraftOutput>) => setOutputs(prev => prev.map((p, index) => index === i ? { ...p, ...value } : p))
  const submit = (e: FormEvent) => {
    e.preventDefault()
    const form = new FormData()
    form.append('maHoSo', String(dossier.maHoSo))
    const taiLieu = docs.map((d, i) => {
      const fileKey = d.mode === 'file' ? `file-${i}` : null
      if (fileKey && d.file) form.append(fileKey, d.file)
      return { loaiHoSo: d.loaiHoSo, maTaiLieu: d.mode === 'existing' ? Number(d.maTaiLieu) : null, link: d.mode === 'link' ? d.link : null, snapshot: d.mode === 'link' ? d.snapshot : null, fileKey }
    })
    form.append('payload', JSON.stringify({ tomTatKetQua: summary, taiLieu, sanPham: outputs.map(o => ({ ...o, loaiHoSo: o.loaiHoSo || null })) }))
    if (window.confirm('Gửi hồ sơ cho GVHD xác nhận?')) void onSubmit(form)
  }
  return <form className={`${card} space-y-4`} onSubmit={submit}>
    <h2 className="text-lg font-bold">Nộp hồ sơ lưu trữ · Lần {dossier.trangThai === 'CanBoSung' ? dossier.lanNop + 1 : dossier.lanNop}</h2>
    <label className="block text-sm font-medium">Tóm tắt kết quả nghiên cứu<textarea className={`${field} mt-1`} rows={4} required maxLength={4000} value={summary} onChange={e => setSummary(e.target.value)}/></label>
    <div className="space-y-3"><h3 className="font-semibold">Danh mục hồ sơ</h3>
      {docs.map((d, i) => <div className="space-y-2 rounded-xl border border-slate-200 p-3" key={i}>
        <div className="flex flex-wrap items-center gap-2"><label className="min-w-40 flex-1 text-sm">Loại hồ sơ {detail.required.includes(d.loaiHoSo) && <span className="text-rose-600">*</span>}<input className={field} required maxLength={30} pattern="[A-Za-z0-9_]+" value={d.loaiHoSo} readOnly={detail.required.includes(d.loaiHoSo)} onChange={e => updateDoc(i, { loaiHoSo: e.target.value })}/></label>
          <label className="min-w-40 flex-1 text-sm">Nguồn<select className={field} value={d.mode} onChange={e => updateDoc(i, { mode: e.target.value as DraftDoc['mode'] })}><option value="link">Liên kết</option><option value="file">Tệp tải lên</option><option value="existing">Tài liệu đã nộp</option></select></label>
          {!detail.required.includes(d.loaiHoSo) && docs.length > 1 && <button type="button" className={secondary} onClick={() => setDocs(prev => prev.filter((_, n) => n !== i))}>Bỏ mục</button>}</div>
        {d.mode === 'link' ? <div className="grid gap-2 sm:grid-cols-2"><label className="text-sm">URL<input className={field} type="url" maxLength={1000} required value={d.link} onChange={e => updateDoc(i, { link: e.target.value })}/></label><label className="text-sm">Snapshot / commit hash / phiên bản<input className={field} required maxLength={1000} value={d.snapshot} onChange={e => updateDoc(i, { snapshot: e.target.value })}/></label></div> : d.mode === 'file' ? <input className={field} type="file" required accept=".pdf,.docx,.xlsx,.zip,.rar,.txt,.png,.jpg,.jpeg" onChange={e => updateDoc(i, { file: e.target.files?.[0] ?? null })}/> : <select aria-label="Tài liệu đã nộp" className={field} required value={d.maTaiLieu} onChange={e => updateDoc(i, { maTaiLieu: e.target.value })}><option value="">Chọn tài liệu</option>{detail.documents?.filter(t => documentKey(t.loaiTaiLieu) === documentKey(d.loaiHoSo)).map(t => <option key={t.maTaiLieu} value={t.maTaiLieu}>#{t.maTaiLieu} · v{t.phienBan} · {dateTime(t.ngayNop)}</option>)}</select>}
      </div>)}
      <button className={secondary} type="button" disabled={docs.length >= 30} onClick={() => setDocs(prev => [...prev, blankDoc()])}>+ Thêm tài liệu</button>
    </div>
    <div className="space-y-3"><h3 className="font-semibold">Sản phẩm đầu ra *</h3>{outputs.map((p, i) => <div key={i} className="space-y-2 rounded-xl border border-slate-200 p-3">
      <div className="grid gap-2 sm:grid-cols-2"><label className="text-sm">Tên sản phẩm<input className={field} required maxLength={250} value={p.tenSanPham} onChange={e => updateOutput(i, { tenSanPham: e.target.value })}/></label><label className="text-sm">Loại sản phẩm<select className={field} value={p.loaiSanPham} onChange={e => updateOutput(i, { loaiSanPham: e.target.value })}><option value="BaoCao">Báo cáo</option><option value="SourceCode">Mã nguồn</option><option value="BaiBao">Bài báo</option><option value="Khac">Khác</option></select></label></div>
      <label className="block text-sm">Mô tả<textarea className={field} maxLength={4000} value={p.moTa} onChange={e => updateOutput(i, { moTa: e.target.value })}/></label><label className="block text-sm">Minh chứng (nếu có)<select className={field} value={p.loaiHoSo} onChange={e => updateOutput(i, { loaiHoSo: e.target.value })}><option value="">Không đính kèm</option>{docs.filter(d => d.loaiHoSo).map((d, n) => <option key={n} value={d.loaiHoSo}>{d.loaiHoSo}</option>)}</select></label>
      {outputs.length > 1 && <button type="button" className={secondary} onClick={() => setOutputs(prev => prev.filter((_, n) => n !== i))}>Bỏ sản phẩm</button>}</div>)}<button className={secondary} type="button" disabled={outputs.length >= 30} onClick={() => setOutputs(prev => [...prev, blankOutput()])}>+ Thêm sản phẩm</button></div>
    <p className="text-sm text-slate-500">Tệp tối đa 25 MB/tệp, tổng yêu cầu tối đa 100 MB. Lần nộp lại giữ nguyên hồ sơ cũ.</p><button className={primary} disabled={busy} type="submit">{busy ? 'Đang xử lý…' : 'Nộp hồ sơ cho GVHD'}</button>
  </form>
}

export default function CompletionWorkflowPage({ mode, initialTopic }: { mode: Mode; initialTopic?: number }) {
  const [list, setList] = useState<{ version: number; topics: CompletionTopic[]; error: string } | null>(null)
  const [preferred, setPreferred] = useState(initialTopic ?? 0)
  const [round, setRound] = useState(0)
  const [search, setSearch] = useState('')
  const [loaded, setLoaded] = useState<{ key: string; data: CompletionDetail | null; error: string } | null>(null)
  const [actionError, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [busy, setBusy] = useState(false)
  const [reason, setReason] = useState('')
  const [newDeadline, setNewDeadline] = useState('')
  const [version, setVersion] = useState(0)
  const [selectionVersion, setSelectionVersion] = useState(0)
  const topics = list?.topics ?? emptyTopics
  const rows = useMemo(() => topics.filter(t => (!round || t.maDot === round) && `${t.maDeTai} ${t.tenDeTai} ${topicStatusLabel(t.trangThai)}`.toLowerCase().includes(search.toLowerCase())), [topics, round, search])
  const selected = initialTopic ?? (rows.some(t => t.maDeTai === preferred) ? preferred : rows[0]?.maDeTai ?? 0)
  const requestKey = `${selected}:${version}:${selectionVersion}`
  const listLoading = !initialTopic && list?.version !== version
  const detail = !listLoading && loaded?.key === requestKey ? loaded.data : null
  const loading = listLoading || (!!selected && loaded?.key !== requestKey)
  const error = actionError || (loaded?.key === requestKey ? loaded.error : '') || (list?.version === version ? list?.error ?? '' : '')
  const h = detail?.history?.[0]
  useEffect(() => {
    if (initialTopic) return
    let active = true
    void completionService.topics().then(data => {
      if (active) setList({ version, topics: data, error: '' })
    }).catch(e => {
      if (active) setList(prev => ({ version, topics: prev?.topics ?? [], error: getErrorMessage(e) }))
    })
    return () => { active = false }
  }, [initialTopic, version])
  useEffect(() => {
    if (!selected || listLoading) return
    let active = true
    void (initialTopic ? completionService.archiveDetail(selected) : completionService.detail(selected)).then(data => {
      if (active) setLoaded({ key: requestKey, data, error: '' })
    }).catch(e => {
      if (active) setLoaded({ key: requestKey, data: null, error: getErrorMessage(e) })
    })
    return () => { active = false }
  }, [selected, requestKey, listLoading, initialTopic])
  const resetSelection = () => { setReason(''); setNewDeadline(''); setError(''); setNotice(''); setSelectionVersion(v => v + 1) }
  const refresh = () => { resetSelection(); setVersion(v => v + 1) }
  const act = async (fn: () => Promise<void>, message: string) => {
    setBusy(true); setError(''); setNotice('')
    try { await fn(); refresh(); setNotice(message) } catch (e) { setError(getErrorMessage(e)) } finally { setBusy(false) }
  }
  const download = async (id: number) => { try { await completionService.download(selected, id) } catch (e) { setError(getErrorMessage(e)) } }
  const decide = (action: 'supervisor-review' | 'faculty-review' | 'accept' | 'return-for-supplement' | 'fail-overdue', yes: boolean) => {
    if (!h) return
    if (!yes && !reason.trim()) { setError('Vui lòng nhập lý do.'); return }
    if (!window.confirm(yes ? 'Xác nhận thao tác này?' : 'Xác nhận trả bổ sung / không đạt?')) return
    void act(() => completionService.decide(selected, action, h.maHoSo, yes, reason), 'Đã lưu kết quả xử lý.')
  }
  return <div className="space-y-5"><PageTitle title={labels[mode]} description="UC-41–47 · Hồ sơ theo đợt, lịch sử phiên bản, nghiệm thu và chứng nhận." busy={loading || busy} onRefresh={refresh}/>
    {error && <p className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700" role="alert">{error}</p>}{notice && <p className="rounded-xl bg-emerald-50 p-3 text-sm text-emerald-700" role="status">{notice}</p>}
    {!initialTopic && <section className={`${card} space-y-3`}><div className="grid gap-3 sm:grid-cols-2"><label className="text-sm">Tìm đề tài<input className={field} value={search} disabled={busy} onChange={e => { setSearch(e.target.value); resetSelection() }} placeholder="Tên, mã, trạng thái"/></label><label className="text-sm">Đợt nghiên cứu<select className={field} value={round} disabled={busy} onChange={e => { setRound(Number(e.target.value)); resetSelection() }}><option value={0}>Tất cả đợt</option>{[...new Set(topics.map(t => t.maDot))].map(n => <option key={n} value={n}>Đợt #{n}</option>)}</select></label></div>
      <label className="block text-sm">Đề tài<select className={field} value={rows.some(t => t.maDeTai === selected) ? selected : 0} disabled={busy} onChange={e => { setPreferred(Number(e.target.value)); resetSelection() }}><option value={0}>Chọn đề tài</option>{rows.map(t => <option key={t.maDeTai} value={t.maDeTai}>#{t.maDeTai} · {t.tenDeTai} · {topicStatusLabel(t.trangThai)}</option>)}</select></label>{!rows.length && <Empty text="Không có đề tài phù hợp."/>}</section>}
    {detail && detail.maDeTai === selected && (initialTopic || rows.some(t => t.maDeTai === selected)) && <><section className={card}><h2 className="text-xl font-bold">#{detail.maDeTai} · {detail.tenDeTai}</h2><p className="mt-2"><span className={badge}>{topicStatusLabel(detail.trangThai)}</span> {h && <span className={badge}>{status[h.trangThai] ?? h.trangThai}</span>}</p></section>
      <div className="grid gap-3 sm:grid-cols-3"><Metric label="Hạn nộp hồ sơ" value={h ? dateTime(h.hanNopMoi ?? h.hanNop) : '—'}/><Metric label="Số lần gia hạn" value={h?.soLanGiaHan ?? 0}/><Metric label="Điểm tổng kết" value={detail.score ?? '—'}/></div>
      {!detail.gate.scoreLocked || detail.gate.appealPending || detail.gate.correctionPending ? <Callout>Chưa đủ điều kiện mở/tiếp tục nghiệm thu: { !detail.gate.scoreLocked && 'điểm chưa chốt; '}{detail.gate.appealPending && 'còn phúc khảo; '}{detail.gate.correctionPending && 'còn chỉnh sửa sau bảo vệ; '}</Callout> : !h && !detail.acceptance.length && <Callout>Chờ xử lý kết quả cuối cùng và hết hạn phúc khảo ({dateTime(detail.gate.appealDeadline)}).</Callout>}
      {h && <section className={`${card} space-y-2`}><h2 className="font-bold">Danh mục hồ sơ bắt buộc</h2>{detail.required.map(x => <p key={x} className="text-sm"><span className={badge}>{detail.missing.includes(x) ? 'Thiếu / cần bổ sung' : 'Đã nộp'}</span> {x}</p>)}{detail.missing.length > 0 && <p className="text-sm text-amber-800">Còn thiếu: {detail.missing.join(', ')}</p>}{h.ghiChu && <Callout>Phản hồi: {h.ghiChu}</Callout>}</section>}
      {mode !== 'admin' && detail.actions.submit && h && <DossierForm key={`${selected}-${h.maHoSo}-${h.trangThai}-${version}`} detail={detail} dossier={h} busy={busy} onSubmit={form => act(() => completionService.submit(selected, form), 'Đã gửi hồ sơ cho GVHD.')}/>}
      {mode !== 'admin' && h && (detail.actions.supervisor || detail.actions.review || detail.actions.extend || detail.actions.accept || detail.actions.returnForSupplement || detail.actions.failOverdue) && <section className={`${card} space-y-3`}><h2 className="text-lg font-bold">Xử lý hồ sơ</h2><label className="block text-sm">Nhận xét / lý do (bắt buộc khi trả hồ sơ, không đạt hoặc gia hạn)<textarea className={field} rows={3} maxLength={4000} value={reason} onChange={e => setReason(e.target.value)}/></label>
        <div className="flex flex-wrap gap-2">{detail.actions.supervisor && <><button className={primary} disabled={busy} onClick={() => decide('supervisor-review', true)}>GVHD xác nhận</button><button className={secondary} disabled={busy} onClick={() => decide('supervisor-review', false)}>Yêu cầu bổ sung</button></>}{detail.actions.review && <><button className={primary} disabled={busy} onClick={() => decide('faculty-review', true)}>Hồ sơ đạt · Chờ nghiệm thu</button><button className={secondary} disabled={busy} onClick={() => decide('faculty-review', false)}>Trả hồ sơ bổ sung</button></>}{detail.actions.accept && <><button className={primary} disabled={busy || detail.missing.length > 0} onClick={() => decide('accept', true)}>Nghiệm thu đạt</button><button className="rounded-xl border border-rose-300 px-4 py-2.5 text-sm font-semibold text-rose-700" disabled={busy} onClick={() => decide('accept', false)}>Nghiệm thu không đạt</button></>}</div>
        {detail.actions.returnForSupplement && <button className={secondary} disabled={busy} onClick={() => decide('return-for-supplement', false)}>Trả hồ sơ trước nghiệm thu</button>}
        {detail.actions.failOverdue && <button className={secondary} disabled={busy} onClick={() => decide('fail-overdue', false)}>Không gia hạn · Không đạt</button>}
        {detail.actions.extend && <form className="flex flex-wrap items-end gap-2" onSubmit={e => { e.preventDefault(); if (!reason.trim()) { setError('Vui lòng nhập lý do gia hạn.'); return } if (window.confirm('Phê duyệt gia hạn hồ sơ?')) void act(() => completionService.extend(selected, h.maHoSo, new Date(newDeadline).toISOString(), reason), 'Đã gia hạn hồ sơ.') }}><label className="text-sm">Hạn nộp mới<input className={field} type="datetime-local" required value={newDeadline} onChange={e => setNewDeadline(e.target.value)}/></label><button className={primary} disabled={busy} type="submit">Gia hạn</button></form>}
      </section>}
      {mode !== 'admin' && detail.actions.complete && <section className={card}><h2 className="font-bold">Nghiệm thu đạt – xác nhận hoàn tất</h2><p className="my-2 text-sm text-slate-600">Cấp chứng nhận và chuyển hồ sơ sang kho chỉ đọc.</p><button className={primary} disabled={busy} onClick={() => { if (window.confirm('Hoàn tất và cấp chứng nhận? Hồ sơ sẽ được khóa.')) void act(() => completionService.complete(selected), 'Đã hoàn tất và cấp chứng nhận.') }}>Xác nhận hoàn tất & cấp chứng nhận</button></section>}
      {detail.history?.length ? <section className={`${card} space-y-3`}><h2 className="text-lg font-bold">Lịch sử hồ sơ</h2>{detail.history.map((d, i) => <details className="rounded-xl border border-slate-200 p-3" key={d.maHoSo} open={i === 0}><summary className="cursor-pointer font-semibold">Lần {d.lanNop} · {status[d.trangThai] ?? d.trangThai} · {dateTime(d.ngayTao)}</summary><p className="my-2 whitespace-pre-wrap text-sm">{d.tomTatKetQua}</p><p className="text-xs text-slate-500">GVHD: {dateTime(d.ngayXacNhanGVHD)} · Khoa: {dateTime(d.ngayKiemTraKhoa)}</p>{d.ghiChu && <p className="text-sm text-amber-800">Phản hồi: {d.ghiChu}</p>}<div className="overflow-x-auto"><table className="w-full"><thead><tr><th className={th}>Tài liệu</th><th className={th}>Phiên bản</th><th className={th}>Kiểm tra</th><th className={th}>Thao tác</th></tr></thead><tbody>{d.taiLieu.map(t => <tr key={t.maTaiLieu}><td className={td}>{t.loaiHoSo}{t.snapshot && <details className="mt-1 text-xs text-slate-500"><summary>Snapshot</summary><pre className="whitespace-pre-wrap break-all">{t.snapshot}</pre></details>}</td><td className={td}>v{t.phienBan}</td><td className={td}>{t.trangThaiKiemTra}</td><td className={td}><button className={secondary} onClick={() => void download(t.maTaiLieu)}>Xem / tải</button></td></tr>)}</tbody></table></div><h3 className="mt-3 font-semibold">Sản phẩm đầu ra</h3>{d.sanPham.map(p => <div className="mt-2 rounded-lg bg-slate-50 p-3 text-sm" key={p.maSanPham}><strong>{p.tenSanPham}</strong> · {p.loaiSanPham}<p className="whitespace-pre-wrap">{p.moTa}</p><p className="text-xs text-slate-500">Khai báo: {dateTime(p.ngayKhaiBao)}</p>{outputEvidence(p.minhChung).maTaiLieu && <button className={secondary} onClick={() => void download(outputEvidence(p.minhChung).maTaiLieu!)}>Tải minh chứng</button>}{p.maTaiLieu && <button className={secondary} onClick={() => void download(p.maTaiLieu!)}>Tải bản khai báo</button>}</div>)}</details>)}</section> : null}
      {detail.acceptance.length > 0 && <section className={`${card} space-y-3`}><h2 className="font-bold">Kết quả nghiệm thu</h2>{detail.acceptance.map(n => <div key={n.maNghiemThu} className="text-sm"><span className={badge}>{n.ketQua === 'Dat' ? 'Đạt' : 'Không đạt'}</span> {dateTime(n.ngayChot)}<p>{n.lyDoKhongDat ?? n.nhanXet}</p>{n.maBienBan && <button className={secondary} onClick={() => void download(n.maBienBan!)}>Tải biên bản nghiệm thu</button>}</div>)}{detail.certificates?.map(c => <div key={c.soHieu} className="rounded-xl bg-slate-50 p-3 text-sm">Chứng nhận {c.soHieu} · {dateTime(c.ngayCap)} {c.maTaiLieu && <button className={secondary} onClick={() => void download(c.maTaiLieu!)}>Tải chứng nhận</button>}</div>)}</section>}
      {(mode === 'faculty' || mode === 'admin' || detail.daLuuTru) && detail.documents?.length ? <section className={`${card} space-y-2`}><h2 className="font-bold">Tài liệu đề tài (chỉ đọc)</h2>{detail.documents.map(d => <div key={d.maTaiLieu} className="flex flex-wrap items-center justify-between gap-2 text-sm"><span>{d.loaiTaiLieu} · v{d.phienBan} · {dateTime(d.ngayNop)}</span><button className={secondary} onClick={() => void download(d.maTaiLieu)}>Xem / tải</button></div>)}</section> : null}
      {detail.archiveInfo && <section className={`${card} space-y-3`}><h2 className="font-bold">Hồ sơ chi tiết · Chỉ đọc</h2>{Object.entries(detail.archiveInfo).map(([key, records]) => <details key={key} className="rounded-xl border border-slate-200 p-3"><summary className="cursor-pointer font-semibold">{({members:'Thành viên', lecturers:'Giảng viên', scores:'Điểm tổng hợp', assessmentScores:'Điểm từng nguồn', rubricScores:'Điểm rubric', defenses:'Lịch bảo vệ', appeals:'Phúc khảo', revisions:'Phiên bản đề tài', reviews:'Phản biện tài liệu', audit:'Nhật ký'} as Record<string,string>)[key] ?? key} ({records.length})</summary>{records.map((record, i) => <dl key={i} className="mt-2 grid gap-2 rounded-lg bg-slate-50 p-3 text-sm sm:grid-cols-2">{Object.entries(record).map(([name, value]) => <div key={name} className="min-w-0"><dt className="font-medium text-slate-500">{name}</dt><dd className="break-words whitespace-pre-wrap">{value == null ? '—' : String(value)}</dd></div>)}</dl>)}</details>)}</section>}
    </>}
    {mode === 'student' && <RegistrationBansPanel mode="student"/>}
  </div>
}
