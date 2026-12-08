// TLR 메뉴: 웹(WebGL) 빌드 → EC2 배포를 한 번에.
// 빌드 결과는 db_team/web-deploy 에, 배포는 db_team/deploy-web.ps1 (scp + ssh) 이 맡음.
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TLR.EditorTools
{
  public static class TlrWebDeploy
  {
    // 프로젝트 폴더 기준 세 단계 위 = db_team (the-last-raid-unity/The-last-raid, pixel-raid-client/client-unity 둘 다)
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
    static string OutDir => Path.Combine(Root, "web-deploy");
    static string Script => Path.Combine(Root, "deploy-web.ps1");

    [MenuItem("TLR/웹 빌드 후 EC2 배포", false, 100)]
    static void BuildAndDeploy() { if (Build()) Deploy(); }

    [MenuItem("TLR/웹 빌드만", false, 101)]
    static void BuildOnly() { if (Build()) EditorUtility.RevealInFinder(Path.Combine(OutDir, "index.html")); }

    [MenuItem("TLR/EC2 배포만 (지난 빌드)", false, 102)]
    static void DeployOnly() { Deploy(); }

    static bool Build()
    {
      var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
      if (scenes.Length == 0) scenes = new[] { UnityEngine.SceneManagement.SceneManager.GetActiveScene().path };
      var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
      {
        scenes = scenes, locationPathName = OutDir, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None
      });
      if (report.summary.result != BuildResult.Succeeded)
      {
        EditorUtility.DisplayDialog("웹 빌드 실패", "콘솔의 에러를 확인하세요. (" + report.summary.result + ")", "확인");
        return false;
      }
      UnityEngine.Debug.Log("[TLR] 웹 빌드 완료 → " + OutDir);
      return true;
    }

    static void Deploy()
    {
      if (!File.Exists(Path.Combine(OutDir, "index.html"))) { EditorUtility.DisplayDialog("배포", "빌드 폴더가 없습니다: " + OutDir, "확인"); return; }
      if (!File.Exists(Script)) { EditorUtility.DisplayDialog("배포", "배포 스크립트가 없습니다: " + Script, "확인"); return; }
      // 새 PowerShell 창에서 업로드 (진행 상황과 결과가 그 창에 보임)
      Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + Script + "\"") { UseShellExecute = true, WorkingDirectory = Root });
    }
  }
}
