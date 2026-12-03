/**
 * Controller cho trang dự phòng offline.html:
 * - Gắn sự kiện nút "Thử kết nối lại ngay" (không dùng inline onclick theo quy chuẩn AGENTS.md).
 * - Tự động dò /api/health mỗi 5 giây; ngay khi máy chủ hoạt động trở lại sẽ tự động tải lại trang.
 */

import { APP_CONFIG } from '../../core/config/app.config.js';

const RETRY_INTERVAL_MS = 5000;

async function probeServerAndReload(statusEl) {
    try {
        const res = await fetch(`${APP_CONFIG.API_BASE_URL}/health?_t=${Date.now()}`, {
            method: 'GET',
            cache: 'no-store'
        });
        if (res.ok) {
            if (statusEl) {
                statusEl.textContent = 'Đã kết nối lại máy chủ! Đang tải lại ứng dụng...';
            }
            window.location.reload();
            return true;
        }
    } catch {
        // Máy chủ vẫn chưa phản hồi
    }
    return false;
}

document.addEventListener('DOMContentLoaded', () => {
    const retryBtn = document.getElementById('btn-offline-retry');
    const statusEl = document.getElementById('offline-auto-status');

    retryBtn?.addEventListener('click', async () => {
        retryBtn.disabled = true;
        if (statusEl) statusEl.textContent = 'Đang kiểm tra kết nối máy chủ...';
        const ok = await probeServerAndReload(statusEl);
        if (!ok) {
            retryBtn.disabled = false;
            if (statusEl) statusEl.textContent = 'Máy chủ chưa sẵn sàng — đang tiếp tục dò mỗi 5 giây...';
        }
    });

    window.addEventListener('online', () => probeServerAndReload(statusEl));
    window.setInterval(() => probeServerAndReload(statusEl), RETRY_INTERVAL_MS);
});
