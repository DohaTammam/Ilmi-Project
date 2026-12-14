import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { CheckCircle2 } from 'lucide-react'
import { useEffect, useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { supportApi } from '../../api/endpoints'
import { queryKeys, useCountries, useProfile } from '../../api/queries'
import type { CountryDto, TicketSubmittedDto } from '../../api/types'
import { PhoneField } from '../../components/forms/PhoneField'
import { useFieldError } from '../../components/forms/useFieldError'
import { Alert, Button, Page, PageHeader, SelectField, TextAreaField, TextField } from '../../components/ui'
import { applyApiError, checkMobile, v } from '../../lib/forms'
import { useErrorMessage, useLookupName } from '../../lib/i18n-helpers'

const MAX_DESCRIPTION = 2500

const schema = (countries: CountryDto[] | undefined) =>
  z
    .object({
      ticketTypeId: z.number({ error: 'validation.required' }).int().positive('validation.required'),
      firstName: v.name(),
      lastName: v.name(),
      email: v.email(),
      mobileCountryId: z.number({ error: 'validation.required' }).int().positive('validation.required'),
      mobileNationalNumber: v.digits(),
      description: z.string().trim().min(1, 'validation.required').max(MAX_DESCRIPTION, `validation.maxLength?max=${MAX_DESCRIPTION}`),
    })
    .superRefine((x, ctx) => checkMobile(countries, x.mobileCountryId, x.mobileNationalNumber, ctx))
type Values = z.infer<ReturnType<typeof schema>>

/** Contact Us (UC019): POST /api/support/tickets. Open to guests; a signed-in user's details are prefilled. */
export default function ContactPage() {
  const { t } = useTranslation()
  const fieldError = useFieldError()
  const errorMessage = useErrorMessage()
  const lookupName = useLookupName()
  const countries = useCountries()
  const profile = useProfile()
  const types = useQuery({ queryKey: queryKeys.ticketTypes, queryFn: supportApi.ticketTypes })
  const [formError, setFormError] = useState<unknown>(null)
  const [submitted, setSubmitted] = useState<TicketSubmittedDto | null>(null)
  const resolver = useMemo(() => zodResolver(schema(countries.data)), [countries.data])
  const { register, handleSubmit, setError, setValue, getValues, watch, reset, formState } = useForm<Values>({
    resolver,
    defaultValues: { ticketTypeId: 0, firstName: '', lastName: '', email: '', mobileCountryId: 0, mobileNationalNumber: '', description: '' },
  })

  useEffect(() => {
    if (countries.data && !getValues('mobileCountryId')) {
      const preferred = countries.data.find((c) => c.isDefault) ?? countries.data[0]
      if (preferred) setValue('mobileCountryId', preferred.id)
    }
  }, [countries.data, getValues, setValue])

  useEffect(() => {
    const p = profile.data
    if (!p) return
    if (!getValues('firstName')) setValue('firstName', p.firstName)
    if (!getValues('lastName')) setValue('lastName', p.lastName)
    if (!getValues('email')) setValue('email', p.email)
  }, [profile.data, getValues, setValue])

  const onSubmit = async (values: Values) => {
    setFormError(null)
    try {
      setSubmitted(
        await supportApi.submitTicket({ ...values, firstName: values.firstName.trim(), lastName: values.lastName.trim(), email: values.email.trim() }),
      )
    } catch (e) {
      setFormError(
        applyApiError(e, setError, {
          'support.unknown_ticket_type': 'ticketTypeId',
          'support.unknown_country': 'mobileCountryId',
          'support.mobile_length_invalid': 'mobileNationalNumber',
        }),
      )
    }
  }

  const description = watch('description') ?? ''

  return (
    <Page width="narrow">
      <PageHeader title={t('support.title')} back />
      {submitted ? (
        <div className="flex flex-col items-center gap-4 rounded-m bg-surface-muted px-6 py-12 text-center" role="status">
          <CheckCircle2 size={48} className="text-success" aria-hidden="true" />
          <h2 className="font-brand text-2xl font-extrabold">{t('support.successTitle')}</h2>
          <p className="text-text-secondary">{t('support.successText', { number: submitted.ticketNumber })}</p>
          <Button
            variant="outline"
            onClick={() => {
              setSubmitted(null)
              reset({ ...getValues(), ticketTypeId: 0, description: '' })
            }}
          >
            {t('support.newRequest')}
          </Button>
        </div>
      ) : (
        <form onSubmit={handleSubmit(onSubmit)} noValidate className="flex flex-col gap-5">
          <p className="text-sm text-text-secondary">{t('support.description')}</p>
          <SelectField label={t('support.type')} required error={fieldError(formState.errors.ticketTypeId)} {...register('ticketTypeId', { valueAsNumber: true })}>
            <option value={0}>{t('support.choose')}</option>
            {types.data?.map((type) => (
              <option key={type.id} value={type.id}>
                {lookupName(type)}
              </option>
            ))}
          </SelectField>
          <div className="grid gap-5 sm:grid-cols-2">
            <TextField label={t('support.firstName')} required autoComplete="given-name" error={fieldError(formState.errors.firstName)} {...register('firstName')} />
            <TextField label={t('support.lastName')} required autoComplete="family-name" error={fieldError(formState.errors.lastName)} {...register('lastName')} />
          </div>
          <TextField label={t('support.email')} type="email" dir="ltr" required autoComplete="email" error={fieldError(formState.errors.email)} {...register('email')} />
          <PhoneField
            countries={countries.data}
            required
            selectedCountryId={watch('mobileCountryId')}
            countryField={register('mobileCountryId', { valueAsNumber: true })}
            numberField={register('mobileNationalNumber')}
            countryError={formState.errors.mobileCountryId}
            numberError={formState.errors.mobileNationalNumber}
          />
          <TextAreaField
            label={t('support.message')}
            required
            maxLength={MAX_DESCRIPTION}
            counter={`${description.length}/${MAX_DESCRIPTION}`}
            error={fieldError(formState.errors.description)}
            {...register('description')}
          />
          {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
          {types.isError && <Alert tone="error">{errorMessage(types.error)}</Alert>}
          <Button type="submit" loading={formState.isSubmitting} className="md:self-start">
            {t('support.submit')}
          </Button>
        </form>
      )}
    </Page>
  )
}
