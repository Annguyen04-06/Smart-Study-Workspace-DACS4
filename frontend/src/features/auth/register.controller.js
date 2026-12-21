/**
 * Controller trang Đăng ký tài khoản Sinh viên 2 bước có xác thực OTP Gmail (pages/auth/register.html):
 * - Bước 1: Kiểm tra hợp lệ thông tin + chặn Email ảo/tạm thời -> gọi POST /auth/register/send-otp.
 * - Bước 2: Nhập/dán 6 chữ số OTP đã gửi về hộp thư thật -> gọi POST /auth/register để lưu vào Database và đăng nhập.
 */

import { ROUTES } from '../../core/config/app.config.js';
import { redirectGuestIfLoggedIn } from '../../core/guards/routeGuard.js';
import { appStore } from '../../core/state/appStore.js';
import { initOtaAutoSync } from '../../core/sync/otaUpdater.service.js';
import { toast } from '../../shared/components/toast.component.js';
import { qs, qsa } from '../../shared/utils/dom.utils.js';
import { initTheme, runViewTransition, toggleTheme } from '../../shared/utils/theme.utils.js';
import {
    isDisposableEmail,
    isValidEmail,
    isValidPassword,
    isValidStudentCode
} from '../../shared/utils/validation.utils.js';
import { authApi } from './auth.api.js';

let pendingRegistration = null;
let resendTimerId = null;

function setRegisterStep(stepNumber) {
    runViewTransition(() => {
        qs('#register-form')?.classList.toggle('hidden', stepNumber !== 1);
        qs('#register-otp-form')?.classList.toggle('hidden', stepNumber !== 2);

        qsa('[data-reg-step-indicator]').forEach((el) => {
            const idx = Number(el.dataset.regStepIndicator);
            if (idx === stepNumber) {
                el.className = 'rounded-xl border border-indigo-500 bg-indigo-50 dark:bg-indigo-500/20 px-3 py-2 text-center transition';
            } else if (idx < stepNumber) {
                el.className = 'rounded-xl border border-emerald-400/70 bg-emerald-50/70 dark:bg-emerald-500/15 px-3 py-2 text-center transition';
            } else {
                el.className = 'rounded-xl border border-slate-200 dark:border-slate-800 bg-white/70 dark:bg-slate-900/60 px-3 py-2 text-center opacity-60 transition';
            }
        });
    });
}

function startResendCountdown(seconds = 60) {
    const resendBtn = qs('#reg-resend-otp-btn');
    if (!resendBtn) return;

    if (resendTimerId) {
        clearInterval(resendTimerId);
    }

    let remaining = seconds;
    resendBtn.disabled = true;
    resendBtn.textContent = `Gửi lại mã (${remaining}s)`;

    resendTimerId = setInterval(() => {
        remaining -= 1;
        if (remaining <= 0) {
            clearInterval(resendTimerId);
            resendTimerId = null;
            resendBtn.disabled = false;
            resendBtn.textContent = 'Gửi lại mã mới';
        } else {
            resendBtn.textContent = `Gửi lại mã (${remaining}s)`;
        }
    }, 1000);
}

function fillOtpInputs(codeString) {
    const digits = String(codeString || '').replace(/\D/g, '').slice(0, 6);
    const inputs = qsa('[data-reg-otp-index]');
    inputs.forEach((inp, idx) => {
        inp.value = digits[idx] || '';
    });
    if (digits.length === 6) {
        inputs[5]?.focus();
    }
}

function readOtpInputs() {
    return qsa('[data-reg-otp-index]')
        .map((inp) => inp.value.trim())
        .join('');
}

