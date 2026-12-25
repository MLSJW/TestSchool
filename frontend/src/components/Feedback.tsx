export function Notice({ text, error = false }: { text: string; error?: boolean }) {
    if (!text) return null
    return (
        <p className={error ? 'notice error' : 'notice'} role={error ? 'alert' : 'status'}>
            {text}
        </p>
    )
}

export function Empty({ children }: { children: string }) {
    return <p className="empty">{children}</p>
}

export function duration(seconds: number) {
    const remaining = Math.max(0, Math.ceil(seconds))
    const minutes = Math.floor(remaining / 60)
    return `${minutes}:${String(remaining % 60)
        .padStart(2, '0')}`
}
