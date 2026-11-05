import SidebarLayout from "../layouts/KhoaSidebarLayout"
import '../styles/admin.css'
import '../styles/sidebar.css'

const assetPath = "../assets/Khoa"

const stats = [
  { label: "Đang xử lý", value: "12", color: "#1e4db7" },
  { label: "Sắp đến hạn", value: "4", color: "#f59e0b" },
  { label: "Quá hạn", value: "2", color: "#dc2626" },
  { label: "Hoàn tất", value: "36", color: "#16a34a" },
]

const progress = [
  { label: "Đề cương", value: 86, barAsset: "5dcea.svg" },
  { label: "Giữa kỳ", value: 62, barAsset: "0315c.svg" },
  { label: "Cuối kỳ", value: 34, barAsset: "1c8f2.svg" },
]

const deadlines = [
  {
    label: "T-7 NỘP TÀI LIỆU",
    background: "2a486.svg",
    dot: "e888d.svg",
    color: "#f59e0b",
  },
  {
    label: "T-3 XÁC NHẬN",
    background: "dd623.svg",
    dot: "24693.svg",
    color: "#f97316",
  },
  {
    label: "T-1 KHÓA ĐIỂM",
    background: "8e2dc.svg",
    dot: "26a20.svg",
    color: "#dc2626",
  },
]

function Header() {
  return (
    <header className="relative h-[64px] min-w-[720px] bg-white">
      <img
        src={`${assetPath}/3322a.svg`}
        alt=""
        className="absolute left-0 top-0"
      />
      <div className="relative flex h-full items-center">
        <h2 className="ml-[72px] font-['Inter:Bold'] text-[17px] font-bold leading-normal text-[#1f2937] lg:ml-8">
          Dashboard hệ thống <span className="text-[#6b7280]">(AD01)</span>
        </h2>

        <div className="ml-auto flex items-center pr-[63px]">
          <button
            type="button"
            className="relative flex h-[37px] w-[171px] items-center justify-center text-[10px] leading-normal text-[#1f2937]"
          >
            <img
              src={`${assetPath}/e8d34.svg`}
              alt=""
              className="absolute left-0 top-0"
            />
            <span className="relative">ADMIN⌄</span>
          </button>
          <button
            type="button"
            aria-label="Thông báo"
            className="relative ml-[23px] size-8"
          >
            <img
              src={`${assetPath}/754b5.svg`}
              alt=""
              className="absolute left-0 top-0"
            />
            <span className="relative grid size-8 place-items-center text-[11px] leading-normal text-[#1e4db7]">
              !
            </span>
          </button>
          <button
            type="button"
            aria-label="Tài khoản người dùng"
            className="relative ml-[66px] size-9"
          >
            <img
              src={`${assetPath}/c6bf2.svg`}
              alt=""
              className="absolute left-0 top-0"
            />
            <span className="relative grid size-9 place-items-center font-['Inter:Bold'] text-[11px] font-bold leading-normal text-[#1e4db7]">
              U
            </span>
          </button>
        </div>
      </div>
      <img
        src={`${assetPath}/51584.svg`}
        alt=""
        className="absolute bottom-0 left-0"
      />
    </header>
  )
}

function StatCard({ label, value, color }: typeof stats[number]) {
  return (
    <article className="relative h-[93px] w-[247px] shrink-0">
      <img
        src={`${assetPath}/3fd2c.svg`}
        alt=""
        className="absolute left-0 top-0"
      />
      <div className="relative px-[18px] pt-[18px]">
        <p className="text-[10px] leading-normal text-[#6b7280]">{label}</p>
        <p
          className="mt-[7px] font-['Inter:Bold'] text-[27px] font-bold leading-normal"
          style={{ color }}
        >
          {value}
        </p>
      </div>
    </article>
  )
}

function ProgressPanel() {
  return (
    <section className="relative h-[307px] w-[731px] shrink-0 overflow-hidden">
      <img
        src={`${assetPath}/5f678.svg`}
        alt=""
        className="absolute left-0 top-0"
      />
      <div className="relative px-[18px] pt-[16px]">
        <h3 className="font-['Inter:Bold'] text-[15px] font-bold leading-normal text-[#1f2937]">
          Tổng quan tiến độ
        </h3>
        <div className="mt-[20px] space-y-[46px] pl-[14px]">
          {progress.map((item) => (
            <div key={item.label} className="flex h-3 items-center">
              <span className="w-[158px] text-[11px] leading-normal text-[#1f2937]">
                {item.label}
              </span>
              <div className="relative h-3 w-[420px] shrink-0">
                <img
                  src={`${assetPath}/e1761.svg`}
                  alt=""
                  className="absolute left-0 top-0"
                />
                <img
                  src={`${assetPath}/${item.barAsset}`}
                  alt=""
                  className="absolute left-0 top-0"
                />
              </div>
              <span className="ml-[22px] text-[10px] leading-normal text-[#6b7280]">
                {item.value}%
              </span>
            </div>
          ))}
        </div>
      </div>
    </section>
  )
}

function DeadlinePanel() {
  return (
    <section className="relative h-[307px] w-[381px] shrink-0 overflow-hidden">
      <img
        src={`${assetPath}/f35be.svg`}
        alt=""
        className="absolute left-0 top-0"
      />
      <div className="relative px-[18px] pt-[16px]">
        <h3 className="font-['Inter:Bold'] text-[15px] font-bold leading-normal text-[#1f2937]">
          Deadline
        </h3>
        <div className="ml-2 mt-[28px] space-y-[28px]">
          {deadlines.map((item) => (
            <div key={item.label} className="relative h-[26px] w-[170px]">
              <img
                src={`${assetPath}/${item.background}`}
                alt=""
                className="absolute left-0 top-0"
              />
              <div className="relative flex h-full items-center pl-[10px]">
                <img
                  src={`${assetPath}/${item.dot}`}
                  alt=""
                  className="mr-[8px] size-2"
                />
                <span
                  className="font-['Inter:Bold'] text-[10px] font-bold leading-normal"
                  style={{ color: item.color }}
                >
                  {item.label}
                </span>
              </div>
            </div>
          ))}
        </div>
      </div>
    </section>
  )
}

function DashboardPage() {
  return (
    <div className="min-h-dvh min-w-0">
      <div className="overflow-x-auto">
        <Header />
        <main className="min-w-[1192px] px-8 pt-[21px]">
          <p className="text-[11px] leading-normal text-[#6b7280]">
            Số liệu tổng quan toàn hệ thống
          </p>

          <div className="mt-[26px] flex gap-[19px]">
            {stats.map((stat) => (
              <StatCard key={stat.label} {...stat} />
            ))}
          </div>

          <div className="mt-[21px] flex gap-[19px]">
            <ProgressPanel />
            <DeadlinePanel />
          </div>
        </main>
      </div>
    </div>
  )
}

export default function KhoaHomePage() {
  return (
    <SidebarLayout>
      <DashboardPage />
    </SidebarLayout>
  )
}
