import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { afterEach, expect, test, vi } from 'vitest'
import type { ReviewPage, ReviewSummary } from './api/types'
import { ReviewListPage } from './ReviewListPage'

function review(id: number): ReviewSummary {
  return {
    id, owner: 'test-owner', repo: 'test-repo', pullRequestNumber: id,
    headSha: 'a1b2c3d', model: 'test-model', createdAt: '2026-12-26T14:05:00Z',
    findingCount: 1, commentCount: 1, inputTokens: 100, outputTokens: 50, durationMs: 1000,
  }
}

/** One page of the API's answer, with these reviews on it. */
function pageOf(ids: number[], totalCount: number, page = 1): ReviewPage {
  return {
    items: ids.map(review), page, pageSize: 20,
    totalCount, totalWithFindings: totalCount, totalFindings: totalCount,
  }
}

function renderPage() {
  render(<MemoryRouter><ReviewListPage /></MemoryRouter>)
}

afterEach(() => vi.unstubAllGlobals())

// ---- 4a: when is there a button? ----

test('offers to show more when there are more reviews', async () => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json(pageOf([5, 4], 5))))

  renderPage()

  expect(await screen.findByRole('button', { name: 'Show more' })).toBeInTheDocument()
})

test('has no button when every review is on screen', async () => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json(pageOf([2, 1], 2))))

  renderPage()

  await screen.findByRole('link', { name: 'test-owner/test-repo #2' })
  expect(screen.queryByRole('button', { name: 'Show more' })).not.toBeInTheDocument()
})

test('has no button while the first page is loading', () => {
  vi.stubGlobal('fetch', vi.fn(() => new Promise(() => {})))

  renderPage()

  expect(screen.queryByRole('button', { name: 'Show more' })).not.toBeInTheDocument()
})
