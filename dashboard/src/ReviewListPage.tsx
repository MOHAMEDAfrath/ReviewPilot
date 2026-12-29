import { useEffect, useState } from 'react'
import type { ReviewPage, ReviewSummary } from './api/types'
import { ReviewList } from './ReviewList'
import { ReviewBanner } from './ReviewBanner'
import { LoadingMessage } from './LoadingMessage'

export function ReviewListPage() {
  const [reviews, setReviews] = useState<ReviewSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [failed, setFailed] = useState(false)
  const [attempt, setAttempt] = useState(0)

  function tryAgain() {
    setFailed(false)
    setLoading(true)
    setAttempt(attempt + 1)
  }

  useEffect(() => {
    fetch(`${import.meta.env.VITE_API_BASE_URL}/api/reviews`)
      .then(response => {
        if (!response.ok) throw new Error(`API returned ${response.status}`)
        return response.json()
      })
      .then((data: ReviewPage) => setReviews(data.items))
      .catch(() => setFailed(true))
      .finally(() => setLoading(false))
  }, [attempt])
  return (
    <>
      {loading && <LoadingMessage/>}
      {failed &&
        <>
          <p>Reviews could not be loaded</p>
          <button className="button" onClick={tryAgain}>Try again</button>
        </>
      }
      {!loading && !failed && reviews.length == 0 && <p>No reviews yet</p>}
      {reviews.length > 0 && <ReviewBanner reviews={reviews} />}
      {reviews.length > 0 && <ReviewList reviews={reviews} />}
    </>
  )
}