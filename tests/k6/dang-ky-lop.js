// k6: 50 nhân viên cùng đăng ký một lớp còn 5 chỗ → đúng 5 ghi danh (NFR-P03, AT-06).
//
// Chuẩn bị (CSDL phát triển hoặc kiểm thử, KHÔNG chạy trên dữ liệu thật):
//   - 50 tài khoản vai trò EMP cùng mật khẩu, tên <PREFIX>01 … <PREFIX>50;
//   - một lớp Blended Đã lập lịch, sức chứa 5, đang mở đăng ký cho phòng ban của 50 tài khoản đó;
//   - Security:LoginAttemptsPerMinute đủ lớn (giới hạn đăng nhập tính theo IP).
// Chạy:
//   k6 run -e BASE=http://localhost:5080 -e PREFIX=t7load. -e PASSWORD=... -e COURSE=3 -e CLASS=12 tests/k6/dang-ky-lop.js
// Kỳ vọng: registered_ok = 5, class_full = 45, không có lỗi khác. Đối chiếu Classes.EnrolledCount = 5.
//
// Bản tự động tương đương chạy trong bộ test xUnit:
//   LearningTests.Fifty_employees_register_concurrently_for_class_with_five_seats

import http from 'k6/http';
import { check } from 'k6';
import { Counter } from 'k6/metrics';

const BASE = __ENV.BASE || 'http://localhost:5080';
const USERS = 50;
const registeredOk = new Counter('registered_ok');
const classFull = new Counter('class_full');
const otherErrors = new Counter('other_errors');

export const options = {
  scenarios: {
    register: { executor: 'per-vu-iterations', vus: USERS, iterations: 1, maxDuration: '1m' },
  },
  thresholds: {
    registered_ok: ['count==5'],
    other_errors: ['count==0'],
  },
};

function xsrf(jar) {
  const cookies = jar.cookiesForURL(BASE);
  return (cookies['XSRF-TOKEN'] || [''])[0];
}

export default function () {
  const username = `${__ENV.PREFIX}${String(__VU).padStart(2, '0')}`;
  const jar = http.cookieJar();
  http.get(`${BASE}/api/auth/csrf`);
  const login = http.post(`${BASE}/api/auth/login`, JSON.stringify({ username, password: __ENV.PASSWORD }), {
    headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': xsrf(jar) },
  });
  check(login, { 'đăng nhập': (r) => r.status === 200 });
  http.get(`${BASE}/api/auth/csrf`); // token mới sau khi đăng nhập

  const body = JSON.stringify({ courseId: Number(__ENV.COURSE), classId: Number(__ENV.CLASS) });
  const res = http.post(`${BASE}/api/catalog/register`, body, {
    headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': xsrf(jar) },
  });
  if (res.status === 200) registeredOk.add(1);
  else if (res.status === 409 && res.body.includes('CLASS_FULL')) classFull.add(1);
  else otherErrors.add(1);
}
