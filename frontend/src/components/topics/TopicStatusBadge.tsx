import { statusInfo, TONE_CLASS } from '../../utils/topicDisplay'

type Props = { status: string | null | undefined; size?: 'sm' | 'lg'; className?: string }

/**
 * Nhãn trạng thái đề tài. Cỡ nhỏ (trong bảng) dùng nhãn ngắn một dòng, kèm chú thích đầy đủ khi rê chuột;
 * cỡ lớn (đầu trang chi tiết) dùng nhãn đầy đủ.
 */
export default function TopicStatusBadge({ status, size = 'sm', className = '' }: Props) {
  const info = statusInfo(status)
  const large = size === 'lg'
  const sizing = large ? 'px-4 py-1.5 text-base' : 'px-2.5 py-0.5 text-sm'
  return (
    <span
      title={[info.label, info.hint].filter(Boolean).join(' - ')}
      className={`inline-flex items-center whitespace-nowrap rounded-full border font-semibold ${sizing} ${TONE_CLASS[info.tone]} ${className}`}
    >
      {large ? info.label : info.short}
    </span>
  )
}
