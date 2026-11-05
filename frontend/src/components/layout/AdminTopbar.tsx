type AdminTopbarProps = {
  title: string
  /** Nhãn vai trò hiển thị trên topbar; mặc định Admin. */
  roleLabel?: string
  onMenuClick: () => void
}

export default function AdminTopbar({ title, roleLabel = 'Admin', onMenuClick }: AdminTopbarProps) {
  return (
    <header className="flex items-center justify-between gap-3 border-b border-gray-200 bg-white px-4 py-3 sm:px-6">
      <div className="flex min-w-0 items-center gap-3">
        <button
          type="button"
          onClick={onMenuClick}
          className="rounded-lg p-2 text-ink hover:bg-page lg:hidden"
          aria-label="Mở menu"
        >
          <svg className="size-6" fill="none" stroke="currentColor" strokeWidth="2" viewBox="0 0 24 24">
            <path strokeLinecap="round" d="M4 6h16M4 12h16M4 18h16" />
          </svg>
        </button>
        <h2 className="truncate text-xl font-bold sm:text-2xl">
          {title}
        </h2>
      </div>

      <div className="flex shrink-0 items-center gap-2 sm:gap-3">
        <span className="hidden rounded-lg border border-gray-200 bg-page px-4 py-2.5 text-sm font-medium uppercase sm:inline-block">
          {roleLabel} ▾
        </span>
        <span className="grid size-9 place-items-center rounded-full bg-primary-soft text-base font-bold text-primary">
          !
        </span>
        <span className="grid size-9 place-items-center rounded-full bg-primary-soft text-base font-bold text-primary">
          U
        </span>
      </div>
    </header>
  )
}
