import { useEffect, useState } from 'react'
import type { ReviewPage, ReviewSummary, ReviewTotals } from './api/types'
import { ReviewList } from './ReviewList'
import { ReviewOverview } from './ReviewOverview'
import { LoadingMessage } from './LoadingMessage'

export function ReviewListPage() {
  const [reviews, setReviews] = useState<ReviewSummary[]>([])
  const [totals, setTotals] = useState<ReviewTotals | null>(null)
  const [loading, setLoading] = useState(true)
  const [failed, setFailed] = useState(false)
  const [attempt, setAttempt] = useState(0)

  function tryAgain() {
    setFailed(false)
    setLoading(true)
    setAttempt(attempt + 1)
  }

  useEffect(() => {
    fetch('/api/reviews')
      .then(response => {
        if (!response.ok) throw new Error(`API returned ${response.status}`)
        return response.json()
      })
      .then((data: ReviewPage) => {
        setReviews(data.items)
        setTotals(data)
      })
      .catch(() => setFailed(true))
      .finally(() => setLoading(false))
  }, [attempt])
  return (
    <>
      <h1>Reviews</h1>
      {loading && <LoadingMessage />}
      {failed &&
        <>
          <p>Reviews could not be loaded</p>
          <button className="button" onClick={tryAgain}>Try again</button>
        </>
      }
      {!loading && !failed && reviews.length === 0 && <p>No reviews yet</p>}
      {reviews.length > 0 && totals && <ReviewOverview reviews={reviews} totals={totals} />}
      {reviews.length > 0 && <ReviewList reviews={reviews} />}
      {totals && totals.totalCount>reviews.length&&<button className="button">Show more</button>}
    </>
  )
}
