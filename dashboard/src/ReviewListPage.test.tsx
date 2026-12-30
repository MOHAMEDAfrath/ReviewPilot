import { fireEvent, render, screen } from '@testing-library/react'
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

/** One page of the API's answer, with these reviews on it. A full page has 2. */
function pageOf(ids: number[], totalCount: number, page = 1): ReviewPage {
  return {
    items: ids.map(review), page, pageSize: 2,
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

// ---- 4b: what does a click do? ----

/** A fake API with these pages. The address decides which one it returns, page 1 by default. */
function fakeApi(...pages: ReviewPage[]) {
  vi.stubGlobal('fetch', vi.fn(async (url: string) => {
    const page = Number(new URL(url, 'http://localhost').searchParams.get('page') ?? 1)
    return Response.json(pages[page - 1])
  }))
}

const clickShowMore = async () => fireEvent.click(await screen.findByRole('button', { name: 'Show more' }))
const reviewLink = (id: number) => screen.findByRole('link', { name: `test-owner/test-repo #${id}` })
const shownReviews = () => screen.getAllByRole('link').map(link => link.textContent)

test('a click adds the next page below the reviews on screen', async () => {
  fakeApi(pageOf([5, 4], 5), pageOf([3, 2], 5, 2), pageOf([1], 5, 3))
  renderPage()

  await clickShowMore()
  await reviewLink(2)
  expect(shownReviews()).toEqual([5, 4, 3, 2].map(id => `test-owner/test-repo #${id}`))

  // The second click loads page 3, not page 2 again. Then everything is on screen.
  await clickShowMore()
  await reviewLink(1)
  expect(shownReviews()).toHaveLength(5)
  expect(screen.queryByRole('button', { name: 'Show more' })).not.toBeInTheDocument()
})

test('a review that arrives while you read is not shown twice, and is counted', async () => {
  // Review 5 is new: page 2 now starts with 3, which is already on screen.
  fakeApi(pageOf([4, 3], 4), pageOf([3, 2], 5, 2), pageOf([1], 5, 3))
  renderPage()

  await clickShowMore()
  await reviewLink(2)

  expect(shownReviews()).toEqual([4, 3, 2].map(id => `test-owner/test-repo #${id}`))
  expect(screen.getAllByRole('definition')[0]).toHaveTextContent('5') // the number "Reviews"

  // After the last page the button goes away, although review 5 (at the top) isn't on screen.
  await clickShowMore()
  await reviewLink(1)
  expect(screen.queryByRole('button', { name: 'Show more' })).not.toBeInTheDocument()
})
