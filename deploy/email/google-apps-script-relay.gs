/**
 * =============================================================================
 * Smart Study Workspace — Google Apps Script HTTPS Email Relay (FREE 100%)
 * Dùng để gửi Gmail OTP qua HTTPS cổng 443 từ Render Free Tier (do Render chặn cổng SMTP 587).
 *
 * Cách cài đặt (chỉ làm 1 lần, mất 60 giây):
 * 1. Đăng nhập tài khoản Gmail gửi thư (nguyenan99222@gmail.com) -> mở https://script.google.com
 * 2. Bấm "New project" -> dán toàn bộ mã này vào Code.gs
 * 3. Đổi giá trị RELAY_SECRET bên dưới thành chuỗi bí mật bất kỳ (giống EMAIL_RELAY_SECRET trên Render)
 *    hoặc đặt Script Property tên RELAY_SECRET trong Project Settings.
 * 4. Bấm "Deploy" -> "New deployment" -> Type: "Web app":
 *      - Execute as: Me
 *      - Who has access: Anyone
 * 5. Cấp quyền gửi Gmail cho script -> copy Web App URL (https://script.google.com/macros/s/.../exec)
 * 6. Dán 2 biến vào Render -> smartstudy-api -> Environment:
 *      - EMAIL_RELAY_URL = <Web App URL>
 *      - EMAIL_RELAY_SECRET = <RELAY_SECRET>
 * =============================================================================
 */

function doPost(e) {
  try {
    var payload = JSON.parse((e && e.postData && e.postData.contents) || '{}');
    var expectedSecret =
      PropertiesService.getScriptProperties().getProperty('RELAY_SECRET') ||
      'CHANGE_ME_TO_A_STRONG_SECRET';

    if (!payload.secret || payload.secret !== expectedSecret) {
      return jsonResponse({ ok: false, error: 'Unauthorized relay secret.' });
    }

    var to = String(payload.to || '').trim();
    var subject = String(payload.subject || '').trim();
    var htmlBody = String(payload.htmlBody || '');
    var senderName = String(payload.senderName || 'Smart Study Workspace VKU').trim();

    if (!to || !subject || !htmlBody) {
      return jsonResponse({ ok: false, error: 'Missing required fields (to, subject, htmlBody).' });
    }

    GmailApp.sendEmail(to, subject, 'Vui long mo email bang trinh doc ho tro HTML de xem ma OTP.', {
      name: senderName,
      htmlBody: htmlBody
    });

    return jsonResponse({ ok: true });
  } catch (err) {
    return jsonResponse({ ok: false, error: String(err) });
  }
}

function jsonResponse(obj) {
  return ContentService.createTextOutput(JSON.stringify(obj)).setMimeType(
    ContentService.MimeType.JSON
  );
}
