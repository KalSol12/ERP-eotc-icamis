import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

export default defineConfig(({ mode }) => ({
  plugins: [react(), tailwindcss()],
  server: {
    proxy: {
      '/api': loadEnv(mode, '.', 'VITE_').VITE_API_TARGET || 'http://localhost:5093',
    },
  },
}));
