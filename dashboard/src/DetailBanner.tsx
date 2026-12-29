import { Link } from 'react-router'
import type { ReviewDetail } from './api/types'
import { Fact } from './Fact'
import { dayName } from './groupByDay'

export function DetailBanner({ review }: { review: ReviewDetail }) {
  const time = new Date(review.createdAt)
    .toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
  const tokens = `${review.inputTokens.toLocaleString()} / ${review.outputTokens.toLocaleString()}`

  return (
    <section className="banner">
      <Link to="/reviews">All reviews</Link>
      <div className="banner-top">
        <div>
          <h2>{review.owner}/{review.repo} #{review.pullRequestNumber}</h2>
          <p>Reviewed {dayName(review.createdAt)} at {time}</p>
        </div>
        <a className="button" href={review.pullRequestUrl}>Open on GitHub</a>
      </div>
      <p className="summary">{review.summary}</p>
      <dl className="facts">
        <Fact label="Findings" value={review.findings.length} />
        <Fact label="Comments" value={review.comments.length} />
        <Fact label="Commit" value={review.headSha.slice(0, 7)} />
        <Fact label="Model" value={review.model} />
        <Fact label="Prompt version" value={review.promptVersion} />
        <Fact label="Tokens in / out" value={tokens} />
        <Fact label="Duration" value={`${(review.durationMs / 1000).toFixed(1)} s`} />
      </dl>
    </section>
  )
}
