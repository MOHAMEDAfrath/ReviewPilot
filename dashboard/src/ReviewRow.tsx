import type { ReviewSummary } from './api/types'
import { Link } from 'react-router'

export function ReviewRow({ review }: { review: ReviewSummary }) {
  return (
    <tr>
      <td><Link to={`/reviews/${review.id}`}>
        {review.owner}/{review.repo} #{review.pullRequestNumber}
      </Link>
      </td>
      <td>{review.findingCount}</td>
      <td>{review.commentCount}</td>
      <td>{review.model}</td>
      <td>{new Date(review.createdAt).toLocaleString()}</td>
    </tr>
  )
}
