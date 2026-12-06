// 좌표·단위 규칙 (서버 기능 정의서 07장 연동 시험 기준안)
// · 월드 1 유닛 = 1 타일 = 32px, 원점 = 맵 왼쪽 아래, +Y 위쪽. 서버 좌표를 그대로 transform.position 으로 쓴다.
// · 캐릭터·몬스터 도트 1px = 1/32 유닛 (PPU 32). 스킬 이펙트는 라이브러리 원본처럼 2배 크기 (PPU 16).
// · 화면(맵) 크기 1280x720px = 40 x 22.5 타일.
using UnityEngine;

namespace TLR
{
  public static class Px
  {
    public const float PPU = 32f;
    public const float MapW = 1280f, MapH = 720f;
    public static float U(float px) { return px / PPU; }                 // px → 유닛
    public static Vector3 W(float tx, float ty) { return new Vector3(tx, ty, 0); }
    // 원본 캔버스 좌표(px, Y 아래) 오프셋 → 월드 오프셋
    public static Vector3 Off(float dxPx, float dyPx) { return new Vector3(dxPx / PPU, -dyPx / PPU, 0); }
    // 정렬: 아래(화면 앞)에 있을수록 위에 그림
    public static int Order(float worldY, int bias = 0) { return Mathf.RoundToInt((MapH / PPU - worldY) * 100f) + bias; }

    public static Color Hex(string hex, float a = 1f)
    {
      Color c; if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.white;
      c.a = a; return c;
    }
  }
}
