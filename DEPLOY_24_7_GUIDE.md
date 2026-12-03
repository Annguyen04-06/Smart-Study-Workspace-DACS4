# Hướng dẫn Triển khai Smart Study Workspace 24/7 với Tên miền `annguyen04it.id.vn`

Tài liệu này hướng dẫn triển khai dự án chạy **online 24/7 (tắt hẳn laptop vẫn dùng mượt trên điện thoại 4G/Wi-Fi)** bằng chính gói Hosting OnePanel (`annguyen04it.id.vn`) kết hợp Cloud miễn phí Render.com, hoặc VPS Linux chuẩn.

---

## Lưu ý Kỹ thuật Quan trọng về gói `wphosting_WPH_1` (OnePanel)

Gói `wphosting_WPH_1` (`202.92.5.23` — CloudLinux + LiteSpeed + MariaDB) là **Shared WordPress Hosting**, không phải máy chủ VPS có quyền `root`:
- **Chạy được trực tiếp:** Toàn bộ tầng **Frontend PWA (`/frontend`)** gồm HTML5, Tailwind CSS, ES6 Modules, Service Worker Offline-First, Web App Manifest + SSL HTTPS `https://annguyen04it.id.vn`.
- **Không chạy được trực tiếp trên Shared Hosting:** Docker, `.NET 8 Runtime` (Backend C# + SignalR) và `Python 3.11 Uvicorn` (AI Microservice).

Vì vậy, có **2 cách triển khai tối ưu 0đ chi phí phát sinh** với tên miền `annguyen04it.id.vn`:

---

## Cách 1 (Khuyên dùng — Gọn nhất): Trỏ tên miền `study.annguyen04it.id.vn` về Render.com All-in-One

Chạy trọn gói cả **Frontend PWA + Backend .NET 8 + SignalR + SQLite Cloud + Python Gemini AI** trên cùng 1 tên miền HTTPS, không cần cấu hình CORS chéo:

1. **Đẩy code mới nhất lên GitHub** (`https://github.com/Annguyen04-06/Smart-Study-Workspace-DACS4`).
2. Vào [https://dashboard.render.com](https://dashboard.render.com) → **`New +`** → **`Blueprint`** → chọn repo `Smart-Study-Workspace-DACS4`.
3. Render tự đọc `render.yaml` và dựng 2 dịch vụ:
   - `smartstudy-ai` (Python FastAPI + Gemini 2.5 Flash)
   - `smartstudy-web` (ASP.NET Core 8 + SignalR + Frontend PWA + SQLite Cloud DB)
4. Điền khóa **`GEMINI_API_KEY`** → bấm **`Apply`**.
5. *(Tùy chọn gắn tên miền riêng)*: Trong `smartstudy-web` → **Settings** → **Custom Domains** → thêm `study.annguyen04it.id.vn`, sau đó vào trang quản lý DNS của tên miền `annguyen04it.id.vn` tạo bản ghi `CNAME`:
   - `Host`: `study`
   - `Value`: `<tên-service>.onrender.com`

---

## Cách 2: Đặt Frontend trên Hosting OnePanel (`https://annguyen04it.id.vn`) + Backend trên Render.com

Nếu muốn chạy giao diện trực tiếp tại tên miền gốc `https://annguyen04it.id.vn` trên OnePanel:

1. Triển khai Backend (`smartstudy-web` + `smartstudy-ai`) trên Render.com như Bước 1–4 ở trên để lấy URL Backend (ví dụ `https://smartstudy-web.onrender.com`).
2. Điền URL Backend đó vào hằng số `DEFAULT_CLOUD_API_URL` trong `frontend/src/core/config/app.config.js` (hoặc truy cập `https://annguyen04it.id.vn/?api=https://smartstudy-web.onrender.com` 1 lần để trình duyệt tự lưu).
3. Mở **OnePanel (`annguyen04it.id.vn`)** → **Quản lý tập tin** → vào thư mục `public_html` → tải lên gói `release-package/frontend-onepanel-annguyen04it.zip` và bấm **Giải nén (Extract)** (đã kèm sẵn `.htaccess` chuẩn LiteSpeed HTTPS + PWA).

---

## Cách 3: Khi có VPS Linux Chuẩn (Ubuntu/Debian có quyền SSH `root`)

Toàn bộ cấu hình Docker Production + Caddy Auto-HTTPS đã có sẵn tại `deploy/vps/`:
- `deploy/vps/docker-compose.prod.yml`
- `deploy/vps/Dockerfile.backend-allinone`
- `deploy/vps/Caddyfile`
- `deploy/vps/deploy-vps.sh` và `deploy/vps/update-vps.sh`
