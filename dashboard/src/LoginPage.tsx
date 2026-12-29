import { Link } from 'react-router'
import { Logo } from './Logo'

export function LoginPage() {
  return (
    <section className="login">
      <Logo />
      <h2>Code reviews for C# pull requests</h2>
      <p>Roslyn finds the problems. Gemini explains them and suggests a fix.</p>
      <div className="login-actions">
        <a className="button" href="/api/auth/login">Sign in with GitHub</a>
        <Link to="/reviews">See the demo</Link>
      </div>
    </section>
  )
}
