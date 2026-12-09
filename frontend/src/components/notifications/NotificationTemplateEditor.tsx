import { channelLabels } from '../../utils/notificationDisplay'
import { useState } from 'react'
import type { FormEvent } from 'react'
import type {
  NotificationChannel,
  NotificationTemplate,
  TemplateInput,
} from '../../types/notification'
import {
  notificationError,
  notificationService,
} from '../../services/notificationService'
import { NotificationDialog } from './NotificationParts'

const empty: TemplateInput = {
  loaiThongBao: '',
  kenhGui: 'TrongHeThong',
  tieuDeMau: '',
  noiDungMau: '',
  bat: true,
}

export default function NotificationTemplateEditor({
  template,
  onClose,
  onSaved,
}: {
  template?: NotificationTemplate
  onClose: () => void
  onSaved: () => void
}) {
  const [form, setForm] = useState<TemplateInput>(template ?? empty)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const distinctVariables = [
    ...new Set(
      Array.from(
        (form.tieuDeMau + '\n' + form.noiDungMau).matchAll(
          /\{([A-Za-z][A-Za-z0-9_]*)\}/g,
        ),
        (x) => x[1],
      ),
    ),
  ]
  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    try {
      await notificationService.saveTemplate(form, template?.maMau)
      onSaved()
    } catch (e) {
      setError(notificationError(e))
    } finally {
      setBusy(false)
    }
  }
  return (
    <NotificationDialog
      title={
        template ? `Chỉnh sửa mẫu #${template.maMau}` : 'Tạo mẫu thông báo'
      }
      onClose={() => {
        if (!busy) onClose()
      }}
    >
      <form onSubmit={(e) => void handleSubmit(e)}>
        <div className="nf-dialog-body nf-form">
          {error && (
            <p className="nf-error" role="alert">
              {error}
            </p>
          )}
          <div className="nf-form-grid">
            <label>
              Loại thông báo <span>*</span>
              <input
                required
                maxLength={30}
                pattern="[A-Za-z][A-Za-z0-9_-]{0,29}"
                placeholder="VD: CAP_NHAT_DE_TAI"
                value={form.loaiThongBao}
                onChange={(e) =>
                  setForm({
                    ...form,
                    loaiThongBao: e.target.value.toUpperCase(),
                  })
                }
              />
              <small>Mỗi loại chỉ có một mẫu cho từng kênh.</small>
            </label>
            <label>
              Kênh gửi <span>*</span>
              <select
                value={form.kenhGui}
                onChange={(e) =>
                  setForm({
                    ...form,
                    kenhGui: e.target.value as NotificationChannel,
                  })
                }
              >
                {Object.entries(channelLabels).map(([key, value]) => (
                  <option key={key} value={key}>
                    {value}
                  </option>
                ))}
              </select>
            </label>
          </div>
          <label>
            Tiêu đề mẫu <span>*</span>
            <input
              required
              maxLength={250}
              value={form.tieuDeMau}
              onChange={(e) => setForm({ ...form, tieuDeMau: e.target.value })}
              placeholder="Cập nhật đề tài {TenDeTai}"
            />
            <small>{form.tieuDeMau.length}/250 ký tự</small>
          </label>
          <label>
            Nội dung mẫu <span>*</span>
            <textarea
              required
              rows={6}
              maxLength={10000}
              value={form.noiDungMau}
              onChange={(e) => setForm({ ...form, noiDungMau: e.target.value })}
              placeholder="Xin chào {TenNguoiNhan}, đề tài {TenDeTai} đã được cập nhật."
            />
            <small>
              {form.noiDungMau.length}/10.000 ký tự · Dùng {'{TenBien}'} để chèn
              dữ liệu.
            </small>
          </label>
          <div className="nf-variable-list">
            <span>Biến trong mẫu:</span>
            {distinctVariables.length ? (
              distinctVariables.map((x) => <code key={x}>{`{${x}}`}</code>)
            ) : (
              <span className="nf-muted">Không có</span>
            )}
          </div>
          <label className="nf-checkbox">
            <input
              type="checkbox"
              checked={form.bat}
              onChange={(e) => setForm({ ...form, bat: e.target.checked })}
            />
            Hoạt động
          </label>
          <p className="nf-muted">
            Mẫu ngừng hoạt động sẽ không được dùng để tạo thông báo mới. Email
            và Zalo ZNS đang dùng kênh mô phỏng.
          </p>
        </div>
        <div className="nf-dialog-footer">
          <button
            type="button"
            className="nf-btn"
            disabled={busy}
            onClick={onClose}
          >
            Hủy
          </button>
          <button className="nf-btn nf-primary" disabled={busy}>
            {busy ? 'Đang lưu…' : 'Lưu mẫu'}
          </button>
        </div>
      </form>
    </NotificationDialog>
  )
}
