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

		public static void Build() { GameBuilder.BuildSudoku(); }
	}

	// Unity -batchmode -projectPath BrainGames -executeMethod BigBangBrain.GameBuilder.BuildNovaSweeper (or BuildRemembrance)
	// Resources folders ship with every player, so the other games' assets are moved aside during the build.
	public static class GameBuilder
	{
		public static void BuildSudoku() { Build("Sudoku", "Big Bang Sudoku", typeof(SudokuGame), "puzzles"); }
		public static void BuildReaction() { Build("Reaction", "Big Bang Reaction", typeof(ReactionGame), "reaction"); }
		public static void BuildFallacy() { Build("Fallacy", "Big Bang Fallacy", typeof(FallacyGame), "fallacy"); }
		public static void BuildNovaSweeper() { Build("Nova", "Big Bang NovaSweeper", typeof(NovaSweeperGame)); }
		public static void BuildEcho() { Build("Echo", "Big Bang Echo", typeof(EchoGame)); }
		public static void BuildRemembrance() { Build("Remembrance", "Big Bang Remembrance", typeof(RemembranceGame)); }

		// Unlit URP materials the runtime scene importer clones (a shader must be referenced by an asset to ship in the player)
		static void EnsureCommonMaterials()
		{
			Directory.CreateDirectory("Assets/Resources/Common");
			var shader = Shader.Find("Universal Render Pipeline/Unlit");
			foreach (var kind in new[] { "SceneOpaque", "SceneAlpha", "SceneAdditive" })
			{
				string path = "Assets/Resources/Common/" + kind + ".mat";
				var m = new Material(kind == "SceneOpaque" ? Shader.Find("Universal Render Pipeline/Simple Lit") : shader);
				if (kind != "SceneOpaque")
				{
					m.SetFloat("_Surface", 1); m.SetFloat("_Blend", kind == "SceneAdditive" ? 2 : 0);
					m.SetFloat("_SrcBlend", kind == "SceneAdditive" ? 1 : 5); m.SetFloat("_DstBlend", kind == "SceneAdditive" ? 1 : 10);
					m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0);
					m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
					m.SetOverrideTag("RenderType", "Transparent");
					m.renderQueue = 3000;
				}
				AssetDatabase.CreateAsset(m, path);
			}
			var psh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
			foreach (var kind in new[] { "ParticleAlpha", "ParticleAdd" })
			{
				var m = new Material(psh);
				bool add = kind == "ParticleAdd";
				m.SetFloat("_Surface", 1); m.SetFloat("_Blend", add ? 2 : 0);
				m.SetFloat("_SrcBlend", add ? 1 : 5); m.SetFloat("_DstBlend", add ? 1 : 10);
				m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0);
				m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
				m.SetOverrideTag("RenderType", "Transparent");
				m.renderQueue = 3000;
				AssetDatabase.CreateAsset(m, "Assets/Resources/Common/" + kind + ".mat");
			}
			AssetDatabase.SaveAssets();
		}

		static void Build(string resources, string product, System.Type game, string streaming = null)
		{
			string scenePath = "Assets/Scenes/" + resources + ".unity";
			string shelf = Path.GetFullPath("Shelf~");
			Directory.CreateDirectory(shelf);
			var moved = new System.Collections.Generic.List<string>();   // paths relative to Assets
			int exit = 0;
			try
			{
				EnsureCommonMaterials();
				foreach (var root in new[] { "Resources", "StreamingAssets" })
				{
					if (!Directory.Exists("Assets/" + root)) continue;
					foreach (var dir in Directory.GetDirectories("Assets/" + root))
					{
						string name = Path.GetFileName(dir);
						if (name == "Common" || name == (root == "Resources" ? resources : streaming)) continue;
						string key = root + "_" + name;
						Directory.Move(dir, Path.Combine(shelf, key));
						if (File.Exists(dir + ".meta")) File.Move(dir + ".meta", Path.Combine(shelf, key + ".meta"));
						moved.Add(root + "/" + name);
					}
				}
				AssetDatabase.Refresh();
				Directory.CreateDirectory("Assets/Scenes");
				var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
				new GameObject(product).AddComponent(game);
				EditorSceneManager.SaveScene(scene, scenePath);
				AssetDatabase.SaveAssets();
				PlayerSettings.productName = product;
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
					scenes = new[] { scenePath },
					locationPathName = Path.Combine(outDir, product + ".app"),
					target = BuildTarget.StandaloneOSX,
					options = BuildOptions.None
				});
				Debug.Log("Build result: " + report.summary.result + " -> " + report.summary.outputPath);
				if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) exit = 1;
			}
			finally
			{
				foreach (var rel in moved)
				{
					string key = rel.Replace('/', '_');
					Directory.Move(Path.Combine(shelf, key), "Assets/" + rel);
					if (File.Exists(Path.Combine(shelf, key + ".meta"))) File.Move(Path.Combine(shelf, key + ".meta"), "Assets/" + rel + ".meta");
				}
				AssetDatabase.Refresh();
			}
			EditorApplication.Exit(exit);
		}
	}

	// Crisp UI art: no mipmaps, transparent edges stay clean.
	public class SudokuTextureImport : AssetPostprocessor
	{
		void OnPreprocessTexture()
		{
			if (assetPath.Contains("/Scene/tex_"))
			{
				var st = (TextureImporter)assetImporter;
				st.alphaIsTransparency = true; st.mipmapEnabled = true; st.wrapMode = TextureWrapMode.Repeat; st.npotScale = TextureImporterNPOTScale.None;
				return;
			}
			if (!assetPath.Contains("/Resources/Sudoku/Textures/") && !assetPath.Contains("/Resources/Nova/Textures/") && !assetPath.Contains("/Resources/Remembrance/Textures/") && !assetPath.Contains("/Resources/Echo/Textures/") && !assetPath.Contains("/Resources/Fallacy/Textures/") && !assetPath.Contains("/Resources/Reaction/Textures/")) return;
			var ti = (TextureImporter)assetImporter;
			ti.alphaIsTransparency = true;
			ti.isReadable = assetPath.Contains("/Resources/Echo/Textures/");   // Echo wraps its planet maps onto spheres in code
			ti.mipmapEnabled = false;
			ti.npotScale = TextureImporterNPOTScale.None;
			ti.wrapMode = TextureWrapMode.Clamp;
		}
	}
}
