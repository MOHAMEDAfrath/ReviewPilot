import type { ReviewSummary } from './api/types'
import { Link } from 'react-router'
import { FindingMarks } from './FindingMarks'

export function ReviewRow({ review }: { review: ReviewSummary }) {
  return (
    <tr>
      <td><Link to={`/reviews/${review.id}`}>
        {review.owner}/{review.repo} #{review.pullRequestNumber}
      </Link>
      </td>
      <td><FindingMarks count={review.findingCount} /></td>
      <td>{review.commentCount}</td>
      <td>{review.model}</td>
      <td>{new Date(review.createdAt).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</td>
    </tr>
  )
}
