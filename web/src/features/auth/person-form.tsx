import { useEffect } from 'react'
import { useFormContext, type FieldErrors } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { useCountries, useDisabilityTypes } from '../../api/queries'
import type { CountryDto, Gender, Language, PersonDetails } from '../../api/types'
import { PhoneField } from '../../components/forms/PhoneField'
import { useFieldError } from '../../components/forms/useFieldError'
import { Checkbox, RadioCard, TextField } from '../../components/ui'
import { checkMobile, v } from '../../lib/forms'
import { useLookupName } from '../../lib/i18n-helpers'

/**
 * The person form shared by self-registration (RequestRegistrationCommand) and Add Dependent (RequestAddDependentCommand):
 * both commands take the same fields. Only format checks here; the backend owns age limits, duplicates and the rest.
 */
export const personSchema = (countries: CountryDto[] | undefined) =>
  z
    .object({
      dateOfBirth: z.string().min(1, 'validation.required'),
      firstName: v.name(),
      lastName: v.name(),
      email: v.email(),
      mobileCountryId: z.number({ error: 'validation.required' }).int().positive('validation.required'),
      mobileNationalNumber: v.digits(),
      gender: z.enum(['Male', 'Female']).or(z.literal('')),
      disabilityTypeIds: z.array(z.string()),
      newsletterOptIn: z.boolean(),
      acceptedTerms: z.boolean().refine((x) => x, 'validation.terms'),
    })
    .superRefine((value, ctx) => checkMobile(countries, value.mobileCountryId, value.mobileNationalNumber, ctx))

export type PersonFormValues = z.infer<ReturnType<typeof personSchema>>

export const emptyPerson: PersonFormValues = {
  dateOfBirth: '',
  firstName: '',
  lastName: '',
  email: '',
  mobileCountryId: 0,
  mobileNationalNumber: '',
  gender: '',
  disabilityTypeIds: [],
  newsletterOptIn: false,
  acceptedTerms: false,
}

export function toPersonDetails(values: PersonFormValues, language: Language): PersonDetails {
  return {
    firstName: values.firstName.trim(),
    lastName: values.lastName.trim(),
    email: values.email.trim(),
    mobileCountryId: values.mobileCountryId,
    mobileNationalNumber: values.mobileNationalNumber.trim(),
    dateOfBirth: values.dateOfBirth,
    gender: values.gender === '' ? null : (values.gender as Gender),
    newsletterOptIn: values.newsletterOptIn,
    disabilityTypeIds: values.disabilityTypeIds.length ? values.disabilityTypeIds.map(Number) : null,
    language,
    acceptedTerms: values.acceptedTerms,
  }
}

/** Which wizard step owns a field, for sending a backend error back to the right screen. */
export const personStepOf: Record<keyof PersonFormValues, 'dob' | 'details' | 'email'> = {
  dateOfBirth: 'dob',
  firstName: 'details',
  lastName: 'details',
  mobileCountryId: 'details',
  mobileNationalNumber: 'details',
  gender: 'details',
  disabilityTypeIds: 'details',
  newsletterOptIn: 'details',
  acceptedTerms: 'details',
  email: 'email',
}

/** Backend error codes that belong to one field (RequestRegistration / RequestAddDependent). */
export const personErrorFields: Partial<Record<string, keyof PersonFormValues>> = {
  'registration.email_taken': 'email',
  'registration.mobile_taken': 'mobileNationalNumber',
  'registration.mobile_length_invalid': 'mobileNationalNumber',
  'registration.unknown_country': 'mobileCountryId',
  'registration.under_minimum_age': 'dateOfBirth',
  'dependent.age_invalid': 'dateOfBirth',
  'registration.unknown_disability_type': 'disabilityTypeIds',
}

export function DateOfBirthField({ label }: { label: string }) {
  const { register, formState } = useFormContext<PersonFormValues>()
  const fieldError = useFieldError()
  const today = new Date().toISOString().slice(0, 10)
  return (
    <TextField
      label={label}
      type="date"
      required
      max={today}
      autoComplete="bday"
      error={fieldError(formState.errors.dateOfBirth)}
      {...register('dateOfBirth')}
    />
  )
}

