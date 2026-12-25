import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import runtimeEnv from 'vite-plugin-runtime-env';

import pkg from "./package.json";

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    react(),
    runtimeEnv(),
  ],
  test: {
    environment: 'jsdom',
    restoreMocks: true,
    env: { VITE_KAPITELSHELF_API: 'http://kapitelshelf.test' },
    // node cannot import the css files of this package
    server: { deps: { inline: ['@mui/x-data-grid'] } },
  },
  define: {
    __APP_VERSION__: JSON.stringify(pkg.version)
  }
})
