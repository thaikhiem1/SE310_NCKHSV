import { useState, type ReactNode } from "react"

const assetPath = "../assets/Admin"

const navigation = [
  "Dashboard GV",
  "Quản lý đề tài đăng",
  "Duyệt nhóm và đề xuất",
  "Kiểm tra đề cương",
  "Theo dõi tiến độ nhóm",
  "Duyệt báo cáo giữa kỳ",
  "Phản biện đề cương",
  "Chấm điểm quá trình",
  "Chấm phản biện báo cáo giữa kỳ",
  "Nhập điểm hội đồng",
  "Chốt điểm hội đồng",
  "Biên bản xác nhận chỉnh sửa sau",
]

type SidebarLayoutProps = {
  children: ReactNode
}

export default function SidebarLayout({ children }: SidebarLayoutProps) {
  const [sidebarOpen, setSidebarOpen] = useState(false)

  return (
    <div className="relative min-h-dvh overflow-x-hidden bg-[#f5f7fa] font-['Inter:Regular']">
      <img
        src={`${assetPath}/98dde.svg`}
        alt=""
        className="pointer-events-none absolute left-0 top-0 hidden lg:block"
      />

      <button
        type="button"
        aria-label="Mở thanh điều hướng"
        aria-expanded={sidebarOpen}
        onClick={() => setSidebarOpen(true)}
        className="fixed left-4 top-3 z-30 grid h-10 w-10 place-items-center rounded-lg border border-[#e5e7eb] bg-white lg:hidden"
      >
        <span className="flex w-4 flex-col gap-1">
          <span className="h-px bg-[#1f2937]" />
          <span className="h-px bg-[#1f2937]" />
          <span className="h-px bg-[#1f2937]" />
        </span>
      </button>

      {sidebarOpen && (
        <button
          type="button"
          aria-label="Đóng thanh điều hướng"
          onClick={() => setSidebarOpen(false)}
          className="fixed inset-0 z-30 bg-[#111827]/30 lg:hidden"
        />
      )}

      <aside
        className={`fixed inset-y-0 left-0 z-40 w-[248px] transform overflow-hidden bg-[#163a8a] text-white transition-transform duration-200 lg:translate-x-0 ${
          sidebarOpen ? "translate-x-0" : "-translate-x-full"
        }`}
      >
        <img
          src={`${assetPath}/1e8e5.svg`}
          alt=""
          className="absolute left-0 top-0"
        />
        <div className="relative flex min-h-[900px] flex-col px-[14px] pb-[46px] pt-[17px]">
          <button
            type="button"
            aria-label="Đóng thanh điều hướng"
            onClick={() => setSidebarOpen(false)}
            className="absolute right-3 top-3 grid h-8 w-8 place-items-center text-xl text-[#d4ddf3] lg:hidden"
          >
            ×
          </button>

          <div className="px-2">
            <h1 className="whitespace-nowrap font-['Inter:Bold'] text-[17px] font-bold leading-normal">
              QUẢN LÝ ĐỒ ÁN / KHÓA LUẬN
            </h1>
            <p className="mt-[3px] text-[10px] leading-normal text-[#c8d5f5]">
              Hệ thống học thuật
            </p>
          </div>

          <nav aria-label="Điều hướng chính" className="mt-[27px] space-y-0">
            {navigation.map((item, index) => (
              <button
                key={item}
                type="button"
                onClick={() => setSidebarOpen(false)}
                aria-current={index === 0 ? "page" : undefined}
                className="group relative flex h-[48px] w-full items-center rounded-lg px-[15px] text-left"
              >
                {index === 0 && (
                  <img
                    src={`${assetPath}/54c0c.svg`}
                    alt=""
                    className="absolute left-0 top-[3px]"
                  />
                )}
                <img
                  src={`${assetPath}/${index === 0 ? "d3b04" : "88826"}.svg`}
                  alt=""
                  className="relative mr-[12px] size-[10px] shrink-0"
                />
                <span
                  className={`relative whitespace-nowrap text-[12px] leading-normal ${
                    index === 0 ? "text-white" : "text-[#d4ddf3]"
                  }`}
                >
                  {item}
                </span>
              </button>
            ))}
          </nav>

          <div className="mt-auto px-[6px]">
            <img src={`${assetPath}/c0c0c.svg`} alt="" className="mb-[18px]" />
            <p className="text-[10px] leading-normal text-[#bfcbf0]">Vai trò</p>
            <p className="mt-[7px] font-['Inter:Bold'] text-[12px] font-bold leading-normal">
              ADMIN
            </p>
          </div>
        </div>
      </aside>

      <div className="min-h-dvh lg:pl-[248px]">{children}</div>
    </div>
  )
}
