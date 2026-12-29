import { render, screen, within } from '@testing-library/react'
import { expect, test } from 'vitest'
import type { CommentDto, FindingDto } from './api/types'
import { FindingsList } from './FindingsList'

const finding = (path: string, line: number, ruleId: string): FindingDto => ({ path, line, ruleId, message: 'm' })
const commentOn = ({ path, line, ruleId }: FindingDto): CommentDto => ({ path, line, ruleId, body: 'b', suggestion: null })

const a42 = finding('src/Orders/A.cs', 42, 'CA2016')
const b58 = finding('src/Orders/B.cs', 58, 'CA2200')
const b91 = finding('src/Orders/B.cs', 91, 'RP0001')

test('groups the findings by file', () => {
  render(<FindingsList findings={[a42, b58, b91]} comments={[a42, b58, b91].map(commentOn)} />)

  expect(screen.getByRole('heading', { name: '3 findings in 2 files' })).toBeInTheDocument()
  expect(screen.getAllByRole('heading', { level: 3 }).map(h => h.textContent)).toEqual(['A.cs', 'B.cs'])
  const lists = screen.getAllByRole('list')
    .map(list => within(list).getAllByRole('listitem').map(item => item.textContent))
  expect(lists).toEqual([['Line 42 CA2016'], ['Line 58 CA2200', 'Line 91 RP0001']])
})

test('links each finding to its comment', () => {
  render(<FindingsList findings={[b58]} comments={[commentOn(b58)]} />)

  expect(screen.getByRole('link', { name: 'Line 58 CA2200' }))
    .toHaveAttribute('href', `#${encodeURIComponent('src/Orders/B.cs:58:CA2200')}`)
})

test('shows a finding without a comment as plain text', () => {
  render(<FindingsList findings={[b58]} comments={[]} />)

  expect(screen.getByText('Line 58')).toBeInTheDocument()
  expect(screen.queryByRole('link')).not.toBeInTheDocument()
})

test('says "1 finding in 1 file"', () => {
  render(<FindingsList findings={[b58]} comments={[]} />)

  expect(screen.getByRole('heading', { name: '1 finding in 1 file' })).toBeInTheDocument()
})
