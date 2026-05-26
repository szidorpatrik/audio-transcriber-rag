import { ApiErrorCode, type ApiError } from "./api"

export function mapHttpError(
    status: number,
    result: any
): ApiError {
    switch (status) {
        case 400:
        case 422:
            return {
                code: ApiErrorCode.VALIDATION,
                status,
                message: 'Validation failed',
                details: result?.detail,
            }

        case 401:
            return {
                code: ApiErrorCode.UNAUTHORIZED,
                status,
                message: result?.detail || 'Unauthorized',
            }

        case 403:
            return {
                code: ApiErrorCode.FORBIDDEN,
                status,
                message: result?.detail || 'Forbidden',
            }

        case 404:
            return {
                code: ApiErrorCode.NOT_FOUND,
                status,
                message: result?.detail || 'Not found',
            }

        case 405:
            return {
                code: ApiErrorCode.METHOD_NOT_ALLOWED,
                status,
                message: result?.detail || 'Method not allowed',
            }

        case 409:
            return {
                code: ApiErrorCode.CONFLICT,
                status,
                message: result?.detail || 'Conflict occurred',
            }

        case 413:
            return {
                code: ApiErrorCode.PAYLOAD_TOO_LARGE,
                status,
                message: result?.detail || 'Payload too large',
            }

        case 415:
            return {
                code: ApiErrorCode.UNSUPPORTED_MEDIA_TYPE,
                status,
                message: result?.detail || 'Unsupported media type',
            }
        case 502:
            return {
                code: ApiErrorCode.BAD_GATEWAY,
                status,
                message: 'Please try again later',
            }
        default:
            if (status >= 500) {
                return {
                    code: ApiErrorCode.SERVER,
                    status,
                    message: result?.detail || 'Something went wrong',
                }
            }

            return {
                code: ApiErrorCode.UNKNOWN,
                status,
                message: result?.detail || 'Unknown error',
            }
    }
}