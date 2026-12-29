import { useEffect, useState } from 'react'
import type { Me } from './api/types'
import { signOut } from './signOut'

export function SignInButton() {
    const [login, setLogin] = useState<string | null>(null)
    const [loading, setLoading] = useState(true)

    useEffect(() => {
        fetch('/api/me')
            .then(response => {
                if (!response.ok) throw new Error('Not signed in')
                return response.json()
            })
            .then((me: Me) => setLogin(me.login))
            .catch(() => setLogin(null))
            .finally(() => setLoading(false))
    }, [])

    if (loading) return null

    if (login === null) return <a href="/api/auth/login">Sign in with GitHub</a>

    return (
        <div className="signed-in">
            <span>{login}</span>
            <button className="link-button" onClick={signOut}>Sign out</button>
        </div>
    )
}
