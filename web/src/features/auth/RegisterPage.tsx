import { zodResolver } from '@hookform/resolvers/zod'
import { LogIn, MailCheck } from 'lucide-react'
import { useMemo, useState } from 'react'
import { FormProvider, useForm, type Path } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { authApi } from '../../api/endpoints'
import { useCountries } from '../../api/queries'
import type { RegisteredDto } from '../../api/types'
import { OtpStep } from '../../components/forms/OtpStep'
import { Alert, Button, ButtonLink, StepHeading } from '../../components/ui'
import { AuthScreen } from '../../app/layouts/AuthLayout'
import { currentLanguage } from '../../i18n'
import { applyApiError } from '../../lib/forms'
import { useErrorMessage } from '../../lib/i18n-helpers'
import {
  DateOfBirthField,
  EmailField,
  PersonDetailsFields,
  emptyPerson,
  personErrorFields,
  personSchema,
  personStepOf,
  toPersonDetails,
  type PersonFormValues,
} from './person-form'

type Step = 'dob' | 'details' | 'email' | 'otp' | 'done'
const order: Step[] = ['dob', 'details', 'email', 'otp', 'done']
const stepFields: Record<'dob' | 'details' | 'email', Path<PersonFormValues>[]> = {
  dob: ['dateOfBirth'],
  details: ['firstName', 'lastName', 'mobileCountryId', 'mobileNationalNumber', 'gender', 'disabilityTypeIds', 'acceptedTerms'],
  email: ['email'],
}

/**
 * Self-registration (UC002) following the backend contract:
 *   POST /api/auth/register/request with ALL details -> code emailed -> POST /api/auth/register/verify -> account created and
 *   the backend emails a generated password. There is no "create password" step and no automatic sign-in.
 * The Figma screens are reused in the order the API needs: date of birth, details, email + "Send code", code, done.
 */
export default function RegisterPage() {
  const { t } = useTranslation()
  const errorMessage = useErrorMessage()
  const countries = useCountries()
  const [step, setStep] = useState<Step>('dob')
  const [formError, setFormError] = useState<unknown>(null)
  const [issuedAt, setIssuedAt] = useState(0)
  const [registered, setRegistered] = useState<RegisteredDto | null>(null)

  const schema = useMemo(() => personSchema(countries.data), [countries.data])
  const form = useForm<PersonFormValues>({ resolver: zodResolver(schema), defaultValues: emptyPerson, mode: 'onTouched' })
  const index = order.indexOf(step)

  const next = async () => {
    if (step === 'otp' || step === 'done') return
    setFormError(null)
    if (!(await form.trigger(stepFields[step], { shouldFocus: true }))) return
    if (step !== 'email') return setStep(order[index + 1])
    await form.handleSubmit(sendCode)()
  }

  const sendCode = async (values: PersonFormValues) => {
    try {
      await authApi.requestRegistration(toPersonDetails(values, currentLanguage()))
      setIssuedAt(Date.now())
      setStep('otp')
    } catch (e) {
      const unhandled = applyApiError(e, form.setError, personErrorFields)
      const field = personErrorFields[(e as { code?: string }).code ?? '']
      if (field) setStep(personStepOf[field])
      else setFormError(unhandled)
    }
  }

  const email = form.watch('email').trim()
  const title = t('auth.register.title')
  const back = index > 0 && step !== 'done' ? () => setStep(order[index - 1]) : undefined
  const haveAccount = (
    <p className="text-center text-sm text-text-secondary">
      {t('auth.register.haveAccount')}{' '}
      <Link to="/login" className="inline-flex items-center gap-1 font-brand text-xs font-extrabold text-navy uppercase underline">
        <LogIn size={14} aria-hidden="true" />
        {t('common.logIn')}
      </Link>
    </p>
  )

  if (step === 'done' && registered)
    return (
      <AuthScreen title={title}>
        <div className="flex flex-1 flex-col items-center justify-center gap-6 text-center">
          <span className="flex size-28 items-center justify-center rounded-full bg-surface-muted text-lavender" aria-hidden="true">
            <MailCheck size={52} />
          </span>
          <h2 className="font-brand text-2xl font-extrabold md:text-3xl">{t('auth.register.done.heading')}</h2>
          <p className="max-w-sm text-text-secondary">
            {registered.passwordEmailed
              ? t('auth.register.done.passwordEmailed', { email: registered.email })
              : t('auth.register.done.passwordNotEmailed')}
          </p>
          <div className="flex w-full flex-col gap-3">
            <ButtonLink to="/login" state={{ email: registered.email }} fullWidth>
              {t('auth.register.done.logIn')}
            </ButtonLink>
            <ButtonLink to="/explore" variant="outline" fullWidth>
              {t('auth.register.done.explore')}
            </ButtonLink>
          </div>
        </div>
      </AuthScreen>
    )

  return (
    <AuthScreen title={title} onBack={back} backTo={index === 0 ? '/login' : undefined} closeTo="/" progress={{ current: index + 1, total: 4 }}>
      <FormProvider {...form}>
        {step === 'otp' ? (
          <OtpStep
            email={email}
            onSubmit={async (code) => {
              const result = await authApi.verifyRegistration(email, code)
              setRegistered(result)
              setStep('done')
            }}
            onResend={() => authApi.resendOtp('Registration', email)}
            issuedAt={issuedAt}
            footer={haveAccount}
          />
        ) : (
          <form
            noValidate
            className="flex flex-1 flex-col"
            onSubmit={(e) => {
              e.preventDefault()
              void next()
            }}
          >
            <div className="flex flex-1 flex-col gap-6">
              {step === 'dob' && (
                <>
                  <StepHeading heading={t('auth.register.dob.heading')} description={t('auth.register.dob.description')} />
                  <DateOfBirthField label={t('auth.register.dob.label')} />
                </>
              )}
              {step === 'details' && (
                <>
                  <StepHeading heading={t('auth.register.details.heading')} description={t('auth.register.details.description')} />
                  <PersonDetailsFields />
                </>
              )}
              {step === 'email' && (
                <>
                  <StepHeading heading={t('auth.register.email.heading')} description={t('auth.register.email.description')} />
                  <EmailField label={t('auth.register.email.label')} />
                </>
              )}
              {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
            </div>
            <div className="mt-8 flex flex-col gap-6">
              <Button type="submit" fullWidth loading={form.formState.isSubmitting}>
                {step === 'email' ? t('auth.register.email.sendCode') : t('common.continue')}
              </Button>
              {step !== 'details' && haveAccount}
            </div>
          </form>
        )}
      </FormProvider>
    </AuthScreen>
  )
}
