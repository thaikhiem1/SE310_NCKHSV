import { channelLabels } from '../../utils/notificationDisplay'
import { useEffect, useState } from 'react'
import type {
  NotificationRecipient,
  NotificationSendResult,
  NotificationTemplate,
  RenderedNotification,
} from '../../types/notification'
import {
  notificationError,
  notificationService,
} from '../../services/notificationService'
import { NotificationDialog } from './NotificationParts'

export default function NotificationSendDialog({
  template,
  onClose,
  onSent,
}: {
  template: NotificationTemplate
  onClose: () => void
  onSent: () => Promise<void>
}) {
  const [search, setSearch] = useState('')
  const [recipients, setRecipients] = useState<NotificationRecipient[]>([])
  const [selected, setSelected] = useState<NotificationRecipient[]>([])
  const [values, setValues] = useState<Record<string, string>>(
    Object.fromEntries(
      template.bien.filter((x) => x !== 'TenNguoiNhan').map((x) => [x, '']),
    ),
  )
  const [eventKey, setEventKey] = useState(`manual:${crypto.randomUUID()}`)
  const [preview, setPreview] = useState<RenderedNotification | null>(null)
  const [results, setResults] = useState<NotificationSendResult[] | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [loading, setLoading] = useState(false)
  useEffect(() => {
    const abort = new AbortController()
    const timer = setTimeout(() => {
      setLoading(true)
      notificationService
        .recipients(search, abort.signal)
        .then((x) => {
          if (!abort.signal.aborted) {
            setRecipients(x)
            setLoading(false)
          }
        })
        .catch((e) => {
          if (!abort.signal.aborted) {
            setError(notificationError(e))
            setLoading(false)
          }
        })
    }, 300)
    return () => {
      clearTimeout(timer)
      abort.abort()
    }
  }, [search])
  const handlePreview = async () => {
    setBusy(true)
    setError('')
    setPreview(null)
    try {
      setPreview(
        await notificationService.preview(template.maMau, {
          ...values,
          ...(template.bien.includes('TenNguoiNhan')
            ? { TenNguoiNhan: selected[0]?.hoTen ?? 'Người nhận' }
            : {}),
        }),
      )
    } catch (e) {
      setError(notificationError(e))
    } finally {
      setBusy(false)
    }
  }
  const handleSend = async () => {
    setBusy(true)
    setError('')
    try {
      setResults(
        await notificationService.send({
          maMau: template.maMau,
          maNguoiNhan: selected.map((x) => x.maNguoiDung),
          maSuKien: eventKey,
          bien: values,
        }),
      )
      await onSent()
    } catch (e) {
      setError(notificationError(e))
    } finally {
      setBusy(false)
    }
  }
  return (
    <NotificationDialog
      title="Gửi thông báo từ mẫu"
      onClose={() => {
        if (!busy) onClose()
      }}
    >
      <div className="nf-dialog-body nf-form">
        <p>
          <strong>{template.tieuDeMau}</strong>
          <br />
          <span className="nf-muted">{channelLabels[template.kenhGui]}</span>
        </p>
        {error && (
          <p className="nf-error" role="alert">
            {error}
          </p>
        )}
        {results ? (
          <div role="status">
            <h3>Đã xử lý {results.length} người nhận</h3>
            {results.map((x) => (
              <p key={x.maNguoiDung}>
                #{x.maNguoiDung}:{' '}
                {x.daTonTai
                  ? 'Đã tồn tại, không gửi trùng'
                  : x.trangThaiGui === 'DaGui'
                    ? 'Đã gửi'
                    : x.trangThaiGui === 'Loi'
                      ? 'Gửi lỗi'
                      : 'Chờ gửi'}
                {x.loiGui ? ` · ${x.loiGui}` : ''}
              </p>
            ))}
            <p className="nf-muted">
              Email/Zalo chỉ ghi nhận kết quả mô phỏng.
            </p>
          </div>
        ) : (
          <fieldset disabled={busy} className="contents">
            <label>
              Tìm người nhận
              <input
                value={search}
                maxLength={100}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Nhập tên hoặc mã số…"
              />
            </label>
            <div className="nf-recipient-list" aria-label="Chọn người nhận">
              {loading ? (
                <p>Đang tìm…</p>
              ) : recipients.length ? (
                recipients.map((user) => (
                  <label className="nf-checkbox" key={user.maNguoiDung}>
                    <input
                      type="checkbox"
                      checked={selected.some(
                        (x) => x.maNguoiDung === user.maNguoiDung,
                      )}
                      onChange={(e) => {
                        setSelected((prev) =>
                          e.target.checked
                            ? [...prev, user]
                            : prev.filter(
                                (x) => x.maNguoiDung !== user.maNguoiDung,
                              ),
                        )
                        setPreview(null)
                      }}
                    />
                    {user.hoTen}
                    <small>{user.maSo}</small>
                  </label>
                ))
              ) : (
                <p className="nf-muted">Không tìm thấy người nhận.</p>
              )}
            </div>
            <p className="nf-muted">
              Đã chọn {selected.length} người. Kết quả tìm kiếm hiển thị tối đa
              30 tài khoản.
            </p>
            {selected.length > 0 && (
              <div className="nf-variable-list">
                {selected.map((x) => (
                  <button
                    key={x.maNguoiDung}
                    className="nf-btn"
                    onClick={() => {
                      setSelected((prev) =>
                        prev.filter((u) => u.maNguoiDung !== x.maNguoiDung),
                      )
                      setPreview(null)
                    }}
                  >
                    {x.hoTen} ×
                  </button>
                ))}
              </div>
            )}
            {Object.keys(values).map((key) => (
              <label key={key}>
                {`{${key}}`}
                <input
                  maxLength={10000}
                  value={values[key]}
                  onChange={(e) => {
                    setValues({ ...values, [key]: e.target.value })
                    setPreview(null)
                  }}
                  placeholder={`Giá trị cho ${key}`}
                />
              </label>
            ))}
            {template.bien.includes('TenNguoiNhan') && (
              <p className="nf-muted">
                {'{TenNguoiNhan}'} tự động dùng họ tên từng người nhận.
              </p>
            )}
            <label>
              Mã sự kiện
              <input
                required
                maxLength={120}
                pattern="[A-Za-z0-9][A-Za-z0-9:_.-]{0,119}"
                value={eventKey}
                onChange={(e) => setEventKey(e.target.value)}
              />
              <small>Giữ nguyên mã nếu cần gửi lại cùng một sự kiện.</small>
            </label>
            <button
              className="nf-btn"
              disabled={busy}
              onClick={() => void handlePreview()}
            >
              Xem trước nội dung
            </button>
            {preview && (
              <article className="nf-preview">
                <h3>{preview.tieuDe}</h3>
                <p className="nf-message-body">{preview.noiDung}</p>
              </article>
            )}
          </fieldset>
        )}
      </div>
      <div className="nf-dialog-footer">
        <button className="nf-btn" disabled={busy} onClick={onClose}>
          Đóng
        </button>
        {!results && (
          <button
            className="nf-btn nf-primary"
            disabled={
              busy ||
              !selected.length ||
              !/^[A-Za-z0-9][A-Za-z0-9:_.-]{0,119}$/.test(eventKey)
            }
            onClick={() => void handleSend()}
          >
            {busy ? 'Đang xử lý…' : 'Gửi thông báo'}
          </button>
        )}
      </div>
    </NotificationDialog>
  )
}