function initRegisterPage() {
    initTheme();
    initOtaAutoSync();
    if (redirectGuestIfLoggedIn()) {
        return;
    }

    qs('#register-theme-toggle')?.addEventListener('click', () => toggleTheme());

    const homeLink = qs('#register-home-link');
    const loginLink = qs('#register-login-link');
    if (homeLink) homeLink.href = ROUTES.LANDING;
    if (loginLink) loginLink.href = ROUTES.LOGIN;

    const step1Form = qs('#register-form');
    const step1Btn = qs('#register-submit-btn');
    const step2Form = qs('#register-otp-form');
    const verifyBtn = qs('#register-verify-btn');

    const dispatchOtp = async (payload) => {
        const res = await authApi.sendRegisterOtp(payload);
        pendingRegistration = payload;

        const maskedEl = qs('#reg-masked-email');
        if (maskedEl) maskedEl.textContent = res.maskedEmail || payload.email;

        fillOtpInputs('');
        setRegisterStep(2);
        startResendCountdown(res.resendCooldownSeconds || 60);
        toast.success(`Đã gửi mã OTP 6 chữ số tới ${res.maskedEmail || payload.email}!`);
        setTimeout(() => qsa('[data-reg-otp-index]')[0]?.focus(), 120);
    };

    // Bước 1: Kiểm tra thông tin & gửi mã OTP về Gmail/Email thật
    step1Form?.addEventListener('submit', async (event) => {
        event.preventDefault();

        const studentCode = qs('#reg-student-code')?.value.trim() || '';
        const fullName = qs('#reg-full-name')?.value.trim() || '';
        const email = qs('#reg-email')?.value.trim() || '';
        const password = qs('#reg-password')?.value || '';
        const confirmPassword = qs('#reg-confirm-password')?.value || '';

        if (!isValidStudentCode(studentCode)) {
            toast.warning('Mã số sinh viên phải từ 3–20 ký tự (chữ cái, chữ số, gạch ngang).');
            return;
        }
        if (fullName.length < 2) {
            toast.warning('Vui lòng nhập đầy đủ Họ và tên sinh viên.');
            return;
        }
        if (!isValidEmail(email)) {
            toast.warning('Định dạng Email không hợp lệ.');
            return;
        }
        if (isDisposableEmail(email)) {
            toast.warning('Hệ thống không chấp nhận Email ảo / tạm thời. Vui lòng dùng Gmail hoặc Email học tập thật.');
            return;
        }
        if (!isValidPassword(password)) {
            toast.warning('Mật khẩu phải có ít nhất 6 ký tự.');
            return;
        }
        if (password !== confirmPassword) {
            toast.warning('Mật khẩu xác nhận không khớp.');
            return;
        }

        if (step1Btn) {
            step1Btn.disabled = true;
            step1Btn.textContent = 'Đang gửi mã OTP tới Gmail...';
        }

        try {
            await dispatchOtp({
                studentCode,
                fullName,
                email,
                password,
                confirmPassword
            });
        } catch (err) {
            toast.error(err.message || 'Không thể gửi mã xác thực OTP tới Email này.');
        } finally {
            if (step1Btn) {
                step1Btn.disabled = false;
                step1Btn.textContent = 'Gửi Mã OTP Xác Thực Email →';
            }
        }
    });

    // Tự động chuyển ô nhập / Backspace / Dán cả 6 chữ số OTP
    const otpInputs = qsa('[data-reg-otp-index]');
    otpInputs.forEach((inp, idx) => {
        inp.addEventListener('input', (e) => {
            const val = e.target.value.replace(/\D/g, '');
            e.target.value = val.slice(-1);
            if (e.target.value && idx < otpInputs.length - 1) {
                otpInputs[idx + 1].focus();
            }
        });
        inp.addEventListener('keydown', (e) => {
            if (e.key === 'Backspace' && !inp.value && idx > 0) {
                otpInputs[idx - 1].focus();
            }
        });
        inp.addEventListener('paste', (e) => {
            e.preventDefault();
            fillOtpInputs(e.clipboardData?.getData('text') || '');
        });
    });

    qs('#reg-back-step1-btn')?.addEventListener('click', () => {
        setRegisterStep(1);
    });

    qs('#reg-resend-otp-btn')?.addEventListener('click', async () => {
        if (!pendingRegistration) return;
        const resendBtn = qs('#reg-resend-otp-btn');
        if (resendBtn) resendBtn.disabled = true;
        try {
            await dispatchOtp(pendingRegistration);
        } catch (err) {
            toast.error(err.message || 'Không thể gửi lại mã OTP.');
            if (resendBtn) resendBtn.disabled = false;
        }
    });

    // Bước 2: Xác thực OTP 6 chữ số và tạo tài khoản lưu thẳng vào Database
    step2Form?.addEventListener('submit', async (event) => {
        event.preventDefault();
        if (!pendingRegistration) {
            setRegisterStep(1);
            return;
        }

        const otpCode = readOtpInputs();
        if (otpCode.length !== 6) {
            toast.warning('Vui lòng nhập đầy đủ 6 chữ số mã OTP.');
            return;
        }

        if (verifyBtn) {
            verifyBtn.disabled = true;
            verifyBtn.textContent = 'Đang xác thực OTP & lưu tài khoản...';
        }

        try {
            const authData = await authApi.register({
                ...pendingRegistration,
                otpCode
            });

            if (resendTimerId) {
                clearInterval(resendTimerId);
                resendTimerId = null;
            }
            appStore.setAuthSession(authData);
            toast.success('Xác thực Gmail & đăng ký tài khoản thành công!');

            setTimeout(() => {
                window.location.href = ROUTES.STUDENT_DASHBOARD;
            }, 250);
        } catch (err) {
            toast.error(err.message || 'Mã OTP không chính xác hoặc đã hết hạn.');
            if (verifyBtn) {
                verifyBtn.disabled = false;
                verifyBtn.textContent = 'Xác thực OTP & Hoàn tất Tạo tài khoản →';
            }
        }
    });
}

document.addEventListener('DOMContentLoaded', initRegisterPage);
