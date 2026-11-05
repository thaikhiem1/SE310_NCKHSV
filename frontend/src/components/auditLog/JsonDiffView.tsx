import type { DiffEntry, DiffStatus } from '../../utils/jsonDiff'
import { diffJson } from '../../utils/jsonDiff'

type JsonDiffViewProps = {
  oldValue: unknown
  newValue: unknown
}

const statusClass: Record<DiffStatus, string> = {
  same: '',
  added: 'bg-success/15 text-success',
  removed: 'bg-danger/15 text-danger',
  changed: 'bg-warning/20 text-ink',
}

function pretty(value: unknown): string {
  return JSON.stringify(value, null, 2)
}

function Panel({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <section className="min-w-0 rounded-xl border border-gray-200">
      <h4 className="border-b border-gray-200 bg-page px-4 py-2.5 text-base font-semibold">
        {title}
      </h4>
      <div className="max-h-96 overflow-auto p-3 font-mono text-sm leading-relaxed">
        {children}
      </div>
    </section>
  )
}

function Entries({ entries, raw }: { entries: DiffEntry[]; raw: unknown }) {
  if (raw === null || raw === undefined) {
    return <p className="font-sans text-base text-pending">Không có dữ liệu</p>
  }

  return (
    <ul className="space-y-0.5">
      {entries.map((entry) => (
        <li key={entry.key} className={`rounded px-2 py-1 ${statusClass[entry.status]}`}>
          <pre className="whitespace-pre-wrap break-words">
            {`"${entry.key}": ${pretty(entry.value)}`}
          </pre>
        </li>
      ))}
    </ul>
  )
}

export default function JsonDiffView({ oldValue, newValue }: JsonDiffViewProps) {
  const diff = diffJson(oldValue, newValue)

  return (
    <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
      <Panel title="Giá trị cũ">
        {diff ? (
          <Entries entries={diff.oldEntries} raw={oldValue} />
        ) : oldValue == null ? (
          <p className="font-sans text-base text-pending">Không có dữ liệu</p>
        ) : (
          <pre className="whitespace-pre-wrap break-words">{pretty(oldValue)}</pre>
        )}
      </Panel>
      <Panel title="Giá trị mới">
        {diff ? (
          <Entries entries={diff.newEntries} raw={newValue} />
        ) : newValue == null ? (
          <p className="font-sans text-base text-pending">Không có dữ liệu</p>
        ) : (
          <pre className="whitespace-pre-wrap break-words">{pretty(newValue)}</pre>
        )}
      </Panel>
    </div>
  )
}
