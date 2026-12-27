import { render, screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import type { ReviewSummary } from './api/types'
import { ReviewBanner } from './ReviewBanner'

function review(id: number, findingCount: number): ReviewSummary {
  return {
    id, owner: 'test-owner', repo: 'test-repo', pullRequestNumber: id,
    headSha: 'a1b2c3d', model: 'test-model', createdAt: '2026-12-26T14:05:00Z',
    findingCount, commentCount: 0, inputTokens: 100, outputTokens: 50, durationMs: 1000,
  }
}

test('counts the reviews with findings, and all findings', () => {
  render(<ReviewBanner reviews={[review(1, 3), review(2, 0), review(3, 1)]} />)

  expect(screen.getByRole('heading', { name: '2 of the last 3 reviews found something to fix' }))
    .toBeInTheDocument()
  expect(screen.getByText('4 findings on this page.')).toBeInTheDocument()
})
