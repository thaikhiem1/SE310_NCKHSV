import { useEffect, useRef } from 'react'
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
  const dialogRef = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = dialogRef.current
    if (dialog && !dialog.open) dialog.showModal()
  }, [])

  return (
    <dialog
      ref={dialogRef}
      aria-label="Chi tiết đề tài"
      onCancel={event => { event.preventDefault(); onClose() }}
      onClick={event => {
        if (event.target !== event.currentTarget) return
        const bounds = event.currentTarget.getBoundingClientRect()
        if (event.clientX < bounds.left || event.clientX > bounds.right || event.clientY < bounds.top || event.clientY > bounds.bottom) onClose()
      }}
      className="m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-2xl overflow-y-auto rounded-2xl border border-gray-200 bg-white p-0 shadow-xl backdrop:bg-black/40"
    >
      <section className="space-y-3 p-4 sm:p-6">
        <div className="flex items-start justify-between gap-3">
          <h3 className="break-words text-xl font-bold">{topic.tenDeTai}</h3>
          <button type="button" autoFocus onClick={onClose} className="rounded-lg border border-gray-200 px-3 py-1.5 hover:bg-page">Đóng</button>
        </div>
        <TopicStatusBadges item={topic} />
        <dl className="grid gap-3 text-base sm:grid-cols-2">
          <div><dt className="font-semibold">Giảng viên hướng dẫn</dt><dd>{topic.giangVien?.hoTen ?? '–'}</dd></div>
          <div><dt className="font-semibold">Đợt</dt><dd>{periodName ?? `Đợt ${topic.maDot}`}</dd></div>
          <div className="sm:col-span-2"><dt className="font-semibold">Mô tả</dt><dd className="whitespace-pre-line break-words">{topic.moTa}</dd></div>
          <div className="sm:col-span-2"><dt className="font-semibold">Mục tiêu</dt><dd className="whitespace-pre-line break-words">{topic.mucTieu}</dd></div>
        </dl>
        {footer}
      </section>
    </dialog>
  )
}
