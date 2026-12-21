/**
 * Lớp HttpClient tập trung cho toàn bộ cuộc gọi REST API tới .NET 8 Backend Core.
 * - Tự động gắn Header Authorization Bearer JWT và bóc tách chuẩn ApiResponse camelCase.
 * - Tích hợp Offline-First thông minh qua offlineStore.js: tự động lưu đệm mọi dữ liệu học tập (Phòng học,
 *   Tin nhắn + @bot, Tài liệu & Tóm tắt AI, Đề Quiz, Bộ thẻ 3D Flashcards) và chuyển sang đọc từ bộ nhớ cục bộ
 *   ngay khi máy chủ tắt hoặc điện thoại mất mạng (không bao giờ gây trắng trang hay lỗi đỏ).
 */

import { APP_CONFIG, ROUTES, STORAGE_KEYS } from '../config/app.config.js';
import { appStore } from '../state/appStore.js';
import { offlineStore } from '../storage/offlineStore.js';

const DEFAULT_GET_TIMEOUT_MS = 12_000;
const DEFAULT_MUTATION_TIMEOUT_MS = 120_000;
const GATEWAY_DOWN_STATUSES = new Set([502, 503, 504]);

export class ApiError extends Error {
    constructor(message, statusCode = 400, errors = []) {
        super(message);
        this.name = 'ApiError';
        this.statusCode = statusCode;
        this.errors = errors;
    }
}

function notifyNetworkStatus(online, fromCache = false) {
    if (typeof window === 'undefined') return;
    window.dispatchEvent(new CustomEvent('ssw:network-status', {
        detail: { online, fromCache }
    }));
}

class HttpClient {
    constructor(baseUrl) {
        this._baseUrl = baseUrl.replace(/\/$/, '');
    }

    async get(endpoint, queryParams = null) {
        const url = this._buildUrl(endpoint, queryParams);
        return this._send(url, { method: 'GET' });
    }

    async post(endpoint, body = {}) {
        return this._send(this._buildUrl(endpoint), {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body)
        });
    }

    async put(endpoint, body = {}) {
        return this._send(this._buildUrl(endpoint), {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body)
        });
    }

    async patch(endpoint, body = {}) {
        return this._send(this._buildUrl(endpoint), {
            method: 'PATCH',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body)
        });
    }

    async delete(endpoint) {
        return this._send(this._buildUrl(endpoint), { method: 'DELETE' });
    }

    async upload(endpoint, formData) {
        // Không tự gán Content-Type để trình duyệt tự đính kèm multipart boundary chuẩn xác
        return this._send(this._buildUrl(endpoint), {
            method: 'POST',
            body: formData
        });
    }

    _buildUrl(endpoint, queryParams = null) {
        const cleanEndpoint = endpoint.startsWith('/') ? endpoint : `/${endpoint}`;
        const url = new URL(`${this._baseUrl}${cleanEndpoint}`);
        if (queryParams && typeof queryParams === 'object') {
            Object.entries(queryParams).forEach(([key, value]) => {
                if (value !== undefined && value !== null && value !== '') {
                    url.searchParams.append(key, String(value));
                }
            });
        }
        return url.toString();
    }

    async _tryOfflineFallback(url, method) {
        if (method !== 'GET' || !offlineStore.isCacheableUrl(url)) {
            return null;
        }
        return offlineStore.getApiResponse(url);
    }

    async _send(url, options) {
        const method = String(options.method || 'GET').toUpperCase();
        const headers = new Headers(options.headers || {});
        const token = localStorage.getItem(STORAGE_KEYS.ACCESS_TOKEN);

        if (token) {
            headers.set('Authorization', `Bearer ${token}`);
        }

        const timeoutMs = method === 'GET' ? DEFAULT_GET_TIMEOUT_MS : DEFAULT_MUTATION_TIMEOUT_MS;
        const controller = new AbortController();
        const timeoutId = globalThis.setTimeout(() => controller.abort(), timeoutMs);

        let response;
        try {
            response = await fetch(url, {
                ...options,
                headers,
                signal: controller.signal
            });
        } catch {
            globalThis.clearTimeout(timeoutId);
            notifyNetworkStatus(false, true);

            // Chuyển sang đọc bản sao JSON từ bộ nhớ cục bộ (Offline-First) thay vì ném lỗi làm vỡ trang
            const cachedPayload = await this._tryOfflineFallback(url, method);
            if (cachedPayload) {
                return cachedPayload;
            }

            throw new ApiError(
                `Đang ở Chế độ Ngoại tuyến (${APP_CONFIG.FILE_BASE_URL} chưa phản hồi). Dữ liệu mục này chưa được tải trước đó.`,
                0
            );
        } finally {
            globalThis.clearTimeout(timeoutId);
        }

        // Nếu máy chủ Reverse Proxy báo 502/503/504 khi tắt server -> cũng thử đọc dữ liệu Offline
        if (GATEWAY_DOWN_STATUSES.has(response.status)) {
            notifyNetworkStatus(false, true);
            const cachedPayload = await this._tryOfflineFallback(url, method);
            if (cachedPayload) {
                return cachedPayload;
            }
        }

        let payload = null;
        try {
            payload = await response.json();
        } catch {
            payload = null;
        }

        const isAccountLocked = (
            payload?.data?.code === 'ACCOUNT_LOCKED'
            || (Array.isArray(payload?.errors) && payload.errors.includes('ACCOUNT_LOCKED'))
            || (response.status === 403 && String(payload?.message || '').toLowerCase().includes('tạm khóa'))
        );

        if (response.status === 401 || isAccountLocked) {
            const path = window.location.pathname;
            const isAuthPage = path.includes('/auth/login.html')
                || path.includes('/auth/register.html')
                || path.includes('/auth/forgot-password.html');
            appStore.clearAuthSession();
            if (!isAuthPage) {
                const targetUrl = isAccountLocked ? `${ROUTES.LOGIN}?reason=locked` : ROUTES.LOGIN;
                window.location.replace(targetUrl);
            }
            throw new ApiError(
                payload?.message || 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.',
                response.status
            );
        }

        if (!response.ok || (payload && payload.success === false)) {
            const errMessage = payload?.message || `Yêu cầu thất bại (HTTP ${response.status}).`;
            const errList = Array.isArray(payload?.errors) ? payload.errors : [];
            throw new ApiError(errMessage, response.status, errList);
        }

        notifyNetworkStatus(true, false);

        // Tự động sao lưu JSON học thuật sau mỗi yêu cầu GET thành công
        if (method === 'GET' && payload && offlineStore.isCacheableUrl(url)) {
            offlineStore.saveApiResponse(url, payload).catch(() => {});
        }

        return payload;
    }
}

export const httpClient = new HttpClient(APP_CONFIG.API_BASE_URL);
