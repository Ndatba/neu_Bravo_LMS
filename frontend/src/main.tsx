import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { QueryClientProvider } from '@tanstack/react-query'
import { App as AntApp, ConfigProvider } from 'antd'
import viVN from 'antd/locale/vi_VN'
import './lib/time'
import './theme/tokens.css'
import { bravoTheme } from './theme/theme'
import App from './App'
import { QueryBridge, queryClient } from './lib/queryClient'

// "Hủy" chỉ dùng cho hành động nghiệp vụ; nút tắt hộp thoại luôn là "Đóng" (design.md mục 12)
const locale = { ...viVN, Modal: { ...viVN.Modal!, cancelText: 'Đóng' }, Empty: { description: 'Chưa có dữ liệu' } }

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ConfigProvider locale={locale} theme={bravoTheme}>
      <AntApp message={{ maxCount: 3 }}>
        <QueryClientProvider client={queryClient}>
          <QueryBridge />
          <BrowserRouter>
            <App />
          </BrowserRouter>
        </QueryClientProvider>
      </AntApp>
    </ConfigProvider>
  </StrictMode>,
)