export function EmailField({ label, hint }: { label: string; hint?: string }) {
  const { register, formState } = useFormContext<PersonFormValues>()
  const fieldError = useFieldError()
  return (
    <TextField
      label={label}
      type="email"
      inputMode="email"
      autoComplete="email"
      dir="ltr"
      required
      hint={hint}
      error={fieldError(formState.errors.email)}
      {...register('email')}
    />
  )
}

/** Names, mobile, gender, accessibility needs, newsletter and terms (Figma "User data" screen). */
export function PersonDetailsFields({ showTerms = true }: { showTerms?: boolean }) {
  const { t } = useTranslation()
  const { register, formState, watch, setValue, getValues } = useFormContext<PersonFormValues>()
  const fieldError = useFieldError()
  const lookupName = useLookupName()
  const countries = useCountries()
  const needs = useDisabilityTypes()
  const errors: FieldErrors<PersonFormValues> = formState.errors

  // Preselect the backend's default country once the list arrives.
  useEffect(() => {
    if (countries.data && !getValues('mobileCountryId')) {
      const preferred = countries.data.find((c) => c.isDefault) ?? countries.data[0]
      if (preferred) setValue('mobileCountryId', preferred.id)
    }
  }, [countries.data, getValues, setValue])

  return (
    <div className="flex flex-col gap-5">
      <div className="grid gap-5 sm:grid-cols-2">
        <TextField label={t('auth.register.details.firstName')} required autoComplete="given-name" error={fieldError(errors.firstName)} {...register('firstName')} />
        <TextField label={t('auth.register.details.lastName')} required autoComplete="family-name" error={fieldError(errors.lastName)} {...register('lastName')} />
      </div>
      <PhoneField
        countries={countries.data}
        required
        selectedCountryId={watch('mobileCountryId')}
        countryField={register('mobileCountryId', { valueAsNumber: true })}
        numberField={register('mobileNationalNumber')}
        countryError={errors.mobileCountryId}
        numberError={errors.mobileNationalNumber}
      />
      <fieldset>
        <legend className="mb-2 text-sm text-text-secondary">
          {t('auth.register.details.gender')} <span className="text-xs">({t('common.optional')})</span>
        </legend>
        <div className="grid grid-cols-2 gap-3">
          <RadioCard label={t('auth.register.details.male')} icon="♂" value="Male" {...register('gender')} />
          <RadioCard label={t('auth.register.details.female')} icon="♀" value="Female" {...register('gender')} />
        </div>
      </fieldset>
      {!!needs.data?.length && (
        <fieldset>
          <legend className="text-sm text-text-secondary">
            {t('auth.register.details.needs')} <span className="text-xs">({t('common.optional')})</span>
          </legend>
          <p className="mb-3 text-xs text-text-secondary">{t('auth.register.details.needsHint')}</p>
          <div className="grid gap-3 sm:grid-cols-2">
            {needs.data.map((n) => (
              <Checkbox key={n.id} label={lookupName(n)} value={String(n.id)} {...register('disabilityTypeIds')} />
            ))}
          </div>
          {errors.disabilityTypeIds && (
            <p role="alert" className="mt-2 text-xs text-error">
              {fieldError(errors.disabilityTypeIds as never)}
            </p>
          )}
        </fieldset>
      )}
      <Checkbox label={t('auth.register.details.newsletter')} {...register('newsletterOptIn')} />
      {showTerms && (
        <Checkbox
          error={fieldError(errors.acceptedTerms)}
          label={
            <>
              {t('auth.register.details.termsBefore')}{' '}
              <a href="/pages/terms" target="_blank" className="font-bold text-navy underline">
                {t('auth.register.details.terms')}
              </a>{' '}
              {t('auth.register.details.and')}{' '}
              <a href="/pages/privacy" target="_blank" className="font-bold text-navy underline">
                {t('auth.register.details.privacy')}
              </a>
            </>
          }
          {...register('acceptedTerms')}
        />
      )}
    </div>
  )
}
