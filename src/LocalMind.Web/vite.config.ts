import { fileURLToPath, URL } from "node:url";
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

const apiTarget = process.env.LOCALMIND_API_URL ?? "http://localhost:5281";

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      "@tanstack/react-query": fileURLToPath(
        new URL("./node_modules/@tanstack/react-query/build/modern/index.js", import.meta.url)
      ),
      "@tanstack/query-core": fileURLToPath(
        new URL("./node_modules/@tanstack/query-core/build/modern/index.js", import.meta.url)
      )
    }
  },
  server: {
    host: true,
    port: 5173,
    proxy: {
      "/api": {
        target: apiTarget,
        changeOrigin: true
      },
      "/health": {
        target: apiTarget,
        changeOrigin: true
      },
      "/swagger": {
        target: apiTarget,
        changeOrigin: true
      }
    }
  }
});
