const dateTime = (iso: string) =>
  new Date(iso).toLocaleString('vi-VN', { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit', year: 'numeric' })

/** Trạng thái cửa sổ đăng ký và mức độ khẩn, để tô màu. */
function windowInfo(mo: string | null | undefined, han: string | null | undefined, now = Date.now()) {
  if (!mo || !han) return { text: 'Đợt chưa đặt thời hạn đăng ký.', tone: 'border-slate-200 bg-slate-50 text-slate-700' }
  if (now < Date.parse(mo)) return { text: `Chưa mở. Mở đăng ký lúc ${dateTime(mo)}.`, tone: 'border-slate-200 bg-slate-50 text-slate-700' }
  if (now > Date.parse(han)) return { text: `Đã hết hạn lúc ${dateTime(han)}.`, tone: 'border-rose-200 bg-rose-50 text-rose-800' }
  const days = Math.ceil((Date.parse(han) - now) / 86_400_000)
  const left = days <= 0 ? 'Hạn là hôm nay' : `Còn ${days} ngày`
  const tone = days <= 3 ? 'border-amber-200 bg-amber-50 text-amber-800' : 'border-emerald-200 bg-emerald-50 text-emerald-800'
  return { text: `${left}. Hạn chót ${dateTime(han)}.`, tone }
}

/** Hiển thị hạn đăng ký đề tài (mốc "Đăng ký đề tài" của đợt), giống chỗ hạn nộp đề cương. */
export default function RegistrationDeadline({ mo, han, action = 'đăng ký đề tài' }: {
  mo?: string | null; han?: string | null; action?: string
}) {
  const info = windowInfo(mo, han)
  return (
    <p role="status" className={`mt-2 inline-block rounded-lg border px-3 py-1.5 text-sm font-medium ${info.tone}`}>
      Hạn {action}: {info.text}
    </p>
  )
}
