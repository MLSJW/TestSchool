import { useEffect, useState } from 'react'
import { createRoot } from 'react-dom/client'
import { Notice } from './components/Feedback'
import { go, usePath } from './hooks/usePath'
import { SchoolLayout } from './layouts/SchoolLayout'
import { LoginPage } from './pages/LoginPage'
import { StudentPages } from './pages/StudentPages'
import { TeacherPages } from './pages/TeacherPages'
import { ApiError, api, forgetCsrf, message } from './services/api'
import type { Session } from './types/school'
import './styles.css'

function App() {
    const [user, setUser] = useState<Session | null>(null)
    const [loading, setLoading] = useState(true)
    const [error, setError] = useState('')
    const path = usePath()
    useEffect(() => {
        api<Session>('/auth/me')
            .then(setUser)
            .catch((problem: unknown) => {
                if (!(problem instanceof ApiError && problem.status === 401)) setError(message(problem))
            })
            .finally(() => setLoading(false))
    }, [])
    async function logout() {
        try {
            await api('/auth/logout', 'POST')
            forgetCsrf()
            setUser(null)
            go('/')
        } catch (problem) {
            setError(message(problem))
        }
    }

    if (loading)
        return (
            <main className="shell content">
                <p>Загрузка кабинета…</p>
            </main>
        )
    if (!user)
        return (
            <>
                <Notice text={error} error />
                <LoginPage
                    signedIn={(session) => {
                        setError('')
                        setUser(session)
                        go('/')
                    }}
                />
            </>
        )
    return (
        <SchoolLayout session={user} path={path} logout={logout}>
            <Notice text={error} error />
            {user.role === 'Teacher' ? <TeacherPages path={path} /> : <StudentPages path={path} />}
        </SchoolLayout>
    )
}

createRoot(document.getElementById('root')!)
    .render(<App />)
