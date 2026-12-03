/**
 * Tầng API lấy đường dẫn mở App trên điện thoại & trạng thái máy chủ:
 * - GET /api/system/mobile-access => { publicHttpsUrl, lanUrl, isTunnelActive, updatedAt }
 * - GET /api/health               => { status, databaseProvider, lanIps, lanUrls, primaryLanUrl, ... }
 */

import { httpClient } from '../../core/http/httpClient.js';

export const mobileAccessApi = {
    async getMobileAccess() {
        const res = await httpClient.get('/system/mobile-access', { _t: Date.now() });
        return res.data || null;
    },

    async getHealthInfo() {
        const res = await httpClient.get('/health', { _t: Date.now() });
        return res.data || null;
    }
};
