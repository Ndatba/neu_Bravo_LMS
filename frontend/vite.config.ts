import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Dev: frontend chạy ở 5173, gọi /api qua proxy tới backend 5080 → cùng origin, cookie phiên hoạt động bình thường.
// Build: xuất vào backend/BravoLms.Api/wwwroot để API phục vụ luôn giao diện.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/api': 'http://localhost:5080', '/swagger': 'http://localhost:5080' },
  },
  build: {
    outDir: '../backend/BravoLms.Api/wwwroot',
    emptyOutDir: true,
  },
})
