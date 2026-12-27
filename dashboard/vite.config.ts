import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import { sampleApi } from './sample/sampleApi.ts'

// https://vite.dev/config/
export default defineConfig(({ mode }) => ({
  // `npm run dev:sample` uses mode "sample": made-up reviews instead of the API.
  plugins: [react(), mode === 'sample' && sampleApi()],
  server: {
    // The API's CORS setting allows exactly this origin, so fail rather than
    // quietly move to another port.
    port: 5173,
    strictPort: true,
  },
  test: {
    environment: 'jsdom', // a simulated browser page, so components can render
    setupFiles: './src/setupTests.ts',
  },
}))
