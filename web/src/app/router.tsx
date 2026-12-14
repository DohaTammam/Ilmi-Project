import { lazy, Suspense } from 'react'
import { createBrowserRouter, Navigate } from 'react-router-dom'
import { PageLoader } from '../components/ui'
import { GuestOnly, RequireAuth } from './guards'
import { AppShell } from './layouts/AppShell'
import { AuthLayout } from './layouts/AuthLayout'

// Every page is its own chunk.
const HomePage = lazy(() => import('../features/content/HomePage'))
const ExplorePage = lazy(() => import('../features/content/ExplorePage'))
const GalleriesPage = lazy(() => import('../features/content/GalleriesPage'))
const ExhibitionPage = lazy(() => import('../features/content/ExhibitionPage'))
const EventsPage = lazy(() => import('../features/content/EventsPage'))
const UpdatesPage = lazy(() => import('../features/content/UpdatesPage'))
const UpdateDetailPage = lazy(() => import('../features/content/UpdateDetailPage'))
const StaticPage = lazy(() => import('../features/content/StaticPage'))
const OnboardingPage = lazy(() => import('../features/onboarding/OnboardingPage'))
const LoginPage = lazy(() => import('../features/auth/LoginPage'))
const LoginOtpPage = lazy(() => import('../features/auth/LoginOtpPage'))
const RegisterPage = lazy(() => import('../features/auth/RegisterPage'))
const ForgotPasswordPage = lazy(() => import('../features/auth/ForgotPasswordPage'))
const ResetPasswordPage = lazy(() => import('../features/auth/ResetPasswordPage'))
const AccountPage = lazy(() => import('../features/account/AccountPage'))
const ProfilePage = lazy(() => import('../features/account/ProfilePage'))
const SettingsPage = lazy(() => import('../features/account/SettingsPage'))
const AccessibilityPage = lazy(() => import('../features/account/AccessibilityPage'))
const NeedsPage = lazy(() => import('../features/account/NeedsPage'))
const ChangePasswordPage = lazy(() => import('../features/account/ChangePasswordPage'))
const FamilyPage = lazy(() => import('../features/family/FamilyPage'))
const AddDependentPage = lazy(() => import('../features/family/AddDependentPage'))
const NotificationsPage = lazy(() => import('../features/notifications/NotificationsPage'))
const ContactPage = lazy(() => import('../features/support/ContactPage'))
const ComingSoonPage = lazy(() => import('../features/misc/ComingSoonPage'))
const NotFoundPage = lazy(() => import('../features/misc/NotFoundPage'))

export const router = createBrowserRouter([
  {
    path: '/onboarding',
    element: (
      <Suspense fallback={<PageLoader />}>
        <OnboardingPage />
      </Suspense>
    ),
  },
  {
    element: <GuestOnly />,
    children: [
      {
        element: <AuthLayout />,
        children: [
          { path: '/login', element: <LoginPage /> },
          { path: '/login/verify', element: <LoginOtpPage /> },
          { path: '/register', element: <RegisterPage /> },
          { path: '/forgot-password', element: <ForgotPasswordPage /> },
          { path: '/reset-password', element: <ResetPasswordPage /> },
        ],
      },
    ],
  },
  {
    element: <AppShell />,
    children: [
      { path: '/', element: <HomePage /> },
      { path: '/explore', element: <ExplorePage /> },
      { path: '/explore/galleries', element: <GalleriesPage /> },
      { path: '/explore/events', element: <EventsPage /> },
      { path: '/explore/exhibitions/:id', element: <ExhibitionPage /> },
      { path: '/updates', element: <UpdatesPage /> },
      { path: '/updates/:id', element: <UpdateDetailPage /> },
      { path: '/pages/:pageKey', element: <StaticPage /> },
      { path: '/contact', element: <ContactPage /> },
      { path: '/account', element: <AccountPage /> },
      { path: '/account/accessibility', element: <AccessibilityPage /> },
      { path: '/coming-soon/:feature', element: <ComingSoonPage /> },
      {
        element: <RequireAuth />,
        children: [
          { path: '/account/profile', element: <ProfilePage /> },
          { path: '/account/settings', element: <SettingsPage /> },
          { path: '/account/needs', element: <NeedsPage /> },
          { path: '/account/password', element: <ChangePasswordPage /> },
          { path: '/account/family', element: <FamilyPage /> },
          { path: '/account/family/add', element: <AddDependentPage /> },
          { path: '/notifications', element: <NotificationsPage /> },
        ],
      },
      { path: '/home', element: <Navigate to="/" replace /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
