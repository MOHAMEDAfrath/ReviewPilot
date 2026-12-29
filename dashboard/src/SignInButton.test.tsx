import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { SignInButton } from './SignInButton'
import { signOut } from './signOut'

vi.mock('./signOut', () => ({ signOut: vi.fn() })) // the real one leaves the page

afterEach(() => vi.unstubAllGlobals())

test('shows who is signed in', async () => {
  const fakeFetch = vi.fn(async () => Response.json({ login: 'octocat' }))
  vi.stubGlobal('fetch', fakeFetch)

  render(<SignInButton />)

  expect(await screen.findByText('octocat')).toBeInTheDocument()
  expect(screen.queryByText('Sign in with GitHub')).not.toBeInTheDocument()
  expect(fakeFetch).toHaveBeenCalledWith('/api/me')
  expect(fakeFetch).toHaveBeenCalledTimes(1)
})

test.each([
  ['nobody is signed in', async () => new Response(null, { status: 401 })],
  ['the API does not answer', async () => { throw new TypeError('Failed to fetch') }],
])('offers to sign in when %s', async (_, fakeFetch) => {
  vi.stubGlobal('fetch', vi.fn(fakeFetch))

  render(<SignInButton />)

  expect(await screen.findByRole('link', { name: 'Sign in with GitHub' })).toHaveAttribute('href', '/api/auth/login')
  expect(screen.queryByRole('button', { name: 'Sign out' })).not.toBeInTheDocument()
})

test('shows nothing until the API answers', () => {
  vi.stubGlobal('fetch', vi.fn(() => new Promise(() => {})))

  const { container } = render(<SignInButton />)

  expect(container).toBeEmptyDOMElement()
})

test('signs out when the button is clicked', async () => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ login: 'octocat' })))
  render(<SignInButton />)

  fireEvent.click(await screen.findByRole('button', { name: 'Sign out' }))

  expect(signOut).toHaveBeenCalledTimes(1)
})
