import type { TopicVersion, TopicVersionComparison } from '../../types/studentTopic'

type TopicProposalVersionHistoryProps = {
  versions: TopicVersion[]
  from: number
  to: number
  comparison: TopicVersionComparison | null
  compareError: string | null
  onFromChange: (version: number) => void
  onToChange: (version: number) => void
  onCompare: () => void
}

const fields = [
  { key: 'tenDeTai', label: 'Tên đề tài', value: (version: TopicVersion) => version.tenDeTai },
  { key: 'moTa', label: 'Mô tả', value: (version: TopicVersion) => version.moTa ?? '–' },
  { key: 'mucTieu', label: 'Mục tiêu', value: (version: TopicVersion) => version.mucTieu ?? '–' },
] as const

export default function TopicProposalVersionHistory({
  versions, from, to, comparison, compareError, onFromChange, onToChange, onCompare,
}: TopicProposalVersionHistoryProps) {
  return (
    <section className="space-y-4 rounded-xl border border-gray-200 p-4">
      <h3 className="text-lg font-bold">Lịch sử phiên bản</h3>
      <ol className="space-y-3">
        {versions.map(version => (
          <li key={version.soPhienBan} className="rounded-lg bg-page p-3">
            <p className="font-semibold">Phiên bản {version.soPhienBan}: {version.tenDeTai}</p>
            <p className="text-sm text-pending">{version.nguoiSua.hoTen} · {new Date(version.ngaySua).toLocaleString()}</p>
            {version.lyDoSua && <p className="mt-1">Lý do: {version.lyDoSua}</p>}
          </li>
        ))}
      </ol>
      {versions.length > 1 && (
        <div className="space-y-3 border-t border-gray-200 pt-4">
          <h4 className="font-semibold">So sánh phiên bản</h4>
          <div className="flex flex-wrap items-end gap-3">
            <label className="grid gap-1 text-sm font-medium">
              Từ
              <select value={from} onChange={event => onFromChange(Number(event.target.value))}
                className="rounded-lg border border-gray-300 px-3 py-2">
                {versions.map(version => <option key={version.soPhienBan} value={version.soPhienBan}>Phiên bản {version.soPhienBan}</option>)}
              </select>
            </label>
            <label className="grid gap-1 text-sm font-medium">
              Đến
              <select value={to} onChange={event => onToChange(Number(event.target.value))}
                className="rounded-lg border border-gray-300 px-3 py-2">
                {versions.map(version => <option key={version.soPhienBan} value={version.soPhienBan}>Phiên bản {version.soPhienBan}</option>)}
              </select>
            </label>
            <button type="button" onClick={onCompare} disabled={from === to}
              className="rounded-lg bg-primary px-4 py-2 font-semibold text-white disabled:opacity-50">
              So sánh
            </button>
          </div>
          {compareError && <p role="alert" className="text-danger">{compareError}</p>}
          {comparison && (
            <div className="grid gap-3 md:grid-cols-2">
              {[comparison.from, comparison.to].map((version, index) => (
                <article key={version.soPhienBan} className="space-y-2 rounded-lg border border-gray-200 p-3">
                  <h5 className="font-semibold">{index === 0 ? 'Phiên bản gốc' : 'Phiên bản mới'} {version.soPhienBan}</h5>
                  {fields.map(field => {
                    const changed = comparison.changedFields.includes(field.key)
                    return (
                      <div key={field.key} className={changed ? 'rounded bg-yellow-50 p-2' : 'p-2'}>
                        <p className="text-sm font-semibold">{field.label}{changed ? ' · đã thay đổi' : ''}</p>
                        <p className="whitespace-pre-line break-words">{field.value(version)}</p>
                      </div>
                    )
                  })}
                </article>
              ))}
            </div>
          )}
        </div>
      )}
    </section>
  )
}
