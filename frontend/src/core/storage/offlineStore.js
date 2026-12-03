/**
 * Bộ lưu trữ đệm Ngoại tuyến Thông minh (Offline-First JSON Cache Store).
 * Tự động sao lưu các bản phản hồi JSON của phòng học, lịch sử tin nhắn + @bot, tài liệu & tóm tắt AI,
 * đề thi trắc nghiệm Quizzes và bộ thẻ 3D Flashcards vào IndexedDB (kèm lớp dự phòng localStorage).
 * Khi máy chủ tắt hoặc điện thoại mất mạng, HttpClient và các Controller tự động đọc lại dữ liệu mới nhất
 * để sinh viên tiếp tục ôn tập mượt mà không bao giờ văng lỗi đỏ hay trắng trang.
 */

import { STORAGE_KEYS } from '../config/app.config.js';

const CACHE_DB_NAME = 'SmartStudyOfflineStoreDb';
const CACHE_DB_VERSION = 1;
const API_CACHE_STORE = 'apiResponses';
const CHAT_HISTORY_STORE = 'chatHistories';
const LOCAL_FALLBACK_PREFIX = 'ssw_offcache_v1:';
const MAX_LOCAL_FALLBACK_CHARS = 120_000;

// Các đường dẫn API học thuật cần tự động sao lưu ngoại tuyến
const CACHEABLE_API_PATTERNS = [
    /^\/api\/rooms(\/\d+)?$/i,
    /^\/api\/rooms\/my$/i,
    /^\/api\/rooms\/\d+\/messages(\/pinned)?$/i,
    /^\/api\/rooms\/\d+\/materials$/i,
    /^\/api\/rooms\/\d+\/quizzes$/i,
    /^\/api\/rooms\/\d+\/flashcards$/i,
    /^\/api\/rooms\/\d+\/leaderboard$/i,
    /^\/api\/quizzes\/\d+$/i,
    /^\/api\/quizzes\/my-attempts$/i,
    /^\/api\/quizzes\/attempts\/\d+$/i,
    /^\/api\/flashcards\/decks\/\d+$/i,
    /^\/api\/auth\/me$/i
];

let dbPromise = null;

function getCurrentUserScope() {
    try {
        const raw = globalThis.localStorage?.getItem(STORAGE_KEYS.CURRENT_USER);
        if (!raw) return 'guest';
        const parsed = JSON.parse(raw);
        return parsed?.id ? `u${parsed.id}` : 'guest';
    } catch {
        return 'guest';
    }
}

function openCacheDb() {
    if (typeof window === 'undefined' || !('indexedDB' in window)) {
        return Promise.resolve(null);
    }
    if (dbPromise) {
        return dbPromise;
    }

    dbPromise = new Promise((resolve) => {
        try {
            const request = window.indexedDB.open(CACHE_DB_NAME, CACHE_DB_VERSION);
            request.onupgradeneeded = (event) => {
                const db = event.target.result;
                if (!db.objectStoreNames.contains(API_CACHE_STORE)) {
                    db.createObjectStore(API_CACHE_STORE, { keyPath: 'cacheKey' });
                }
                if (!db.objectStoreNames.contains(CHAT_HISTORY_STORE)) {
                    db.createObjectStore(CHAT_HISTORY_STORE, { keyPath: 'roomKey' });
                }
            };
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => resolve(null);
        } catch {
            resolve(null);
        }
    });

    return dbPromise;
}

async function idbPut(storeName, record) {
    const db = await openCacheDb();
    if (!db) return false;
    return new Promise((resolve) => {
        try {
            const tx = db.transaction(storeName, 'readwrite');
            tx.objectStore(storeName).put(record);
            tx.oncomplete = () => resolve(true);
            tx.onerror = () => resolve(false);
            tx.onabort = () => resolve(false);
        } catch {
            resolve(false);
        }
    });
}

async function idbGet(storeName, key) {
    const db = await openCacheDb();
    if (!db) return null;
    return new Promise((resolve) => {
        try {
            const tx = db.transaction(storeName, 'readonly');
            const req = tx.objectStore(storeName).get(key);
            req.onsuccess = () => resolve(req.result || null);
            req.onerror = () => resolve(null);
        } catch {
            resolve(null);
        }
    });
}

function saveToLocalFallback(key, value) {
    try {
        const serialized = JSON.stringify(value);
        if (serialized.length <= MAX_LOCAL_FALLBACK_CHARS) {
            globalThis.localStorage?.setItem(`${LOCAL_FALLBACK_PREFIX}${key}`, serialized);
        }
    } catch {
        // Vượt giới hạn dung lượng localStorage -> bỏ qua vì đã có IndexedDB làm tầng chính
    }
}

