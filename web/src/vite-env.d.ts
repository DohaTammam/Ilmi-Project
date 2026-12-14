/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Backend origin for non-proxied deployments (empty in development: Vite proxies /api). */
  readonly VITE_API_BASE_URL?: string
  /** Dev proxy target (vite.config.ts). Defaults to http://localhost:5080. */
  readonly VITE_API_PROXY_TARGET?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
