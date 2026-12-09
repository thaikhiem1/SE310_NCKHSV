export const councilRoleLabel = (role: string | null | undefined) =>
  ({
    ChuTich: 'Chủ tịch',
    ThuKy: 'Thư ký',
    UyVien: 'Ủy viên',
  }[role ?? ''] ?? role ?? '—')

export const conclusionLabel = (value: string | null | undefined) =>
  ({
    Dat: 'Đạt',
    DatCoChinhSua: 'Đạt có chỉnh sửa',
    KhongDat: 'Không đạt',
  }[value ?? ''] ?? 'Chưa kết luận')

export const conclusionTone = (value: string | null | undefined) =>
  ({
    Dat: 'border-emerald-200 bg-emerald-50 text-emerald-800',
    DatCoChinhSua: 'border-amber-200 bg-amber-50 text-amber-800',
    KhongDat: 'border-rose-200 bg-rose-50 text-rose-700',
  }[value ?? ''] ?? 'border-slate-200 bg-slate-100 text-slate-700')

export const summaryStatusLabel = (value: string | null | undefined) =>
  ({
    Nhap: 'Chưa đủ nguồn điểm',
    DaTinh: 'Đã tổng hợp (chờ công bố)',
    DaCongBo: 'Đã công bố',
    DaDieuChinh: 'Đã điều chỉnh sau phúc khảo',
  }[value ?? ''] ?? value ?? '—')

export const summaryStatusTone = (value: string | null | undefined) =>
  ({
    Nhap: 'border-slate-200 bg-slate-100 text-slate-700',
    DaTinh: 'border-amber-200 bg-amber-50 text-amber-800',
    DaCongBo: 'border-emerald-200 bg-emerald-50 text-emerald-800',
    DaDieuChinh: 'border-sky-200 bg-sky-50 text-sky-800',
  }[value ?? ''] ?? 'border-slate-200 bg-slate-100 text-slate-700')

export const appealStatusLabel = (value: string | null | undefined) =>
  ({
    ChoXuLy: 'Chờ Khoa tiếp nhận',
    DangXemXet: 'Đã chuyển GV/HĐ xem xét',
    DaPhanHoi: 'GV/HĐ đã phản hồi',
    DaXuLy: 'Đã có kết quả',
  }[value ?? ''] ?? value ?? '—')

export const appealStatusTone = (value: string | null | undefined) =>
  ({
    ChoXuLy: 'border-amber-200 bg-amber-50 text-amber-800',
    DangXemXet: 'border-sky-200 bg-sky-50 text-sky-800',
    DaPhanHoi: 'border-indigo-200 bg-indigo-50 text-indigo-800',
    DaXuLy: 'border-emerald-200 bg-emerald-50 text-emerald-800',
  }[value ?? ''] ?? 'border-slate-200 bg-slate-100 text-slate-700')

export const appealResultLabel = (value: string | null | undefined) =>
  ({
    GiuNguyen: 'Giữ nguyên điểm',
    DieuChinh: 'Điều chỉnh điểm',
  }[value ?? ''] ?? 'Chưa quyết định')

export const scoreSourceLabel = (value: string | null | undefined) =>
  ({
    DiemGVHD: 'Điểm quá trình (GVHD)',
    DiemGVPB: 'Điểm phản biện (GVPB)',
    DiemHoiDong: 'Điểm thành viên Hội đồng',
    TongHopDiem: 'Điểm tổng hợp',
  }[value ?? ''] ?? value ?? '—')

export const scheduleStatusLabel = (value: string | null | undefined) =>
  ({
    DuKien: 'Dự kiến',
    ChinhThuc: 'Chính thức',
    DaBaoVe: 'Đã bảo vệ & chốt điểm',
    DaHuy: 'Đã hủy',
  }[value ?? ''] ?? value ?? '—')

export const formatScore = (value: number | null | undefined) =>
  value === null || value === undefined ? '—' : value.toFixed(2)
