import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    host: 'localhost',
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
      '/healthz': 'http://localhost:5080',
      '/readyz': 'http://localhost:5080',
    },
  },
  build: {
    outDir: '../src/SupplyGuard.Api/wwwroot',
    emptyOutDir: true,
  },
});
