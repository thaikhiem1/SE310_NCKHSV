import { useEffect, useState } from 'react'
import { completionService } from '../../services/completionService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { card, field, primary, secondary, Callout } from './OperationsUI'

export default function ArchiveIndexPanel({ id, onChange }: { id: number; onChange: () => void }) {
  const [area, setArea] = useState('')
  const [tags, setTags] = useState('')
  const [reason, setReason] = useState('')
  const [exists, setExists] = useState(false)
  const [ready, setReady] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  useEffect(() => {
    let active = true
    void completionService.archiveIndex(id).then(x => {
      if (!active) return
      setArea(x?.linhVuc ?? ''); setTags(x?.tuKhoa ?? ''); setExists(!!x); setReady(true)
    }).catch(e => { if (active) setError(getErrorMessage(e)) })
    return () => { active = false }
  }, [id])
  const change = async (remove: boolean) => {
    if (!reason.trim()) { setError('Nhập lý do thay đổi.'); return }
    if (remove && !window.confirm('Xóa chỉ mục kỹ thuật? Hồ sơ gốc vẫn được giữ nguyên.')) return
    setBusy(true); setError(''); setNotice('')
    try {
      if (remove) { await completionService.deleteArchiveIndex(id, reason); setArea(''); setTags(''); setExists(false) }
      else { await completionService.saveArchiveIndex(id, area, tags, reason); setExists(true) }
      setReason(''); setNotice(remove ? 'Đã xóa chỉ mục kỹ thuật.' : 'Đã lưu chỉ mục kỹ thuật.'); onChange()
    } catch (e) { setError(getErrorMessage(e)) } finally { setBusy(false) }
  }
  return <section className={`${card} space-y-3`}>
    <h2 className="font-bold">Quản trị kỹ thuật chỉ mục · #{id}</h2>
    <Callout>Chỉ quản lý lĩnh vực và từ khóa tra cứu. Không sửa hoặc xóa hồ sơ, điểm, chứng nhận hay kết quả nghiệm thu.</Callout>
    {error && <p role="alert" className="text-sm text-rose-700">{error}</p>}{notice && <p role="status" className="text-sm text-emerald-700">{notice}</p>}
    <form className="space-y-3" onSubmit={e => { e.preventDefault(); void change(false) }}>
      <label className="block text-sm">Lĩnh vực<input className={field} maxLength={150} disabled={!ready || busy} value={area} onChange={e => setArea(e.target.value)}/></label>
      <label className="block text-sm">Từ khóa<input className={field} maxLength={500} disabled={!ready || busy} value={tags} onChange={e => setTags(e.target.value)}/></label>
      <label className="block text-sm">Lý do thay đổi<textarea className={field} maxLength={1000} required disabled={!ready || busy} value={reason} onChange={e => setReason(e.target.value)}/></label>
      <div className="flex flex-wrap gap-2"><button className={primary} disabled={!ready || busy} type="submit">{exists ? 'Cập nhật chỉ mục' : 'Tạo chỉ mục'}</button><button className={secondary} type="button" disabled={!ready || busy || !exists} onClick={() => void change(true)}>Xóa chỉ mục</button></div>
    </form>
  </section>
}
