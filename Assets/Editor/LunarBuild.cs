using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class LunarBuild {
  public static void PreExport() {
    foreach (var (n, k) in new[] { ("Base", ""), ("Bump", "_NORMALMAP"), ("Glow", "_EMISSION") }) {
      var m = new Material(Shader.Find("Standard")); if (k != "") m.EnableKeyword(k); AssetDatabase.CreateAsset(m, "Assets/Resources/" + n + ".mat"); }
    PlayerSettings.productName = "Лунный дозор"; PlayerSettings.colorSpace = ColorSpace.Linear;
    PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; PlayerSettings.stripEngineCode = false;
    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.lunar.dozor");
    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
    var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, "Assets/Main.unity");
    EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Main.unity", true) };
  }
  [MenuItem("Lunar/Build APK")] public static void Apk() {
    PreExport();
    BuildPipeline.BuildPlayer(new[] { "Assets/Main.unity" }, "LunarDozor.apk", BuildTarget.Android, BuildOptions.None);
  }
}
