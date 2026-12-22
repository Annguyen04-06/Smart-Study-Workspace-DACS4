<div align="center">

<a href="https://github.com/Annguyen04-06">
  <img src="https://github.com/Annguyen04-06.png?size=200" width="104" height="104" alt="Nguyễn An" />
</a>

### 👨‍💻 Tác giả: **Nguyễn An** · [@Annguyen04-06](https://github.com/Annguyen04-06)
<sub>Đồ án Chuyên ngành 4 (DACS4) — thiết kế, lập trình và triển khai toàn bộ hệ thống</sub>

<br/>

<img src="docs/assets/hero-banner.svg" width="100%" alt="Smart Study Workspace — AI & Real-Time Learning Platform" />

<br/>

<img src="https://img.shields.io/badge/.NET_8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 8" />
<img src="https://img.shields.io/badge/SignalR-Realtime-7C3AED?style=for-the-badge&logo=dotnet&logoColor=white" alt="SignalR" />
<img src="https://img.shields.io/badge/FastAPI-009688?style=for-the-badge&logo=fastapi&logoColor=white" alt="FastAPI" />
<img src="https://img.shields.io/badge/Google_Gemini-8E75B2?style=for-the-badge&logo=googlegemini&logoColor=white" alt="Google Gemini" />
<img src="https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge" alt="SQL Server" />
<img src="https://img.shields.io/badge/PostgreSQL_18-336791?style=for-the-badge&logo=postgresql&logoColor=white" alt="PostgreSQL 18" />
<br/>
<img src="https://img.shields.io/badge/Vanilla_JS_ES6-F7DF1E?style=for-the-badge&logo=javascript&logoColor=black" alt="Vanilla JS ES6" />
<img src="https://img.shields.io/badge/Tailwind_CSS-06B6D4?style=for-the-badge&logo=tailwindcss&logoColor=white" alt="Tailwind CSS" />
<img src="https://img.shields.io/badge/PWA-Installable-5A0FC8?style=for-the-badge&logo=pwa&logoColor=white" alt="PWA" />
<img src="https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white" alt="Docker" />
<img src="https://img.shields.io/badge/Render_Cloud_24%2F7-46E3B7?style=for-the-badge&logo=render&logoColor=black" alt="Render Cloud" />
<img src="https://img.shields.io/badge/Resend_OTP-000000?style=for-the-badge&logo=resend&logoColor=white" alt="Resend OTP" />

**Phòng học nhóm trực tuyến có Trợ giảng AI `@bot` trả lời dạng stream từng chữ, đọc hiểu giáo trình PDF,<br/>sinh đề trắc nghiệm, thẻ ghi nhớ 3D, xác thực OTP Gmail thật và vận hành 24/7 trên Cloud.**

