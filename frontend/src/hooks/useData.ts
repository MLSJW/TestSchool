import { useCallback, useEffect, useState } from 'react'
import { api, message } from '../services/api'

export function useData<T>(path: string) {
    const [data, setData] = useState<T>()
    const [error, setError] = useState('')
    const reload = useCallback(async () => {
        try {
            setData(await api<T>(path))
            setError('')
        } catch (problem) {
            setError(message(problem))
        }
    }, [path])
    useEffect(() => {
        void reload()
    }, [reload])
    return { data, error, reload }
}
