import { Link } from 'react-router-dom'
import { PATHS } from '../routes/paths'

/** Trang đầu khi truy cập web: nửa trái giới thiệu, nửa phải có nút dẫn tới trang đăng nhập. */
export default function WelcomePage() {
  return (
    <main className="grid min-h-dvh bg-page text-ink md:grid-cols-[45%_55%]">
      <section className="flex min-h-56 flex-col justify-center bg-primary-dark px-8 py-12 text-white sm:px-12 md:min-h-dvh md:px-16">
        <h1 className="text-3xl font-bold uppercase leading-tight lg:text-4xl">
          Quản lý đề tài nghiên cứu khoa học sinh viên
        </h1>
        <p className="mt-4 text-lg text-white/80">Hệ thống học thuật</p>
      </section>

      <section className="flex items-center justify-center px-6 py-12 sm:px-10">
        <div className="w-full max-w-md">
          <h2 className="text-3xl font-bold leading-tight">
            Quản lý đề tài nghiên cứu khoa học sinh viên
          </h2>
          <p className="mt-4 text-lg text-pending">
            Đăng ký đề tài, theo dõi tiến độ, chấm điểm và lưu trữ hồ sơ nghiên cứu
            trên một hệ thống dành cho Sinh viên, Giảng viên, Khoa và Quản trị viên.
          </p>
          <p className="mt-6 text-base text-pending">
            Đăng nhập bằng tài khoản do nhà trường cấp.
          </p>
          <Link
            to={PATHS.login}
            className="mt-4 block w-full rounded-lg bg-primary px-6 py-3.5 text-center text-lg font-medium text-white transition-colors hover:bg-primary-dark focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
          >
            UIT SSO
          </Link>
        </div>
      </section>
    </main>
  )
}
