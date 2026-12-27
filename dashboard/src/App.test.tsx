import { render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import type { ReviewPage } from './api/types'
import App from './App'

// There is no API in tests, so replace fetch with a fake that returns this page.
const page: ReviewPage = {
  items: [{
    id: 7, owner: 'test-owner', repo: 'test-repo', pullRequestNumber: 42,
    headSha: 'a1b2c3d', model: 'test-model', createdAt: '2026-12-26T14:05:00Z',
    findingCount: 3, commentCount: 3, inputTokens: 100, outputTokens: 50, durationMs: 1000,
  }],
  page: 1,
  pageSize: 20,
  totalCount: 1,
}

afterEach(() => vi.unstubAllGlobals())

test('shows the reviews returned by the API', async () => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json(page)))

  render(<App />)

  expect(screen.getByRole('heading', { name: 'ReviewPilot' })).toBeInTheDocument()
  // findBy waits for the row, because it only appears after the fetch finishes.
  expect(await screen.findByText('test-owner/test-repo #42')).toBeInTheDocument()
})

test('shows a loading message until the API answers', () => {
  // A promise that never finishes: the API hasn't answered yet.
  vi.stubGlobal('fetch', vi.fn(() => new Promise(() => {})))

  render(<App />)

  expect(screen.getByText('Loading reviews…')).toBeInTheDocument()
  expect(screen.queryByText('No reviews yet')).not.toBeInTheDocument()
})

test('says so when there are no reviews', async () => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ ...page, items: [], totalCount: 0 })))

  render(<App />)

  expect(await screen.findByText('No reviews yet')).toBeInTheDocument()
  expect(screen.queryByText('Loading reviews…')).not.toBeInTheDocument()
})

test.each([
  ['does not answer', async () => { throw new TypeError('Failed to fetch') }],
  ['returns a 500', async () => new Response('{}', { status: 500 })],
])('shows an error when the API %s', async (_, fakeFetch) => {
  vi.stubGlobal('fetch', vi.fn(fakeFetch))

  render(<App />)

  expect(await screen.findByText('Reviews could not be loaded')).toBeInTheDocument()
  expect(screen.queryByText('No reviews yet')).not.toBeInTheDocument()
  expect(screen.queryByText('Loading reviews…')).not.toBeInTheDocument()
})
