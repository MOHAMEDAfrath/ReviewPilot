import type { ReviewSummary } from './api/types'

export function ReviewRow({ review }: { review: ReviewSummary }) {
  return (
    <tr>
      <td>{review.owner}/{review.repo} #{review.pullRequestNumber}</td>
      <td>{review.findingCount}</td>
    </tr>
  )
}
