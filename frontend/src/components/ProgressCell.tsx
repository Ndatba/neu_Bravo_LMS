import { Progress } from 'antd'
import { fmtRate } from '../lib/format'

/** Thanh tiến độ kèm phần trăm kiểu Việt Nam "66,7%" (design.md mục 12). Hoàn thành chuyển màu success. */
export default function ProgressCell({ value, done, width }: { value?: number | null; done?: boolean; width?: number }) {
  const percent = Number(value ?? 0)
  return (
    <Progress percent={percent} size="small" status={done || percent >= 100 ? 'success' : 'normal'} format={() => fmtRate(percent)}
      style={{ margin: 0, width, minWidth: 110 }} />
  )
}
