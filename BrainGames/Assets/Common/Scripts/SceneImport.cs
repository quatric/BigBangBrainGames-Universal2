using System;
using System.Collections.Generic;
using UnityEngine;

namespace BigBangBrain
{
	// Rebuilds the original 3D backdrop of a game from the data exported by tools/export_scene.py
	// (hierarchy, meshes, materials, textures, camera, lights). Particles, GUI planes and characters are left to the 2D UI.
	public static class SceneImport
	{
		[Serializable] public class CameraData { public float fov, near, far, orthoSize; public bool ortho; public int clear; public float[] color; }
		[Serializable] public class LightData { public int type; public float[] color; public float range, spot; public bool enabled; }
		[Serializable]
		public class Node
		{
			public int id, parent, layer;
			public string name, mesh;
			public bool active, enabled, hasCamera, hasLight;
			public float[] pos, rot, scale;
			public string[] materials;
			public CameraData camera; public LightData light;
		}
		[Serializable] public class Mat { public string id, name, shaderName, texture; public float[] color, scale, offset; public bool alpha; }
		[Serializable] public class Scene { public Node[] nodes; public Mat[] materials; }
		[Serializable] public class MeshData { public string name; public float[] vertices, uv, uv1, normals; public SubMesh[] subs; }
		[Serializable] public class SubMesh { public int[] tris; }
		[Serializable] class MeshRaw { public float[] vertices, uv, uv1, normals; }

		static readonly string[] SkipShaders = { "ToggleButton", "Button", "GUIFly", "Brain Games", "Card:", "Bubble", "Text Bubble", "Character Shader", "Smoke", "LightToggle", "Line Text" };

		// Returns the root of the rebuilt scene, or null when the game has no exported scene.
		public static GameObject Load(string game, Camera cam)
		{
			var json = Resources.Load<TextAsset>(game + "/Scene/scene");
			if (json == null) return null;
			var scene = JsonUtility.FromJson<Scene>(json.text);
			var root = new GameObject("Scene3D");
			var mats = new Dictionary<string, Material>();
			var matInfo = new Dictionary<string, Mat>();
			foreach (var m in scene.materials) matInfo[m.id] = m;
			var meshes = new Dictionary<string, Mesh>();
			var objs = new Dictionary<int, GameObject>();
			foreach (var n in scene.nodes)
			{
				var go = new GameObject(n.name);
				go.transform.SetParent(root.transform, false);
				objs[n.id] = go;
			}
			foreach (var n in scene.nodes)
			{
				var go = objs[n.id];
				if (n.parent != 0 && objs.ContainsKey(n.parent)) go.transform.SetParent(objs[n.parent].transform, false);
				go.transform.localPosition = new Vector3(n.pos[0], n.pos[1], n.pos[2]);
				go.transform.localRotation = new Quaternion(n.rot[0], n.rot[1], n.rot[2], n.rot[3]);
				go.transform.localScale = new Vector3(n.scale[0], n.scale[1], n.scale[2]);
			}
			foreach (var n in scene.nodes)
			{
				var go = objs[n.id];
				if (!string.IsNullOrEmpty(n.mesh) && n.enabled && n.materials.Length > 0)
				{
					var list = new List<Material>();
					bool skip = false;
					foreach (var key in n.materials)
					{
						Mat info; matInfo.TryGetValue(key ?? "", out info);
						if (info != null && IsSkipped(info)) { skip = true; break; }
						list.Add(GetMaterial(game, key, info, mats));
					}
					if (!skip)
					{
						var mesh = GetMesh(game, n.mesh, meshes);
						if (mesh != null)
						{
							go.AddComponent<MeshFilter>().sharedMesh = mesh;
							var r = go.AddComponent<MeshRenderer>();
							while (list.Count < mesh.subMeshCount) list.Add(list[list.Count - 1]);
							if (list.Count > mesh.subMeshCount) list.RemoveRange(mesh.subMeshCount, list.Count - mesh.subMeshCount);
							r.sharedMaterials = list.ToArray();
						}
					}
				}
				if (n.hasLight && n.light.enabled)
				{
					var l = go.AddComponent<Light>();
					l.type = n.light.type == 0 ? LightType.Spot : n.light.type == 1 ? LightType.Directional : LightType.Point;
					l.color = new Color(n.light.color[0], n.light.color[1], n.light.color[2]);
					l.range = n.light.range; l.spotAngle = n.light.spot;
				}
				if (n.hasCamera && cam != null)
				{
					cam.transform.position = go.transform.position;
					cam.transform.rotation = go.transform.rotation;
					cam.fieldOfView = n.camera.fov; cam.nearClipPlane = Mathf.Max(0.1f, n.camera.near); cam.farClipPlane = n.camera.far;
					cam.clearFlags = CameraClearFlags.SolidColor;
					cam.backgroundColor = new Color(n.camera.color[0], n.camera.color[1], n.camera.color[2], 1f);
					cam.cullingMask = ~0;
				}
			}
			foreach (var n in scene.nodes) objs[n.id].SetActive(n.active);
			return root;
		}

