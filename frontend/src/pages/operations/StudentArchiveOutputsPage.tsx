import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { researchOperationsService, type StudentArchiveItem } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field, td, th } from './OperationsUI'

export default function StudentArchiveOutputsPage() {
  const [items, setItems] = useState<StudentArchiveItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [limited, setLimited] = useState(false)
  const [selected, setSelected] = useState(0)
  const load = useCallback(async () => {
    setLoading(true)
    try {
      const result = await researchOperationsService.studentArchiveOutputs()
      setItems(result.items)
      setLimited(result.limited)
      setSelected(prev => result.items.some(x => x.maDeTai === prev) ? prev : result.items[0]?.maDeTai ?? 0)
      setError('')
    } catch (err) { setError(getErrorMessage(err)) }
    finally { setLoading(false) }
  }, [])
  useEffect(() => { void load() }, [load])
  const item = useMemo(() => items.find(x => x.maDeTai === selected), [items, selected])
  const registeredTypes = useMemo(() => new Set(item?.taiLieu.map(t => t.loaiTaiLieu.toUpperCase()) || []), [item])
  const missing = item?.danhMucHoSoBatBuoc.filter(code => !registeredTypes.has(code.toUpperCase())) || []
  return <div className="space-y-5">
    <PageTitle title="Hồ sơ lưu trữ & sản phẩm đầu ra" description="UC41 · Theo dõi tài liệu đã ghi nhận và danh mục hồ sơ bắt buộc của đợt." busy={loading} onRefresh={() => void load()} />
    {error && <p className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700" role="alert">{error}</p>}
    <Callout>Chức năng nộp bộ hồ sơ lưu trữ, khai báo sản phẩm đầu ra, gửi GVHD xác nhận và nghiệm thu <strong>chưa được kết nối đầy đủ</strong>. Dữ liệu hiện tại là tài liệu đã ghi nhận trong đề tài, không phải hồ sơ đã được xác nhận.
      {limited && ' Danh sách có giới hạn số bản ghi hiển thị.'}</Callout>
    {!loading && !error && items.length === 0 && <Empty text="Bạn chưa có đề tài trong nhóm đang tham gia. Khi có đề tài, danh mục hồ sơ theo đợt sẽ xuất hiện tại đây." />}
    {items.length > 0 && <>
      <section className={card}>
        <label className="block max-w-2xl text-sm font-medium text-slate-700">Chọn đề tài của nhóm
          <select className={`${field} mt-1`} value={selected} onChange={e => setSelected(Number(e.target.value))}>
            {items.map(x => <option value={x.maDeTai} key={x.maDeTai}>#{x.maDeTai} · {x.tenDeTai} · Đợt #{x.maDot}</option>)}
          </select>
        </label>
        {item && <div className="mt-3 flex flex-wrap items-center gap-3 text-sm text-slate-600">
          <span className={badge}>{topicStatusLabel(item.trangThai)}</span>
          <span>Nhóm #{item.maNhom} · Đợt #{item.maDot}</span>
          {item.daLuuTru && <span className="font-semibold text-emerald-700">Đề tài đã được đánh dấu lưu trữ</span>}
          <Link to={`/topics/${item.maDeTai}`} className="font-semibold text-blue-700 hover:underline">Xem đề tài</Link>
        </div>}
      </section>
      {item && <>
        <div className="grid gap-3 sm:grid-cols-3">
          <Metric label="Loại hồ sơ theo cấu hình" value={item.danhMucHoSoBatBuoc.length} />
          <Metric label="Loại đã có tài liệu" value={item.danhMucHoSoBatBuoc.length - missing.length} note="Chỉ kiểm tra có bản ghi, chưa xác nhận hợp lệ" />
          <Metric label="Phiên bản tài liệu" value={item.taiLieu.length} />
        </div>
        <section className={card}>
          <h2 className="text-lg font-bold text-slate-900">Danh mục hồ sơ bắt buộc theo đợt</h2>
          <p className="mt-1 text-sm text-slate-500">Mã tài liệu lấy từ CAUHINHDOT.DanhMucHoSoBatBuoc, đối chiếu với TAILIEU.LoaiTaiLieu.</p>
          {!item.hasConfiguration ? <Empty text="Đợt chưa có cấu hình hồ sơ được lưu." /> : !item.configurationValid ?
            <p className="mt-3 text-sm text-rose-700">Không đọc được cấu hình JSON danh mục hồ sơ. Cần Admin kiểm tra.</p> :
            item.danhMucHoSoBatBuoc.length === 0 ? <Empty text="Đợt chưa chỉ định loại hồ sơ bắt buộc cụ thể." /> :
            <div className="mt-4 grid gap-2 md:grid-cols-2">{item.danhMucHoSoBatBuoc.map(code => {
              const exists = registeredTypes.has(code.toUpperCase())
              return <div key={code} className={`flex items-start gap-3 rounded-xl border p-3 ${exists ? 'border-emerald-200 bg-emerald-50' : 'border-amber-200 bg-amber-50'}`}>
                <span aria-hidden="true" className="text-lg">{exists ? '✓' : '!'}</span>
                <div><p className="font-semibold text-slate-900">{code}</p><p className="text-xs text-slate-600">{exists ? 'Đã ghi nhận tài liệu (chưa xác minh)' : 'Chưa có tài liệu cùng loại'}</p></div>
              </div>
            })}</div>}
          {item.danhMucHoSoBatBuoc.length > 0 && missing.length > 0 && <p className="mt-4 text-sm text-amber-800">Còn {missing.length} loại chưa có tài liệu: {missing.join(', ')}.</p>}
        </section>
        <section className={`${card} overflow-x-auto`}>
          <h2 className="mb-3 text-lg font-bold text-slate-900">Tài liệu đã ghi nhận</h2>
          <table className="w-full min-w-[650px]"><thead><tr className="border-b border-slate-200">
            <th className={th}>Loại tài liệu</th><th className={th}>Phiên bản</th><th className={th}>Nguồn</th><th className={th}>Trạng thái</th><th className={th}>Ngày nộp</th>
          </tr></thead><tbody className="divide-y divide-slate-100">{item.taiLieu.map(d => <tr key={d.maTaiLieu}>
            <td className={td}><span className="font-semibold">{d.loaiTaiLieu}</span></td><td className={td}>v{d.phienBan}</td><td className={td}>{d.kieuNguon}</td>
            <td className={td}><span className={badge}>{d.trangThai}</span></td><td className={td}>{dateTime(d.ngayNop)}</td>
          </tr>)}</tbody></table>
          {item.taiLieu.length === 0 && <Empty text="Chưa có tài liệu nào được ghi nhận cho đề tài." />}
        </section>
        <section className={card}>
          <h2 className="text-lg font-bold text-slate-900">Khai báo kết quả & sản phẩm đầu ra</h2>
          <p className="mt-2 text-sm text-slate-600">Theo UC41, sinh viên sẽ khai báo báo cáo, mã nguồn/liên kết, bài báo và các sản phẩm nghiên cứu khác. Hiện schema chưa có SANPHAMDAURA nên chức năng tạo/sửa và gửi duyệt chưa được mở; dữ liệu sẽ không được lưu giả tại trình duyệt.</p>
          <div className="mt-3 rounded-xl border border-dashed border-slate-300 bg-slate-50 p-5 text-center text-sm text-slate-500">Chưa có bản khai báo sản phẩm đầu ra được quản lý trong hệ thống.</div>
        </section>
      </>}
    </>}
  </div>
}
