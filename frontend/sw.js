/**
 * Smart Study Workspace - Progressive Web App Service Worker (Offline-First & OTA Auto-Sync v6)
 * Chiến lược:
 * - API REST (/api/...), SignalR (/hubs/...), Swagger và version.json:
 *   Network-Only tại tầng SW để lớp HttpClient + offlineStore.js tự xử lý bộ đệm JSON theo từng tài khoản.
 * - Tài nguyên giao diện cùng origin (HTML, JS, CSS, ảnh, icons):
 *   Network-First with Cache Fallback (an toàn tuyệt đối cho navigation request mode='navigate';
 *   tự chuyển sang bản đệm khi mất mạng, timeout hoặc gặp 502/503/530 từ proxy/tunnel).
 * - Thư viện CDN cốt lõi (Tailwind, KaTeX, Highlight.js, SignalR, Chart.js, Google Fonts):
 *   Stale-While-Revalidate trong cache riêng để khi tải lại trang lúc mất mạng giao diện vẫn nguyên vẹn.
 */

const CACHE_VERSION = 'v7';
const CACHE_NAME = `smartstudy-cache-${CACHE_VERSION}`;
const CDN_CACHE_NAME = `smartstudy-cdn-${CACHE_VERSION}`;
const NETWORK_TIMEOUT_MS = 4000;

const NETWORK_ONLY_PATH_SEGMENTS = ['/api/', '/hubs/', '/swagger', '/version.json'];
const CACHEABLE_CDN_HOSTS = new Set([
    'cdn.tailwindcss.com',
    'cdn.jsdelivr.net',
    'cdnjs.cloudflare.com',
    'fonts.googleapis.com',
    'fonts.gstatic.com'
]);

const STATIC_ASSETS = [
    './',
    './index.html',
    './offline.html',
    './manifest.webmanifest',
    './pages/auth/login.html',
    './pages/auth/register.html',
    './pages/auth/forgot-password.html',
    './pages/student/dashboard.html',
    './pages/student/workspace.html',
    './pages/student/profile.html',
    './src/assets/icons/icon.svg',
    './src/assets/icons/favicon.png',
    './src/assets/icons/apple-touch-icon.png',
    './src/assets/icons/icon-192.png',
    './src/assets/icons/icon-512.png',
    './src/assets/styles/variables.css',
    './src/assets/styles/components.css',
    './src/assets/styles/animations.css',
    './src/assets/styles/mobile-native.css',
    './src/core/config/app.config.js',
    './src/core/http/httpClient.js',
    './src/core/realtime/signalrClient.js',
    './src/core/state/appStore.js',
    './src/core/guards/routeGuard.js',
    './src/core/guards/sessionGuard.js',
    './src/core/sync/otaUpdater.service.js',
    './src/core/storage/offlineDb.service.js',
    './src/core/storage/offlineStore.js',
    './src/shared/utils/dom.utils.js',
    './src/shared/utils/spotlight.utils.js',
    './src/shared/utils/touchGesture.utils.js',
    './src/shared/components/toast.component.js',
    './src/shared/components/navbar.component.js',
    './src/shared/components/serverHealth.component.js',
    './src/shared/components/mobileAccess.api.js',
    './src/shared/components/mobileAccessQr.component.js',
    './src/shared/components/mobileAccessQr.view.js',
    './src/shared/components/notification.service.js',
    './src/shared/components/bottomSheet.component.js',
    './src/shared/components/pwaInstallGuide.view.js',
    './src/shared/components/pwaInstaller.component.js',
    './src/shared/components/mobileWorkspaceNav.component.js'
];

const OFFLINE_PAGE_URL = new URL('./offline.html', self.registration.scope).href;

self.addEventListener('install', (event) => {
    event.waitUntil((async () => {
        const cache = await caches.open(CACHE_NAME);
        await Promise.allSettled(STATIC_ASSETS.map((asset) => cache.add(asset)));
        await self.skipWaiting();
    })());
});

const LEGACY_PRE_OTA_CACHES = new Set([
    'smartstudy-cache-v1',
    'smartstudy-cache-v2',
    'smartstudy-cache-v3',
    'smartstudy-cache-v4',
    'smartstudy-cache-v5',
    'smartstudy-cache-v6'
]);

self.addEventListener('activate', (event) => {
    event.waitUntil((async () => {
        const activeCaches = new Set([CACHE_NAME, CDN_CACHE_NAME]);
        const staleCacheNames = (await caches.keys()).filter((name) => !activeCaches.has(name));
        await Promise.all(staleCacheNames.map((name) => caches.delete(name)));
        await self.clients.claim();

        if (staleCacheNames.some((name) => LEGACY_PRE_OTA_CACHES.has(name))) {
            const windowClients = await self.clients.matchAll({ type: 'window' });
            await Promise.all(windowClients.map((client) => client.navigate(client.url).catch(() => null)));
        }
    })());
});

