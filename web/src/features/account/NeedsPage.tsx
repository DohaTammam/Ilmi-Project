import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { meApi } from '../../api/endpoints'
import { queryKeys, useDisabilityTypes } from '../../api/queries'
import { Alert, Button, Checkbox, Page, PageHeader, QueryState, useToast } from '../../components/ui'
import { useErrorMessage, useLookupName } from '../../lib/i18n-helpers'

/** Declared special needs: options from GET /api/lookups/disability-types, the user's from GET/PUT /api/me/accessibility-needs. */
export default function NeedsPage() {
  const { t } = useTranslation()
  const toast = useToast()
  const name = useLookupName()
  const errorMessage = useErrorMessage()
  const queryClient = useQueryClient()
  const types = useDisabilityTypes()
  const mine = useQuery({ queryKey: queryKeys.needs, queryFn: meApi.getAccessibilityNeeds })
  // The user's edits; until the first change the saved selection from the server is shown.
  const [edited, setEdited] = useState<Set<number> | null>(null)
  const selected = edited ?? new Set(mine.data?.map((n) => n.id) ?? [])

  const save = useMutation({
    mutationFn: () => meApi.replaceAccessibilityNeeds([...selected]),
    onSuccess: (saved) => {
      queryClient.setQueryData(queryKeys.needs, saved)
      setEdited(null)
      toast(t('common.saved'))
    },
  })

  const toggle = (id: number) => {
    const next = new Set(selected)
    if (next.has(id)) next.delete(id)
    else next.add(id)
    setEdited(next)
  }

  return (
    <Page width="narrow">
      <PageHeader title={t('needs.title')} back backTo="/account" />
      <p className="mb-6 text-sm text-text-secondary">{t('needs.description')}</p>
      <QueryState query={types}>
        {(options) => (
          <QueryState query={mine}>
            {() => (
              <form
                className="flex flex-col gap-4"
                onSubmit={(e) => {
                  e.preventDefault()
                  save.mutate()
                }}
              >
                <fieldset className="flex flex-col gap-3 rounded-s bg-surface-muted p-4">
                  <legend className="sr-only">{t('needs.title')}</legend>
                  {[...options]
                    .sort((a, b) => a.sortOrder - b.sortOrder)
                    .map((o) => (
                      <Checkbox key={o.id} label={name(o)} checked={selected.has(o.id)} onChange={() => toggle(o.id)} />
                    ))}
                </fieldset>
                {save.isError && <Alert tone="error">{errorMessage(save.error)}</Alert>}
                <Button type="submit" loading={save.isPending} className="self-start">
                  {t('common.save')}
                </Button>
              </form>
            )}
          </QueryState>
        )}
      </QueryState>
    </Page>
  )
}
