import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Pencil } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { meApi } from '../../api/endpoints'
import { queryKeys, useProfile } from '../../api/queries'
import type { Gender, UserProfileDto } from '../../api/types'
import { useFieldError } from '../../components/forms/useFieldError'
import { Alert, Button, Card, Dialog, IconButton, ListRow, Page, PageHeader, QueryState, RadioCard, SectionTitle, TextField, useToast } from '../../components/ui'
import { applyApiError, v } from '../../lib/forms'
import { useErrorMessage, useFormatters, useLookupName } from '../../lib/i18n-helpers'

/**
 * My Profile: GET /api/me. Only first name, last name and gender are editable (PUT /api/me, avatar kept as is). Email,
 * mobile and date of birth have no change API yet, so they are shown read-only.
 */
export default function ProfilePage() {
  const { t } = useTranslation()
  const profile = useProfile()
  const fmt = useFormatters()
  const ruleName = useLookupName()
  const [editing, setEditing] = useState(false)
  const notSet = t('common.notSet')
  const genderLabel = (g: string | null) => (g === 'Male' ? t('auth.register.details.male') : g === 'Female' ? t('auth.register.details.female') : notSet)
  const edit = (
    <IconButton label={t('common.edit')} tone="plain" onClick={() => setEditing(true)}>
      <Pencil size={18} />
    </IconButton>
  )

  return (
    <Page>
      <PageHeader title={t('profile.title')} back backTo="/account" />
      <QueryState query={profile}>
        {(p) => (
          <div className="grid gap-8 md:grid-cols-2">
            <section>
              <SectionTitle>{t('profile.personal')}</SectionTitle>
              <Card>
                <ListRow label={t('profile.firstName')} value={p.firstName} trailing={edit} />
                <ListRow label={t('profile.lastName')} value={p.lastName} trailing={edit} />
                <ListRow label={t('profile.gender')} value={genderLabel(p.gender)} trailing={edit} />
                <ListRow label={t('profile.dob')} value={p.dateOfBirth ? fmt.dateOnly(p.dateOfBirth) : notSet} />
              </Card>
            </section>
            <section>
              <SectionTitle>{t('profile.contact')}</SectionTitle>
              <Card>
                <ListRow label={t('profile.email')} value={<span dir="ltr">{p.email}</span>} />
                <ListRow label={t('profile.mobile')} value={p.mobileE164 ? <span dir="ltr">{p.mobileE164}</span> : notSet} />
              </Card>
              <p className="mt-2 px-1 text-xs text-text-secondary">{t('profile.readOnly')}</p>
              {!!p.rules.length && (
                <div className="mt-6">
                  <SectionTitle>{t('profile.rules')}</SectionTitle>
                  <Card>
                    {p.rules.map((r) => (
                      <ListRow key={r.id} label={ruleName(r)} />
                    ))}
                  </Card>
                </div>
              )}
            </section>
            {editing && <EditProfileDialog profile={p} onClose={() => setEditing(false)} />}
          </div>
        )}
      </QueryState>
    </Page>
  )
}

const schema = z.object({ firstName: v.name(), lastName: v.name(), gender: z.enum(['Male', 'Female']).or(z.literal('')) })
type Values = z.infer<typeof schema>

function EditProfileDialog({ profile, onClose }: { profile: UserProfileDto; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const queryClient = useQueryClient()
  const fieldError = useFieldError()
  const errorMessage = useErrorMessage()
  const [formError, setFormError] = useState<unknown>(null)
  const { register, handleSubmit, setError, formState } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { firstName: profile.firstName, lastName: profile.lastName, gender: profile.gender ?? '' },
  })
  const mutation = useMutation({
    mutationFn: (values: Values) =>
      meApi.updateProfile({
        firstName: values.firstName.trim(),
        lastName: values.lastName.trim(),
        gender: values.gender === '' ? null : (values.gender as Gender),
        avatarId: profile.avatarId,
      }),
    onSuccess: (updated) => {
      queryClient.setQueryData(queryKeys.profile, updated)
      toast(t('common.saved'))
      onClose()
    },
    onError: (e) => setFormError(applyApiError(e, setError, {})),
  })

  return (
    <Dialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={t('profile.editTitle')}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {t('common.cancel')}
          </Button>
          <Button type="submit" form="edit-profile" loading={mutation.isPending}>
            {t('common.save')}
          </Button>
        </>
      }
    >
      <form id="edit-profile" noValidate onSubmit={handleSubmit((v) => mutation.mutate(v))} className="flex flex-col gap-5 pt-2">
        <TextField label={t('profile.firstName')} required error={fieldError(formState.errors.firstName)} {...register('firstName')} />
        <TextField label={t('profile.lastName')} required error={fieldError(formState.errors.lastName)} {...register('lastName')} />
        <fieldset>
          <legend className="mb-2 text-sm text-text-secondary">{t('profile.gender')}</legend>
          <div className="grid grid-cols-2 gap-3">
            <RadioCard label={t('auth.register.details.male')} icon="♂" value="Male" {...register('gender')} />
            <RadioCard label={t('auth.register.details.female')} icon="♀" value="Female" {...register('gender')} />
          </div>
        </fieldset>
        {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
      </form>
    </Dialog>
  )
}
