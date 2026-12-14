import { ImageOff } from 'lucide-react'
import { useState } from 'react'
import { cn } from '../../lib/cn'

/** A CMS image with a branded placeholder when the URL is missing or fails to load. */
export function CoverImage({ src, alt, className }: { src: string | null | undefined; alt: string; className?: string }) {
  const [failed, setFailed] = useState(false)
  if (!src || failed)
    return (
      <div
        aria-hidden="true"
        className={cn('flex items-center justify-center bg-gradient-to-br from-navy to-lavender text-white/60', className)}
      >
        <ImageOff size={28} />
      </div>
    )
  return <img src={src} alt={alt} loading="lazy" onError={() => setFailed(true)} className={cn('object-cover', className)} />
}
