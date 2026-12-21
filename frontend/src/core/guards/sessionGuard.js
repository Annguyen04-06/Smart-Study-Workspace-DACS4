/**
 * Bộ bảo vệ phiên đăng nhập thời gian thực (Realtime Session & Account Lock Guard):
 * - Lắng nghe sự kiện SignalR 'AccountLocked' trên MỌI trang nội bộ (Dashboard, Workspace, Hồ sơ, Quản trị).
 * - Ngay khi Quản trị viên khóa tài khoản -> xóa phiên JWT, ngắt kết nối WebSocket và đẩy người dùng
 *   về trang Đăng nhập ngay lập tức kèm thông báo rõ ràng.
 * - Có cơ chế dự phòng kiểm tra /auth/me khi tab vừa mở lại hoặc khi SignalR tạm rớt mạng.
 */

import { ROUTES } from '../config/app.config.js';
import { httpClient } from '../http/httpClient.js';
import { signalrClient } from '../realtime/signalrClient.js';
import { appStore } from '../state/appStore.js';

const FALLBACK_POLL_INTERVAL_MS = 20_000;

let isInitialized = false;
let isEvicting = false;
let unsubscribeLockEvent = null;
let fallbackTimerId = null;

async function forceLogoutLockedUser(customMessage) {
    if (isEvicting) {
        return;
    }
    isEvicting = true;

    if (fallbackTimerId) {
        clearInterval(fallbackTimerId);
        fallbackTimerId = null;
    }

    appStore.clearAuthSession();
    await signalrClient.disconnect();

    const reasonParam = encodeURIComponent(customMessage || 'Tài khoản của bạn đã bị tạm khóa bởi Quản trị viên.');
    window.location.replace(`${ROUTES.LOGIN}?reason=locked&msg=${reasonParam}`);
}

async function verifySessionWithServer() {
    const { token } = appStore.getState();
    if (!token || isEvicting) {
        return;
    }
    try {
        await httpClient.get('/auth/me');
    } catch (err) {
        // httpClient tự xử lý 401/ACCOUNT_LOCKED và chuyển hướng về login.html; bỏ qua lỗi mất mạng tạm thời (status 0)
        if (err?.statusCode === 401) {
            await forceLogoutLockedUser(err.message);
        }
    }
}

/**
 * Khởi chạy giám sát khóa tài khoản tức thì.
 * @param {{ manageConnection?: boolean }} options - true với Dashboard/Profile/Admin; false với Workspace (tự quản lý joinRoom).
 */
export function initSessionGuard({ manageConnection = true } = {}) {
    if (isInitialized) {
        return;
    }
    isInitialized = true;

    const { token } = appStore.getState();
    if (!token) {
        return;
    }

    unsubscribeLockEvent = signalrClient.on('AccountLocked', (payload) => {
        forceLogoutLockedUser(payload?.message);
    });

    if (manageConnection && window.signalR) {
        signalrClient.connect().catch(() => {
            // Sẽ có cơ chế fallback /auth/me bên dưới nếu tạm thời không mở được WebSocket
        });
    }

    // Kiểm tra lại trạng thái tài khoản mỗi khi người dùng mở lại tab/ứng dụng điện thoại
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible') {
            if (manageConnection && window.signalR && !signalrClient.isConnected()) {
                signalrClient.connect().catch(() => {});
            }
            verifySessionWithServer();
        }
    });

    // Nhịp kiểm tra dự phòng chỉ chạy HTTP khi WebSocket không ở trạng thái Connected
    fallbackTimerId = window.setInterval(() => {
        if (document.visibilityState !== 'visible') {
            return;
        }
        if (!signalrClient.isConnected()) {
            verifySessionWithServer();
        }
    }, FALLBACK_POLL_INTERVAL_MS);

    window.addEventListener('beforeunload', () => {
        unsubscribeLockEvent?.();
        if (fallbackTimerId) {
            clearInterval(fallbackTimerId);
            fallbackTimerId = null;
        }
    }, { once: true });
}
