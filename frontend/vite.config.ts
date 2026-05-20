import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: 'http://localhost:8081', changeOrigin: true },
    },
  },
  build: {
    chunkSizeWarningLimit: 700,
    rolldownOptions: {
      output: {
        manualChunks: (id: string) => {
          if (id.includes('recharts'))      return 'vendor-recharts'
          if (id.includes('@tanstack'))     return 'vendor-query'
          if (id.includes('react-router') || id.includes('react-dom') || id.includes('/react/'))
            return 'vendor-react'
        },
      },
    },
  },
})
