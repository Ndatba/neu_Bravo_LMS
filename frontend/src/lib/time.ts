import dayjs from 'dayjs'
import utc from 'dayjs/plugin/utc'
import timezone from 'dayjs/plugin/timezone'
import 'dayjs/locale/vi'

// Máy chủ lưu và trả thời gian UTC; giao diện hiển thị theo giờ Việt Nam (NFR-D06)
dayjs.extend(utc)
dayjs.extend(timezone)
dayjs.locale('vi')
export const APP_TZ = 'Asia/Ho_Chi_Minh'

export const fmtDateTime = (v?: string | null) => (v ? dayjs.utc(v).tz(APP_TZ).format('DD/MM/YYYY HH:mm') : '')
export const fmtDate = (v?: string | null) => (v ? dayjs(v).format('DD/MM/YYYY') : '')
export default dayjs