self.addEventListener('message', (event) => {
    const data = event.data;
    if (!data || typeof data !== 'object') {
        return;
    }

    if (data.type === 'SKIP_WAITING') {
        self.skipWaiting();
        return;
    }

    if (data.type === 'FORCE_SYNC_UPDATE') {
        event.waitUntil(
            caches.keys()
                .then((names) => Promise.all(names.map((name) => caches.delete(name))))
                .then(() => self.skipWaiting())
                .then(() => self.clients.matchAll({ type: 'window', includeUncontrolled: true }))
                .then((clients) => {
                    clients.forEach((client) => {
                        client.postMessage({ type: 'SYNC_CACHE_CLEARED', cacheVersion: CACHE_VERSION });
                    });
                })
        );
    }
});

function isNetworkOnlyRequest(url) {
    return NETWORK_ONLY_PATH_SEGMENTS.some((segment) => url.pathname.includes(segment));
}

function saveToCache(cacheName, cacheKeyRequest, response) {
    if (response && (response.status === 200 || response.type === 'opaque')) {
        const copy = response.clone();
        caches.open(cacheName).then((cache) => cache.put(cacheKeyRequest, copy)).catch(() => {});
    }
    return response;
}

async function findCachedAsset(request, isNavigation) {
    const exactMatch = await caches.match(request);
    if (exactMatch) {
        return exactMatch;
    }
    if (isNavigation) {
        const cleanUrl = new URL(request.url);
        cleanUrl.search = '';
        const noSearchMatch = await caches.match(cleanUrl.href, { ignoreSearch: true });
        if (noSearchMatch) {
            return noSearchMatch;
        }
        if (cleanUrl.pathname === '/' || cleanUrl.pathname.endsWith('/')) {
            const indexMatch = await caches.match(new URL('./index.html', self.registration.scope).href);
            if (indexMatch) {
                return indexMatch;
            }
        }
    }
    return null;
}

/**
 * Network-First with Cache Fallback an toàn chuẩn Fetch Spec:
 * - Với điều hướng trang (mode === 'navigate'), tạo Request mới từ request.url (không copy mode='navigate' để tránh TypeError trên Chrome).
 * - Nếu gặp lỗi mạng, timeout hoặc HTTP 5xx (502/503/530) -> trả ngay bản HTML/JS đã lưu trong Cache để Offline-First hoạt động!
 */
async function networkFirst(request, { isNavigation }) {
    const cachedResponse = await findCachedAsset(request, isNavigation);

    const freshRequest = isNavigation
        ? new Request(request.url, { cache: 'no-store', credentials: 'same-origin' })
        : new Request(request.url, { cache: 'no-store', credentials: request.credentials });

    const cacheKey = isNavigation ? new URL(request.url).pathname : request;

    const networkPromise = fetch(freshRequest).then((response) => {
        if (!response.ok && response.status >= 500) {
            throw new Error(`Upstream HTTP ${response.status}`);
        }
        return saveToCache(CACHE_NAME, cacheKey, response);
    });
    networkPromise.catch(() => {});

    try {
        if (!cachedResponse) {
            return await networkPromise;
        }
        const timeoutPromise = new Promise((resolve) => {
            setTimeout(() => resolve(cachedResponse), NETWORK_TIMEOUT_MS);
        });
        return await Promise.race([networkPromise, timeoutPromise]);
    } catch {
        if (cachedResponse) {
            return cachedResponse;
        }
        if (isNavigation) {
            const offlinePage = await caches.match(OFFLINE_PAGE_URL);
            if (offlinePage) {
                return offlinePage;
            }
        }
        return Response.error();
    }
}

/**
 * Stale-While-Revalidate cho các thư viện CDN giao diện (Tailwind, KaTeX, Highlight.js, SignalR).
 */
async function staleWhileRevalidateCdn(request) {
    const cached = await caches.match(request);
    const networkPromise = fetch(request)
        .then((response) => saveToCache(CDN_CACHE_NAME, request, response))
        .catch(() => null);

    if (cached) {
        return cached;
    }
    const fresh = await networkPromise;
    return fresh || Response.error();
}

self.addEventListener('fetch', (event) => {
    const { request } = event;
    if (request.method !== 'GET') {
        return;
    }

    const url = new URL(request.url);

    if (url.origin !== self.location.origin) {
        if (CACHEABLE_CDN_HOSTS.has(url.hostname)) {
            event.respondWith(staleWhileRevalidateCdn(request));
        }
        return;
    }

    if (isNetworkOnlyRequest(url)) {
        return;
    }

    event.respondWith(networkFirst(request, { isNavigation: request.mode === 'navigate' }));
});
