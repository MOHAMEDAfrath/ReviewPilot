import { render, screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import { FindingMarks } from './FindingMarks'

test.each([
  [1, 1],
  [3, 3],
  [50, 10], // at most 10 marks, but still the real number
])('shows the number %i with %i marks', (count, marks) => {
  const { container } = render(<FindingMarks count={count} />)

  expect(screen.getByText(String(count))).toBeInTheDocument()
  expect(container.querySelectorAll('.marks span')).toHaveLength(marks)
})

test('says "Clean" when there are no findings', () => {
  const { container } = render(<FindingMarks count={0} />)

  expect(screen.getByText('✓ Clean')).toBeInTheDocument()
  expect(container.querySelector('.marks')).toBeNull()
})
