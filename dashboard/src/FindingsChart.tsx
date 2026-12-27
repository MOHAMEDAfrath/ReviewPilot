import type { ReviewSummary } from './api/types'

export function FindingsChart({ reviews }: { reviews: ReviewSummary[] }) {
  const highest = Math.max(1, ...reviews.map(r => r.findingCount))
  const oldestFirst = reviews.toReversed()

  return (
    <ul className="chart">
      {oldestFirst.map(r => (
        <li key={r.id}>
          <div className="bar-area">
            <strong>{r.findingCount}</strong>
            <div
              className= {r.findingCount == highest ? "bar highest":"bar"}
              style={{ height: `${r.findingCount / highest * 85}%` }}
            />
          </div>
          {r.repo}<br />#{r.pullRequestNumber}
        </li>
      ))}
    </ul>
  )
}