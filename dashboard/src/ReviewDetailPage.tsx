import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import type { ReviewDetail } from './api/types'
import { CommentCard } from './CommentCard'

export function ReviewDetailPage() {
    const { id } = useParams()
    const [review, setReview] = useState<ReviewDetail | null>(null)
    const [failed, setFailed] = useState(false)

    useEffect(() => {
        fetch(`${import.meta.env.VITE_API_BASE_URL}/api/reviews/${id}`)
            .then(response => {
                if (!response.ok) throw new Error(`API returned ${response.status}`)
                return response.json()
            })
            .then((data: ReviewDetail) => setReview(data))
            .catch(() => setFailed(true))
    }, [id])

    if (failed) return <p>Review could not be loaded</p>
    if (review === null) return <p>Loading review…</p>

    return (
        <>
            <Link to="/">Back to all reviews</Link>
            <h2>{review.owner}/{review.repo} #{review.pullRequestNumber}</h2>
            <p>{review.summary}</p>
            <a className="button" href={review.pullRequestUrl}>Open on GitHub</a>
            <ul className="facts">
                <li>Reviewed: {new Date(review.createdAt).toLocaleString()}</li>
                <li>Model: {review.model}</li>
                <li>Tokens in / out: {review.inputTokens.toLocaleString()} / {review.outputTokens.toLocaleString()} </li>
                <li>Duration: {(review.durationMs / 1000).toFixed(1)} s</li>
            </ul>
            <h2>Comments</h2>
            {review.findings.length === 0 && <p>No problems found</p>}
            {review.findings.length > 0 && review.comments.length === 0 &&
                <p>Problems were found, but no comments were written</p>}
            {review.comments.map(c => (<CommentCard key={`${c.path}:${c.line}:${c.ruleId}`} comment={c} />))}
        </>
    )
}