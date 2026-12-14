import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { meApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import type { Language, UserSettingsDto } from '../../api/types'
import { Card, Page, PageHeader, QueryState, SectionTitle, Segmented, Switch, useToast } from '../../components/ui'
import { useErrorMessage } from '../../lib/i18n-helpers'

/** Settings: language and communication preferences (GET/PUT /api/me/settings). Changing the language also switches the UI. */
export default function SettingsPage() {
  const { t, i18n } = useTranslation()
  const toast = useToast()
  const errorMessage = useErrorMessage()
  const queryClient = useQueryClient()
  const settings = useQuery({ queryKey: queryKeys.settings, queryFn: meApi.getSettings })

  const mutation = useMutation({
    mutationFn: meApi.updateSettings,
    onMutate: async (next) => {
      await queryClient.cancelQueries({ queryKey: queryKeys.settings })
      const previous = queryClient.getQueryData<UserSettingsDto>(queryKeys.settings)
      queryClient.setQueryData(queryKeys.settings, next)
      return { previous }
    },
    onSuccess: (saved) => {
      queryClient.setQueryData(queryKeys.settings, saved)
      if (saved.language !== i18n.language) void i18n.changeLanguage(saved.language)
      toast(t('common.saved'))
    },
    onError: (e, _next, ctx) => {
      if (ctx?.previous) queryClient.setQueryData(queryKeys.settings, ctx.previous)
      toast(errorMessage(e), 'error')
    },
  })

  return (
    <Page width="narrow">
      <PageHeader title={t('settings.title')} back backTo="/account" />
      <QueryState query={settings}>
        {(s) => (
          <div className="flex flex-col gap-8">
            <section>
              <SectionTitle>{t('settings.language')}</SectionTitle>
              <Segmented<Language>
                label={t('settings.language')}
                value={s.language}
                onChange={(language) => mutation.mutate({ ...s, language })}
                options={[
                  { value: 'en', label: t('settings.english') },
                  { value: 'ar', label: t('settings.arabic') },
                ]}
              />
            </section>
            <section>
              <SectionTitle>{t('settings.communication')}</SectionTitle>
              <Card className="px-4">
                <Switch
                  label={t('settings.newsletter')}
                  checked={s.newsletterOptIn}
                  disabled={mutation.isPending}
                  onChange={(newsletterOptIn) => mutation.mutate({ ...s, newsletterOptIn })}
                />
                <Switch
                  label={t('settings.marketing')}
                  checked={s.marketingEmailsOptIn}
                  disabled={mutation.isPending}
                  onChange={(marketingEmailsOptIn) => mutation.mutate({ ...s, marketingEmailsOptIn })}
                />
              </Card>
            </section>
          </div>
        )}
      </QueryState>
    </Page>
  )
}
