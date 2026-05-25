type ValidationError = {
    type: string
    loc: string[]
    msg: string
    input: Record<string, unknown>
}

export type ApiResult<T> = {
    data: T | null
    error:
    | {
        type: 'validation'
        status_code: number
        detail: ValidationError[]
    }
    | {
        type: 'general'
        status_code: number
        detail: string
    }
    | null
}

export async function apiFetch<TResponse>(
    endpoint: string,
    options: RequestInit = {}
): Promise<ApiResult<TResponse>> {
    try {
        const isFormData = options.body instanceof FormData

        const res = await fetch(`/api${endpoint}`, {
            ...options,
            headers: {
                ...(isFormData
                    ? {}
                    : { 'Content-Type': 'application/json' }),
                ...options.headers,
            },
            credentials: 'include',
        })

        const result = await res.json()

        if (res.ok) {
            return {
                data: result as TResponse,
                error: null,
            }
        }

        if (res.status === 422) {
            return {
                data: null,
                error: {
                    type: 'validation',
                    status_code: res.status,
                    detail: result.detail as ValidationError[],
                },
            }
        }

        return {
            data: null,
            error: {
                type: 'general',
                status_code: res.status,
                detail: result.detail || 'Unknown error',
            },
        }
    } catch (err: any) {
        return {
            data: null,
            error: {
                type: 'general',
                status_code: 0,
                detail: err.message || 'Network Error',
            },
        }
    }
}
