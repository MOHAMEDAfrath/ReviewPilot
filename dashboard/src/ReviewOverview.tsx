import type { ReviewSummary } from './api/types'
import { FindingsChart } from './FindingsChart'
import { Fact } from './Fact'

export function ReviewOverview({ reviews }: { reviews: ReviewSummary[] }) {
  const withFindings = reviews.filter(x => x.findingCount > 0)
  const totalFindings = reviews.reduce((sum, x) => sum + x.findingCount, 0)

  return (
    <section className="overview card">
      <dl className="stats">
        <Fact label="Reviews" value={reviews.length} />
        <Fact label="With something to fix" value={withFindings.length} />
        <Fact label="Findings" value={totalFindings} />
      </dl>
      <div>
        <h2>Findings per review</h2>
        <FindingsChart reviews={reviews} />
      </div>
    </section>
  )
}
