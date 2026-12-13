import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import RegistrationDeadline from '../../components/common/RegistrationDeadline'
import { outlineService, type ExecutionItem } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { formatDate, panel, primary } from './shared'

export function ConfirmState({ label, at }: { label: string; at: string | null }) {
  return (
    <div className={`rounded-lg border p-3 ${at ? 'border-emerald-200 bg-emerald-50' : 'border-amber-200 bg-amber-50'}`}>
      <p className="text-sm text-slate-600">{label}</p>
      <p className={`font-semibold ${at ? 'text-emerald-800' : 'text-amber-800'}`}>{at ? `Đã xác nhận ${formatDate(at)}` : 'Chưa xác nhận'}</p>
    </div>
  )
}

/** SV06 (chủ nhiệm) và GV16 (GVHD): xác nhận thực hiện đề tài sau khi Khoa xác nhận đề cương đạt. */
export default function ExecutionConfirmationPage({ audience }: { audience: 'sinhvien' | 'giangvien' }) {
  const [items, setItems] = useState<ExecutionItem[] | null>(null)
  const [busyId, setBusyId] = useState<number | null>(null)

  const load = useCallback(async () => {
    try { setItems(audience === 'sinhvien' ? await outlineService.executionMine() : await outlineService.executionSupervisor()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [audience])
  useEffect(() => { void load() }, [load])

  const confirm = async (item: ExecutionItem) => {
    if (!await toast.confirm(`Xác nhận thực hiện đề tài "${item.tenDeTai}"? Bạn không thể hoàn tác.`, { confirmLabel: 'Xác nhận thực hiện' })) return
    setBusyId(item.maDeTai)
    try {
      const result = await outlineService.confirmExecution(item.maDeTai)
      toast.success(result.batDauThucHien ? 'Cả hai bên đã xác nhận. Đề tài bắt đầu thực hiện.' : 'Đã xác nhận. Đang chờ bên còn lại.')
      await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusyId(null) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-32 animate-pulse rounded-xl bg-slate-200/70" />)}</div>
  if (items.length === 0) {
    return <div className={`${panel} text-center text-base text-slate-500`}>
      {audience === 'sinhvien' ? 'Nhóm của bạn chưa có đề tài nào chờ xác nhận thực hiện.' : 'Chưa có đề tài hướng dẫn nào chờ xác nhận thực hiện.'}
    </div>
  }

  return (
    <div className="space-y-5">
      {items.map(item => {
        const started = item.trangThai === 'DangThucHien'
        return (
        <section key={item.maDeTai} className={`${panel} ${started ? 'opacity-90' : ''}`} aria-label={item.tenDeTai}>
          <div className="flex flex-wrap items-start justify-between gap-2">
            <h2 className="text-xl font-semibold leading-snug">{item.tenDeTai}</h2>
            {started && <span className="rounded-full bg-emerald-100 px-3 py-1 text-sm font-medium text-emerald-800">Đã bắt đầu thực hiện</span>}
          </div>
          <dl className="mt-3 grid gap-x-6 gap-y-1 text-base sm:grid-cols-[auto_1fr]">
            <dt className="text-slate-500">Chủ nhiệm</dt><dd>{item.truongNhom}</dd>
            <dt className="text-slate-500">GVHD</dt><dd>{item.gvhd}</dd>
            {item.ngayDeCuongDat && <><dt className="text-slate-500">Đề cương đạt</dt><dd>{formatDate(item.ngayDeCuongDat)}</dd></>}
          </dl>
          <p className="mt-3 text-base text-slate-600">
            {started ? 'Chủ nhiệm và GVHD đã xác nhận. Đề tài đang trong giai đoạn thực hiện.'
              : 'Đề cương đã được Khoa xác nhận đạt. Cần cả chủ nhiệm và GVHD xác nhận thì đề tài mới bắt đầu thực hiện.'}
          </p>
          {!started && <RegistrationDeadline mo={item.moXacNhan} han={item.hanXacNhan} action="xác nhận thực hiện" />}
          {!started && item.vaiTroCuaToi && (
            <p className="mt-2 text-sm text-slate-600">
              Nếu chưa thể đồng ý thực hiện, không bấm xác nhận. Hãy ghi rõ lý do và gửi
              <Link className="mx-1 font-medium text-primary underline" to={`/topics/${item.maDeTai}`}>
                yêu cầu ngoại lệ tại trang chi tiết đề tài
              </Link>
              để Khoa xem xét theo quy trình xử lý ngoại lệ; việc này không tự chuyển trạng thái đề tài.
            </p>
          )}
          <div className="mt-4 grid gap-3 sm:grid-cols-2">
            <ConfirmState label="Chủ nhiệm" at={item.ngayCNDTXacNhan} />
            <ConfirmState label="Giảng viên hướng dẫn" at={item.ngayGVHDXacNhan} />
          </div>
          <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
            <Link className="text-sm font-medium text-primary underline" to={`/topics/${item.maDeTai}`}>Xem tiến trình đề tài</Link>
            {started ? null : item.vaiTroCuaToi ? (
              item.coTheXacNhan
                ? <button className={primary} disabled={busyId === item.maDeTai} onClick={() => void confirm(item)}>
                    {busyId === item.maDeTai ? 'Đang gửi...' : 'Xác nhận thực hiện'}
                  </button>
                : <p className="text-base text-slate-600">{item.lyDoKhongXacNhan ?? 'Bạn đã xác nhận. Đang chờ bên còn lại.'}</p>
            ) : <p className="text-base text-slate-500">Chỉ chủ nhiệm mới xác nhận thực hiện. Bạn có thể theo dõi tại đây.</p>}
          </div>
        </section>
        )
      })}
    </div>
  )
}
