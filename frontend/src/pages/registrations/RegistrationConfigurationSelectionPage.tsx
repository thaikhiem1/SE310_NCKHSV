import { Link } from 'react-router-dom'

/** This menu entry is a starting point, not a second copy of the registration list. */
export default function RegistrationConfigurationSelectionPage() {
  return (
    <div className="space-y-1">
      <p className="mb-4 text-base text-pending">Thiết lập mốc thời gian, quy định và tiêu chí đánh giá cho từng đợt nghiên cứu</p>
      <section className="rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <h1 className="text-xl font-bold text-ink">Cấu hình đợt nghiên cứu</h1>
        <div className="mx-auto flex max-w-xl flex-col items-center gap-4 py-12 text-center sm:py-16">
          <div className="flex size-14 items-center justify-center rounded-full bg-primary-soft text-primary" aria-hidden="true">
            <svg className="size-7" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">
              <path d="M12 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7" />
              <path d="m16 5 3 3M9 15l3.5-.5L21 6a2.12 2.12 0 0 0-3-3l-8.5 8.5L9 15Z" />
            </svg>
          </div>
          <h2 className="text-lg font-semibold text-ink">Vui lòng chọn đợt cần cấu hình</h2>
          <p className="text-sm leading-6 text-pending">
            Truy cập Danh sách Đợt, sau đó chọn <strong>Cấu hình</strong> tại đợt nghiên cứu bạn muốn thiết lập.
          </p>
          <Link
            to="/admin/rounds"
            className="inline-flex items-center justify-center rounded-lg bg-primary px-5 py-2.5 text-sm font-semibold text-white transition hover:bg-primary-dark focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
          >
            Đi đến Danh sách Đợt
          </Link>
        </div>
      </section>
    </div>
  )
}
