import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { authApi } from '../../api/endpoints'
import { useFieldError } from '../../components/forms/useFieldError'
import { Alert, Button, Page, PageHeader, PasswordField, useToast } from '../../components/ui'
import { applyApiError, v } from '../../lib/forms'
import { useErrorMessage } from '../../lib/i18n-helpers'

const schema = z
  .object({ currentPassword: v.password(), newPassword: v.password(), confirmPassword: z.string().min(1, 'validation.required') })
  .refine((x) => x.newPassword === x.confirmPassword, { path: ['confirmPassword'], message: 'validation.passwordsMismatch' })
type Values = z.infer<typeof schema>

/** Change password (UC008): POST /api/auth/password/change. The password policy is checked by the backend. */
export default function ChangePasswordPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const toast = useToast()
  const fieldError = useFieldError()
  const errorMessage = useErrorMessage()
  const [formError, setFormError] = useState<unknown>(null)
  const { register, handleSubmit, setError, formState } = useForm<Values>({ resolver: zodResolver(schema) })

  const onSubmit = async (values: Values) => {
    setFormError(null)
    try {
      await authApi.changePassword(values.currentPassword, values.newPassword)
      toast(t('auth.changePassword.success'))
      navigate('/account')
    } catch (e) {
      setFormError(
        applyApiError(e, setError, {
          'auth.invalid_credentials': 'currentPassword',
          'password.policy': 'newPassword',
          'password.same_as_current': 'newPassword',
        }),
      )
    }
  }

  return (
    <Page width="narrow">
      <PageHeader title={t('auth.changePassword.title')} back backTo="/account" />
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="flex flex-col gap-5">
        <PasswordField label={t('auth.changePassword.current')} autoComplete="current-password" required error={fieldError(formState.errors.currentPassword)} {...register('currentPassword')} />
        <PasswordField
          label={t('auth.changePassword.newPassword')}
          autoComplete="new-password"
          required
          hint={t('auth.reset.passwordHint')}
          error={fieldError(formState.errors.newPassword)}
          {...register('newPassword')}
        />
        <PasswordField label={t('auth.changePassword.confirmPassword')} autoComplete="new-password" required error={fieldError(formState.errors.confirmPassword)} {...register('confirmPassword')} />
        {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
        <Button type="submit" loading={formState.isSubmitting} className="mt-2 md:self-start">
          {t('auth.changePassword.submit')}
        </Button>
      </form>
    </Page>
  )
}
