import type { ReviewSummary } from './api/types'
import { FindingsChart } from './FindingsChart'

export function ReviewBanner({ reviews }: { reviews: ReviewSummary[] }) {
  const withFindings = reviews.filter(x=>x.findingCount>0)
  const totalFindings = reviews.reduce((sum,x)=>sum+x.findingCount,0)

  return (
    <section className="banner">
      <h2>{withFindings.length} of the last {reviews.length} reviews found something to fix</h2>
      <p>{totalFindings} findings on this page.</p>
      <FindingsChart reviews={reviews} />
    </section>
  )
}