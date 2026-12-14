import { useTranslation } from 'react-i18next'
import { Card, Page, PageHeader, SectionTitle, Segmented, Switch } from '../../components/ui'
import { setAccessibilityPrefs, useAccessibilityPrefs, type TextSize } from '../../lib/accessibility-prefs'

/**
 * Accessibility settings (Figma "Settings / Accessibility settings"): text size, contrast and motion. These modes are managed
 * by the Frontend only (no backend table), stored on this device and available to guests too.
 */
export default function AccessibilityPage() {
  const { t } = useTranslation()
  const prefs = useAccessibilityPrefs()
  return (
    <Page width="narrow">
      <PageHeader title={t('settings.accessibility.title')} back backTo="/account" />
      <p className="mb-6 text-sm text-text-secondary">{t('settings.accessibility.description')}</p>
      <div className="flex flex-col gap-8">
        <section>
          <SectionTitle>{t('settings.accessibility.textSize')}</SectionTitle>
          <Segmented<TextSize>
            label={t('settings.accessibility.textSize')}
            value={prefs.textSize}
            onChange={(textSize) => setAccessibilityPrefs({ textSize })}
            options={[
              { value: 'normal', label: t('settings.accessibility.normal') },
              { value: 'large', label: t('settings.accessibility.large') },
              { value: 'x-large', label: t('settings.accessibility.xlarge') },
            ]}
          />
        </section>
        <Card className="px-4">
          <Switch
            label={t('settings.accessibility.contrast')}
            description={t('settings.accessibility.contrastHint')}
            checked={prefs.highContrast}
            onChange={(highContrast) => setAccessibilityPrefs({ highContrast })}
          />
          <Switch
            label={t('settings.accessibility.motion')}
            description={t('settings.accessibility.motionHint')}
            checked={prefs.reduceMotion}
            onChange={(reduceMotion) => setAccessibilityPrefs({ reduceMotion })}
          />
        </Card>
      </div>
    </Page>
  )
}
