import { Route, Routes, useSearchParams } from 'react-router'
import { ReviewDetailPage } from './ReviewDetailPage'
import { ReviewListPage } from './ReviewListPage'
import { InstallButton } from './InstallButton'
import { SignInButton } from './SignInButton'

function App() {
  const [params] = useSearchParams() // the part after ? in the address

  return (
    <>
      <header className="top-bar">
        <h1>ReviewPilot</h1>
        <div className="top-bar-actions">
          <SignInButton />
          <InstallButton />
        </div>
      </header>
      {params.get('signin') === 'failed' && <p className="notice" role="alert">Sign-in did not work. Please try again.</p>}
      <main>
        <Routes>
          <Route path='/' element={<ReviewListPage />} />
          <Route path='reviews/:id' element={<ReviewDetailPage />} />
        </Routes>
      </main>
    </>
  )
}

export default App