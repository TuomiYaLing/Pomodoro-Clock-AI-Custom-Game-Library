using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class BuildClock {
 [MenuItem("柿间/构建 Windows x64")]
 public static void Build(){
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  new GameObject("柿间 · 番茄时钟",typeof(Tomato));
  EditorSceneManager.SaveScene(scene,"Assets/Desk.unity");
  PlayerSettings.companyName="Shijian";PlayerSettings.productName="Shijian Clock";
  PlayerSettings.runInBackground=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  PlayerSettings.defaultScreenWidth=400;PlayerSettings.defaultScreenHeight=400;
  PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
  var r=BuildPipeline.BuildPlayer(new[]{"Assets/Desk.unity"},"Release/Engine/Clock.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
  if(r.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed: "+r.summary.result);
 }
}
