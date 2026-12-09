import Pagination from '../../components/common/Pagination'
import {
  channelLabels,
  formatNotificationDate,
} from '../../utils/notificationDisplay'
import { useCallback, useEffect, useState } from 'react'
import type { NotificationItem } from '../../types/notification'
import { useNotificationList } from '../../hooks/useNotificationList'
import {
  notificationError,
  notificationService,
} from '../../services/notificationService'
import { useNotificationSession } from '../../hooks/useNotificationSession'
import { Link } from 'react-router-dom'
import { notificationTarget } from '../../utils/notificationDisplay'
import {
  BellIcon,
  NotificationDialog,
} from '../../components/notifications/NotificationParts'

export default function NotificationsPage() {
  const { unread, refreshUnread } = useNotificationSession()
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(20)
  const [status, setStatus] = useState('')
  const [channel, setChannel] = useState('')
  const [search, setSearch] = useState('')
  const [keyword, setKeyword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [revision, setRevision] = useState(0)
  const [detail, setDetail] = useState<NotificationItem | null>(null)
  const {
    data,
    loading,
    error: loadError,
  } = useNotificationList(
    notificationService.list,
    {
      page,
      pageSize,
      search: keyword,
      kenhGui: channel || undefined,
      daDoc: status === '' ? undefined : status === 'read',
    },
    revision,
    true,
    setPage,
  )
  useEffect(() => {
    const timer = setTimeout(() => {
      setKeyword(search)
      setPage(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [search])

  // Mở thông báo là đọc luôn: hiện ngay là đã đọc, gửi máy chủ ở nền, lỗi thì báo và tải lại.
  const openItem = useCallback(
    (item: NotificationItem) => {
      setDetail(item.daDoc ? item : { ...item, daDoc: true })
      if (item.daDoc) return
      notificationService
        .read(item.maThongBao)
        .then(() => {
          void refreshUnread().catch(() => {})
          setRevision((x) => x + 1)
        })
        .catch((e) => {
          setError(notificationError(e))
          setDetail((current) =>
            current?.maThongBao === item.maThongBao ? { ...current, daDoc: false } : current,
          )
        })
    },
    [refreshUnread],
  )

  const handleRead = useCallback(
    async (item?: NotificationItem) => {
      setBusy(true)
      setError('')
      try {
        if (item) await notificationService.read(item.maThongBao)
        else await notificationService.readAll()
        await refreshUnread()
        if (item) {
          // Không mở lại hộp thoại nếu người dùng đã đóng/chuyển thông báo lúc chờ API.
          setDetail((current) =>
            current?.maThongBao === item.maThongBao
              ? { ...current, daDoc: true }
              : current,
          )
        }
        setRevision((x) => x + 1)
      } catch (e) {
        setError(notificationError(e))
      } finally {
        setBusy(false)
      }
    },
    [refreshUnread],
  )

  return (
    <div className="nf-content space-y-5">
      <div className="nf-page-heading">
        <div>
          <p className="nf-eyebrow">HỘP THƯ CÁ NHÂN</p>
          <h2>Thông báo của bạn</h2>
          <p>Theo dõi các cập nhật và thông tin liên quan đến đề tài.</p>
        </div>
        <button
          className="nf-btn nf-primary"
          disabled={busy || unread === 0}
          onClick={() => void handleRead()}
        >
          ✓ Đánh dấu tất cả đã đọc
        </button>
      </div>
      <div className="nf-stats">
        <div>
          <span>Chưa đọc</span>
          <strong className="nf-blue">{unread}</strong>
        </div>
        <div>
          <span>Kết quả đang hiển thị</span>
          <strong>{loading ? '—' : (data?.totalItems ?? 0)}</strong>
        </div>
        <div>
          <span>Cập nhật hộp thư</span>
          <button
            className="nf-text-btn"
            onClick={() => {
              setRevision((x) => x + 1)
              void refreshUnread().catch((e) => setError(notificationError(e)))
            }}
          >
            Làm mới ↻
          </button>
        </div>
      </div>
      <section className="nf-panel" aria-label="Danh sách thông báo">
        <div className="nf-toolbar">
          <div className="nf-tabs" role="group" aria-label="Lọc trạng thái đọc">
            {[
              ['', 'Tất cả'],
              ['unread', 'Chưa đọc'],
              ['read', 'Đã đọc'],
            ].map(([value, label]) => (
              <button
                key={value}
                className={status === value ? 'nf-tab-active' : ''}
                aria-pressed={status === value}
                onClick={() => {
                  setStatus(value)
                  setPage(1)
                }}
              >
                {label}
              </button>
            ))}
          </div>
          <div className="nf-actions nf-filter-inputs">
            <input
              aria-label="Tìm thông báo"
              placeholder="Tìm tiêu đề, nội dung…"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              maxLength={100}
            />
            <select
              aria-label="Kênh thông báo"
              value={channel}
              onChange={(e) => {
                setChannel(e.target.value)
                setPage(1)
              }}
            >
              <option value="">Tất cả kênh</option>
              {Object.entries(channelLabels).map(([key, label]) => (
                <option key={key} value={key}>
                  {label}
                </option>
              ))}
            </select>
          </div>
        </div>
        {(error || loadError) && (
          <p className="nf-error" role="alert">
            {error || loadError}
          </p>
        )}
        {loading ? (
          <div className="nf-empty" role="status">
            Đang tải thông báo…
          </div>
        ) : data?.items.length ? (
          <div className="nf-inbox">
            {data.items.map((item) => (
              <button
                key={item.maThongBao}
                className={`nf-notification ${!item.daDoc ? 'nf-unread' : ''}`}
                onClick={() => openItem(item)}
              >
                <span className="nf-item-icon">
                  <BellIcon />
                </span>
                <span className="nf-item-content">
                  <span className="nf-item-title">
                    {item.tieuDe}
                    {!item.daDoc && <i aria-label="Chưa đọc" />}
                  </span>
                  <span className="nf-item-body">{item.noiDung}</span>
                  <span className="nf-item-meta">
                    {channelLabels[item.kenhGui]} · {item.loaiThongBao}
                  </span>
                </span>
                <span className="nf-item-time">
                  <time>{formatNotificationDate(item.ngayTao)}</time>
                  <span
                    className={`nf-badge ${item.daDoc ? '' : 'nf-badge-blue'}`}
                  >
                    {item.daDoc ? 'Đã đọc' : 'Chưa đọc'}
                  </span>
                </span>
              </button>
            ))}
          </div>
        ) : (
          <div className="nf-empty">
            <BellIcon />
            <h3>
              {loadError
                ? 'Chưa tải được dữ liệu'
                : 'Không có thông báo phù hợp'}
            </h3>
            <p>
              {loadError
                ? 'Bấm Làm mới để thử lại.'
                : 'Thông báo mới sẽ xuất hiện tại đây.'}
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
      {detail && (
        <NotificationDialog
          title="Chi tiết thông báo"
          onClose={() => setDetail(null)}
        >
          <div className="nf-dialog-body">
            <p className="nf-eyebrow">
              {channelLabels[detail.kenhGui]} ·{' '}
              {formatNotificationDate(detail.ngayTao)}
            </p>
            <h3>{detail.tieuDe}</h3>
            <p className="nf-message-body">{detail.noiDung}</p>
            <p className="nf-muted">
              Trạng thái gửi:{' '}
              {detail.trangThaiGui === 'DaGui'
                ? 'Đã gửi'
                : detail.trangThaiGui === 'Loi'
                  ? 'Gửi lỗi'
                  : 'Chờ gửi'}
            </p>
            {detail.loiGui && <p className="nf-error">{detail.loiGui}</p>}
          </div>
          <div className="nf-dialog-footer">
            <button className="nf-btn" onClick={() => setDetail(null)}>
              Đóng
            </button>
            {notificationTarget(detail) && (
              <Link
                className="nf-btn nf-primary"
                to={notificationTarget(detail)!}
                onClick={() => setDetail(null)}
              >
                Mở nội dung liên quan
              </Link>
            )}
          </div>
        </NotificationDialog>
      )}
    </div>
  )
}
