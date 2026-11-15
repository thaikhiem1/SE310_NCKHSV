import type { DuplicateCheckResult, MucTrungLap } from '../../types/duplicateCheck'
import { formatPercent } from '../../utils/duplicateCheck'

type DuplicateCheckPanelProps = {
  result: DuplicateCheckResult | null
  loading: boolean
  error: string | null
  giaiTrinh: string
  onGiaiTrinhChange: (value: string) => void
  /** Lỗi của trường giải trình trả từ backend (422), nếu có. */
  giaiTrinhError?: string
  disabled?: boolean
}

const levelStyle: Record<MucTrungLap, string> = {
  KhongTrung: 'border-success/40 bg-success/10',
  CanhBao: 'border-warning/50 bg-warning/10',
  Chan: 'border-danger/40 bg-danger/10',
}

function levelMessage(result: DuplicateCheckResult): string {
  const rate = formatPercent(result.tyLeCaoNhat)
  if (result.mucTrung === 'KhongTrung') {
    return `Không phát hiện đề tài trùng (tỷ lệ cao nhất ${rate}, dưới ngưỡng cảnh báo ${formatPercent(result.nguongCanhBao)}).`
  }
  if (result.mucTrung === 'CanhBao') {
    return `Đề tài trùng ${rate}, vượt ngưỡng cảnh báo ${formatPercent(result.nguongCanhBao)}. Bạn cần giải trình để tiếp tục.`
  }
  return result.choPhepDiTiep
    ? `Đề tài trùng ${rate}, vượt ngưỡng chặn ${formatPercent(result.nguongChan)}. Bạn vẫn có thể tiếp tục nếu giải trình.`
    : `Đề tài trùng ${rate}, vượt ngưỡng chặn ${formatPercent(result.nguongChan)}. Không thể gửi, vui lòng sửa nội dung.`
}

/** Hiển thị kết quả kiểm tra trùng lặp: mức, danh sách đề tài trùng và ô giải trình khi ở mức cảnh báo. */
export default function DuplicateCheckPanel({
  result,
  loading,
  error,
  giaiTrinh,
  onGiaiTrinhChange,
  giaiTrinhError,
  disabled = false,
}: DuplicateCheckPanelProps) {
  if (loading) {
    return (
      <p role="status" className="rounded-xl border border-gray-200 bg-white px-4 py-3 text-base text-pending">
        Đang kiểm tra trùng lặp…
      </p>
    )
  }

  if (error) {
    return (
      <p role="alert" className="rounded-xl border border-danger/40 bg-danger/10 px-4 py-3 text-base text-danger">
        Không kiểm tra được trùng lặp: {error}
      </p>
    )
  }

  if (!result) return null

  return (
    <section aria-label="Kiểm tra trùng lặp" className="space-y-4">
      <p
        role={result.choPhepDiTiep ? 'status' : 'alert'}
        className={`rounded-xl border px-4 py-3 text-base font-medium ${levelStyle[result.mucTrung]}`}
      >
        {levelMessage(result)}
      </p>

      {result.deTaiTrung.length > 0 && (
        <div className="overflow-x-auto rounded-xl border border-gray-200 bg-white">
          <table className="w-full min-w-[32rem] text-left text-base">
            <caption className="sr-only">Các đề tài trùng lặp</caption>
            <thead className="bg-page text-sm uppercase text-pending">
              <tr>
                <th scope="col" className="px-4 py-2 font-semibold">Đề tài</th>
                <th scope="col" className="px-4 py-2 font-semibold">Đợt</th>
                <th scope="col" className="px-4 py-2 font-semibold">Tình trạng</th>
                <th scope="col" className="px-4 py-2 text-right font-semibold">Tỷ lệ trùng</th>
              </tr>
            </thead>
            <tbody>
              {result.deTaiTrung.map((match) => (
                <tr key={match.maDeTai} className="border-t border-gray-100">
                  <td className="px-4 py-3 font-medium">{match.tenDeTai}</td>
                  <td className="px-4 py-3">Đợt {match.maDot}</td>
                  <td className="px-4 py-3">{match.daLuuTru ? 'Đã lưu trữ' : 'Đang thực hiện'}</td>
                  <td className="px-4 py-3 text-right">
                    <span className="font-semibold">{formatPercent(match.tyLe)}</span>
                    <span className="block text-sm text-pending">
                      Tên {formatPercent(match.tyLeTen)}
                      {match.tyLeNoiDung !== null && ` · Nội dung ${formatPercent(match.tyLeNoiDung)}`}
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {result.canGiaiTrinh && (
        <div>
          <label htmlFor="duplicate-giai-trinh" className="block text-base font-medium">
            Giải trình <span className="text-danger">*</span>
          </label>
          <p className="mt-1 text-sm text-pending">
            Nêu rõ vì sao đề tài của bạn vẫn khác các đề tài trên (phạm vi, đối tượng, phương pháp).
          </p>
          <textarea
            id="duplicate-giai-trinh"
            value={giaiTrinh}
            onChange={(event) => onGiaiTrinhChange(event.target.value)}
            disabled={disabled}
            rows={4}
            required
            aria-invalid={Boolean(giaiTrinhError)}
            aria-describedby={giaiTrinhError ? 'duplicate-giai-trinh-error' : undefined}
            className="mt-2 block w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-base outline-none focus:border-primary focus:ring-2 focus:ring-primary/20 disabled:opacity-60"
          />
          {giaiTrinhError && (
            <p id="duplicate-giai-trinh-error" role="alert" className="mt-1 text-base text-danger">
              {giaiTrinhError}
            </p>
          )}
        </div>
      )}
    </section>
  )
}