		static bool IsSkipped(Mat m)
		{
			foreach (var s in SkipShaders) if (m.shaderName != null && m.shaderName.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) return true;
			return false;
		}

		static Material GetMaterial(string game, string key, Mat info, Dictionary<string, Material> cache)
		{
			if (string.IsNullOrEmpty(key) || info == null) return new Material(Resources.Load<Material>("Common/SceneOpaque"));
			Material m;
			if (cache.TryGetValue(key, out m)) return m;
			string kind = "SceneOpaque";
			string sh = (info.shaderName ?? "").ToLowerInvariant();
			if (sh.Contains("add") || sh.Contains("bloom") || sh.Contains("glow")) kind = "SceneAdditive";
			else if (info.alpha) kind = "SceneAlpha";
			m = new Material(Resources.Load<Material>("Common/" + kind));
			m.name = info.name;
			float k = kind == "SceneOpaque" ? 0.5f : 1f;   // lit scenery: the original shaders were darker than a plain texture
			var c = new Color(info.color[0] * k, info.color[1] * k, info.color[2] * k, 1f);
			m.SetColor("_BaseColor", c);
			if (!string.IsNullOrEmpty(info.texture))
			{
				var tex = Resources.Load<Texture2D>(game + "/Scene/tex_" + info.texture);
				if (tex != null)
				{
					m.SetTexture("_BaseMap", tex);
					m.SetTextureScale("_BaseMap", new Vector2(info.scale[0], info.scale[1]));
					m.SetTextureOffset("_BaseMap", new Vector2(info.offset[0], info.offset[1]));
				}
			}
			cache[key] = m;
			return m;
		}

		static Mesh GetMesh(string game, string key, Dictionary<string, Mesh> cache)
		{
			Mesh mesh;
			if (cache.TryGetValue(key, out mesh)) return mesh;
			var ta = Resources.Load<TextAsset>(game + "/Scene/mesh_" + key);
			if (ta == null) return null;
			var d = JsonUtility.FromJson<MeshJson>(ta.text);
			mesh = new Mesh { name = d.name, indexFormat = d.vertices.Length / 3 > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
			int vc = d.vertices.Length / 3;
			var v = new Vector3[vc];
			for (int i = 0; i < vc; i++) v[i] = new Vector3(d.vertices[i * 3], d.vertices[i * 3 + 1], d.vertices[i * 3 + 2]);
			mesh.vertices = v;
			if (d.uv.Length / 2 == vc) { var uv = new Vector2[vc]; for (int i = 0; i < vc; i++) uv[i] = new Vector2(d.uv[i * 2], d.uv[i * 2 + 1]); mesh.uv = uv; }
			if (d.uv1.Length / 2 == vc) { var uv = new Vector2[vc]; for (int i = 0; i < vc; i++) uv[i] = new Vector2(d.uv1[i * 2], d.uv1[i * 2 + 1]); mesh.uv2 = uv; }
			if (d.normals.Length / 3 == vc) { var nr = new Vector3[vc]; for (int i = 0; i < vc; i++) nr[i] = new Vector3(d.normals[i * 3], d.normals[i * 3 + 1], d.normals[i * 3 + 2]); mesh.normals = nr; }
			mesh.subMeshCount = Mathf.Max(1, d.subs.Length);
			for (int s = 0; s < d.subs.Length; s++) mesh.SetTriangles(d.subs[s].tris, s);
			if (d.normals.Length / 3 != vc) mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			cache[key] = mesh;
			return mesh;
		}

		[Serializable] class MeshJson { public string name; public float[] vertices, uv, uv1, normals; public SubMesh[] subs; }
	}
}
