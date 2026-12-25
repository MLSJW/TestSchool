import { useState } from 'react'
import { message } from '../services/api'

export function useAction() {
    const [busy, setBusy] = useState(false)
    const [error, setError] = useState('')
    const [notice, setNotice] = useState('')
    async function run(action: () => Promise<void>, success = '') {
        setBusy(true)
        setError('')
        setNotice('')
        try {
            await action()
            setNotice(success)
        } catch (problem) {
            setError(message(problem))
        } finally {
            setBusy(false)
        }
    }
    return { busy, error, notice, run }
}
