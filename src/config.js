/* 배포 설정 — 서버 준비 전에는 SERVER_URL 을 비워 두면 오프라인(AI 동료) 모드만 활성화됩니다.
 * 예) SERVER_URL: 'https://raid.example.com'  (EC2 · HTTPS)
 */
window.TLR = window.TLR || {};
TLR.CONFIG = {
  SERVER_URL: new URLSearchParams(location.search).has('online') ? location.origin : '',
  DEBUG: false, // true 면 F9 로 현재 스테이지 즉시 클리어 (테스트용)
};
