import { mapHttpError } from "@utils/httpErrors"

export type ValidationError = {
    type: string
    loc: string[]
    msg: string
    input: Record<string, unknown>
}

export const ApiErrorCode = {
    VALIDATION: 0,
    UNAUTHORIZED: 1,
    FORBIDDEN: 2,
    NOT_FOUND: 3,
    SERVER: 4,
    NETWORK: 5,
    UNKNOWN: 6,
    CONFLICT: 7,
    METHOD_NOT_ALLOWED: 8,
    PAYLOAD_TOO_LARGE: 9,
    UNSUPPORTED_MEDIA_TYPE: 10,
    BAD_GATEWAY: 11,
} as const

export type ApiErrorCode = typeof ApiErrorCode[keyof typeof ApiErrorCode]

export type ApiError = {
    code: ApiErrorCode
    status?: number
    message: string
    details?: unknown
}

export type ApiResult<T> = {
    data: T | null
    error: ApiError | null
}

type ErrorHandler = (error: ApiError) => void

let globalErrorHandler: ErrorHandler | null = null

export function registerApiErrorHandler(handler: ErrorHandler) {
    globalErrorHandler = handler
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

        let result: any = null
        if (res.status !== 204) {
            const rawText = await res.text()
            try {
                result = rawText ? JSON.parse(rawText) : null
            } catch {
                result = { detail: rawText || 'Invalid response format' }
            }
        }

        if (res.ok) {
            return {
                data: result as TResponse,
                error: null,
            }
        }

        const error = mapHttpError(res.status, result)
        globalErrorHandler?.(error)

        return {
            data: null,
            error,
        }
    }
    catch (err: any) {
        const error: ApiError = {
            code: ApiErrorCode.NETWORK,
            message: err?.message || 'Network error',
            details: err,
        }

        globalErrorHandler?.(error)

        return {
            data: null,
            error,
        }
    }
}
