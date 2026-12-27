import { Route, Routes } from 'react-router'
import { ReviewDetailPage } from './ReviewDetailPage'
import { ReviewListPage } from './ReviewListPage'

function App() {
  return (
    <>
      <header className="top-bar">
        <h1>ReviewPilot</h1>
      </header>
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