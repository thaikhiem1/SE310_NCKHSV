import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { groupResearchService, type RoundChoice } from '../../services/groupResearchService'
import RegistrationDeadline from '../../components/common/RegistrationDeadline'
import { formatDate, panel, secondary, problem } from './shared'

type ActiveRoundState = {
  round: RoundChoice | null
  loading: boolean
  error: string
  refresh: () => Promise<void>
}

const ActiveRoundContext = createContext<ActiveRoundState | null>(null)

export function useStudentActiveRound() {
  const value = useContext(ActiveRoundContext)
  if (!value) throw new Error('StudentActiveRoundProvider is required for student group pages.')
  return value
}

export function StudentActiveRoundProvider({ children }: { children: ReactNode }) {
  const [round, setRound] = useState<RoundChoice | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const refresh = useCallback(async () => {
    setLoading(true)
    try {
      const active = await groupResearchService.rounds()
      if (active.length > 1) throw new Error('Có nhiều đợt đang kích hoạt. Vui lòng liên hệ quản trị viên.')
      setRound(active[0] ?? null)
      setError('')
    } catch (err) {
      setRound(null)
      setError(problem(err))
    } finally {
      setLoading(false)
    }
  }, [])
  useEffect(() => { void refresh() }, [refresh])

  const outsideDates = round && (Date.now() < new Date(round.ngayBatDau).getTime() ||
    Date.now() > new Date(round.ngayKetThuc).getTime())

  return <ActiveRoundContext.Provider value={{ round, loading, error, refresh }}>
    <div className="space-y-4">
      <section className={panel} aria-label="Đợt nghiên cứu hiện tại">
      {loading ? <p role="status" className="text-sm text-pending">Đang tải đợt nghiên cứu hiện tại...</p> :
        error ? <div role="alert" className="flex flex-wrap items-center justify-between gap-3">
          <p className="text-sm text-red-700">Không thể xác định đợt đang kích hoạt: {error}</p>
          <button type="button" className={secondary} onClick={() => void refresh()}>Thử tải lại</button>
        </div> :
        round ? <div className="space-y-1">
          <p className="text-sm text-pending">Đợt nghiên cứu đang kích hoạt</p>
          <p className="font-semibold">{round.tenDot}</p>
          <p className="text-sm text-pending">Thời gian đợt: {formatDate(round.ngayBatDau)} – {formatDate(round.ngayKetThuc)}</p>
          <RegistrationDeadline mo={round.dangKyMo} han={round.dangKyHan} />
          {outsideDates && <p className="text-sm text-amber-700">Đợt đã kích hoạt nhưng hiện nằm ngoài thời gian hoạt động. Chưa thể đăng ký đề tài.</p>}
        </div> : <p role="status" className="text-sm text-pending">Hiện không có đợt nghiên cứu nào đang kích hoạt. Bạn chưa thể tạo nhóm hoặc gửi đề xuất mới.</p>}
      </section>
      {children}
    </div>
  </ActiveRoundContext.Provider>
}
