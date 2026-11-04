import { useState } from "react"
import '../styles/login.css'

import loginBackground from "../assets/Login/LoginBackground.svg"
import loginButton from "../assets/Login/LoginButton.svg"
import loginCard from "../assets/Login/LoginCard.svg"
import loginInputField from "../assets/Login/LoginInputField.svg"
import loginSidePanel from "../assets/Login/LoginSidePanel.svg"

const assets = {
  page: loginBackground,
  panel: loginSidePanel,
  card: loginCard,
  field: loginInputField,
  button: loginButton,
}

export default function Login() {
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [message, setMessage] = useState("Lịch sử đăng nhập sẽ được ghi nhận.")

  const handleSubmit = () => {
    setIsSubmitting(true)
    setMessage("Đang kết nối đến hệ thống SSO...")

    window.setTimeout(() => {
      setIsSubmitting(false)
      setMessage("Yêu cầu đăng nhập SSO đã sẵn sàng.")
    }, 900)
  }

  return (
    <main className="relative min-h-dvh overflow-hidden bg-[#f5f7fa] text-[#1f2937]">
      <img
        alt=""
        aria-hidden="true"
        className="pointer-events-none absolute inset-0 h-full w-full max-w-none"
        src={assets.page}
      />

      <section className="relative z-10 grid min-h-dvh md:grid-cols-[45.14%_54.86%]">
        <div className="relative min-h-[240px] overflow-hidden md:min-h-dvh">
          <img
            alt=""
            aria-hidden="true"
            className="pointer-events-none absolute inset-0 h-full w-full max-w-none"
            src={assets.panel}
          />
          <div className="relative px-7 pt-12 sm:px-10 md:px-[11.08%] md:pt-[9.78vh]">
            <h1
              className="whitespace-nowrap text-[clamp(21px,2.083vw,30px)] leading-normal font-bold text-white"
              style={{ fontFamily: "'Inter:Bold'" }}
            >
              QUẢN LÝ ĐỒ ÁN / KHÓA LUẬN
            </h1>
            <p
              className="mt-[20px] text-[14px] leading-normal font-normal text-[#cfdaf6]"
              style={{ fontFamily: "'Inter:Regular'" }}
            >
              Một cổng SSO cho mọi vai trò học thuật
            </p>
          </div>
        </div>

        <div className="flex items-start justify-center px-5 py-10 md:justify-start md:px-0 md:py-0">
          <div className="relative w-full max-w-[501px] md:ml-[15.19%] md:mt-[18.67vh] md:h-[62.33vh] md:min-h-[500px] md:max-h-[561px]">
            <img
              alt=""
              aria-hidden="true"
              className="pointer-events-none absolute inset-0 h-full w-full max-w-none"
              src={assets.card}
            />

            <div className="relative z-10 px-[10%] pt-[44px] pb-[62px] md:pt-[45px]">
              <h2
                className="text-[24px] leading-normal font-bold text-[#1f2937]"
                style={{ fontFamily: "'Inter:Bold'" }}
              >
                Đăng nhập SSO
              </h2>
              <p
                className="mt-[16px] text-[11px] leading-normal font-normal text-[#6b7280]"
                style={{ fontFamily: "'Inter:Regular'" }}
              >
                Sử dụng tài khoản do nhà trường cấp
              </p>

              <form className="mt-[55px]" onSubmit={handleSubmit}>
                <label className="relative block h-[49px]">
                  <img
                    alt=""
                    aria-hidden="true"
                    className="pointer-events-none absolute inset-0 h-full w-full max-w-none"
                    src={assets.field}
                  />
                  <span className="sr-only">Tài khoản trường</span>
                  <input
                    autoComplete="username"
                    className="relative z-10 h-full w-full bg-transparent px-[21px] text-[11px] leading-normal text-[#374151] outline-none placeholder:text-[#6b7280] focus:ring-2 focus:ring-[#2457c5]/20"
                    name="username"
                    placeholder="Tài khoản trường"
                    required
                    style={{ fontFamily: "'Inter:Regular'" }}
                    type="text"
                  />
                </label>

                <label className="relative mt-[29px] block h-[49px]">
                  <img
                    alt=""
                    aria-hidden="true"
                    className="pointer-events-none absolute inset-0 h-full w-full max-w-none"
                    src={assets.field}
                  />
                  <span className="sr-only">Mật khẩu</span>
                  <input
                    autoComplete="current-password"
                    className="relative z-10 h-full w-full bg-transparent px-[21px] text-[11px] leading-normal text-[#374151] outline-none placeholder:text-[#6b7280] focus:ring-2 focus:ring-[#2457c5]/20"
                    name="password"
                    placeholder="Mật khẩu"
                    required
                    style={{ fontFamily: "'Inter:Regular'" }}
                    type="password"
                  />
                </label>

                <button
                  className="relative mt-[45px] block h-[38px] w-full cursor-pointer overflow-hidden rounded-lg outline-none transition-[filter,transform] hover:brightness-110 focus-visible:ring-2 focus-visible:ring-[#2457c5] focus-visible:ring-offset-2 active:scale-[0.99] disabled:cursor-wait disabled:opacity-80"
                  disabled={isSubmitting}
                  type="submit"
                >
                  <img
                    alt=""
                    aria-hidden="true"
                    className="pointer-events-none absolute inset-0 h-full w-full max-w-none"
                    src={assets.button}
                  />
                  <span
                    className="relative z-10 text-[11px] leading-normal font-bold text-white"
                    style={{ fontFamily: "'Inter:Bold'" }}
                  >
                    {isSubmitting ? "ĐANG KẾT NỐI..." : "ĐĂNG NHẬP VỚI SSO"}
                  </span>
                </button>

                <p
                  aria-live="polite"
                  className="mt-[24px] text-[10px] leading-normal font-normal text-[#6b7280]"
                  style={{ fontFamily: "'Inter:Regular'" }}
                >
                  {message}
                </p>
              </form>
            </div>
          </div>
        </div>
      </section>
    </main>
  )
}
