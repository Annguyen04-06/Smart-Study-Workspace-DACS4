/**
 * Smart Study Workspace - Universal Dynamic Origin Configuration.
 * Cấu hình trung tâm của tầng Frontend (API URLs, SignalR Hub, File Storage & Routes).
 *
 * Cơ chế tự động phát hiện môi trường thông minh (loại bỏ hoàn toàn lỗi localhost cứng trên điện thoại):
 * 1. Ưu tiên cao nhất: localStorage.getItem('CUSTOM_API_URL') nếu người dùng chủ động ghi đè URL Cloud Backend.
 * 2. Môi trường Cloud (HTTPS hoặc tên miền công khai khác mạng nội bộ):
 *    - Nếu chạy All-in-One trên cùng tên miền HTTPS (Render.com, Cloudflare Tunnel, VPS Caddy) -> dùng chính window.location.origin.
 *    - Nếu deploy tách rời trên static host (GitHub Pages / Netlify / Vercel) -> dùng DEFAULT_CLOUD_API_URL đã cấu hình.
 * 3. Môi trường mạng LAN hoặc Local (localhost, 127.0.0.1, 192.168.x.x, 10.x.x.x, 172.x.x.x, 26.x.x.x):
 *    - Tự động ghép http://${window.location.hostname}:5000 cho API_BASE_URL và /hubs/study-room cho HUB_URL
 *      để mở từ điện thoại qua cổng 5500 (Live Server / Static Server) hay cổng 5000 (Backend) đều kết nối chuẩn xác.
 */

export const CUSTOM_API_URL_KEY = 'CUSTOM_API_URL';

// URL Cloud Backend mặc định khi triển khai Frontend tĩnh độc lập trên Hosting riêng (ví dụ https://annguyen04it.id.vn).
// Để trống ('') nếu dùng chế độ All-in-One cùng tên miền trên Render.com / Subdomain CNAME.
export const DEFAULT_CLOUD_API_URL = 'https://smartstudy-api-bcfc.onrender.com';
const BACKEND_LOCAL_PORT = '5000';

/**
 * Kiểm tra hostname có thuộc mạng Local / LAN nội bộ hay không.
 */
export function isLocalOrLanHostname(hostname) {
    const host = String(hostname || '').trim().toLowerCase();
    if (!host) {
        return true;
    }
    return host === 'localhost'
        || host === '127.0.0.1'
        || host === '::1'
        || host === '[::1]'
        || host.startsWith('192.168.')
        || host.startsWith('10.')
        || host.startsWith('172.')
        || host.startsWith('26.')
        || host.endsWith('.local');
}

function normalizeOriginUrl(rawUrl) {
    const cleaned = String(rawUrl || '').trim().replace(/\/+$/, '');
    if (!cleaned || !/^https?:\/\/[^/\s]+/i.test(cleaned)) {
        return '';
    }
    return cleaned.replace(/\/api$/i, '');
}

export function getCustomApiUrl() {
    try {
        return normalizeOriginUrl(globalThis.localStorage?.getItem(CUSTOM_API_URL_KEY));
    } catch {
        return '';
    }
}

export function setCustomApiUrl(url) {
    try {
        const normalized = normalizeOriginUrl(url);
        if (normalized) {
            globalThis.localStorage?.setItem(CUSTOM_API_URL_KEY, normalized);
        } else {
            globalThis.localStorage?.removeItem(CUSTOM_API_URL_KEY);
        }
        return normalized;
    } catch {
        return '';
    }
}

