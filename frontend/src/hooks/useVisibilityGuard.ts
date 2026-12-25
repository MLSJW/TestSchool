import { useEffect } from 'react'

export type FocusSource = 'page-hidden' | 'window-blur' | 'both'
type FocusEvent = { id: string; source: FocusSource }

export function useVisibilityGuard(
    armed: boolean,
    assignmentId: number,
    round: number,
    report: (eventId: string, source?: FocusSource) => Promise<boolean>,
) {
    useEffect(() => {
        if (!armed) return
        const key = 'schooltest-focus-' + assignmentId + '-' + round
        let timer: ReturnType<typeof setTimeout> | undefined
        let away = false
        let sending = false
        let stopped = false
        let source: FocusSource
        let pending: (FocusEvent | string)[] = []
        try {
            pending = JSON.parse(sessionStorage.getItem(key) ?? '[]')
        } catch {}

        function save() {
            try {
                if (pending.length) sessionStorage.setItem(key, JSON.stringify(pending))
                else sessionStorage.removeItem(key)
            } catch {}
        }

        async function send() {
            if (sending || stopped) return
            sending = true
            try {
                while (!stopped && pending.length) {
                    const event = pending[0]
                    const sent =
                        typeof event === 'string' ? await report(event) : await report(event.id, event.source)
                    if (!sent) break
                    pending.shift()
                    save()
                }
            } finally {
                sending = false
            }
        }

        function record() {
            timer = undefined
            const hex = Array.from(crypto.getRandomValues(new Uint8Array(16)), (byte) =>
                byte.toString(16)
                    .padStart(2, '0'),
            )
                .join('')
            const id = [
                hex.slice(0, 8),
                hex.slice(8, 12),
                hex.slice(12, 16),
                hex.slice(16, 20),
                hex.slice(20),
            ].join('-')
            pending.push({ id, source })
            save()
            void send()
        }

        function lostFocus(nextSource: Exclude<FocusSource, 'both'>) {
            if (away) {
                if (timer !== undefined && source !== nextSource) source = 'both'
                return
            }
            away = true
            source = nextSource
            timer = setTimeout(record, 200)
        }

        function gainedFocus() {
            if (document.hidden) return
            if (timer !== undefined) {
                clearTimeout(timer)
                record()
            }
            away = false
            void send()
        }

        function visibility() {
            if (document.hidden) lostFocus('page-hidden')
            else if (document.hasFocus()) gainedFocus()
        }

        function windowBlur() {
            lostFocus('window-blur')
        }

        function leaving() {
            clearTimeout(timer)
            timer = undefined
            away = false
        }

        document.addEventListener('visibilitychange', visibility)
        window.addEventListener('blur', windowBlur)
        window.addEventListener('focus', gainedFocus)
        window.addEventListener('pagehide', leaving)
        window.addEventListener('online', send)
        void send()
        return () => {
            stopped = true
            leaving()
            document.removeEventListener('visibilitychange', visibility)
            window.removeEventListener('blur', windowBlur)
            window.removeEventListener('focus', gainedFocus)
            window.removeEventListener('pagehide', leaving)
            window.removeEventListener('online', send)
        }
    }, [armed, assignmentId, round, report])
}
