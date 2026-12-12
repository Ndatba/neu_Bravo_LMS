import type { ThemeConfig } from 'antd'

const font = "'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', Arial, 'Noto Sans', sans-serif"

// Ô nhập và ô chọn cần viền ≥ 3:1 (WCAG 1.4.11); nút, nhãn dùng viền nhạt chung
const control = { colorBorder: '#8592a3' }

/** Cấu hình Ant Design của BRAVO LMS. Giá trị phải khớp src/theme/tokens.css (design.md mục 14). */
export const bravoTheme: ThemeConfig = {
  token: {
    colorPrimary: '#00796b',
    colorPrimaryHover: '#00695c',
    colorPrimaryActive: '#005b50',
    colorPrimaryBg: '#e0f2ef',
    colorPrimaryBgHover: '#cde9e4',
    colorLink: '#00796b',
    colorLinkHover: '#00695c',
    colorLinkActive: '#005b50',

    // Nền/viền/chữ trạng thái khai báo thẳng: màu Ant Design tự sinh từ các mã này bị xỉn
    colorSuccess: '#16835d', colorSuccessBg: '#e7f4ee', colorSuccessBorder: '#a9d8c3', colorSuccessText: '#12704f',
    colorWarning: '#b7791f', colorWarningBg: '#fdf4e3', colorWarningBorder: '#ecd09a', colorWarningText: '#8a5a12',
    colorError: '#c53d3d', colorErrorBg: '#fcebeb', colorErrorBorder: '#efb8b8', colorErrorText: '#a93232',
    colorErrorHover: '#a93232', colorErrorActive: '#8e2929',
    colorInfo: '#2563a6', colorInfoBg: '#e8f0f9', colorInfoBorder: '#b0cbe8', colorInfoText: '#1f5590',

    // Không đặt colorTextBase: Ant Design pha nó vào mọi màu nền nhạt
    colorText: '#182230',
    colorTextSecondary: '#566479',
    colorTextDescription: '#566479',
    colorTextPlaceholder: '#64748b',
    colorTextDisabled: '#94a3b8',
    colorBgLayout: '#e6f0ef',
    colorBorder: '#cbd3dd',
    colorBorderSecondary: '#e0e4e9',
    colorSplit: '#e0e4e9',

    fontFamily: font,
    fontSize: 14,
    controlHeight: 36,
    controlHeightSM: 28,
    controlHeightLG: 40,
    borderRadius: 6,
    borderRadiusSM: 4,
    borderRadiusLG: 10,
    boxShadow: '0 8px 24px rgb(18 33 59 / 16%)',
    boxShadowSecondary: '0 4px 12px rgb(18 33 59 / 12%)',
    colorBgSpotlight: '#12213b',
    motionDurationFast: '0.12s',
    motionDurationMid: '0.16s',
    motionDurationSlow: '0.18s',
  },
  components: {
    Input: control, InputNumber: control, Select: control, DatePicker: control, Checkbox: control, Radio: control, Upload: control,
    Layout: { headerBg: '#ffffff', headerColor: '#182230', headerHeight: 56, headerPadding: '0 24px', bodyBg: '#e6f0ef', lightSiderBg: '#0b5c53' },
    // Chỉ menu trái dùng Menu: nền teal đậm
    Menu: {
      itemHeight: 36, itemMarginBlock: 2, itemBorderRadius: 6, iconSize: 16, groupTitleFontSize: 12,
      itemBg: 'transparent', itemColor: '#e0f2ef', itemHoverBg: '#0f6b61', itemHoverColor: '#ffffff', itemActiveBg: '#0f6b61',
      itemSelectedBg: '#063f39', itemSelectedColor: '#ffffff', groupTitleColor: '#a9d6cf',
    },
    Button: { fontWeight: 500, primaryShadow: 'none', defaultShadow: 'none', dangerShadow: 'none', contentFontSizeLG: 14 },
    Card: { headerFontSize: 16, headerFontSizeSM: 15, headerHeight: 48, headerHeightSM: 40, bodyPadding: 20, bodyPaddingSM: 16 },
    Table: {
      headerBg: '#f3f8f7', headerColor: '#182230', headerSplitColor: 'transparent', borderColor: '#e0e4e9', rowHoverBg: '#f3f8f7',
      rowSelectedBg: '#e0f2ef', rowSelectedHoverBg: '#cde9e4', cellFontSizeSM: 13, headerBorderRadius: 0,
    },
    Tabs: { itemColor: '#566479', itemSelectedColor: '#005b50', itemHoverColor: '#00695c', inkBarColor: '#00796b', horizontalItemGutter: 24 },
    Statistic: { titleFontSize: 13, contentFontSize: 28 },
    Form: { labelFontSize: 13, itemMarginBottom: 20, verticalLabelPadding: '0 0 4px' },
    Tag: { defaultBg: '#eef1f5', defaultColor: '#475569' },
    Progress: { defaultColor: '#00796b', remainingColor: '#e0e4e9' },
    Segmented: { trackBg: '#eef1f5', itemSelectedColor: '#005b50' },
    Modal: { titleFontSize: 18 },
    Dropdown: { paddingBlock: 7 },
    Breadcrumb: { fontSize: 13, itemColor: '#566479', linkColor: '#566479', linkHoverColor: '#00695c', lastItemColor: '#182230', separatorColor: '#566479' },
    Descriptions: { itemPaddingBottom: 12, labelColor: '#566479' },
  },
}

// Ô lọc và ô tìm nhanh: viền nhạt hơn ô nhập của biểu mẫu vì đã có chữ gợi ý và biểu tượng; rê chuột, focus vẫn đổi sang teal
const soft = { colorBorder: '#cbd3dd' }
export const filterTheme: ThemeConfig = { components: { Input: soft, InputNumber: soft, Select: soft, DatePicker: soft } }
