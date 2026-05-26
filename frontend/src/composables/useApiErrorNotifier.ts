import { ApiErrorCode, registerApiErrorHandler } from '@utils/api'
import type { ApiError, ValidationError } from '@utils/api'

export function useApiErrorNotifier() {
    const toast = useToast()

    registerApiErrorHandler((error: ApiError) => {
        switch (error.code) {
            case ApiErrorCode.VALIDATION:
                (error.details as ValidationError[])
                    ?.forEach((err) => {
                        toast.add({
                            title: 'Validation Error',
                            description: err.msg,
                            color: 'error',
                        })
                    })
                break

            case ApiErrorCode.UNAUTHORIZED:
                toast.add({
                    title: 'Unauthorized',
                    description: error.message,
                    color: 'warning',
                })
                break

            case ApiErrorCode.FORBIDDEN:
                toast.add({
                    title: 'Forbidden',
                    description: error.message,
                    color: 'error',
                })
                break

            case ApiErrorCode.NOT_FOUND:
                toast.add({
                    title: 'Not Found',
                    description: error.message,
                    color: 'warning',
                })
                break

            case ApiErrorCode.CONFLICT:
                toast.add({
                    title: 'Conflict',
                    description: error.message,
                    color: 'warning',
                })
                break

            case ApiErrorCode.METHOD_NOT_ALLOWED:
                toast.add({
                    title: 'Method Not Allowed',
                    description: error.message,
                    color: 'error',
                })
                break

            case ApiErrorCode.PAYLOAD_TOO_LARGE:
                toast.add({
                    title: 'File Too Large',
                    description: error.message,
                    color: 'error',
                })
                break

            case ApiErrorCode.UNSUPPORTED_MEDIA_TYPE:
                toast.add({
                    title: 'Unsupported Format',
                    description: error.message,
                    color: 'error',
                })
                break

            case ApiErrorCode.SERVER:
                toast.add({
                    title: 'Server Error',
                    description: error.message,
                    color: 'error',
                })
                break

            case ApiErrorCode.NETWORK:
                toast.add({
                    title: 'Network Error',
                    description: 'Please check your internet connection.',
                    color: 'error',
                })
                break

            case ApiErrorCode.BAD_GATEWAY:
                toast.add({
                    title: 'Server Unavailable',
                    description: error.message,
                    color: 'warning',
                })
                break

            case ApiErrorCode.UNKNOWN:
                toast.add({
                    title: 'Unknown Error',
                    description: error.message,
                    color: 'error',
                })
                break

            default:
                error.code satisfies never
                toast.add({
                    title: 'Fatal Error',
                    description: 'An unhandled application error occurred.',
                    color: 'error',
                })
        }
    })
}
