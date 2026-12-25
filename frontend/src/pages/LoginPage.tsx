import { useState, type FormEvent } from 'react'
import { Notice } from '../components/Feedback'
import { PasswordField } from '../components/PasswordField'
import { api, forgetCsrf, message } from '../services/api'
import type { Session } from '../types/school'

export function LoginPage({ signedIn }: { signedIn: (user: Session) => void }) {
    const [error, setError] = useState('')
    const [busy, setBusy] = useState(false)
    async function submit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = new FormData(event.currentTarget)
        setBusy(true)
        setError('')
        try {
            const session = await api<Session>('/auth/login', 'POST', {
                login: form.get('login'),
                password: form.get('password'),
            })
            forgetCsrf()
            signedIn(session)
        } catch (problem) {
            setError(message(problem))
        } finally {
            setBusy(false)
        }
    }
    return (
        <main className="login-shell">
            <span className="brand">SchoolTest</span>
            <form className="panel login-panel" onSubmit={submit}>
                <h1>Вход в кабинет</h1>
                <label>
                    Логин
                    <input name="login" autoComplete="username" required maxLength={256} />
                </label>
                <PasswordField autoComplete="current-password" />
                <Notice text={error} error />
                <button disabled={busy}>{busy ? 'Вход…' : 'Войти'}</button>
            </form>
        </main>
    )
}
