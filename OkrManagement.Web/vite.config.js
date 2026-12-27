import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig(({ mode }) => ({
  plugins: [react()],
  // A logged request error carries its headers and body, the session token
  // among them, so the published site writes nothing to the console.
  esbuild: mode === 'production' ? { drop: ['console'] } : undefined,
  test: {
    environment: 'jsdom',
    // Testing Library cleans the page up between tests through a global afterEach.
    globals: true,
  },
}))
