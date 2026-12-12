/** Hình ở trang đăng nhập: lộ trình học qua bốn chặng của hệ thống (tài liệu, video, bài kiểm tra, hoàn thành). Trang trí nên ẩn với trình đọc màn hình. */
export default function LoginArt() {
  const card = { fill: 'var(--bravo-brand-hover)', stroke: 'rgb(255 255 255 / 14%)' }
  const ink = { fill: 'none', stroke: '#7fd1c6', strokeWidth: 3, strokeLinecap: 'round', strokeLinejoin: 'round' } as const
  const bar = 'rgb(255 255 255 / 26%)'
  const faint = 'rgb(255 255 255 / 14%)'
  return (
    <svg className="bravo-login-art" viewBox="0 0 440 300" aria-hidden>
      <path d="M112 62h150a44 44 0 0 1 0 88H170a44 44 0 0 0 0 88h160" fill="none" stroke="rgb(255 255 255 / 18%)" strokeWidth="3" strokeDasharray="2 10" strokeLinecap="round" />
      <path d="M112 62h150a44 44 0 0 1 0 88H170" fill="none" stroke="#4db6a9" strokeWidth="3" strokeLinecap="round" />
      {/* Tài liệu */}
      <rect x="20" y="22" width="150" height="80" rx="10" {...card} />
      <path d="M40 44h16l6 6v28H40z" {...ink} /><rect x="78" y="48" width="72" height="8" rx="4" fill={bar} /><rect x="78" y="66" width="48" height="8" rx="4" fill={faint} />
      {/* Video */}
      <rect x="250" y="76" width="170" height="104" rx="10" {...card} />
      <circle cx="335" cy="116" r="20" fill="var(--bravo-primary)" /><path d="m329 106 16 10-16 10z" fill="#fff" />
      <rect x="268" y="156" width="134" height="6" rx="3" fill={faint} /><rect x="268" y="156" width="86" height="6" rx="3" fill="#4db6a9" />
      {/* Bài kiểm tra */}
      <rect x="60" y="126" width="150" height="104" rx="10" {...card} />
      {[148, 174, 200].map((y, i) => <g key={y}><circle cx="84" cy={y + 4} r="7" {...(i === 1 ? { fill: '#7fd1c6' } : { fill: 'none', stroke: bar, strokeWidth: 2 })} /><rect x="102" y={y} width={[84, 64, 74][i]} height="8" rx="4" fill={i === 1 ? bar : faint} /></g>)}
      {/* Hoàn thành */}
      <rect x="262" y="206" width="158" height="72" rx="10" {...card} />
      <circle cx="296" cy="242" r="16" fill="var(--bravo-primary)" /><path d="m289 242 5 5 9-10" {...ink} stroke="#fff" />
      <rect x="324" y="230" width="78" height="8" rx="4" fill={bar} /><rect x="324" y="248" width="50" height="8" rx="4" fill={faint} />
    </svg>
  )
}
