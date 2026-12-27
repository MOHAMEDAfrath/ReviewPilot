import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { expect, test } from 'vitest'
import type { ReviewSummary } from './api/types'
import { ReviewList } from './ReviewList'

const review: ReviewSummary = {
  id: 7, owner: 'test-owner', repo: 'test-repo', pullRequestNumber: 42,
  headSha: 'a1b2c3d', model: 'test-model', createdAt: '2026-12-26T14:05:00Z',
  findingCount: 3, commentCount: 2, inputTokens: 100, outputTokens: 50, durationMs: 1000,
}

test('shows each value under its own heading', () => {
  render(<MemoryRouter><ReviewList reviews={[review]} /></MemoryRouter>)

  // The table matches headings to values by position, so check them as pairs.
  const headings = screen.getAllByRole('columnheader').map(h => h.textContent)
  const values = screen.getAllByRole('cell').map(c => c.textContent)
  expect(headings.map((heading, i) => [heading, values[i]])).toEqual([
    ['Pull request', 'test-owner/test-repo #42'],
    ['Findings', '3'],
    ['Comments', '2'],
    ['Model', 'test-model'],
    ['Reviewed', new Date(review.createdAt).toLocaleString()],
  ])
})
