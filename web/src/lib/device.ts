/** A stable per-browser id, used where the backend expects a device id (onboarding completion). */
const DEVICE_KEY = 'ilmi.deviceId'
const ONBOARDED_KEY = 'ilmi.onboarded'

export function getDeviceId(): string {
  try {
    let id = localStorage.getItem(DEVICE_KEY)
    if (!id) {
      id = `web-${crypto.randomUUID()}`
      localStorage.setItem(DEVICE_KEY, id)
    }
    return id
  } catch {
    return `web-${crypto.randomUUID()}`
  }
}

export function isOnboardedLocally(): boolean {
  try {
    return localStorage.getItem(ONBOARDED_KEY) === 'true'
  } catch {
    return true
  }
}

export function markOnboardedLocally() {
  try {
    localStorage.setItem(ONBOARDED_KEY, 'true')
  } catch {
    /* ignore */
  }
}
