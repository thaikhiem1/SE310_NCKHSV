import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { defenseResultsService } from '../../services/defenseResultsService'
import type { TopicResultDetail } from '../../types/defenseResults'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicCode } from '../../utils/topicDisplay'
import { Callout, Empty, PageTitle, card, dateTime, primary, secondary } from '../operations/OperationsUI'
import { conclusionLabel, conclusionTone, councilRoleLabel, formatScore, scoreSourceLabel, summaryStatusLabel, summaryStatusTone } from './defenseResultHelpers'

export default function StudentResultsPage() {
  const [results, setResults] = useState<TopicResultDetail[]>([])
  const [refreshKey, setRefreshKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const reload = useCallback(() => {
    setLoading(true)
    setRefreshKey((k) => k + 1)
  }, [])

  useEffect(() => {
    let cancelled = false
    void defenseResultsService
      .studentResults()
      .then((data) => {
        if (cancelled) return
        setResults(data)
        setError('')
      })
      .catch((err) => {
        if (!cancelled) setError(getErrorMessage(err))
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [refreshKey])

  return (
    <div className="space-y-5">
      <PageTitle
        title="Kết quả & bảng điểm bảo vệ (SV11)"
        description="Điểm tổng hợp 3 nguồn (GVHD, GVPB, Hội đồng), xếp loại và nhận xét chính thức. Điểm chỉ hiển thị sau khi Khoa công bố (UC-37)."
        busy={loading}
        onRefresh={reload}
      />

      {error && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700" role="alert">
          {error}
        </div>
      )}

      {!loading && results.length === 0 ? (
        <div className={card}>
          <Empty text="Nhóm của bạn hiện chưa có đề tài nào để hiển thị kết quả." />
        </div>
      ) : (
        <div className="space-y-5">
          {results.map((item) => {
            const cur = item.ketQuaHienTai
            return (
              <section key={item.maDeTai} className={`${card} space-y-4`}>
                <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 pb-4">
                  <div>
                    <Link to={`/topics/${item.maDeTai}`} className="text-lg font-bold text-blue-700 hover:underline">
                      {topicCode(item.maDeTai)} · {item.tenDeTai}
                    </Link>
                    <p className="mt-1 text-sm text-slate-500">
                      {item.tenDot} · Trọng số: GVHD {item.trongSoGVHD}% · GVPB {item.trongSoGVPB}% · Hội đồng {item.trongSoHoiDong}% · Điểm đạt ≥ {item.diemDat}
                    </p>
                  </div>
                  <div className="flex flex-wrap gap-2">
                    {item.daCongBo && (
                      <button
                        type="button"
                        className={secondary}
                        onClick={() => void defenseResultsService.exportTopicPdf(item.maDeTai).catch((err) => setError(getErrorMessage(err)))}
                      >
                        Tải phiếu điểm PDF
                      </button>
                    )}
                    {item.canChinhSuaSauBaoVe && !item.daXacNhanChinhSua && (
                      <Link to="/sinhvien/defense/post-defense-edits" className={primary}>
                        Nộp bản chỉnh sửa (SV12)
                      </Link>
                    )}
                    {item.coTheGuiPhucKhao && (
                      <Link to="/sinhvien/defense/appeals" className={secondary}>
                        Gửi phúc khảo (SV13)
                      </Link>
                    )}
                  </div>
                </div>

                {!item.daCongBo || !cur ? (
                  <Callout>
                    Kết quả bảo vệ và bảng điểm của đề tài này <b>chưa được Khoa công bố</b>. Theo quy định bảo mật điểm, điểm số và nhận xét sẽ tự động hiển thị ngay khi Khoa công bố chính thức.
                  </Callout>
                ) : (
                  <>
                    <div className="grid gap-3 sm:grid-cols-5">
                      <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                        <p className="text-xs text-slate-500">GVHD ({item.trongSoGVHD}%)</p>
                        <p className="mt-1 text-2xl font-bold tabular-nums text-slate-900">{formatScore(cur.diemGVHD)}</p>
                      </div>
                      <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                        <p className="text-xs text-slate-500">GVPB ({item.trongSoGVPB}%)</p>
                        <p className="mt-1 text-2xl font-bold tabular-nums text-slate-900">{formatScore(cur.diemGVPB)}</p>
                      </div>
                      <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                        <p className="text-xs text-slate-500">Hội đồng ({item.trongSoHoiDong}%)</p>
                        <p className="mt-1 text-2xl font-bold tabular-nums text-slate-900">{formatScore(cur.diemHoiDong)}</p>
                      </div>
                      <div className="rounded-xl border border-blue-200 bg-blue-50/70 p-3">
                        <p className="text-xs font-semibold text-blue-700">Điểm tổng (Lần {cur.lanBaoVe})</p>
                        <p className="mt-1 text-3xl font-bold tabular-nums text-blue-800">{formatScore(cur.diemTong)}</p>
                      </div>
                      <div className="rounded-xl border border-slate-200 bg-white p-3">
                        <p className="text-xs text-slate-500">Xếp loại &amp; Kết quả</p>
                        <p className="mt-1 text-lg font-bold text-slate-900">{cur.xepLoai ?? '—'}</p>
                        <span className={`mt-1 inline-flex rounded-full border px-2 py-0.5 text-xs font-semibold ${conclusionTone(cur.ketLuanHD)}`}>
                          {conclusionLabel(cur.ketLuanHD)}
                        </span>
                      </div>
                    </div>

                    <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className={`inline-flex rounded-full border px-2.5 py-0.5 font-medium ${summaryStatusTone(cur.trangThaiTongHop)}`}>
                          {summaryStatusLabel(cur.trangThaiTongHop)}
                        </span>
                        <span>Công bố lúc: {dateTime(item.ngayCongBo)}</span>
                      </div>
                      {item.hanPhucKhao && <span>Hạn gửi phúc khảo: <b>{dateTime(item.hanPhucKhao)}</b></span>}
                    </div>

                    {item.canChinhSuaSauBaoVe && (
                      <div className="rounded-xl border border-amber-200 bg-amber-50 p-3.5 text-sm text-amber-900">
                        <p className="font-semibold">
                          Yêu cầu chỉnh sửa sau bảo vệ {item.daXacNhanChinhSua ? '(✓ Đã được Hội đồng xác nhận hoàn tất)' : `(Hạn nộp: ${dateTime(item.hanChinhSua)})`}
                        </p>
                        {item.noiDungCanChinhSua && <p className="mt-1 whitespace-pre-wrap">{item.noiDungCanChinhSua}</p>}
                      </div>
                    )}

                    {/* Chi tiết nhận xét */}
                    {item.nguonDiem.length > 0 && (
                      <div className="space-y-2">
                        <h3 className="text-sm font-bold text-slate-900">Chi tiết điểm và nhận xét từ giảng viên &amp; Hội đồng</h3>
                        <div className="overflow-x-auto rounded-xl border border-slate-200">
                          <table className="min-w-full divide-y divide-slate-200 text-sm">
                            <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                              <tr>
                                <th className="px-4 py-2.5 text-left">Nguồn chấm</th>
                                <th className="px-4 py-2.5 text-left">Người chấm</th>
                                <th className="px-4 py-2.5 text-right">Điểm</th>
                                <th className="px-4 py-2.5 text-left">Nhận xét</th>
                              </tr>
                            </thead>
                            <tbody className="divide-y divide-slate-100 bg-white">
                              {item.nguonDiem.map((src) => (
                                <tr key={src.maDiem}>
                                  <td className="px-4 py-2.5 font-medium text-slate-900">
                                    {scoreSourceLabel(src.loaiDiem)}
                                    {src.vaiTroHoiDong ? ` (${councilRoleLabel(src.vaiTroHoiDong)})` : ''}
                                  </td>
                                  <td className="px-4 py-2.5">{src.tenNguoiCham}</td>
                                  <td className="px-4 py-2.5 text-right font-semibold tabular-nums">{formatScore(src.diemSo)}</td>
                                  <td className="px-4 py-2.5 text-slate-600">{src.nhanXet ?? '—'}</td>
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                      </div>
                    )}

                    {/* Lịch sử nhiều lần bảo vệ (UC-39) */}
                    {item.lichSuBaoVe.length > 1 && (
                      <div className="space-y-2 border-t border-slate-100 pt-3">
                        <h3 className="text-sm font-bold text-slate-900">Lịch sử các lần bảo vệ</h3>
                        <div className="space-y-1.5 text-xs text-slate-600">
                          {item.lichSuBaoVe.map((h) => (
                            <div key={h.lanBaoVe} className="flex flex-wrap justify-between gap-2 rounded-lg bg-slate-50 px-3 py-2">
                              <span>
                                <b>Lần {h.lanBaoVe}</b> · {h.tenHoiDong ?? 'Hội đồng'} · Điểm tổng: <b>{formatScore(h.diemTong)}</b> ({h.xepLoai ?? '—'})
                              </span>
                              <span>Kết luận HĐ: {conclusionLabel(h.ketLuanHD)}</span>
                            </div>
                          ))}
                        </div>
                      </div>
                    )}
                  </>
                )}
              </section>
            )
          })}
        </div>
      )}
    </div>
  )
}
