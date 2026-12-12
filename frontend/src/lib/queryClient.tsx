import { useEffect } from 'react'
import { MutationCache, QueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { setUnauthorizedHandler } from '../api/http'
import { ME_KEY } from '../api/auth'

declare module '@tanstack/react-query' {
  interface Register {
    mutationMeta: { silent?: boolean }
  }
}

const notifier: { error?: (text: string) => void } = {}

export const queryClient = new QueryClient({
  defaultOptions: { queries: { refetchOnWindowFocus: false, retry: 1 } },
  // Mọi thao tác lỗi đều báo cho người dùng (NFR-U04), trừ khi màn hình tự hiển thị lỗi (meta.silent)
  mutationCache: new MutationCache({
    onError: (error, _vars, _ctx, mutation) => {
      if (!mutation.meta?.silent) notifier.error?.(error.message)
    },
  }),
})

/** Nối thông báo của Ant Design và xử lý phiên hết hạn vào tầng gọi API. Đặt bên trong <App>. */
export function QueryBridge() {
  const { message } = App.useApp()
  useEffect(() => {
    notifier.error = (text) => message.error(text, 5)
    setUnauthorizedHandler(() => queryClient.setQueryData(ME_KEY, null))
  }, [message])
  return null
}
