import { useTranslation } from 'react-i18next'
import logoUrl from '../../assets/logo.svg'
import { cn } from '../../lib/cn'

/**
 * The ilmi logo (src/assets/logo.svg, exported from Figma). The SVG is 169x169 and the rounded tile inside it is 121x121,
 * surrounded by a 24px soft glow. `size` is the size of the visible tile; the glow overflows around it (negative margin) so
 * the logo lines up with neighbouring content like a plain square.
 */
const TILE = 121
const CANVAS = 169
const tileSize = { sm: 40, md: 56, lg: 112 } as const

export function Logo({ size = 'md', className }: { size?: keyof typeof tileSize; className?: string }) {
  const { t } = useTranslation()
  const tile = tileSize[size]
  const image = Math.round((tile * CANVAS) / TILE)
  const bleed = (image - tile) / 2
  return (
    <span className={cn('relative inline-block shrink-0', className)} style={{ width: tile, height: tile }}>
      <img
        src={logoUrl}
        alt={t('common.appName')}
        width={image}
        height={image}
        draggable={false}
        className="pointer-events-none absolute max-w-none select-none"
        style={{ top: -bleed, left: -bleed, width: image, height: image }}
      />
    </span>
  )
}
