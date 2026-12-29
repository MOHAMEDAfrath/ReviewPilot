import type { ReviewSummary } from './api/types'
import { Link } from 'react-router'
import { FindingLabel } from './FindingLabel'

export function ReviewRow({ review }: { review: ReviewSummary }) {
  return (
    <tr>
      <td>
        <Link to={`/reviews/${review.id}`}>
          {review.owner}/{review.repo} <span>#{review.pullRequestNumber}</span>
        </Link>
      </td>
      <td><FindingLabel count={review.findingCount} /></td>
      <td>{review.commentCount}</td>
      <td>{new Date(review.createdAt).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</td>
    </tr>
  )
}
