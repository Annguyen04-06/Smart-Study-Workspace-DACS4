/**
 * Component quản lý Progressive Web App (PWA) Cài đặt 1 chạm:
 * 1. Đăng ký bắt sự kiện `beforeinstallprompt` NGAY Ở TOP-LEVEL MODULE (trước DOMContentLoaded)
 *    để KHÔNG BAO GIỜ bỏ lỡ lời mời cài đặt gốc của Chrome/Edge trên Android, Windows và macOS.
 * 2. Bấm nút "Tải App":
 *    - Nếu đã có `deferredPrompt`: bật ngay hộp thoại Cài đặt 1 chạm của hệ điều hành!
 *    - Nếu đang mở qua HTTP mạng LAN (!isSecureContext) và máy chủ có link HTTPS Tunnel hoạt động:
 *      chuyển thẳng sang bản HTTPS để bật cài đặt 1 chạm ngay lập tức.
 *    - Nếu trên iPhone/iPad (Safari): mở hướng dẫn trực quan 2 bước Chia sẻ -> Thêm vào MH chính.
 *    - Trường hợp khác (đã cài sẵn hoặc trình duyệt không hỗ trợ): mở hướng dẫn ngắn gọn kèm nút mở Mã QR.
 */

import { APP_CONFIG } from '../../core/config/app.config.js';
import { closeBottomSheet, openBottomSheet } from './bottomSheet.component.js';
import { mobileAccessApi } from './mobileAccess.api.js';
import { openMobileQrModal } from './mobileAccessQr.component.js';
import {
    renderInstallButtonContent,
    renderIosInstallGuide,
    renderManualInstallGuide
} from './pwaInstallGuide.view.js';
import { toast } from './toast.component.js';

const INSTALL_SLOT_ID = 'pwa-install-container';
const INSTALL_BUTTON_CLASS = 'pwa-install-btn';

let deferredPrompt = null;
let isInitialized = false;
let hasInstalledInSession = false;
let swRegistered = false;

/**
 * Kiểm tra ứng dụng hiện có đang chạy ở chế độ Standalone (đã cài đặt) không.
 */
export function isPwaInstalled() {
    return hasInstalledInSession
        || window.matchMedia('(display-mode: standalone)').matches
        || window.matchMedia('(display-mode: fullscreen)').matches
        || window.navigator.standalone === true;
}

/**
 * Nhận diện iPhone / iPad (kể cả iPadOS 13+ giả lập User-Agent của macOS).
 */
export function isIosDevice() {
    const userAgent = navigator.userAgent || '';
    const isIphoneOrIpad = /iPad|iPhone|iPod/.test(userAgent);
    const isIpadOsDesktopMode = navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1;
    return isIphoneOrIpad || isIpadOsDesktopMode;
}

function isIosSafariBrowser() {
    return isIosDevice() && !/CriOS|FxiOS|EdgiOS|OPiOS|GSA/i.test(navigator.userAgent || '');
}

function isAndroidDevice() {
    return /Android/i.test(navigator.userAgent || '');
}

function resolveServiceWorkerUrl() {
    return `${APP_CONFIG.FRONTEND_ROOT}/sw.js`;
}

function registerServiceWorker(swPath = null) {
    if (swRegistered || !('serviceWorker' in navigator) || !window.isSecureContext) {
        return;
    }
    swRegistered = true;

    const doRegister = () => {
        navigator.serviceWorker.register(swPath || resolveServiceWorkerUrl())
            .then((registration) => {
                console.log('[PWA] Service Worker đăng ký thành công:', registration.scope);
            })
            .catch((error) => {
                swRegistered = false;
                console.warn('[PWA] Đăng ký Service Worker thất bại:', error);
            });
    };

    if (document.readyState === 'complete' || document.readyState === 'interactive') {
        doRegister();
    } else {
        window.addEventListener('DOMContentLoaded', doRegister, { once: true });
    }
}

function removeInstallButtons() {
    document.querySelectorAll(`.${INSTALL_BUTTON_CLASS}`).forEach((btn) => btn.remove());
}

function updateInstallButtonsAppearance() {
    document.querySelectorAll(`.${INSTALL_BUTTON_CLASS}`).forEach((btn) => {
        btn.innerHTML = renderInstallButtonContent({ isOneTapReady: Boolean(deferredPrompt) });
        if (deferredPrompt) {
            btn.title = 'Cài đặt 1 chạm Smart Study Workspace ngay lập tức';
        }
    });
}

// Bắt beforeinstallprompt NGAY TẠI TOP-LEVEL MODULE (trước DOMContentLoaded) để không bao giờ bị lỡ sự kiện!
if (typeof window !== 'undefined') {
    window.addEventListener('beforeinstallprompt', (event) => {
        event.preventDefault();
        deferredPrompt = event;
        mountPwaInstallButton();
        updateInstallButtonsAppearance();
    });

    window.addEventListener('appinstalled', () => {
        deferredPrompt = null;
        hasInstalledInSession = true;
        removeInstallButtons();
        closeBottomSheet();
        toast.success('Đã cài đặt Smart Study Workspace thành công vào thiết bị của bạn!');
    });

    registerServiceWorker();
}

function buildHttpsDeepLink(httpsOrigin) {
    const { pathname, search } = window.location;
    const frontendRoot = APP_CONFIG.FRONTEND_ROOT || '';
    const relativePath = frontendRoot && pathname.startsWith(frontendRoot)
        ? pathname.slice(frontendRoot.length)
        : pathname;
    return `${httpsOrigin.replace(/\/$/, '')}${relativePath || '/'}${search}`;
}

