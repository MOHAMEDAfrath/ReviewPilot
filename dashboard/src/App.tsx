import { Route, Routes } from 'react-router'
import { ReviewDetailPage } from './ReviewDetailPage'
import { ReviewListPage } from './ReviewListPage'

function App() {
  return (
    <main>
      <h1>ReviewPilot</h1>
      <Routes>
       <Route path='/' element = {<ReviewListPage/>} />
       <Route path='reviews/:id' element = {<ReviewDetailPage/>} />
      </Routes>
    </main>
  )
}

export default App