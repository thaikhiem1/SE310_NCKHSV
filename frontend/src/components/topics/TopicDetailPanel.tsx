import type { TopicDetail } from '../../types/topic'
import { TopicStatusBadges } from './TopicTable'

type TopicDetailPanelProps = {
  topic: TopicDetail
  periodName?: string
  onClose: () => void
  /** Chỗ cho hành động bổ sung (ví dụ nút đăng ký ở SV03). */
  footer?: React.ReactNode
}

export default function TopicDetailPanel({ topic, periodName, onClose, footer }: TopicDetailPanelProps) {
  return (
    <section aria-label="Chi tiết đề tài" className="space-y-3 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6">
      <div className="flex items-start justify-between gap-3">
        <h3 className="text-xl font-bold">{topic.tenDeTai}</h3>
        <button type="button" onClick={onClose} className="rounded-lg border border-gray-200 px-3 py-1.5 hover:bg-page">Đóng</button>
      </div>
      <TopicStatusBadges item={topic} />
      <dl className="grid gap-3 text-base sm:grid-cols-2">
        <div><dt className="font-semibold">Giảng viên hướng dẫn</dt><dd>{topic.giangVien?.hoTen ?? '–'}</dd></div>
        <div><dt className="font-semibold">Đợt</dt><dd>{periodName ?? `Đợt ${topic.maDot}`}</dd></div>
        <div className="sm:col-span-2"><dt className="font-semibold">Mô tả</dt><dd className="whitespace-pre-line">{topic.moTa}</dd></div>
        <div className="sm:col-span-2"><dt className="font-semibold">Mục tiêu</dt><dd className="whitespace-pre-line">{topic.mucTieu}</dd></div>
      </dl>
      {footer}
    </section>
  )
}
