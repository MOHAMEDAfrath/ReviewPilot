import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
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
})
