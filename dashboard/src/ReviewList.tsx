import type { ReviewSummary } from './api/types'
import { ReviewRow } from './ReviewRow'
import { groupByDay } from './groupByDay'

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
            {groupByDay(reviews).map(group => (
                <tbody key={group.day}>
                    <tr className="day">
                        <th colSpan={5} scope="rowgroup">{group.day}</th>
                    </tr>
                    {group.reviews.map(x => (
                        <ReviewRow key={x.id} review={x} />
                    ))}
                </tbody>
            ))}
        </table>
    )
}