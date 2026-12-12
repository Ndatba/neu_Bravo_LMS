import { useState } from 'react'
import { Alert, App, Button, Descriptions, Modal, Radio, Skeleton, Space } from 'antd'
import { FileExcelOutlined, FilePdfOutlined } from '@ant-design/icons'
import { downloadReport, fetchPrintReport, useExportPreview } from '../../api/reports'
import { fmtNumber } from '../../lib/format'
import { printReport } from './printReport'
import { withoutLabel } from './shared'

type Format = 'xlsx' | 'pdf'

interface Props {
  /** API xuất (`…/export`) của đúng báo cáo đang xem. */
  path: string
  /** Bộ lọc đang áp dụng trên màn hình. */
  params?: object
  /** Báo cáo có phần chi tiết: tên phần đó, vd. "chi tiết từng ghi danh". */
  detail?: string
}

/** Hai nút xuất Excel, PDF theo đúng bộ lọc đang xem (FR06-06), mở hộp thoại xác nhận phạm vi trước khi tạo tệp. */
export default function ExportButtons(props: Props) {
  const [format, setFormat] = useState<Format>()
  return (
    <>
      <Button icon={<FileExcelOutlined />} onClick={() => setFormat('xlsx')}>Xuất Excel</Button>
      <Button icon={<FilePdfOutlined />} onClick={() => setFormat('pdf')}>Xuất PDF</Button>
      {format && <ExportDialog {...props} initial={format} onClose={() => setFormat(undefined)} />}
    </>
  )
}

function ExportDialog({ path, params, detail, initial, onClose }: Props & { initial: Format; onClose: () => void }) {
  const { message } = App.useApp()
  const [format, setFormat] = useState<Format>(initial)
  const [full, setFull] = useState(false)
  const [busy, setBusy] = useState(false)
  const [failed, setFailed] = useState<string>()
  const query = { ...params, detail: full || undefined }
  const { data: r, error, isFetching, refetch } = useExportPreview(path, query)

  const run = async () => {
    setBusy(true)
    setFailed(undefined)
    try {
      if (format === 'xlsx') {
        await downloadReport(path, query)
        message.success('Đã tạo tệp Excel')
        onClose()
      } else {
        const report = await fetchPrintReport(path, query)
        onClose()
        // Chờ hộp thoại đóng rồi mới mở hộp thoại in
        setTimeout(() => void printReport(report), 300)
      }
    } catch (e) {
      setFailed((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal open width={600} title="Xuất báo cáo" okText={failed ? 'Thử lại' : format === 'xlsx' ? 'Tải Excel' : 'Mở bản in PDF'} cancelText="Đóng"
      onOk={run} confirmLoading={busy} okButtonProps={{ disabled: !r || isFetching }} onCancel={onClose} destroyOnHidden>
      <div className="bravo-stack">
        <Space size={24} wrap>
          <Radio.Group aria-label="Định dạng" value={format} onChange={(e) => { setFormat(e.target.value); setFailed(undefined) }}
            options={[{ value: 'xlsx', label: 'Excel (.xlsx)' }, { value: 'pdf', label: 'PDF' }]} />
          {detail && (
            <Radio.Group aria-label="Nội dung" value={full} onChange={(e) => { setFull(e.target.value); setFailed(undefined) }}
              options={[{ value: false, label: 'Tổng hợp' }, { value: true, label: `Tổng hợp và ${detail}` }]} />
          )}
        </Space>
        {error ? <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />
          : !r ? <Skeleton active title={false} paragraph={{ rows: 5 }} /> : (
            <Descriptions size="small" column={1} styles={{ label: { width: 120 } }} items={[
              { key: 'code', label: 'Biểu mẫu', children: [r.code, r.appendix].filter(Boolean).join(' – ') },
              { key: 'title', label: 'Báo cáo', children: r.title },
              { key: 'period', label: 'Kỳ', children: withoutLabel(r.period) },
              { key: 'scope', label: 'Phạm vi', children: r.scope.map(withoutLabel).join('; ') || 'Toàn bộ dữ liệu được phép xem' },
              { key: 'rows', label: 'Số dòng', children: `${fmtNumber(r.rowCount)} dòng (toàn bộ dữ liệu đã lọc, không chỉ trang đang xem)` },
              { key: 'file', label: 'Tên tệp', children: `${r.fileName}.${format}` },
            ]} />
          )}
        {r?.rowCount === 0 && <div className="bravo-sub">Bộ lọc hiện tại không có dữ liệu; tệp xuất chỉ có phần tiêu đề.</div>}
        {format === 'pdf' && <div className="bravo-sub">Trình duyệt mở hộp thoại in khổ A4; chọn máy in "Lưu dưới dạng PDF" để lưu tệp.</div>}
        {failed && <Alert type="error" showIcon message="Chưa xuất được báo cáo" description={failed} />}
      </div>
    </Modal>
  )
}
