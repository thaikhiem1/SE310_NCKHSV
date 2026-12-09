import { useState } from 'react'
import FinalReviewerAssignmentPage from './FinalReviewerAssignmentPage'
import OutlineAssignmentPage from './OutlineAssignmentPage'

/** K04: Khoa phân công GVPB cho giai đoạn đề cương, và xác nhận GVPB chấm báo cáo cuối kỳ. */
export default function ReviewerAssignmentPage() {
  const [tab, setTab] = useState<'outline' | 'final'>('outline')
  return (
    <div className="space-y-5">
      <div role="tablist" aria-label="Phân công GVPB" className="flex gap-2 border-b border-slate-200">
        {([['outline', 'GVPB phản biện đề cương'], ['final', 'GVPB chấm báo cáo cuối kỳ']] as const).map(([key, label]) => (
          <button key={key} type="button" role="tab" aria-selected={tab === key} onClick={() => setTab(key)}
            className={`-mb-px border-b-2 px-4 py-2.5 text-base font-semibold ${tab === key ? 'border-primary text-primary' : 'border-transparent text-slate-600 hover:text-slate-900'}`}>{label}</button>
        ))}
      </div>
      {tab === 'outline' ? <OutlineAssignmentPage /> : <FinalReviewerAssignmentPage />}
    </div>
  )
}
