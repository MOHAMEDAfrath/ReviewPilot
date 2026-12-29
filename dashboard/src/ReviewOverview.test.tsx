import { render, screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import type { ReviewSummary } from './api/types'
import { ReviewOverview } from './ReviewOverview'

function review(id: number, findingCount: number): ReviewSummary {
  return {
    id, owner: 'test-owner', repo: 'test-repo', pullRequestNumber: id,
    headSha: 'a1b2c3d', model: 'test-model', createdAt: '2026-12-26T14:05:00Z',
    findingCount, commentCount: 0, inputTokens: 100, outputTokens: 50, durationMs: 1000,
  }
}

test('counts the reviews with findings, and all findings', () => {
  render(<ReviewOverview reviews={[review(1, 3), review(2, 0), review(3, 1)]} />)

  const labels = screen.getAllByRole('term').map(x => x.textContent)
  const values = screen.getAllByRole('definition').map(x => x.textContent)
  expect(labels.map((label, i) => [label, values[i]])).toEqual([
    ['Reviews', '3'],
    ['With something to fix', '2'],
    ['Findings', '4'],
  ])
})
