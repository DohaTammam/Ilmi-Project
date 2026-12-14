import { CalendarHeart, Compass, HeartHandshake } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { cmsApi } from '../../api/endpoints'
import { LanguageToggle } from '../../app/layouts/AppShell'
import { Button, Logo, ProgressSteps } from '../../components/ui'
import { getDeviceId, markOnboardedLocally } from '../../lib/device'
import { cn } from '../../lib/cn'

const icons = [Compass, CalendarHeart, HeartHandshake]
const accents = ['bg-lavender', 'bg-sky', 'bg-lime']

/**
 * First-visit onboarding (G12), adapted for the web: shown once per browser. Completion is recorded with
 * POST /api/onboarding (device id generated per browser, no platform) and remembered locally so a failed call never blocks.
 */
export default function OnboardingPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const steps = t('onboarding.steps', { returnObjects: true }) as { title: string; text: string }[]
  const [index, setIndex] = useState(0)
  const last = index === steps.length - 1

  const finish = (to: string) => {
    markOnboardedLocally()
    void cmsApi.completeOnboarding(getDeviceId()).catch(() => undefined)
    navigate(to, { replace: true })
  }

  const Icon = icons[index]
  return (
    <div className="flex min-h-dvh flex-col bg-navy text-white">
      <div className="mx-auto flex w-full max-w-xl flex-1 flex-col px-6 py-6">
        <div className="flex items-center justify-between">
          <Logo size="sm" className="bg-white text-navy" />
          <div className="flex items-center gap-2">
            <LanguageToggle className="hover:bg-white/10" />
            {!last && (
              <button type="button" onClick={() => finish('/')} className="h-10 rounded-full px-3 text-sm font-bold hover:bg-white/10">
                {t('onboarding.skip')}
              </button>
            )}
          </div>
        </div>
        <div className="flex flex-1 flex-col items-center justify-center gap-8 py-10 text-center" aria-live="polite">
          <div className="relative">
            <span aria-hidden="true" className={cn('absolute -start-6 -top-6 size-16 rotate-12 rounded-m opacity-80', accents[(index + 1) % 3])} />
            <span aria-hidden="true" className={cn('relative flex size-48 items-center justify-center rounded-full md:size-56', accents[index])}>
              <Icon size={88} className="text-navy" />
            </span>
          </div>
          <div>
            <h1 className="font-brand text-3xl font-extrabold md:text-4xl">{steps[index].title}</h1>
            <p className="mx-auto mt-3 max-w-sm text-white/85 md:text-lg">{steps[index].text}</p>
          </div>
        </div>
        <div className="flex flex-col gap-4">
          <ProgressSteps current={index + 1} total={steps.length} label={`${index + 1} / ${steps.length}`} />
          {last ? (
            <>
              <Button fullWidth onClick={() => finish('/login')}>
                {t('onboarding.login')}
              </Button>
              <Button fullWidth variant="outline" className="border-white/40 bg-transparent text-white hover:bg-white/10" onClick={() => finish('/')}>
                {t('onboarding.continueAsGuest')}
              </Button>
            </>
          ) : (
            <Button fullWidth onClick={() => setIndex((i) => i + 1)}>
              {t('onboarding.next')}
            </Button>
          )}
        </div>
      </div>
    </div>
  )
}
