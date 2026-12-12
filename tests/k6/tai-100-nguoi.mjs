// Tải cơ sở NFR-P01: 100 người dùng đồng thời xem danh sách, tìm kiếm, mở trang nội dung → p95 <= 2 giây.
// Viết bằng Node (>= 18) thuần để chạy được trên máy không cài k6. Chỉ đọc dữ liệu, trừ bước đăng nhập (ghi nhật ký LOGIN).
//
// Chuẩn bị: CSDL có dữ liệu mẫu (KHÔNG chạy trên dữ liệu thật); API chạy với Security__LoginAttemptsPerMinute=1000
// vì giới hạn đăng nhập tính theo IP và 100 phiên cùng đến từ một máy.
// Chạy:  BASE=http://localhost:5080 PASSWORD=... node tests/k6/tai-100-nguoi.mjs
// Tùy chọn: USERS=100 SECONDS=60. Mã thoát 1 nếu không đạt.

const BASE = process.env.BASE ?? 'http://localhost:5080'
const USERS = Number(process.env.USERS ?? 100)
const SECONDS = Number(process.env.SECONDS ?? 60)
const PASSWORD = process.env.PASSWORD
if (!PASSWORD) { console.error('Thiếu biến PASSWORD'); process.exit(2) }

// Tỷ lệ gần với thực tế: phần lớn là nhân viên, một ít GV và QLĐT
const ACCOUNTS = ['nv.an', 'nv.binh', 'nv.chi', 'nv.an', 'nv.binh', 'nv.chi', 'nv.an', 'nv.binh', 'gv.minh', 'qldt']
const EMPLOYEE = ['/api/auth/me', '/api/my/courses', '/api/my/tasks', '/api/catalog', '/api/documents', '/api/documents?q=quy%20trinh',
  '/api/notifications', '/api/notifications/unread-count', '/api/forum/boards', '/api/my/profile']
const PAGES = {
  'gv.minh': [...EMPLOYEE, '/api/courses', '/api/classes', '/api/grading/submissions', '/api/reports/classes'],
  qldt: [...EMPLOYEE, '/api/courses', '/api/classes', '/api/learning-paths', '/api/assignments', '/api/reports/dashboard', '/api/reports/deployment'],
}

const samples = [] // { url, ms }
const errors = new Map()
const sleep = (ms) => new Promise((r) => setTimeout(r, ms))
const p = (list, q) => list[Math.min(list.length - 1, Math.ceil(list.length * q) - 1)]

async function session(username) {
  const jar = new Map()
  const call = async (method, url, body) => {
    const t = performance.now()
    const res = await fetch(BASE + url, {
      method, redirect: 'manual',
      headers: {
        cookie: [...jar].map(([k, v]) => `${k}=${v}`).join('; '),
        ...(body ? { 'content-type': 'application/json', 'x-xsrf-token': decodeURIComponent(jar.get('XSRF-TOKEN') ?? '') } : {}),
      },
      body: body ? JSON.stringify(body) : undefined,
    })
    await res.arrayBuffer()
    for (const c of res.headers.getSetCookie()) {
      const [pair] = c.split(';'); const i = pair.indexOf('=')
      jar.set(pair.slice(0, i), pair.slice(i + 1))
    }
    return { status: res.status, ms: performance.now() - t }
  }
  await call('GET', '/api/auth/csrf')
  const login = await call('POST', '/api/auth/login', { username, password: PASSWORD })
  if (login.status !== 200) throw new Error(`đăng nhập ${username}: ${login.status}`)
  return { call, loginMs: login.ms }
}

async function user(i, until) {
  const name = ACCOUNTS[i % ACCOUNTS.length]
  const pages = PAGES[name] ?? EMPLOYEE
  const s = sessions[i]
  while (Date.now() < until) {
    const url = pages[Math.floor(Math.random() * pages.length)]
    try {
      const r = await s.call('GET', url)
      samples.push({ url, ms: r.ms })
      if (r.status !== 200) errors.set(`${r.status} ${url}`, (errors.get(`${r.status} ${url}`) ?? 0) + 1)
    } catch (e) { errors.set(String(e.cause?.code ?? e.message), (errors.get(String(e.cause?.code ?? e.message)) ?? 0) + 1) }
    await sleep(500 + Math.random() * 1500) // thời gian người dùng đọc màn hình
  }
}

const sessions = await Promise.all(Array.from({ length: USERS }, (_, i) => session(ACCOUNTS[i % ACCOUNTS.length])))
const logins = sessions.map((s) => s.loginMs).sort((a, b) => a - b)
console.log(`${USERS} phiên đăng nhập cùng lúc: p95 ${p(logins, 0.95).toFixed(0)} ms`)
const until = Date.now() + SECONDS * 1000
await Promise.all(sessions.map((_, i) => user(i, until)))

const all = samples.map((s) => s.ms).sort((a, b) => a - b)
console.log(`${all.length} yêu cầu trong ${SECONDS} giây (${(all.length / SECONDS).toFixed(0)}/giây)`)
console.log(`p50 ${p(all, 0.5).toFixed(0)} ms · p95 ${p(all, 0.95).toFixed(0)} ms · p99 ${p(all, 0.99).toFixed(0)} ms · lớn nhất ${all.at(-1).toFixed(0)} ms`)
for (const url of [...new Set(samples.map((s) => s.url))].sort()) {
  const l = samples.filter((s) => s.url === url).map((s) => s.ms).sort((a, b) => a - b)
  console.log(`  ${url.padEnd(38)} ${String(l.length).padStart(5)} lần  p95 ${p(l, 0.95).toFixed(0)} ms`)
}
for (const [k, n] of errors) console.log(`  LỖI ${k}: ${n}`)
const ok = errors.size === 0 && p(all, 0.95) <= 2000
console.log(ok ? 'ĐẠT (p95 <= 2000 ms, không lỗi)' : 'KHÔNG ĐẠT')
process.exit(ok ? 0 : 1)
