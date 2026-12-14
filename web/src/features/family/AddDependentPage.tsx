import { zodResolver } from '@hookform/resolvers/zod'
import { useQueryClient } from '@tanstack/react-query'
import { UserCheck } from 'lucide-react'
import { useMemo, useState } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { familyApi } from '../../api/endpoints'
import { queryKeys, useCountries } from '../../api/queries'
import type { DependentAddedDto } from '../../api/types'
import { OtpStep } from '../../components/forms/OtpStep'
import { Alert, Button, ButtonLink, Page, PageHeader, StepHeading } from '../../components/ui'
import { currentLanguage } from '../../i18n'
import { applyApiError } from '../../lib/forms'
import { useErrorMessage } from '../../lib/i18n-helpers'
import { DateOfBirthField, EmailField, PersonDetailsFields, emptyPerson, personErrorFields, personSchema, toPersonDetails, type PersonFormValues } from '../auth/person-form'

/**
 * Add Dependent (UC013): the child's details (same fields as registration) -> POST /api/family/dependents emails a code to the
 * child's address -> POST /api/family/dependents/verify creates the account, links it and emails its password. The backend
 * decides who may add a child (403) and the allowed ages.
 */
export default function AddDependentPage() {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const errorMessage = useErrorMessage()
  const countries = useCountries()
  const [step, setStep] = useState<'details' | 'otp' | 'done'>('details')
  const [formError, setFormError] = useState<unknown>(null)
  const [result, setResult] = useState<DependentAddedDto | null>(null)
  const [issuedAt, setIssuedAt] = useState(0)
  const schema = useMemo(() => personSchema(countries.data), [countries.data])
  const form = useForm<PersonFormValues>({ resolver: zodResolver(schema), defaultValues: emptyPerson, mode: 'onTouched' })
  const email = form.watch('email').trim()

  const submit = async (values: PersonFormValues) => {
    setFormError(null)
    try {
      await familyApi.requestAddDependent(toPersonDetails(values, currentLanguage()))
      setIssuedAt(Date.now())
      setStep('otp')
    } catch (e) {
      setFormError(applyApiError(e, form.setError, personErrorFields))
    }
  }

  return (
    <Page width="narrow">
      <PageHeader title={t('family.add.title')} back={step === 'details'} backTo="/account/family" />
      {step === 'details' && (
        <FormProvider {...form}>
          <form noValidate onSubmit={form.handleSubmit(submit)} className="flex flex-col gap-6">
            <StepHeading heading={t('family.add.detailsHeading')} description={t('family.add.detailsDescription')} />
            <DateOfBirthField label={t('auth.register.dob.label')} />
            <PersonDetailsFields />
            <EmailField label={t('family.add.email')} hint={t('family.add.emailHint')} />
            {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
            <Button type="submit" fullWidth loading={form.formState.isSubmitting}>
              {t('family.add.sendCode')}
            </Button>
          </form>
        </FormProvider>
      )}
      {step === 'otp' && (
        <OtpStep
          email={email}
          issuedAt={issuedAt}
          onSubmit={async (code) => {
            const added = await familyApi.verifyAddDependent(email, code)
            queryClient.setQueryData(queryKeys.family, added.family)
            setResult(added)
            setStep('done')
          }}
          // No resend endpoint exists for this code purpose: sending the details again issues a new code.
          onResend={async () => {
            const sent = await familyApi.requestAddDependent(toPersonDetails(form.getValues(), currentLanguage()))
            return { resendsRemaining: sent.resendsRemaining }
          }}
          footer={
            <Button variant="ghost" onClick={() => setStep('details')}>
              {t('common.back')}
            </Button>
          }
        />
      )}
      {step === 'done' && result && (
        <div className="flex flex-col items-center gap-5 py-8 text-center">
          <span aria-hidden="true" className="flex size-24 items-center justify-center rounded-full bg-success-50 text-success">
            <UserCheck size={44} />
          </span>
          <h2 className="font-brand text-2xl font-extrabold">{t('family.add.doneHeading')}</h2>
          <p className="max-w-sm text-text-secondary">
            {result.passwordEmailed ? t('family.add.passwordEmailed', { email }) : t('family.add.passwordNotEmailed')}
          </p>
          <ButtonLink to="/account/family">{t('family.add.backToFamily')}</ButtonLink>
        </div>
      )}
    </Page>
  )
}
