# ilmi web

Responsive React web application (mobile, tablet, desktop) for **ilmi Phase 1**, built against the ASP.NET Core backend in `../src`.
UI reference: the Figma file "UI ilmi app (EXT) Final" (screens are designed at 375px; tablet and desktop layouts are derived from them).

## Run

```bash
npm install
npm run dev        # http://localhost:5173, proxies /api to the backend on http://localhost:5080
```

Start the backend first (from the repository root):

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Host/Ilmi.Api --urls http://localhost:5080
```

The backend never applies migrations itself; the database must be up to date (`dotnet ef database update` per module).
Flows that send an email code (registration, login, password reset, add child) need SMTP configured on the backend
(`UsersIdentity:Email:Smtp:*`); without it the codes cannot be received.

| Script | What it does |
|---|---|
| `npm run dev` | dev server with the `/api` proxy |
| `npm run build` | type check + production build to `dist/` |
| `npm run typecheck` | TypeScript only |
| `npm test` | Vitest + Testing Library; the backend is mocked with MSW (tests only) |
| `npm run lint` | oxlint |

Configuration: see `.env.example`.

## Stack

Vite, React 19, TypeScript, React Router, TanStack Query, axios, react-hook-form + zod, i18next (Arabic RTL / English),
Tailwind CSS 4 (tokens from the Figma variables), Radix Dialog, lucide icons.

## Structure

```text
src/
  api/            client.ts (axios: bearer token, problem-details -> ApiError, session expiry), errors.ts,
                  types.ts (mirrors the backend DTOs), endpoints.ts (one function per backend endpoint), queries.ts (query keys, shared hooks)
  app/            providers, router (lazy pages), route guards, auth context, navigation, layouts (AppShell, AuthLayout)
  components/ui/  design-system components: Button, TextField/PasswordField/SelectField/TextAreaField, Checkbox, Switch,
                  RadioCard, Chip, Segmented, OtpInput, Dialog (bottom sheet on phones), Toast, Alert, EmptyState,
                  ErrorState, QueryState, PageHeader, ListRow, ProgressSteps…
  components/forms/ PhoneField, OtpStep, ResendCode, useFieldError
  features/       auth, onboarding, content (home, explore, galleries, events, updates, static pages), account,
                  family, notifications, support, misc (coming soon, not found)
  i18n/           en.ts, ar.ts (same typed shape), setup + <html lang dir>
  lib/            session store, form helpers, i18n helpers, accessibility modes, device id
  styles/         fonts.css (the ONLY place fonts are configured), index.css (tokens)
```

## How it talks to the backend

- **Auth**: `POST /api/auth/login` then `/login/verify-otp` returns an opaque session token, sent as `Authorization: Bearer`.
  It is kept in localStorage until it expires; a 401 *authentication* failure (no body) ends the session. Business 401s
  (for example `auth.invalid_credentials` on change password) do not.
- **Errors**: every failure is RFC 7807 with a stable `code`. Messages are translated by code (`i18n/*.ts > errors.codes`), then
  fall back to the server `detail`. Field-specific codes are attached to their form field (`lib/forms.ts > applyApiError`).
- **Validation**: the client checks formats only (required, email shape, digits, lengths, mobile length from the countries
  lookup). Business rules (ages, duplicates, password policy, OTP limits) are the backend's.
- **Registration** follows the backend contract: all details -> code -> the backend emails a generated password. There is no
  "create password" screen.

## Product decisions

- Designed features without a backend (Tickets, Map, Payments, Cart, Membership, Rewards, AI buddy, Friends, Activities,
  Learning resources, Digital pass…) are reachable from the navigation and show a **Coming soon** page. No mock APIs.
- Not on the web: Quick Login / Face ID / passcode (device keys, iOS/Android only), sign-up or login by phone (email only in
  the API), Google/Apple sign-in (needs provider client IDs; the API supports it).
- Accessibility modes (text size, contrast, motion) are frontend-only, stored per device.
- Font: Noto Sans Arabic stands in for the licensed "Loew Next Arabic"; swap it in `src/styles/fonts.css`.
- Logo: `src/assets/logo.svg` (from Figma), rendered by `components/ui/Logo.tsx` everywhere; `public/favicon.svg` is the same file.
