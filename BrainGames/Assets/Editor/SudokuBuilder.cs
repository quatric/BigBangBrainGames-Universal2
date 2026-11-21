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

	// Unity -batchmode -projectPath BrainGames -executeMethod BigBangBrain.NovaSweeperBuilder.Build
	// Resources folders ship with every player, so the other games' assets are moved aside during the build.
	public static class NovaSweeperBuilder
	{
		const string ScenePath = "Assets/Scenes/NovaSweeper.unity";

		public static void Build()
		{
			string shelf = Path.GetFullPath("Shelf~");
			Directory.CreateDirectory(shelf);
			var moved = new System.Collections.Generic.List<string>();
			try
			{
				foreach (var dir in Directory.GetDirectories("Assets/Resources"))
				{
					string name = Path.GetFileName(dir);
					if (name == "Nova") continue;
					Directory.Move(dir, Path.Combine(shelf, name));
					if (File.Exists(dir + ".meta")) File.Move(dir + ".meta", Path.Combine(shelf, name + ".meta"));
					moved.Add(name);
				}
				AssetDatabase.Refresh();
				Directory.CreateDirectory("Assets/Scenes");
				var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
				new GameObject("NovaSweeper").AddComponent<NovaSweeperGame>();
				EditorSceneManager.SaveScene(scene, ScenePath);
				AssetDatabase.SaveAssets();
				PlayerSettings.productName = "Big Bang NovaSweeper";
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
					locationPathName = Path.Combine(outDir, "Big Bang NovaSweeper.app"),
					target = BuildTarget.StandaloneOSX,
					options = BuildOptions.None
				});
				Debug.Log("Build result: " + report.summary.result + " -> " + report.summary.outputPath);
				if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
			}
			finally
			{
				foreach (var name in moved)
				{
					Directory.Move(Path.Combine(shelf, name), "Assets/Resources/" + name);
					if (File.Exists(Path.Combine(shelf, name + ".meta"))) File.Move(Path.Combine(shelf, name + ".meta"), "Assets/Resources/" + name + ".meta");
				}
				AssetDatabase.Refresh();
			}
			EditorApplication.Exit(0);
		}
	}

	// Crisp UI art: no mipmaps, transparent edges stay clean.
	public class SudokuTextureImport : AssetPostprocessor
	{
		void OnPreprocessTexture()
		{
			if (!assetPath.Contains("/Resources/Sudoku/Textures/") && !assetPath.Contains("/Resources/Nova/Textures/")) return;
			var ti = (TextureImporter)assetImporter;
			ti.alphaIsTransparency = true;
			ti.mipmapEnabled = false;
			ti.npotScale = TextureImporterNPOTScale.None;
			ti.wrapMode = TextureWrapMode.Clamp;
		}
	}
}
