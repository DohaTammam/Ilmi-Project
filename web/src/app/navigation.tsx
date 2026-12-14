import { Compass, Home, Map, Newspaper, QrCode, Ticket } from 'lucide-react'
import type { ReactNode } from 'react'

export interface NavItem {
  to: string
  labelKey: string
  icon: ReactNode
  comingSoon?: boolean
  /** Only in the desktop top bar. */
  desktopOnly?: boolean
  /** Only in the mobile bottom bar. */
  mobileOnly?: boolean
}

export const comingSoonPath = (feature: string) => `/coming-soon/${feature}`

/** Main navigation. The Figma bottom bar is Home, Explore, (QR), Map, Tickets; Map/Tickets/QR have no backend yet. */
export const mainNav: NavItem[] = [
  { to: '/', labelKey: 'nav.home', icon: <Home size={22} /> },
  { to: '/explore', labelKey: 'nav.explore', icon: <Compass size={22} /> },
  { to: '/updates', labelKey: 'nav.updates', icon: <Newspaper size={22} />, desktopOnly: true },
  { to: comingSoonPath('digital-pass'), labelKey: 'nav.myPass', icon: <QrCode size={26} />, comingSoon: true, mobileOnly: true },
  { to: comingSoonPath('map'), labelKey: 'nav.map', icon: <Map size={22} />, comingSoon: true },
  { to: comingSoonPath('tickets'), labelKey: 'nav.tickets', icon: <Ticket size={22} />, comingSoon: true },
]
