let csrfToken = ''

export class ApiError extends Error {
    constructor(
        public status: number,
        message: string,
    ) {
        super(message)
    }
}

export async function refreshCsrf() {
    const response = await fetch('/api/auth/csrf', { cache: 'no-store' })
    if (!response.ok) throw new ApiError(response.status, 'Не удалось подготовить безопасный запрос.')
    const data = (await response.json()) as { token: string }
    csrfToken = data.token
}

export async function api<T>(path: string, method = 'GET', body?: unknown, keepalive = false): Promise<T> {
    const headers = new Headers()
    if (method !== 'GET') {
        if (!csrfToken) await refreshCsrf()
        headers.set('X-CSRF-Token', csrfToken)
    }
    let requestBody: BodyInit | undefined
    if (body instanceof FormData) {
        requestBody = body
    } else if (body !== undefined) {
        headers.set('Content-Type', 'application/json')
        requestBody = JSON.stringify(body)
    }
    const response = await fetch('/api' + path, {
        method,
        headers,
        body: requestBody,
        keepalive,
        cache: 'no-store',
    })
    if (!response.ok) {
        const problem = await response
            .json()
            .catch(() => null)

        const details = problem?.errors
            ? Object.values(problem.errors)
                .flat()
                .join(' ')
            : problem?.title

        const defaults: Record<number, string> = {
            401: 'Войдите в систему заново.',
            403: 'У вас нет доступа.',
            404: 'Запись не найдена.',
            429: 'Слишком много попыток. Попробуйте через минуту.',
        }
        throw new ApiError(response.status, details || defaults[response.status] || 'Запрос не выполнен.')
    }
    if (response.status === 204) return undefined as T
    return response.json() as Promise<T>
}

export function forgetCsrf() {
    csrfToken = ''
}

export function message(error: unknown) {
    return error instanceof ApiError
        ? error.message
        : 'Не удалось связаться с сервером. Проверьте подключение.'
}
