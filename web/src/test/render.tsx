import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider, type RouteObject } from 'react-router-dom'
import { AppProviders, createQueryClient } from '../app/providers'

/** Renders routes inside the real providers with a memory router. */
export function renderRoutes(routes: RouteObject[], initialEntries: (string | { pathname: string; state?: unknown })[] = ['/']) {
  const router = createMemoryRouter(routes, { initialEntries })
  const queryClient = createQueryClient()
  queryClient.setDefaultOptions({ queries: { retry: false } })
  const utils = render(
    <AppProviders queryClient={queryClient}>
      <RouterProvider router={router} />
    </AppProviders>,
  )
  return { ...utils, router }
}

export const problem = (status: number, code: string, detail = code) => ({ status, title: code, detail, code })
