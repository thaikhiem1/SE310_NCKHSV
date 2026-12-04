import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { researchOperationsService, type LecturerCouncil } from '../../services/researchOperationsService'
import { defenseCouncilStatusLabel, defenseScheduleStatusLabel } from '../../utils/defenseStatusLabels'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field } from './OperationsUI'

type Mode = 'scoring' | 'finalize' | 'minutes'
const modeDetails: Record<Mode, { title: string; help: string; note: string }> = {
  scoring: {
    title: 'Hội đồng · Nhập điểm',
    help: 'GV10 · Xem đề tài và lịch bảo vệ thuộc Hội đồng mà bạn được phân công.',
    note: 'Phần nhập điểm Hội đồng độc lập chưa có service tính điểm và rubric hoàn chỉnh. Chưa mở chức năng nhập điểm.',
  },
  finalize: {
    title: 'Hội đồng · Chốt điểm',
    help: 'GV11 · Theo dõi kết quả chốt điểm theo lịch bảo vệ và vai trò của giảng viên.',
    note: 'Chốt điểm thuộc quyền Chủ tịch Hội đồng và phải kiểm tra đủ điểm/chênh lệch. Nghiệp vụ này chưa được tích hợp, nên không có nút chốt điểm.',
  },
  minutes: {
    title: 'Hội đồng · Biên bản & chỉnh sửa',
    help: 'GV12 · Xem lịch, kết luận và trạng thái chỉnh sửa sau bảo vệ.',
    note: 'Chưa có quy trình tạo biên bản và xác nhận chỉnh sửa đầy đủ. Các trường dưới đây chỉ là dữ liệu đã ghi nhận trong lịch bảo vệ.',
  },
}
const roleText = (role: string) => ({ ChuTich: 'Chủ tịch', ThuKy: 'Thư ký', UyVien: 'Ủy viên' }[role] || 'Thành viên')

export default function LecturerCouncilPage({ mode }: { mode: Mode }) {
  const [items, setItems] = useState<LecturerCouncil[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [limited, setLimited] = useState(false)
  const [search, setSearch] = useState('')
  const [round, setRound] = useState('all')
  const load = useCallback(async () => {
    setLoading(true)
    try {
      const result = await researchOperationsService.lecturerCommittees()
      setItems(result.items)
      setLimited(result.limited)
      setError('')
    } catch (err) { setError(getErrorMessage(err)) }
    finally { setLoading(false) }
  }, [])
  useEffect(() => { void load() }, [load])
  const rounds = useMemo(() => [...new Set(items.map(c => c.maDot))].sort((a, b) => b - a), [items])
  const filtered = useMemo(() => items.filter(c =>
    (round === 'all' || c.maDot === Number(round)) &&
    `${c.tenHoiDong} ${c.maHoiDong} ${c.vaiTroCuaToi} ${c.lich.map(s => s.tenDeTai).join(' ')}`
      .toLocaleLowerCase('vi-VN').includes(search.trim().toLocaleLowerCase('vi-VN')),
  ), [items, round, search])
  const details = modeDetails[mode]
  return <div className="space-y-5">
    <PageTitle title={details.title} description={details.help} busy={loading} onRefresh={() => void load()} />
    {error && <p className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700" role="alert">{error}</p>}
    <div className="grid gap-3 sm:grid-cols-3">
      <Metric label="Hội đồng tham gia" value={items.length} />
      <Metric label="Lịch bảo vệ" value={items.reduce((count, c) => count + c.lich.length, 0)} />
      <Metric label="Vai trò Chủ tịch" value={items.filter(c => c.vaiTroCuaToi === 'ChuTich').length} />
    </div>
    <Callout>{details.note}{limited ? ' Danh sách hiển thị bị giới hạn để bảo đảm hiệu năng.' : ''}</Callout>
    <div className={`${card} grid gap-3 sm:grid-cols-[1fr_220px]`}>
      <label className="text-sm font-medium text-slate-700">Tìm Hội đồng hoặc đề tài
        <input className={`${field} mt-1`} value={search} onChange={e => setSearch(e.target.value)} placeholder="Tên Hội đồng, mã hoặc đề tài" />
      </label>
      <label className="text-sm font-medium text-slate-700">Đợt nghiên cứu
        <select className={`${field} mt-1`} value={round} onChange={e => setRound(e.target.value)}>
          <option value="all">Tất cả đợt</option>
          {rounds.map(id => <option key={id} value={id}>Đợt #{id}</option>)}
        </select>
      </label>
    </div>
    <div className="space-y-4">
      {filtered.map(c => <section key={c.maHoiDong} className={card}>
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div><h2 className="text-lg font-bold text-slate-900">{c.tenHoiDong}</h2>
            <p className="mt-1 text-sm text-slate-500">Hội đồng #{c.maHoiDong} · Đợt #{c.maDot}</p></div>
          <div className="flex gap-2"><span className={badge}>{roleText(c.vaiTroCuaToi)}</span><span className={badge}>{defenseCouncilStatusLabel(c.trangThai)}</span></div>
        </div>
        <div className="mt-4 rounded-xl bg-slate-50 p-3 text-sm text-slate-700">
          <p className="mb-1 font-semibold text-slate-800">Thành viên Hội đồng</p>
          <div className="flex flex-wrap gap-x-4 gap-y-1">{c.thanhVien.map(m =>
            <span key={m.maSo}>{m.hoTen} ({roleText(m.vaiTro)})</span>)}</div>
        </div>
        <h3 className="mt-5 mb-3 font-semibold text-slate-900">Đề tài & lịch bảo vệ</h3>
        {c.lich.length === 0 ? <Empty text="Hội đồng chưa được xếp lịch bảo vệ." /> : <div className="space-y-3">
          {c.lich.map(s => <article key={s.maLich} className="rounded-xl border border-slate-200 p-4">
            <div className="flex flex-wrap items-start justify-between gap-2">
              <Link to={`/topics/${s.maDeTai}`} className="font-semibold text-blue-700 hover:underline">#{s.maDeTai} · {s.tenDeTai}</Link>
              <span className={badge}>{defenseScheduleStatusLabel(s.trangThaiLich)}</span>
            </div>
            <p className="mt-2 text-sm text-slate-600">{dateTime(s.thoiGianBatDau)} — {dateTime(s.thoiGianKetThuc)} · Phòng {s.phongBaoVe}</p>
            {mode === 'scoring' && <p className="mt-2 text-sm text-amber-700">Chưa có dữ liệu điểm Hội đồng để nhập hoặc chỉnh sửa.</p>}
            {mode === 'finalize' && <p className="mt-2 text-sm text-slate-600">Chốt điểm: {s.ngayChotDiem ? dateTime(s.ngayChotDiem) : 'Chưa chốt'}{c.vaiTroCuaToi !== 'ChuTich' ? ' · Chỉ Chủ tịch có thẩm quyền chốt' : ''}</p>}
            {mode === 'minutes' && <p className="mt-2 text-sm text-slate-600">Kết luận: {s.ketLuan || 'Chưa có'} · Xác nhận chỉnh sửa: {s.ngayXacNhanChinhSua ? dateTime(s.ngayXacNhanChinhSua) : 'Chưa có'}</p>}
          </article>)}
        </div>}
      </section>)}
      {!loading && !error && filtered.length === 0 && <Empty text={items.length ? 'Không tìm thấy Hội đồng phù hợp bộ lọc.' : 'Bạn chưa được phân công vào Hội đồng nào.'} />}
    </div>
  </div>
}
