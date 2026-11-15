import { useEffect, useRef, useState } from 'react'
import { topicApiError } from '../../services/topicService'
import type { StudentLeaderGroup } from '../../types/studentTopic'
import type { TopicDetail } from '../../types/topic'

type TopicRegistrationDialogProps = {
  topic: TopicDetail
  group: StudentLeaderGroup
  open: boolean
  onClose: () => void
  onConfirm: () => Promise<void>
}

export default function TopicRegistrationDialog({
  topic, group, open, onClose, onConfirm,
}: TopicRegistrationDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const dialog = dialogRef.current
    if (!dialog) return
    if (open && !dialog.open) dialog.showModal()
    if (!open && dialog.open) dialog.close()
  }, [open])

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (pending) return
    setPending(true)
    setError(null)
    try {
      await onConfirm()
      onClose()
    } catch (requestError) {
      setError(topicApiError(requestError).message)
    } finally {
      setPending(false)
    }
  }

  return (
    <dialog
      ref={dialogRef}
      aria-labelledby="topic-registration-title"
      onCancel={event => { event.preventDefault(); if (!pending) onClose() }}
      className="m-auto w-[calc(100%-2rem)] max-w-lg rounded-2xl border border-gray-200 bg-white p-0 shadow-xl backdrop:bg-black/40"
    >
      <form onSubmit={event => void handleSubmit(event)} className="space-y-4 p-5 sm:p-6">
        <h3 id="topic-registration-title" className="text-xl font-bold">Xác nhận đăng ký đề tài</h3>
        <p>Bạn sẽ gửi yêu cầu cho nhóm <strong>{group.maNhom}</strong> đăng ký đề tài:</p>
        <p className="rounded-lg bg-page p-3 font-semibold">{topic.tenDeTai}</p>
        {error && <p role="alert" className="rounded-lg bg-danger/10 p-3 text-danger">{error}</p>}
        <div className="flex justify-end gap-3">
          <button type="button" disabled={pending} onClick={onClose}
            className="rounded-lg border border-gray-300 px-4 py-2 font-semibold disabled:opacity-50">
            Hủy
          </button>
          <button type="submit" disabled={pending}
            className="rounded-lg bg-primary px-4 py-2 font-semibold text-white disabled:opacity-50">
            {pending ? 'Đang gửi…' : 'Xác nhận đăng ký'}
          </button>
        </div>
      </form>
    </dialog>
  )
}