async function resolveActiveHttpsUpgradeUrl() {
    if (window.location.protocol === 'https:') {
        return null;
    }
    try {
        const info = await mobileAccessApi.getMobileAccess();
        if (info?.isTunnelActive && info?.publicHttpsUrl) {
            return buildHttpsDeepLink(info.publicHttpsUrl);
        }
    } catch {
        // Không lấy được link HTTPS
    }
    return null;
}

async function promptNativeInstall() {
    const promptEvent = deferredPrompt;
    if (!promptEvent) {
        return false;
    }
    try {
        await promptEvent.prompt();
    } catch (error) {
        console.warn('[PWA] Không mở được hộp thoại cài đặt gốc:', error);
        return false;
    }
    deferredPrompt = null;
    updateInstallButtonsAppearance();

    const { outcome } = await promptEvent.userChoice;
    if (outcome === 'accepted') {
        toast.success('Đang cài đặt Smart Study Workspace vào thiết bị của bạn...');
    } else {
        toast.info('Bạn có thể bấm lại nút "Tải App" bất cứ lúc nào để cài đặt.');
    }
    return true;
}

function openIosInstallGuide(httpsUpgradeUrl = null) {
    openBottomSheet({
        title: 'Cài Smart Study lên iPhone / iPad',
        subtitle: 'Chỉ 2 bước — không cần App Store',
        contentHtml: renderIosInstallGuide({
            isSafari: isIosSafariBrowser(),
            isSecureContext: window.isSecureContext,
            httpsUpgradeUrl
        })
    });
}

function openManualInstallGuide(httpsUpgradeUrl = null) {
    openBottomSheet({
        title: 'Cài đặt Smart Study Workspace',
        subtitle: httpsUpgradeUrl
            ? 'Chuyển sang bản HTTPS để bật cài đặt 1 chạm ngay'
            : 'Cài nhanh chỉ với 1 bước từ trình duyệt',
        contentHtml: renderManualInstallGuide({
            isAndroid: isAndroidDevice(),
            isSecureContext: window.isSecureContext,
            httpsUpgradeUrl
        })
    });
}

async function handleInstallClick(event) {
    const btn = event?.currentTarget;

    // 1. Trình duyệt đã sẵn sàng cài 1 chạm -> bật hộp thoại cài đặt gốc NGAY LẬP TỨC!
    if (deferredPrompt) {
        const prompted = await promptNativeInstall();
        if (prompted) return;
    }

    // 2. Nếu vừa tải trang & đang trên Secure Context (HTTPS / localhost), chờ tối đa 600ms xem sự kiện có kịp tới không
    if (window.isSecureContext && !isIosDevice()) {
        if (btn) btn.disabled = true;
        await new Promise((resolve) => window.setTimeout(resolve, 450));
        if (btn) btn.disabled = false;
        if (deferredPrompt) {
            const prompted = await promptNativeInstall();
            if (prompted) return;
        }
    }

    // 3. Nếu đang mở qua HTTP mạng LAN trên điện thoại/máy tính và có link HTTPS Tunnel -> chuyển sang HTTPS để cài 1 chạm!
    const httpsUpgradeUrl = !window.isSecureContext ? await resolveActiveHttpsUpgradeUrl() : null;
    if (httpsUpgradeUrl && isAndroidDevice()) {
        toast.info('Đang chuyển sang bản HTTPS để bật cài đặt App 1 chạm...');
        window.location.href = httpsUpgradeUrl;
        return;
    }

    if (isIosDevice()) {
        openIosInstallGuide(httpsUpgradeUrl);
        return;
    }

    openManualInstallGuide(httpsUpgradeUrl);
}

function createInstallButton() {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = `${INSTALL_BUTTON_CLASS} group relative inline-flex items-center gap-1.5 whitespace-nowrap rounded-xl border border-indigo-400/30 bg-gradient-to-r from-indigo-600 to-violet-600 px-2.5 sm:px-3 py-1.5 text-xs font-bold text-white shadow-md shadow-indigo-500/25 hover:from-indigo-500 hover:to-violet-500 hover:shadow-indigo-500/40 transition-all duration-200`;
    btn.title = deferredPrompt
        ? 'Cài đặt 1 chạm Smart Study Workspace ngay lập tức'
        : 'Cài đặt Smart Study Workspace như một ứng dụng trên thiết bị';
    btn.setAttribute('aria-label', 'Tải ứng dụng Smart Study Workspace');
    btn.innerHTML = renderInstallButtonContent({ isOneTapReady: Boolean(deferredPrompt) });
    btn.addEventListener('click', handleInstallClick);
    return btn;
}

/**
 * Gắn (hoặc gắn lại sau khi Header render lại) nút "Tải App" vào slot #pwa-install-container.
 */
export function mountPwaInstallButton() {
    if (isPwaInstalled()) {
        return;
    }
    const slot = document.getElementById(INSTALL_SLOT_ID);
    if (!slot) {
        return;
    }
    if (slot.querySelector(`.${INSTALL_BUTTON_CLASS}`)) {
        updateInstallButtonsAppearance();
        return;
    }
    slot.appendChild(createInstallButton());
}

/**
 * Khởi tạo Service Worker, lắng nghe hành động trong Bottom Sheet và hiển thị nút "Tải App".
 */
export function initPwaInstaller(swPath = null) {
    registerServiceWorker(swPath);

    if (!isInitialized) {
        isInitialized = true;
        document.addEventListener('click', (event) => {
            if (event.target.closest('[data-pwa-action="open-qr"]')) {
                closeBottomSheet();
                openMobileQrModal();
            }
        });
    }

    mountPwaInstallButton();
}
