import type { ReviewSummary } from './api/types'
import { ReviewRow } from './ReviewRow'

export function ReviewList({ reviews }: { reviews: ReviewSummary[] }) {
    return (
        <table>
            <thead>
                <tr>
                    <th>Pull request</th>
                    <th>Findings</th>
                    <th>Comments</th>
                    <th>Model</th>
                    <th>Reviewed</th>
                </tr>
            </thead>
            <tbody>
                {reviews.map(x => (
                    <ReviewRow key={x.id} review={x} />
                ))}
            </tbody>
        </table>
    )
}