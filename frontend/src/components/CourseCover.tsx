import { ClusterOutlined, CodeOutlined, ReadOutlined, SafetyOutlined, TeamOutlined } from '@ant-design/icons'

// Biểu tượng đoán theo tên danh mục; không khớp thì dùng quyển sách
const ICONS: [RegExp, JSX.Element][] = [
  [/erp|nghiệp vụ|quy trình/i, <ClusterOutlined key="erp" />],
  [/kỹ thuật|lập trình|sql|công nghệ/i, <CodeOutlined key="tech" />],
  [/mềm|giao tiếp|lãnh đạo|quản lý/i, <TeamOutlined key="soft" />],
  [/an toàn|bảo mật/i, <SafetyOutlined key="safe" />],
]
const TONES = 4

/** Bìa thẻ khóa học: màu cố định theo danh mục (4 màu nhạt ở tokens.css), luôn kèm tên danh mục nên không chỉ dựa vào màu. */
export default function CourseCover({ categoryId, categoryName }: { categoryId: number; categoryName: string }) {
  return (
    <div className={`bravo-cover is-tone-${categoryId % TONES}`}>
      <span>{categoryName}</span>
      <span aria-hidden>{ICONS.find(([match]) => match.test(categoryName))?.[1] ?? <ReadOutlined />}</span>
    </div>
  )
}
