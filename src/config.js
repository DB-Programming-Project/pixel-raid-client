/* 배포 설정 — 서버 준비 전에는 SERVER_URL 을 비워 두면 오프라인(AI 동료) 모드만 활성화됩니다.
 * 예) SERVER_URL: 'https://raid.example.com'  (EC2 · HTTPS)
 */
window.TLR = window.TLR || {};
TLR.CONFIG = {
  SERVER_URL: new URLSearchParams(location.search).has('online') ? location.origin : '',
  DEBUG: false, // true 면 F9 로 현재 스테이지 즉시 클리어 (테스트용)
};


// A local game server can serve the base URL as well as ?online=1.
TLR.CONFIG.detectLocalServer = async function () {
  if (this.SERVER_URL || !['127.0.0.1', 'localhost', '[::1]'].includes(location.hostname)) return;
  try {
    const response = await fetch('/health', { cache: 'no-store', signal: AbortSignal.timeout(1500) });
    const health = response.ok ? await response.json() : null;
    if (health?.ok === true && health.status === 'ok') this.SERVER_URL = location.origin;
  } catch {
    // A static preview still supports offline play.
  }
};
