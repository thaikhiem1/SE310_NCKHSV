import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { researchOperationsService, type StudentDefenseSchedule } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { Empty, PageTitle, card, dateTime } from '../operations/OperationsUI'

const councilRoleLabels: Record<string, string> = {
  ChuTich: 'Chủ tịch',
  ThuKy: 'Thư ký',
  UyVien: 'Ủy viên',
}

export default function StudentDefenseSchedulePage() {
  const [schedules, setSchedules] = useState<StudentDefenseSchedule[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [refreshKey, setRefreshKey] = useState(0)
  const refresh = useCallback(() => {
    setLoading(true)
    setRefreshKey(value => value + 1)
  }, [])

  useEffect(() => {
    let active = true
    void researchOperationsService.studentDefenseSchedules()
      .then(data => {
        if (!active) return
        setSchedules(data)
        setError('')
      })
      .catch(loadError => {
        if (active) setError(getErrorMessage(loadError))
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => { active = false }
  }, [refreshKey])

  return <div className="space-y-5">
    <PageTitle title="Lịch bảo vệ" description="Theo dõi thời gian, địa điểm và Hội đồng bảo vệ đề tài của nhóm."
      busy={loading} onRefresh={refresh}/>
    {error && <p role="alert" className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">{error}</p>}
    {!loading && !error && schedules.length === 0 && (
      <section className={card}><Empty text="Nhóm của bạn hiện chưa có lịch bảo vệ được công bố."/></section>
    )}
    <div className="space-y-4">
      {schedules.map(schedule => <article key={schedule.maLich} className={`${card} space-y-4`}>
        <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 pb-3">
          <div>
            <Link to={`/topics/${schedule.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
              {schedule.tenDeTai}
            </Link>
            <p className="mt-1 text-sm text-slate-500">{schedule.tenHoiDong} · Lần bảo vệ {schedule.lanBaoVe}</p>
          </div>
        </div>
        <dl className="grid gap-3 text-sm sm:grid-cols-2">
          <div><dt className="font-semibold text-slate-600">Thời gian</dt>
            <dd className="mt-1">{dateTime(schedule.thoiGianBatDau)} — {dateTime(schedule.thoiGianKetThuc)}</dd></div>
          <div><dt className="font-semibold text-slate-600">Địa điểm</dt>
            <dd className="mt-1">Phòng {schedule.phongBaoVe}</dd></div>
        </dl>
        <section className="border-t border-slate-100 pt-3">
          <h2 className="font-semibold">Thành viên Hội đồng</h2>
          {schedule.thanhVien.length
            ? <ul className="mt-2 grid gap-2 text-sm sm:grid-cols-2">
              {schedule.thanhVien.map((member, index) => <li key={`${member.maSo}-${index}`}>
                {member.hoTen} · {member.maSo} · {councilRoleLabels[member.vaiTro] ?? 'Ủy viên'}
              </li>)}
            </ul>
            : <p className="mt-2 text-sm text-slate-500">Chưa có thông tin thành viên Hội đồng.</p>}
        </section>
      </article>)}
    </div>
  </div>
}
