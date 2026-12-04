import { useI18n } from 'vue-i18n'
import { ApiError } from '@/api/http'

/** Turns API errors (ProblemDetails with a `code`) into translated messages. */
export function useApiError() {
  const { t, te } = useI18n()

  function translateCode(code: string): string {
    if (te(`errors.${code}`)) return t(`errors.${code}`)
    if (te(code)) return t(code)
    return t('errors.generic')
  }

  function message(error: unknown): string {
    if (error instanceof ApiError) {
      if (error.code) return translateCode(error.code)
      if (error.status === 403) return t('errors.forbidden')
      if (error.status === 404) return t('errors.notFound')
      if (error.status === 429) return t('errors.tooManyRequests')
      const firstField = Object.values(error.fieldErrors)[0]?.[0]
      if (firstField) return translateCode(firstField)
      return t('errors.generic')
    }
    if (error instanceof TypeError) return t('errors.network')
    return t('errors.generic')
  }

  /** Field name -> translated message, for showing errors under inputs. */
  function fieldErrors(error: unknown): Record<string, string> {
    if (!(error instanceof ApiError)) return {}
    return Object.fromEntries(
      Object.entries(error.fieldErrors).map(([field, codes]) => [field, codes.map(translateCode).join(' ')]),
    )
  }

  return { message, fieldErrors }
}
