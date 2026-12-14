import { setupServer } from 'msw/node'

/** MSW server for tests only (each test registers the backend responses it needs). Never used by the app itself. */
export const server = setupServer()