[✨ Điểm nổi bật](#-điểm-nổi-bật) · [🎬 Demo](#-demo-thực-tế) · [⚡ Hiệu năng](#-hiệu-năng-đo-thực-tế) · [📁 Cấu trúc dự án](#-cấu-trúc-dự-án) · [🚀 Cài đặt và chạy](#-cài-đặt-và-chạy) · [👥 Tài khoản demo](#-tài-khoản-demo) · [🔌 API](#-api)

</div>

---

## ✨ Điểm nổi bật

<table>
<tr>
<td width="50%" valign="top">

### 🤖 Trợ giảng `@bot` Streaming
Gõ `@bot` trong phòng chat là Gemini trả lời **từng chữ như ChatGPT** qua SSE, bám sát học liệu PDF của phòng, hiển thị **Markdown, bảng, công thức KaTeX, code highlight** và huy hiệu tốc độ phản hồi.

</td>
<td width="50%" valign="top">

### ⚡ Thời gian thực với SignalR
Chat nhóm, ai đang online, đang gõ phím, **bảng trắng vẽ chung có con trỏ**, **Pomodoro đồng bộ cả phòng**, ghim kiến thức, thả cảm xúc — tất cả qua **WebSockets (TCP/TLS)** có fallback SSE → Long Polling.

</td>
</tr>
<tr>
<td valign="top">

### 📚 AI Study Studio
Tải giáo trình PDF → AI **tóm tắt**, sinh **đề trắc nghiệm** có đồng hồ & bảng xếp hạng, **Flashcards 3D** lặp lại ngắt quãng, **sơ đồ tư duy Mermaid** và **radar điểm yếu** cá nhân.

</td>
<td valign="top">

### 🛡️ Bảo mật & Xác thực OTP thật
Đăng ký **2 bước xác thực OTP Gmail** qua **Resend HTTPS (`443`)** (DKIM/SPF/DMARC), chặn email ảo (`yopmail`, `tempmail`…), băm BCrypt và **đá văng tức thì** khi Admin khóa tài khoản.

</td>
</tr>
<tr>
<td valign="top">

### 📱 PWA Offline-First như App thật
Cài 1 chạm trên Android/iPhone, giao diện native dưới `768px`, **Service Worker + IndexedDB** cho xem lại chat, tóm tắt PDF, đề Quiz và lật thẻ 3D ngay cả khi mất mạng.

</td>
<td valign="top">

### 🌐 Cloud 24/7 (Không cần bật Laptop)
Frontend tĩnh tại [`annguyen04it.id.vn`](https://annguyen04it.id.vn), Docker All-in-One (**`.NET 8 + Python FastAPI` loopback `127.0.0.1:8000`**) trên Render Oregon, lưu trữ vĩnh viễn trên **Neon PostgreSQL 18**.

</td>
</tr>
</table>

## 🎬 Demo thực tế

<div align="center">

**`@bot` trả lời dạng stream ngay trong phòng học** <sub>(quay màn hình thật)</sub>

<img src="docs/assets/demo-bot-streaming.gif" width="560" alt="Trợ giảng @bot trả lời dạng stream" />

<br/><br/>

**Không gian học tập 3 cột trên Laptop**

<img src="docs/assets/workspace-desktop.png" width="100%" alt="Workspace 3 cột: thành viên, thảo luận @bot, AI Study Studio" />

<br/><br/>

**Giao diện Native trên điện thoại** — Sảnh phòng học · Chat & `@bot` · Flashcards 3D

<img src="docs/assets/mobile-showcase.png" width="100%" alt="Giao diện điện thoại" />

<br/><br/>

**Trang giới thiệu**

<img src="docs/assets/landing.png" width="100%" alt="Trang chủ Smart Study Workspace" />

</div>

## ⚡ Hiệu năng đo thực tế

| Chỉ số | Trước tối ưu | Sau tối ưu (Live Cloud) |
|---|:---:|:---:|
| `@bot` phản hồi trên Cloud | ~15 s (chờ trọn câu) | **~1.2 s** ¹ |
| Sinh bộ thẻ Flashcards 3D | 10 – 25 s | **~2.1 s** ¹ |
| Phân tích lỗ hổng (Weakness Radar) | 12 – 30 s | **~4.3 s** ¹ |
| Sinh đề trắc nghiệm Quiz từ PDF | Từng timeout `119 s` (`504`) | **~5.6 s** ¹ |
| Hiện tin nhắn vừa gửi | Chờ máy chủ | **0 ms** (Optimistic UI) |
| Dung lượng HTML / JS / CSS | 100% | **giảm 66 – 75%** (Brotli) |
| Khóa tài khoản từ Admin | Chờ JWT hết hạn | **< 1 s** (SignalR + DB check) |

<sub>¹ Đo trực tiếp trên `AiUsageLogs` (Neon PostgreSQL) sau khi tắt suy luận thừa (`thinking_level="minimal"` / `thinking_budget=0`), lấy mẫu đều 3 vùng PDF (giảm ~70% Input Tokens) và đặt timeout `22 s`/model kèm tự hạ hạng `503`/`504`/`429`.</sub>

## 🧩 Kiến trúc

<div align="center">
<img src="docs/assets/architecture.svg" width="100%" alt="Kiến trúc hệ thống" />
</div>

| Tầng | Công nghệ | Giao thức / Cổng |
|---|---|---|
| **Frontend (PWA)** | HTML5 · Tailwind CSS · Vanilla ES6 Modules · Service Worker `v7` · IndexedDB | **HTTPS (`443`)**, **WSS (`443`)** |
| **Backend Core** | ASP.NET Core 8 (Kestrel) · SignalR · EF Core `8.0.11` · JWT · BCrypt · FluentValidation | **HTTPS REST (`443`/`5000`)**, **WSS** `/hubs/study-room` |
| **AI Microservice** | Python `3.11+` · FastAPI · `google-genai` · Pydantic v2 · `pdfplumber` · `pypdf` | **HTTP/1.1 + SSE** loopback `127.0.0.1:8000` |
| **Database** | **SQL Server** (Local, chuẩn 3NF) · **PostgreSQL 18** (Neon Cloud) · **SQLite** (dự phòng) | **TDS (`1433`)** / **Postgres Wire TLS (`5432`)** |
| **Email OTP** | **Resend API** (DKIM/SPF/DMARC) · dự phòng Brevo → Apps Script Relay → Gmail SMTP | **HTTPS (`443`)** / **SMTP STARTTLS (`587`)** |
| **Triển khai** | Docker (`Dockerfile.cloud`) · Render.com (Oregon) · OnePanel / iNET · Let's Encrypt | **TLS 1.3** |

---

## 📁 Cấu trúc dự án

<details open>
<summary><b>Backend — 105 tệp C# (.NET 8 Clean Architecture)</b></summary>

```text
backend-core/src/
├── 💎 SmartStudy.Domain/              # Thuần nghiệp vụ, 0 phụ thuộc EF/Web/JSON
│   ├── Entities/                      # 14 entity chuẩn 3NF (User, StudyRoom, Quiz, EmailVerificationToken...)
│   ├── Enums/                         # 5 enum (UserRole, RoomStatus, QuizDifficulty, AiFeatureType...)
│   └── Exceptions/                    # DomainException, NotFoundException, ForbiddenAccessException
├── ⚙️ SmartStudy.Application/         # Hợp đồng, DTO, Validator & nghiệp vụ
│   ├── Common/                        # Interfaces (IAppDbContext, IEmailSender, IAiMicroserviceClient...) & ApiResponse
│   ├── DTOs/                          # Đối tượng Request/Response chuẩn camelCase
│   ├── Validators/                    # FluentValidation (bao gồm chặn email ảo EmailDomainPolicy)
│   └── Services/                      # 7 service: Auth, Room, Chat, Material, Quiz, Flashcard, Admin
├── 🔧 SmartStudy.Infrastructure/      # Triển khai hạ tầng & tích hợp ngoài
│   ├── Persistence/                   # AppDbContext, 14 IEntityTypeConfiguration, DbSeeder (SQL Server/Postgres/SQLite)
│   ├── Identity/                      # PasswordHasher (BCrypt) & JwtTokenGenerator
│   ├── ExternalServices/              # PythonAiMicroserviceClient (SSE), GoogleSmtpEmailSender (Resend/Brevo/Relay/SMTP)
│   ├── Serialization/                 # UtcDateTimeJsonConverter (ép hậu tố 'Z' chuẩn UTC)
│   └── Storage/                       # LocalFileStorageService (PDF, Avatar)
└── 🌐 SmartStudy.API/                 # Tầng HTTP mỏng & Realtime
    ├── Controllers/                   # 8 Thin Controller (không tiêm trực tiếp AppDbContext)
    ├── Hubs/                          # StudyRoomHub, AccountLockHubFilter, Presence/Pomodoro/Whiteboard Trackers
    ├── Middlewares/                   # GlobalExceptionMiddleware
    ├── Services/                      # SelfKeepAliveService, MobileAccessProvider, AppVersionProvider
    └── Program.cs                     # Kestrel 0.0.0.0, CORS, ForwardedHeaders, Brotli/Gzip, Static Frontend

backend-core/tests/SmartStudy.UnitTests/   # 8 tệp kiểm thử xUnit (28/28 unit tests pass)
```

</details>

<details>
<summary><b>AI Microservice — 36 tệp Python (FastAPI + Google Gemini)</b></summary>

```text
ai-service/app/
├── 🌐 api/v1/endpoints/               # assistant, quiz, flashcards, mindmap, pdf, config_key, health
├── 🔐 core/                           # config.py (.env), security.py (X-Internal-Api-Key), exceptions.py
├── 📝 prompts/                        # academic_prompts.py (tập trung toàn bộ System Instructions & Templates)
├── 📦 schemas/                        # Pydantic v2 Request/Response & TokenUsageMetadata
├── 🧠 services/
│   ├── gemini_client.py               # Singleton google-genai, tắt thinking, failover 503/504/429/404, streaming
│   ├── context_utils.py               # Lấy mẫu đều 3 vùng PDF (đầu/giữa/cuối) giảm ~70% Input Tokens
│   ├── assistant_service.py           # Trợ giảng @bot (Sliding Window + SSE events)
│   ├── quiz_generator_service.py      # Structured Output đề thi & Weakness Radar
│   ├── flashcard_generator_service.py # Structured Output bộ thẻ 3D
│   ├── mindmap_generator_service.py   # Structured Output sơ đồ tư duy Mermaid
│   ├── pdf_service.py                 # Bóc tách pdfplumber/pypdf + chuẩn hóa Unicode NFC tiếng Việt
│   └── local_grounded_nlp.py          # Dự phòng cục bộ khi chưa gắn GEMINI_API_KEY
└── main.py                            # Lifespan warm-up Gemini, CORS & xử lý lỗi tập trung
```

</details>

<details>
<summary><b>Frontend — 9 màn hình · 71 ES Module · 4 tệp CSS (Zero Bundler)</b></summary>

```text
frontend/
├── 🏠 index.html · offline.html · sw.js (v7) · manifest.webmanifest · version.json
├── pages/
│   ├── auth/                          # login · register (OTP 2 bước) · forgot-password
│   ├── student/                       # dashboard · workspace (3 cột) · profile
│   └── admin/                         # dashboard (biểu đồ Token, kiểm duyệt PDF, khóa user)
└── src/
    ├── assets/styles/                 # variables · components · animations · mobile-native
    ├── core/                          # config/app.config · http/httpClient · realtime/signalrClient · guards · storage · sync
    ├── shared/                        # components (navbar, toast, modal, markdownViewer) · utils (dom, format, printExport...)
    └── features/                      # Feature-Sliced MVC (*.api.js · *.view.js · *.controller.js)
        ├── auth/ · dashboard/ · profile/ · admin/
        └── workspace/                 # chat · materials · quiz · flashcards · pomodoro · whiteboard · scratchpad
```

</details>

**Vì sao kiến trúc đáng chú ý:**
- **Toàn bộ `*.controller.js`, `*.view.js`, `*.api.js` tách bạch tuyệt đối** — không viết logic JS nội tuyến trong HTML, mọi chuỗi người dùng nhập đi qua `escapeHtml()` chống XSS.
- **Định tuyến động không dính `localhost`** — [app.config.js](frontend/src/core/config/app.config.js) tự nhận diện Local, LAN Wi-Fi (`192.168.x.x`, `10.x.x.x`) hay Cloud HTTPS (`annguyen04it.id.vn` → `smartstudy-api-bcfc.onrender.com`).
- **Tối ưu socket & streaming** — [signalrClient.js](frontend/src/core/realtime/signalrClient.js) dùng `skipNegotiation: true` + `WebSockets` (giảm 1 RTT), tự hạ cấp nếu bị tường lửa chặn; `@bot` gom cụm chữ mỗi `50 ms` tránh nghẽn khung hình.
- **Đồng bộ UTC tuyệt đối** — `UtcDateTimeJsonConverter` gắn vào cả REST JSON lẫn SignalR JSON Protocol, giúp mọi mốc giờ hiển thị chuẩn `GMT+7` trên cả laptop lẫn điện thoại.

> [!TIP]
> Khi chạy nội bộ `.NET 8 ↔ Python FastAPI`, cấu hình luôn dùng `http://127.0.0.1:8000` thay vì `http://localhost:8000`. Trên Windows, `localhost` thường thử phân giải IPv6 `::1` trước và mất ~2 giây chờ timeout khi AI Service chỉ nghe IPv4.

---

## 🚀 Cài đặt và chạy

### 1️⃣ Yêu cầu

<img src="https://img.shields.io/badge/.NET_SDK-8.0_LTS-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 8 SDK" /> <img src="https://img.shields.io/badge/Python-3.11+-3776AB?style=flat-square&logo=python&logoColor=white" alt="Python 3.11+" /> <img src="https://img.shields.io/badge/SQL_Server-2022_Express-CC2927?style=flat-square" alt="SQL Server" />

SQL Server cần bật **SQL Server Authentication** (hoặc Windows Auth mặc định `localhost\SQLEXPRESS`) và giao thức **TCP/IP**.

### 2️⃣ Tạo cơ sở dữ liệu

```sql
CREATE DATABASE SmartStudyWorkspaceDb COLLATE Vietnamese_CI_AS;
GO
```

Sau đó có thể chạy lần lượt 3 script tham chiếu trong thư mục `database/` (`01_schema_tables.sql`, `02_indexes_constraints.sql`, `03_seed_data.sql`) — hoặc để `DbSeeder.cs` tự khởi tạo schema **14 bảng chuẩn 3NF** và nạp dữ liệu mẫu ngay lần chạy đầu (chạy lặp lại không trùng bản ghi).

> [!WARNING]
> Toàn bộ cột chứa chuỗi tiếng Việt bắt buộc dùng **`NVARCHAR`** (kèm `COLLATE Vietnamese_CI_AS`). Nếu dùng `VARCHAR`, các ký tự có dấu như `ễ`, `ă`, `đ` sẽ biến thành dấu `?`. Khi triển khai Cloud miễn phí (không có SQL Server), đặt `DatabaseProvider=Postgres` + `DATABASE_URL` để tự động chuyển sang PostgreSQL (hoặc `Sqlite`).

### 3️⃣ Cấu hình bí mật

```bash
cp ai-service/.env.example ai-service/.env
```

Tệp `ai-service/.env` và `backend-core/src/SmartStudy.API/appsettings.Local.json` đã được `.gitignore`. Có thể cấu hình trực tiếp bằng biến môi trường:

| Khóa | Mặc định | Ý nghĩa |
|---|---|---|
| `DatabaseProvider` | `SqlServer` | `SqlServer` (Local), `Postgres` (Cloud Neon/Supabase) hoặc `Sqlite` |
| `DATABASE_URL` | rỗng | Chuỗi kết nối PostgreSQL (`postgresql://...`) — tự động ưu tiên trên Cloud |
| `GEMINI_API_KEY` | rỗng | Khóa Google Gemini (`AIza*` hoặc Vertex Express `AQ.*`) — bỏ trống vẫn chạy NLP cục bộ |
| `GEMINI_MODEL_NAME` | `gemini-2.5-flash` | Model mặc định (Cloud ưu tiên `gemini-3.5-flash-lite`) |
| `INTERNAL_API_KEY` | khóa nội bộ dev | Header `X-Internal-Api-Key` bảo vệ giao tiếp `.NET 8 ↔ FastAPI` |
| `RESEND_API_KEY` / `RESEND_FROM_EMAIL` | rỗng | Kênh gửi Email OTP ưu tiên #1 (HTTPS `443`, khuyến nghị kèm domain riêng) |
| `BREVO_API_KEY` / `BREVO_SENDER_EMAIL` | rỗng | Kênh dự phòng #2 (HTTPS `443`, 300 thư/ngày miễn phí) |
| `EMAIL_RELAY_URL` / `EMAIL_RELAY_SECRET` | rỗng | Kênh dự phòng #3 (Google Apps Script HTTPS Relay) |
| `GOOGLE_SMTP_EMAIL` / `GOOGLE_SMTP_APP_PASSWORD` | rỗng | Kênh dự phòng #4 (`smtp.gmail.com:587` STARTTLS — chỉ dùng Local/VPS) |

### 4️⃣ Khởi chạy

```bash
# Cách nhanh trên Windows (bật ngầm cả Backend + AI + giao diện)
scripts\start-app.bat

# Hoặc chạy thủ công từng dịch vụ (3 terminal):
# 1) AI Microservice (Port 8000)
cd ai-service && python -m venv .venv && .venv\Scripts\pip install -r requirements.txt
.venv\Scripts\uvicorn app.main:app --host 127.0.0.1 --port 8000

# 2) Backend Core + SignalR + phục vụ luôn Frontend (Port 5000)
cd backend-core/src/SmartStudy.API && dotnet run

# 3) (Tùy chọn) Static server riêng cho Frontend (Port 5500)
python -m http.server 5500 --directory frontend
```

| Dịch vụ | Địa chỉ Local | Live Cloud 24/7 |
|---|---|---|
| 🖥️ **Giao diện Web / PWA** | `http://localhost:5000` *(hoặc `:5500`)* | [`https://annguyen04it.id.vn`](https://annguyen04it.id.vn) |
| 🔌 **REST API & Health** | `http://localhost:5000/api/health` | [`https://smartstudy-api-bcfc.onrender.com/api/health`](https://smartstudy-api-bcfc.onrender.com/api/health) |
| ⚡ **SignalR Hub** | `ws://localhost:5000/hubs/study-room` | `wss://smartstudy-api-bcfc.onrender.com/hubs/study-room` |
| 📘 **Swagger UI** | `http://localhost:5000/swagger` | [`https://smartstudy-api-bcfc.onrender.com/swagger`](https://smartstudy-api-bcfc.onrender.com/swagger) |
| 🧠 **FastAPI AI Docs** | `http://127.0.0.1:8000/docs` | Loopback nội bộ container (`Dockerfile.cloud`) |

---

## 👥 Tài khoản demo

> Mật khẩu chỉ dùng cho dữ liệu seed ở môi trường phát triển / bảo vệ đồ án.

| Vai trò | Email | Mật khẩu |
|---|---|---|
| 🛡️ **Quản trị viên (Admin)** | `admin@vku.udn.vn` | `Admin@123` |
| 👤 **Sinh viên (11+ tài khoản seed)** | `an.nv.23it@vku.udn.vn` · `binh.tt.23it@vku.udn.vn` · `nam.lh.23it@vku.udn.vn` · … · `minh.tn.23it@vku.udn.vn` | `Student@123` |

---

## 🔌 API

> Mọi REST API từ Backend Core trả JSON `camelCase` bọc chuẩn `{ "success": true, "message": "...", "data": ..., "errors": [] }`.

<details>
<summary><b>🔑 Xác thực & Hồ sơ (<code>/api/auth</code>)</b></summary>

```http
POST   /api/auth/register/send-otp     # Chặn email ảo & gửi OTP 6 số qua Resend/Brevo/SMTP
POST   /api/auth/register              # Xác thực OTP BCrypt & tạo tài khoản
POST   /api/auth/login                 # Cấp JWT Bearer Token
POST   /api/auth/forgot-password       # Gửi OTP khôi phục mật khẩu
POST   /api/auth/verify-reset-otp      # Kiểm tra OTP trước khi đặt mật khẩu mới
POST   /api/auth/reset-password        # Cập nhật mật khẩu mới bằng OTP
GET    /api/auth/me                    # Lấy hồ sơ & thống kê học tập cá nhân
PUT    /api/auth/profile               # Cập nhật họ tên / MSSV
PUT    /api/auth/change-password       # Đổi mật khẩu khi đang đăng nhập
POST   /api/auth/avatar                # Tải ảnh đại diện (.jpg/.png/.webp <= 5 MB)
```

</details>

<details>
<summary><b>💬 Phòng học & Tin nhắn (<code>/api/rooms</code>)</b></summary>

```http
GET    /api/rooms                              # Danh sách phòng học công khai
GET    /api/rooms/my                           # Phòng học đã tham gia
GET    /api/rooms/{roomId}                     # Chi tiết phòng học
GET    /api/rooms/{roomId}/online-users        # Danh sách thành viên đang online
GET    /api/rooms/{roomId}/leaderboard         # Bảng xếp hạng điểm thi trong phòng
POST   /api/rooms                              # Tạo phòng học mới (kèm mã mời)
POST   /api/rooms/join                         # Tham gia phòng bằng mã mời
POST   /api/rooms/{roomId}/join                # Tham gia phòng theo ID
DELETE /api/rooms/{roomId}/leave               # Rời phòng học
DELETE /api/rooms/{roomId}                     # Xóa phòng (chủ phòng / Admin)

GET    /api/rooms/{roomId}/messages            # Lịch sử tin nhắn (hỗ trợ Delta Sync)
GET    /api/rooms/{roomId}/messages/pinned     # Danh sách tin nhắn đã ghim
PATCH  /api/rooms/{roomId}/messages/{id}/pin   # Ghim / bỏ ghim kiến thức
POST   /api/rooms/{roomId}/messages/{id}/reactions  # Thả cảm xúc dưới tin nhắn
POST   /api/rooms/{roomId}/messages            # Gửi tin nhắn dự phòng qua REST
```

</details>

<details>
<summary><b>📄 Học liệu PDF, Quiz, Weakness Radar & Flashcards 3D</b></summary>

```http
GET    /api/rooms/{roomId}/materials           # Danh sách tài liệu PDF của phòng
GET    /api/materials/{materialId}             # Chi tiết + nội dung tóm tắt AI
POST   /api/rooms/{roomId}/materials           # Tải lên PDF -> bóc tách & tóm tắt AI
POST   /api/materials/{materialId}/mindmap     # Sinh sơ đồ tư duy Mermaid từ PDF
DELETE /api/materials/{materialId}             # Xóa học liệu

GET    /api/rooms/{roomId}/quizzes             # Danh sách đề trắc nghiệm
POST   /api/rooms/{roomId}/quizzes/generate    # AI sinh đề Quiz (Structured Output JSON)
GET    /api/quizzes/{quizId}                   # Tải đề thi (ẩn CorrectOption/Explanation)
POST   /api/quizzes/{quizId}/submit            # Nộp bài & chấm điểm tự động thang 10
GET    /api/quizzes/my-attempts                # Lịch sử làm bài cá nhân
GET    /api/quizzes/attempts/{attemptId}       # Xem lại chi tiết từng câu & giải thích AI
POST   /api/quizzes/analyze-weakness           # Smart Weakness Radar (AI chẩn đoán 3 lỗ hổng)
POST   /api/quizzes/generate-remedial          # Tạo ngay đề Quiz vá lỗ hổng

GET    /api/rooms/{roomId}/flashcards          # Danh sách bộ thẻ 3D
POST   /api/rooms/{roomId}/flashcards/generate # AI sinh bộ thẻ ghi nhớ từ PDF
GET    /api/flashcards/decks/{deckId}          # Lấy toàn bộ thẻ trong bộ
PATCH  /api/flashcards/cards/{cardId}/mastery  # Cập nhật mức độ nhớ (Spaced Repetition)
```

</details>

<details>
<summary><b>🛡️ Quản trị Admin & Hệ thống (<code>/api/admin</code> · <code>/api/system</code>)</b></summary>

```http
GET    /api/admin/overview                           # Thống kê tổng quan & biểu đồ Token theo ngày
GET    /api/admin/users                              # Danh sách tài khoản
PATCH  /api/admin/users/{userId}/toggle-lock         # Khóa/mở khóa -> đẩy AccountLocked đá văng < 1s
GET    /api/admin/rooms                              # Quản lý toàn bộ phòng học
PATCH  /api/admin/rooms/{roomId}/status              # Đóng/mở phòng học
DELETE /api/admin/rooms/{roomId}                     # Xóa phòng học
GET    /api/admin/materials                          # Danh sách học liệu kiểm duyệt
PATCH  /api/admin/materials/{materialId}/toggle-approval  # Duyệt / ẩn học liệu PDF
DELETE /api/admin/materials/{materialId}             # Xóa học liệu vi phạm
GET    /api/admin/ai-logs                            # Nhật ký Token & độ trễ từng lượt gọi AI
GET    /api/admin/ai-status                          # Kiểm tra trạng thái & model Gemini đang hoạt động
POST   /api/admin/ai-key                             # Cập nhật nóng GEMINI_API_KEY

GET    /api/health                                   # Sức khỏe hệ thống, DB Provider & IP LAN
GET    /api/system/version                           # Phiên bản OTA hiện hành
GET    /api/system/mobile-access                     # URL & mã QR truy cập trên điện thoại
```

</details>

<details>
<summary><b>🧠 AI Microservice nội bộ (<code>127.0.0.1:8000/api/v1</code> · Header <code>X-Internal-Api-Key</code>)</b></summary>

```http
GET    /api/v1/health                  # Kiểm tra sức khỏe FastAPI (công khai)
GET    /api/v1/ai/config-status        # Model Gemini & trạng thái khóa hiện hành
POST   /api/v1/ai/config-key           # Kiểm định & cập nhật khóa API nóng
POST   /api/v1/ai/extract-pdf          # Bóc tách PDF tiếng Việt + tóm tắt học thuật
POST   /api/v1/ai/chat-assistant       # Trả lời @bot dạng JSON thường (dự phòng)
POST   /api/v1/ai/chat-assistant-stream # Streaming @bot qua Server-Sent Events (text/event-stream)
POST   /api/v1/ai/generate-quiz        # Sinh đề trắc nghiệm chuẩn Pydantic response_schema
POST   /api/v1/ai/analyze-weakness     # Chẩn đoán lỗ hổng kiến thức
POST   /api/v1/ai/generate-flashcards  # Sinh bộ thẻ ghi nhớ 2 mặt
POST   /api/v1/ai/generate-mindmap     # Sinh mã sơ đồ tư duy Mermaid flowchart TD
```

</details>

<details>
<summary><b>⚡ SignalR Hub (<code>/hubs/study-room</code> · JWT qua <code>?access_token=</code>)</b></summary>

```text
Client -> Server:  JoinRoom · LeaveRoom · SendChatMessage · SendTypingStatus · TogglePinMessage
                   StartPomodoro · PausePomodoro · ResetPomodoro · SendRoomReaction · ToggleMessageReaction
                   RequestWhiteboardState · SendDrawStroke · SendCursorMove · ClearWhiteboard

Server -> Client:  OnlineUsersUpdated · ReceiveMessage · UserTyping · MessagePinUpdated · MessageReactionsUpdated
                   BotThinking · BotStreamStart · BotStreamChunk · BotStreamComplete · BotStreamFailed
                   PomodoroStateUpdated · ReceiveRoomReaction · WorkspaceResourceUpdated
                   WhiteboardStateSynced · ReceiveDrawStroke · ReceiveCursorMove · WhiteboardCleared
                   ServerVersion (OTA) · AccountLocked (cưỡng chế đăng xuất tức thì)
```

</details>

---

<div align="center">

### 👨‍💻 Tác giả

<a href="https://github.com/Annguyen04-06"><img src="https://github.com/Annguyen04-06.png?size=120" width="64" height="64" alt="Nguyễn An" /></a>

**Nguyễn An** — [@Annguyen04-06](https://github.com/Annguyen04-06)

Nếu dự án hữu ích, hãy tặng một ⭐ để ủng hộ tác giả nhé!

<img src="docs/assets/footer-wave.svg" width="100%" alt="Smart Study Workspace — Nguyễn An — DACS4" />

</div>
