import { render, screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import type { CommentDto } from './api/types'
import { CommentCard } from './CommentCard'

const comment: CommentDto = {
  path: 'src/OrderService.cs',
  line: 58,
  ruleId: 'CA2200',
  severity: 'Medium',
  body: 'throw ex; loses the original stack trace.',
  suggestion: 'throw;',
}

test('shows the rule, place, explanation and suggested fix', () => {
  render(<CommentCard comment={comment} />)

  expect(screen.getByRole('heading', { name: 'CA2200' })).toBeInTheDocument()
  expect(screen.getByText('Medium')).toBeInTheDocument()
  expect(screen.getByText('src/OrderService.cs:58')).toBeInTheDocument()
  expect(screen.getByText('throw ex; loses the original stack trace.')).toBeInTheDocument()
  expect(screen.getByText('throw;')).toBeInTheDocument()
  expect(screen.getByText('Replace line 58 with')).toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Copy' })).toBeInTheDocument()
})

test('shows no code block when there is no suggestion', () => {
  const { container } = render(<CommentCard comment={{ ...comment, suggestion: null }} />)

  expect(container.querySelector('pre')).toBeNull()
  expect(screen.queryByRole('button')).not.toBeInTheDocument()
})
