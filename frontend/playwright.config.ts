import { defineConfig } from '@playwright/test'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

// E2E 5 quy trình AD01–AD05. Playwright tự build giao diện, khởi động API ở cổng 5090, dùng CSDL riêng `BravoLms27_E2E`
// và thư mục tệp riêng `backend/.e2e/` → không đụng dữ liệu phát triển, chạy được cả khi API dev (5080) đang mở.
// Dùng Chrome cài sẵn trên máy; đổi sang Edge bằng E2E_BROWSER=msedge.

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
const work = path.join(root, 'backend', '.e2e')
const web = path.join(work, 'web')
const project = path.join(root, 'backend', 'BravoLms.Api')
// Chạy thẳng tệp vừa build: `dotnet run --artifacts-path` build vào đây nhưng vẫn chạy bản cũ trong bin/ của dự án
const build = path.join(work, 'build')
const BASE = 'http://localhost:5090'
const env = process.env

const connection = env.E2E_DB
  ?? 'Server=.\\SQLEXPRESS;Database=BravoLms27_E2E;Trusted_Connection=True;TrustServerCertificate=True'
// Kịch bản tạo tài khoản, khóa đào tạo thật trong CSDL: chặn chạy nhầm vào CSDL phát triển hoặc CSDL thật
if (!/(Database|Initial Catalog)\s*=\s*[^;]*E2E/i.test(connection))
  throw new Error('E2E_DB phải trỏ tới CSDL có chữ "E2E" trong tên.')

export default defineConfig({
  testDir: './e2e',
  outputDir: './e2e/ket-qua/chi-tiet',
  timeout: 120_000,
  expect: { timeout: 10_000 },
  workers: 1, // máy 16 GB: chạy song song làm Windows thiếu bộ nhớ, SQL Server co lại và mọi truy vấn chờ 10–20 giây
  fullyParallel: true,
  forbidOnly: !!env.CI,
  retries: 0, // kịch bản chập chờn phải sửa, không che bằng chạy lại
  reporter: [['list'], ['html', { outputFolder: 'e2e/ket-qua/bao-cao', open: 'never' }]],
  use: {
    baseURL: BASE,
    channel: env.E2E_BROWSER ?? 'chrome',
    viewport: { width: 1440, height: 900 },
    locale: 'vi-VN',
    timezoneId: 'Asia/Ho_Chi_Minh',
    actionTimeout: 15_000,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  // Build giao diện rồi cho API phục vụ luôn, giống bản triển khai (một cổng, có header CSP)
  webServer: {
    command: `npx vite build --outDir "${web}" --logLevel warn && dotnet build "${project}" --artifacts-path "${build}" -v quiet && dotnet "${path.join(build, 'bin', 'BravoLms.Api', 'debug', 'BravoLms.Api.dll')}" --contentRoot "${project}"`,
    url: `${BASE}/api/health`,
    timeout: 300_000,
    reuseExistingServer: false, // luôn chạy mã nguồn hiện tại
    stdout: 'ignore',
    env: {
      // Không dùng 'Development': môi trường đó luôn phục vụ giao diện trong backend/BravoLms.Api/wwwroot (bản build cũ)
      ASPNETCORE_ENVIRONMENT: 'E2E',
      ASPNETCORE_URLS: BASE,
      ASPNETCORE_WEBROOT: web,
      ConnectionStrings__Default: connection,
      Database__MigrateOnStartup: 'true',
      Database__SeedDemoData: 'true',
      Storage__RootPath: path.join(work, 'storage'),
      Security__LoginAttemptsPerMinute: '10000', // mọi phiên cùng đến từ một IP
      Serilog__WriteTo__1__Args__path: path.join(work, 'logs', 'e2e-.log'),
    },
  },
})