function readFromLocalFallback(key) {
    try {
        const raw = globalThis.localStorage?.getItem(`${LOCAL_FALLBACK_PREFIX}${key}`);
        return raw ? JSON.parse(raw) : null;
    } catch {
        return null;
    }
}

export const offlineStore = {
    /**
     * Kiểm tra một URL GET có thuộc nhóm dữ liệu học tập được phép lưu đệm ngoại tuyến hay không.
     */
    isCacheableUrl(fullUrl) {
        try {
            const parsed = new URL(fullUrl);
            const path = parsed.pathname.replace(/\/+$/, '');
            return CACHEABLE_API_PATTERNS.some((regex) => regex.test(path));
        } catch {
            return false;
        }
    },

    /**
     * Tạo khóa chuẩn hóa gắn theo người dùng hiện tại (bỏ tham số chống cache _t, sắp xếp query params).
     */
    buildCacheKey(fullUrl) {
        const parsed = new URL(fullUrl);
        const params = new URLSearchParams(parsed.search);
        params.delete('_t');

        const sortedEntries = Array.from(params.entries()).sort(([a], [b]) => a.localeCompare(b));
        const normalizedQuery = new URLSearchParams(sortedEntries).toString();
        const normalizedPath = parsed.pathname.replace(/\/+$/, '');
        return `${getCurrentUserScope()}:${normalizedPath}${normalizedQuery ? `?${normalizedQuery}` : ''}`;
    },

    /**
     * Lưu bản sao JSON phản hồi thành công từ Backend Core.
     */
    async saveApiResponse(fullUrl, payload) {
        if (!payload || !this.isCacheableUrl(fullUrl)) {
            return;
        }
        const cacheKey = this.buildCacheKey(fullUrl);
        const record = {
            cacheKey,
            url: fullUrl,
            payload,
            cachedAt: Date.now()
        };

        await idbPut(API_CACHE_STORE, record);
        saveToLocalFallback(cacheKey, record);
    },

    /**
     * Đọc bản sao JSON gần nhất khi mất kết nối máy chủ.
     */
    async getApiResponse(fullUrl) {
        if (!this.isCacheableUrl(fullUrl)) {
            return null;
        }
        const cacheKey = this.buildCacheKey(fullUrl);
        const idbRecord = await idbGet(API_CACHE_STORE, cacheKey);
        if (idbRecord?.payload) {
            return {
                ...idbRecord.payload,
                _fromOfflineCache: true,
                _cachedAt: idbRecord.cachedAt
            };
        }

        const localRecord = readFromLocalFallback(cacheKey);
        if (localRecord?.payload) {
            return {
                ...localRecord.payload,
                _fromOfflineCache: true,
                _cachedAt: localRecord.cachedAt
            };
        }

        return null;
    },

    /**
     * Lưu lịch sử tin nhắn (bao gồm cả câu trả lời @bot) theo từng phòng học để xem lại hoàn chỉnh khi Offline.
     */
    async saveRoomChatHistory(roomId, messages = []) {
        if (!roomId || !Array.isArray(messages)) {
            return;
        }
        // Giữ tối đa 120 tin nhắn gần nhất theo thứ tự thời gian tăng dần
        const dedupMap = new Map();
        for (const msg of messages) {
            if (msg?.id !== undefined && msg?.id !== null) {
                dedupMap.set(Number(msg.id), msg);
            }
        }
        const sorted = Array.from(dedupMap.values())
            .sort((a, b) => Number(a.id) - Number(b.id))
            .slice(-120);

        const roomKey = `${getCurrentUserScope()}:room:${Number(roomId)}`;
        const record = {
            roomKey,
            roomId: Number(roomId),
            messages: sorted,
            updatedAt: Date.now()
        };

        await idbPut(CHAT_HISTORY_STORE, record);
        saveToLocalFallback(`chat:${roomKey}`, record);
    },

    /**
     * Gộp thêm 1 tin nhắn mới (hoặc câu trả lời @bot vừa nhận) vào bộ nhớ đệm hội thoại của phòng.
     */
    async appendRoomChatMessage(roomId, message) {
        if (!roomId || !message?.id) {
            return;
        }
        const existing = await this.getRoomChatHistory(roomId);
        existing.push(message);
        await this.saveRoomChatHistory(roomId, existing);
    },

    async getRoomChatHistory(roomId) {
        if (!roomId) return [];
        const roomKey = `${getCurrentUserScope()}:room:${Number(roomId)}`;
        const record = (await idbGet(CHAT_HISTORY_STORE, roomKey)) || readFromLocalFallback(`chat:${roomKey}`);
        return Array.isArray(record?.messages) ? record.messages : [];
    }
};