const resolveBackendBaseOrigin = () => {
    // 0. Cho phép liên kết nhanh Cloud Backend qua tham số ?api=https://... trên trình duyệt / điện thoại
    try {
        const searchParams = new URLSearchParams(globalThis.location?.search || '');
        const queryApiUrl = normalizeOriginUrl(searchParams.get('api'));
        if (queryApiUrl) {
            setCustomApiUrl(queryApiUrl);
            return queryApiUrl;
        }
    } catch {
        // Bỏ qua nếu môi trường thực thi không có location.search
    }

    // 1. Ghi đè nhanh qua localStorage.getItem('CUSTOM_API_URL')
    const customOverride = getCustomApiUrl();
    if (customOverride) {
        return customOverride;
    }

    const { protocol, hostname, origin } = globalThis.location;
    const lowerHost = String(hostname || '').toLowerCase();

    // 2. Môi trường Cloud (HTTPS hoặc tên miền công khai như annguyen04it.id.vn / onrender.com)
    if (protocol === 'https:' || !isLocalOrLanHostname(lowerHost)) {
        const configuredCloudOrigin = normalizeOriginUrl(DEFAULT_CLOUD_API_URL);
        if (configuredCloudOrigin && origin !== configuredCloudOrigin) {
            return configuredCloudOrigin;
        }
        return configuredCloudOrigin && protocol === 'file:'
            ? configuredCloudOrigin
            : origin;
    }

    // 3. Môi trường Local hoặc mạng LAN (localhost, 127.0.0.1, 192.168.x.x, 10.x.x.x, 172.x.x.x)
    return `http://${hostname}:${BACKEND_LOCAL_PORT}`;
};

export const BASE_ORIGIN = resolveBackendBaseOrigin();
export const API_BASE_URL = `${BASE_ORIGIN}/api`;
export const HUB_URL = `${BASE_ORIGIN}/hubs/study-room`;
export const FILE_BASE_URL = BASE_ORIGIN;

const resolvedFrontendRoot = new URL('../../../', import.meta.url).pathname.replace(/\/$/, '');

export const STORAGE_KEYS = Object.freeze({
    ACCESS_TOKEN: 'ssw_access_token',
    CURRENT_USER: 'ssw_current_user',
    TOKEN_EXPIRES_AT: 'ssw_token_expires_at'
});

export const ROUTES = Object.freeze({
    LANDING: `${resolvedFrontendRoot}/index.html`,
    LOGIN: `${resolvedFrontendRoot}/pages/auth/login.html`,
    REGISTER: `${resolvedFrontendRoot}/pages/auth/register.html`,
    FORGOT_PASSWORD: `${resolvedFrontendRoot}/pages/auth/forgot-password.html`,
    STUDENT_DASHBOARD: `${resolvedFrontendRoot}/pages/student/dashboard.html`,
    STUDENT_WORKSPACE: `${resolvedFrontendRoot}/pages/student/workspace.html`,
    STUDENT_PROFILE: `${resolvedFrontendRoot}/pages/student/profile.html`,
    ADMIN_DASHBOARD: `${resolvedFrontendRoot}/pages/admin/dashboard.html`
});

export const APP_CONFIG = Object.freeze({
    APP_NAME: 'Smart Study Workspace',
    BASE_ORIGIN,
    API_BASE_URL,
    HUB_URL,
    FILE_BASE_URL,
    FRONTEND_ROOT: resolvedFrontendRoot,
    ROUTES
});

/**
 * Ghép đường dẫn tương đối từ Backend (ví dụ /uploads/materials/abc.pdf) thành URL tuyệt đối.
 */
export function resolveBackendFileUrl(relativeOrFullUrl) {
    if (!relativeOrFullUrl) {
        return '';
    }
    if (/^https?:\/\//i.test(relativeOrFullUrl)) {
        return relativeOrFullUrl;
    }
    const cleanPath = relativeOrFullUrl.startsWith('/') ? relativeOrFullUrl : `/${relativeOrFullUrl}`;
    return `${FILE_BASE_URL}${cleanPath}`;
}

/**
 * Xây dựng URL mở không gian học tập 3 cột của một phòng học cụ thể.
 */
export function buildWorkspaceUrl(roomId) {
    return `${ROUTES.STUDENT_WORKSPACE}?roomId=${encodeURIComponent(roomId)}`;
}

export default APP_CONFIG;
