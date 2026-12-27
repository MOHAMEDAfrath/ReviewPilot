import { expect, test } from 'vitest'
import type { ReviewPage } from '../src/api/types.ts'
import { answer } from './sampleApi.ts'

test('lists the reviews newest first', () => {
  const { items, totalCount } = answer('/api/reviews') as ReviewPage

  const dates = items.map(r => r.createdAt)
  expect(totalCount).toBe(12)
  expect(dates).toEqual(dates.toSorted().toReversed())
})

test('returns one review, or nothing for an unknown id', () => {
  expect(answer('/api/reviews/12')).toMatchObject({ repo: 'shop', pullRequestNumber: 128 })
  expect(answer('/api/reviews/99')).toBeNull()
})
