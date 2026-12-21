/**
 * Kiểm tra tính hợp lệ của dữ liệu biểu mẫu phía Client trước khi gọi REST API.
 */

const DISPOSABLE_EMAIL_DOMAINS = new Set([
    '10minutemail.com', '10minutemail.net', 'tempmail.com', 'temp-mail.org', 'temp-mail.io',
    'tmpmail.net', 'tmpmail.org', 'guerrillamail.com', 'guerrillamail.net', 'guerrillamail.org',
    'guerrillamailblock.com', 'grr.la', 'sharklasers.com', 'mailinator.com', 'mailinator.net',
    'yopmail.com', 'yopmail.fr', 'yopmail.net', 'trashmail.com', 'trashmail.net',
    'getnada.com', 'nada.email', 'fakeinbox.com', 'fakemailgenerator.com', 'throwawaymail.com',
    'dispostable.com', 'maildrop.cc', 'mohmal.com', 'emailondeck.com', 'burnermail.io',
    'mailnesia.com', 'mytemp.email', 'mintemail.com', 'spam4.me', 'bccto.me',
    'anonbox.net', 'discard.email', 'moakt.com', 'inboxkitten.com', 'crazymailing.com',
    'emailfake.com', 'generator.email', 'mailcatch.com', 'tempail.com', 'tempr.email'
]);

export function isValidEmail(email) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(String(email || '').trim());
}

export function isDisposableEmail(email) {
    const clean = String(email || '').trim().toLowerCase();
    const atIdx = clean.lastIndexOf('@');
    if (atIdx < 0) return false;
    return DISPOSABLE_EMAIL_DOMAINS.has(clean.slice(atIdx + 1));
}

export function isValidStudentCode(code) {
    return /^[A-Za-z0-9_-]{3,20}$/.test(String(code || '').trim());
}

export function isValidPassword(password) {
    return String(password || '').length >= 6;
}

export function validatePdfFile(file, maxSizeMb = 25) {
    if (!file) {
        return { valid: false, message: 'Vui lòng chọn một tệp PDF học liệu.' };
    }
    const isPdf = file.name.toLowerCase().endsWith('.pdf') || file.type === 'application/pdf';
    if (!isPdf) {
        return { valid: false, message: 'Chỉ chấp nhận tệp định dạng .pdf hợp lệ.' };
    }
    if (file.size <= 0 || file.size > maxSizeMb * 1024 * 1024) {
        return { valid: false, message: `Dung lượng tệp PDF không được vượt quá ${maxSizeMb} MB.` };
    }
    return { valid: true, message: '' };
}

export function validateAvatarFile(file, maxSizeMb = 5) {
    if (!file) {
        return { valid: false, message: 'Vui lòng chọn một tệp ảnh.' };
    }
    const allowedExt = ['.jpg', '.jpeg', '.png', '.webp'];
    const lowerName = file.name.toLowerCase();
    const ok = allowedExt.some((ext) => lowerName.endsWith(ext));
    if (!ok) {
        return { valid: false, message: 'Ảnh đại diện chỉ hỗ trợ định dạng JPG, PNG hoặc WEBP.' };
    }
    if (file.size > maxSizeMb * 1024 * 1024) {
        return { valid: false, message: `Dung lượng ảnh không được vượt quá ${maxSizeMb} MB.` };
    }
    return { valid: true, message: '' };
}
