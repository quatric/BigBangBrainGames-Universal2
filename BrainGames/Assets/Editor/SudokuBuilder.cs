using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BigBangBrain
{
	// Batch-mode entry points:  Unity -batchmode -projectPath BrainGames -executeMethod BigBangBrain.SudokuBuilder.Build -quit
	public static class SudokuBuilder
	{
		const string ScenePath = "Assets/Scenes/Sudoku.unity";

		public static void MakeScene()
		{
			Directory.CreateDirectory("Assets/Scenes");
			var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
			var go = new GameObject("Sudoku");
			go.AddComponent<SudokuGame>();
			EditorSceneManager.SaveScene(scene, ScenePath);
			AssetDatabase.SaveAssets();
		}

		public static void Build()
		{
			MakeScene();
			PlayerSettings.productName = "Big Bang Sudoku";
			PlayerSettings.companyName = "BigBangBrainGames";
			PlayerSettings.defaultScreenWidth = 1280;
			PlayerSettings.defaultScreenHeight = 800;
			PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
			PlayerSettings.resizableWindow = true;
			PlayerSettings.runInBackground = true;
			string outDir = System.Environment.GetEnvironmentVariable("BUILD_OUT") ?? Path.GetFullPath("../build");
			Directory.CreateDirectory(outDir);
			var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
			{
				scenes = new[] { ScenePath },
				locationPathName = Path.Combine(outDir, "Big Bang Sudoku.app"),
				target = BuildTarget.StandaloneOSX,
				options = BuildOptions.None
			});
			Debug.Log("Build result: " + report.summary.result + " (" + report.summary.totalErrors + " errors) -> " + report.summary.outputPath);
			EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
		}
	}

	// Crisp UI art: no mipmaps, transparent edges stay clean.
	public class SudokuTextureImport : AssetPostprocessor
	{
		void OnPreprocessTexture()
		{
			if (!assetPath.Contains("/Resources/Sudoku/Textures/")) return;
			var ti = (TextureImporter)assetImporter;
			ti.alphaIsTransparency = true;
			ti.mipmapEnabled = false;
			ti.npotScale = TextureImporterNPOTScale.None;
			ti.wrapMode = TextureWrapMode.Clamp;
		}
	}
}
