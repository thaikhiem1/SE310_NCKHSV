import Pagination from '../../components/common/Pagination'
import {
  channelLabels,
  formatNotificationDate,
} from '../../utils/notificationDisplay'
import { useEffect, useState } from 'react'
import type { NotificationTemplate } from '../../types/notification'
import { useNotificationList } from '../../hooks/useNotificationList'
import {
  notificationError,
  notificationService,
} from '../../services/notificationService'
import { useNotificationSession } from '../../hooks/useNotificationSession'
import { NotificationDialog } from '../../components/notifications/NotificationParts'
import NotificationTemplateEditor from '../../components/notifications/NotificationTemplateEditor'
import NotificationSendDialog from '../../components/notifications/NotificationSendDialog'

export default function NotificationTemplatesPage() {
  const { user, refreshUnread } = useNotificationSession()
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(20)
  const [search, setSearch] = useState('')
  const [keyword, setKeyword] = useState('')
  const [channel, setChannel] = useState('')
  const [status, setStatus] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [revision, setRevision] = useState(0)
  const [editing, setEditing] = useState<NotificationTemplate | 'new' | null>(
    null,
  )
  const [deleting, setDeleting] = useState<NotificationTemplate | null>(null)
  const [sending, setSending] = useState<NotificationTemplate | null>(null)
  const {
    data,
    loading,
    error: loadError,
  } = useNotificationList(
    notificationService.templates,
    {
      page,
      pageSize,
      search: keyword,
      kenhGui: channel || undefined,
      bat: status === '' ? undefined : status === 'active',
    },
    revision,
    user.vaiTro === 'Admin',
    setPage,
  )
  useEffect(() => {
    const timer = setTimeout(() => {
      setKeyword(search)
      setPage(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [search])
  const handleDelete = async () => {
    if (!deleting) return
    setBusy(true)
    setError('')
    try {
      await notificationService.deleteTemplate(deleting.maMau)
      setDeleting(null)
      setNotice('Đã xóa mẫu thông báo.')
      if (data?.items.length === 1 && page > 1) setPage(page - 1)
      setRevision((x) => x + 1)
    } catch (e) {
      setError(notificationError(e))
      setDeleting(null)
    } finally {
      setBusy(false)
    }
  }
  if (user.vaiTro !== 'Admin')
    return (
      <div className="nf-panel nf-empty" role="alert">
        <h2>Không có quyền truy cập</h2>
        <p>Chức năng quản lý mẫu thông báo dành cho Admin.</p>
      </div>
    )
  return (
    <div className="nf-content space-y-5">
      <div className="nf-page-heading">
        <div>
          <p className="nf-eyebrow">QUẢN TRỊ HỆ THỐNG</p>
          <h2>Mẫu thông báo</h2>
          <p>Quản lý nội dung và kênh gửi cho từng loại sự kiện.</p>
        </div>
        <button className="nf-btn nf-primary" onClick={() => setEditing('new')}>
          + Tạo mẫu thông báo
        </button>
      </div>
      <div className="nf-channel-note">
        <strong>Trong hệ thống</strong>
        <span>Thông báo được lưu vào hộp thư cá nhân.</span>
        <strong>Email / Zalo ZNS</strong>
        <span>Đang dùng bộ gửi mô phỏng.</span>
      </div>
      {notice && (
        <p className="nf-success" role="status">
          {notice}
        </p>
      )}
      <section className="nf-panel">
        <div className="nf-toolbar">
          <h3>
            Danh sách mẫu{' '}
            <span className="nf-badge">
              {loading ? '…' : (data?.totalItems ?? 0)}
            </span>
          </h3>
          <button
            className="nf-text-btn"
            onClick={() => setRevision((x) => x + 1)}
          >
            Làm mới ↻
          </button>
        </div>
        <div className="nf-toolbar nf-filter-inputs">
          <input
            aria-label="Tìm mẫu thông báo"
            placeholder="Tìm loại, tiêu đề hoặc nội dung…"
            maxLength={100}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select
            aria-label="Lọc kênh gửi"
            value={channel}
            onChange={(e) => {
              setChannel(e.target.value)
              setPage(1)
            }}
          >
            <option value="">Tất cả kênh</option>
            {Object.entries(channelLabels).map(([key, text]) => (
              <option key={key} value={key}>
                {text}
              </option>
            ))}
          </select>
          <select
            aria-label="Lọc trạng thái mẫu"
            value={status}
            onChange={(e) => {
              setStatus(e.target.value)
              setPage(1)
            }}
          >
            <option value="">Tất cả trạng thái</option>
            <option value="active">Hoạt động</option>
            <option value="inactive">Ngừng hoạt động</option>
          </select>
        </div>
        {(error || loadError) && (
          <p className="nf-error" role="alert">
            {error || loadError}
          </p>
        )}
        {loading ? (
          <div className="nf-empty" role="status">
            Đang tải mẫu thông báo…
          </div>
        ) : data?.items.length ? (
          <div className="nf-table-wrap">
            <table className="nf-table">
              <thead>
                <tr>
                  <th>Mẫu / Loại sự kiện</th>
                  <th>Kênh gửi</th>
                  <th>Trạng thái</th>
                  <th>Cập nhật</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((item) => (
                  <tr key={item.maMau}>
                    <td>
                      <strong className="nf-template-title">
                        {item.tieuDeMau}
                      </strong>
                      <small>
                        #{item.maMau} · {item.loaiThongBao}
                      </small>
                    </td>
                    <td>{channelLabels[item.kenhGui]}</td>
                    <td>
                      <span
                        className={`nf-badge ${item.bat ? 'nf-badge-green' : ''}`}
                      >
                        {item.bat ? 'Hoạt động' : 'Ngừng hoạt động'}
                      </span>
                    </td>
                    <td className="nf-date-cell">
                      {formatNotificationDate(item.ngayCapNhat)}
                    </td>
                    <td>
                      <div className="nf-actions">
                        <button
                          className="nf-text-btn"
                          onClick={() => setEditing(item)}
                        >
                          Chi tiết / Sửa
                        </button>
                        <button
                          className="nf-text-btn"
                          disabled={!item.bat}
                          onClick={() => setSending(item)}
                        >
                          Gửi
                        </button>
                        <button
                          className="nf-text-btn nf-danger-text"
                          onClick={() => setDeleting(item)}
                        >
                          Xóa
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="nf-empty">
            <h3>
              {loadError ? 'Chưa tải được dữ liệu' : 'Chưa có mẫu phù hợp'}
            </h3>
            <p>
              {loadError
                ? 'Bấm Làm mới để thử lại.'
                : 'Tạo mẫu mới hoặc thay đổi bộ lọc.'}
            </p>
          </div>
        )}
        {data && !loading && (
          <div className="p-4 sm:p-6">
            <Pagination
              page={data.page}
              pageSize={data.pageSize}
              totalItems={data.totalItems}
              totalPages={data.totalPages}
              pageSizeOptions={[10, 20, 50]}
              onPageChange={setPage}
              onPageSizeChange={(size) => {
                setPageSize(size)
                setPage(1)
              }}
            />
          </div>
        )}
      </section>
      {editing && (
        <NotificationTemplateEditor
          template={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null)
            setNotice('Đã lưu mẫu thông báo.')
            setRevision((x) => x + 1)
          }}
        />
      )}
      {deleting && (
        <NotificationDialog
          title="Xóa mẫu thông báo?"
          onClose={() => {
            if (!busy) setDeleting(null)
          }}
        >
          <div className="nf-dialog-body">
            <p>
              Xóa mẫu <strong>{deleting.loaiThongBao}</strong> qua kênh{' '}
              {channelLabels[deleting.kenhGui]}?
            </p>
            <p className="nf-muted">
              Mẫu đã được dùng sẽ được giữ lại. Có thể sửa mẫu và bỏ chọn Hoạt
              động.
            </p>
          </div>
          <div className="nf-dialog-footer">
            <button
              className="nf-btn"
              disabled={busy}
              onClick={() => setDeleting(null)}
            >
              Hủy
            </button>
            <button
              className="nf-btn nf-danger"
              disabled={busy}
              onClick={() => void handleDelete()}
            >
              {busy ? 'Đang xóa…' : 'Xác nhận xóa'}
            </button>
          </div>
        </NotificationDialog>
      )}
      {sending && (
        <NotificationSendDialog
          template={sending}
          onClose={() => setSending(null)}
          onSent={refreshUnread}
        />
      )}
    </div>
  )
}
