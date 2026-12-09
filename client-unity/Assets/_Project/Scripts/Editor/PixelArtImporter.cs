// 픽셀 아트 임포트 규칙 자동 적용 (기능 정의서 07장): Point 필터 · 압축 없음 · 밉맵 끔 · PPU 32 · 커서는 Cursor 타입
// _Project/Resources/Art 아래 PNG 에만 적용된다. 구운 이펙트(Fx/*.bytes)는 텍스처가 아니므로 해당 없음.
using UnityEditor;
using UnityEngine;

namespace TLR.EditorTools
{
  public class PixelArtImporter : AssetPostprocessor
  {
    void OnPreprocessTexture()
    {
      if (!assetPath.Contains("/_Project/Resources/Art/")) return;
      var ti = (TextureImporter)assetImporter;
      string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
      if (file.StartsWith("cursor_"))
      {
        ti.textureType = TextureImporterType.Cursor;
        ti.isReadable = true;
      }
      else
      {
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 32;
        // 각성 디졸브·무지개 테두리는 픽셀을 읽는다
        ti.isReadable = assetPath.Contains("/Art/Heroes/") || assetPath.Contains("/Art/UI/");
      }
      ti.filterMode = FilterMode.Point;
      ti.textureCompression = TextureImporterCompression.Uncompressed;
      ti.mipmapEnabled = false;
      ti.alphaIsTransparency = true;
      ti.wrapMode = TextureWrapMode.Clamp;
      ti.maxTextureSize = 4096;
      ti.npotScale = TextureImporterNPOTScale.None;
    }
  }
}
