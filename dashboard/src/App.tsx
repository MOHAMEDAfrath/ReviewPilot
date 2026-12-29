import { Link, Navigate, Route, Routes, useLocation, useSearchParams } from 'react-router'
import { InstallButton } from './InstallButton'
import { LoginPage } from './LoginPage'
import { Logo } from './Logo'
import { ReviewDetailPage } from './ReviewDetailPage'
import { ReviewListPage } from './ReviewListPage'
import { SignInButton } from './SignInButton'
import { useMe } from './useMe'
import { DemoNotice } from './DemoNotice'

function App() {
  const { login, loading } = useMe() 
  const { pathname } = useLocation()
  const [params] = useSearchParams() 

  return (
    <>
      <header className="top-bar">
        <h1><Link to="/"><Logo />ReviewPilot</Link></h1>
        <div className="top-bar-actions">
          {/* The login page has its own, bigger button. */}
          {!loading && pathname !== '/' && <SignInButton login={login} />}
          <InstallButton />
        </div>
      </header>
      {params.get('signin') === 'failed' && <p className="notice" role="alert">Sign-in did not work. Please try again.</p>}
      {!loading && login === null && pathname === '/reviews' && <DemoNotice />}
      <main>
        <Routes>
          {/* The login page doesn't wait for the API, which may be asleep. */}
          <Route path='/' element={login === null ? <LoginPage /> : <Navigate to="/reviews" replace />} />
          <Route path='reviews' element={<ReviewListPage />} />
          <Route path='reviews/:id' element={<ReviewDetailPage />} />
        </Routes>
      </main>
    </>
  )
}

export default App
