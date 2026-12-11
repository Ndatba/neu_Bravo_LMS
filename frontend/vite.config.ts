import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Dev: frontend chạy ở 5173, gọi /api qua proxy tới backend 5080 → cùng origin, cookie phiên hoạt động bình thường.
// Build: xuất vào backend/BravoLms.Api/wwwroot để API phục vụ luôn giao diện.
// Đổi backend đích bằng biến môi trường API_TARGET (vd. chạy thử bản build khác ở cổng 5081).
// (đọc qua globalThis vì dự án không cài @types/node)
const nodeEnv = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env
const apiTarget = nodeEnv?.API_TARGET ?? 'http://localhost:5080'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/api': apiTarget, '/swagger': apiTarget },
  },
  build: {
    outDir: '../backend/BravoLms.Api/wwwroot',
    emptyOutDir: true,
  },
})
