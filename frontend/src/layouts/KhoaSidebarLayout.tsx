import { useState, type ReactNode } from "react"

const assetPath = "../assets/Khoa"

const navigationItems = [
  "Dashboard Khoa",
  "Duyệt đề tài",
  "Xử lý ngoại lệ",
  "Phân công GVPB",
  "Xác nhận kết quả đề cương",
  "Theo dõi xác nhận thực hiện",
  "Theo dõi tiến độ & giữa kỳ",
  "Điều kiện bảo vệ",
  "Thành lập Hội đồng",
  "Xếp lịch bảo vệ tự động",
  "Ngoại lệ lịch",
  "Tổng hợp điểm & công bố",
] as const

type NavigationItem = typeof navigationItems[number]

type SidebarLayoutProps = {
  children: ReactNode
}

export default function SidebarLayout({ children }: SidebarLayoutProps) {
  const [activeItem, setActiveItem] = useState<NavigationItem>("Dashboard Khoa")

  return (
    <div className="flex min-h-dvh bg-[#f5f7fa]">
      <aside
        aria-label="Điều hướng quản lý đồ án và khóa luận"
        className="relative flex min-h-dvh w-[248px] shrink-0 flex-col overflow-hidden bg-[#163a8a] text-white"
      >
        <img
          src={`${assetPath}/sidebar-background.svg`}
          alt=""
          aria-hidden="true"
          className="pointer-events-none absolute left-0 top-0 h-[900px] w-[248px]"
        />

        <header className="relative h-[63px] shrink-0 px-[22px] pt-[17px]">
          <h1 className="whitespace-nowrap font-['Inter:Bold'] text-[17px] leading-normal font-bold">
            QUẢN LÝ ĐỒ ÁN / KHÓA LUẬN
          </h1>
          <p className="absolute top-[46px] font-['Inter:Regular'] text-[10px] leading-normal font-normal text-[#c8d5f5]">
            Hệ thống học thuật
          </p>
        </header>

        <nav
          className="relative mt-[19px] px-[14px]"
          aria-label="Chức năng khoa"
        >
          <ul className="space-y-[6px]">
            {navigationItems.map((item) => {
              const isActive = activeItem === item

              return (
                <li key={item}>
                  <button
                    type="button"
                    aria-current={isActive ? "page" : undefined}
                    onClick={() => setActiveItem(item)}
                    className="group relative flex h-[42px] w-full cursor-pointer items-center rounded-[8px] text-left outline-none focus-visible:ring-2 focus-visible:ring-white/90 focus-visible:ring-offset-2 focus-visible:ring-offset-[#163a8a]"
                  >
                    {isActive && (
                      <img
                        src={`${assetPath}/active-item.svg`}
                        alt=""
                        aria-hidden="true"
                        className="pointer-events-none absolute inset-0 h-[42px] w-[220px]"
                      />
                    )}
                    <img
                      src={`${assetPath}/${
                        isActive ? "active-dot.svg" : "inactive-dot.svg"
                      }`}
                      alt=""
                      aria-hidden="true"
                      className="relative ml-[15px] h-[10px] w-[10px] shrink-0"
                    />
                    <span
                      className={`relative ml-[11px] whitespace-nowrap font-['Inter:Regular'] text-[12px] leading-normal font-normal transition-colors ${
                        isActive
                          ? "text-white"
                          : "text-[#d4ddf3] group-hover:text-white"
                      }`}
                    >
                      {item}
                    </span>
                  </button>
                </li>
              )
            })}
          </ul>
        </nav>

        <footer className="relative mt-auto px-[20px] pb-[50px]">
          <img
            src={`${assetPath}/footer-divider.svg`}
            alt=""
            aria-hidden="true"
            className="h-[1px] w-[208px]"
          />
          <p className="mt-[19px] font-['Inter:Regular'] text-[10px] leading-normal font-normal text-[#bfcbf0]">
            Vai trò
          </p>
          <p className="mt-[4px] font-['Inter:Bold'] text-[12px] leading-normal font-bold text-white">
            KHOA
          </p>
        </footer>
      </aside>

      <main className="min-w-0 flex-1">{children}</main>
    </div>
  )
}
