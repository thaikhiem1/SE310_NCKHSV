import { useEffect, useState } from 'react'
import { formatDate } from '../../pages/groupResearch/shared'
import { kanbanService, type KanbanSummary } from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'

const SPRINT_LABEL: Record<string, string> = { ChuaBatDau: 'Chưa bắt đầu', DangChay: 'Đang chạy', DaKetThuc: 'Đã kết thúc' }

function Stat({ label, value, tone = 'text-slate-900' }: { label: string; value: string | number; tone?: string }) {
  return (
    <div className="rounded-xl border border-slate-200 bg-slate-50 px-3 py-2">
      <p className="text-xs font-medium uppercase tracking-wide text-slate-500">{label}</p>
      <p className={`text-xl font-bold ${tone}`}>{value}</p>
    </div>
  )
}

/**
 * Tóm tắt Kanban của một đề tài (UC-23): tiến độ chung, theo sprint và theo thành viên, số task quá hạn và số lần bị
 * trả về. Là căn cứ để GVHD chấm điểm quá trình. `version` đổi thì tải lại (sau mỗi thao tác trên bảng).
 */
export default function KanbanSummaryPanel({ topicId, version = 0 }: { topicId: number; version?: number }) {
  const [data, setData] = useState<KanbanSummary | null>(null)
  const [error, setError] = useState('')
  const [open, setOpen] = useState(false)

  useEffect(() => {
    let alive = true
    kanbanService.summary(topicId)
      .then(next => { if (alive) { setData(next); setError('') } })
      .catch(e => { if (alive) setError(getErrorMessage(e)) })
    return () => { alive = false }
  }, [topicId, version])

  if (error) return <p role="alert" className="rounded-xl bg-rose-50 px-4 py-3 text-base text-rose-700">{error}</p>
  if (!data) return <div className="h-24 animate-pulse rounded-2xl bg-slate-200/70" aria-busy="true" />

  return (
    <section aria-label="Tóm tắt tiến độ" className="rounded-2xl border border-slate-300 bg-white p-5 shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-lg font-bold text-slate-900">Tóm tắt tiến độ</h2>
        <p className="text-sm text-slate-500">
          {data.sprintDaKetThuc}/{data.soSprint} sprint đã kết thúc
          {data.capNhatGanNhat && <> · cập nhật gần nhất {formatDate(data.capNhatGanNhat)}</>}
        </p>
      </div>
      <div className="mt-3 grid grid-cols-2 gap-2 sm:grid-cols-5">
        <Stat label="Tiến độ" value={`${data.tienDo}%`} tone="text-emerald-700" />
        <Stat label="Task xong" value={`${data.taskXong}/${data.tongTask}`} />
        <Stat label="Chờ duyệt" value={data.choDuyet} tone={data.choDuyet > 0 ? 'text-amber-700' : 'text-slate-900'} />
        <Stat label="Quá hạn" value={data.quaHan} tone={data.quaHan > 0 ? 'text-rose-700' : 'text-slate-900'} />
        <Stat label="Lần bị trả về" value={data.soLanTraVe} />
      </div>
      <button type="button" className="mt-3 text-base font-semibold text-primary hover:underline" aria-expanded={open}
        onClick={() => setOpen(v => !v)}>{open ? 'Ẩn chi tiết' : 'Xem chi tiết theo sprint và thành viên'}</button>
      {open && (
        <div className="mt-3 grid gap-4 2xl:grid-cols-2">
          <div className="overflow-x-auto">
            <table className="w-full min-w-[26rem] text-left text-sm">
              <caption className="pb-2 text-left text-base font-semibold text-slate-800">Theo sprint</caption>
              <thead><tr className="text-slate-500"><th className="py-1 pr-2">Sprint</th><th className="pr-2">Trạng thái</th><th className="pr-2">Xong</th><th className="pr-2">Quá hạn</th><th>%</th></tr></thead>
              <tbody>
                {data.sprints.map(s => (
                  <tr key={s.maGiaiDoan} className="border-t border-slate-200">
                    <td className="py-1.5 pr-2 font-medium">{s.ten}</td>
                    <td className="pr-2">{SPRINT_LABEL[s.trangThai] ?? s.trangThai}</td>
                    <td className="pr-2">{s.taskXong}/{s.tongTask}</td>
                    <td className={`pr-2 ${s.quaHan > 0 ? 'font-semibold text-rose-700' : ''}`}>{s.quaHan}</td>
                    <td>{s.tienDo}%</td>
                  </tr>
                ))}
                {data.sprints.length === 0 && <tr><td colSpan={5} className="py-2 text-slate-500">Chưa có sprint.</td></tr>}
              </tbody>
            </table>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full min-w-[26rem] text-left text-sm">
              <caption className="pb-2 text-left text-base font-semibold text-slate-800">Theo thành viên</caption>
              <thead><tr className="text-slate-500"><th className="py-1 pr-2">Thành viên</th><th className="pr-2">Xong</th><th className="pr-2">Quá hạn</th><th className="pr-2">Trả về</th><th>%</th></tr></thead>
              <tbody>
                {data.thanhVien.map(m => (
                  <tr key={m.maNguoiDung} className="border-t border-slate-200">
                    <td className="py-1.5 pr-2 font-medium">{m.hoTen}{m.laNhomTruong && <span className="ml-1 text-xs text-slate-500">(CNĐT)</span>}</td>
                    <td className="pr-2">{m.hoanThanh}/{m.duocGiao}</td>
                    <td className={`pr-2 ${m.quaHan > 0 ? 'font-semibold text-rose-700' : ''}`}>{m.quaHan}</td>
                    <td className="pr-2">{m.soLanTraVe}</td>
                    <td>{m.tienDo}%</td>
                  </tr>
                ))}
              </tbody>
            </table>
            <p className="mt-2 text-xs text-slate-500">Task chưa giao được tính cho người tạo.</p>
          </div>
        </div>
      )}
    </section>
  )
}
