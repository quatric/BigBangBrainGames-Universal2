using System;
using System.Collections.Generic;
using UnityEngine;

namespace BigBangBrain
{
	// Rebuilds the original 3D backdrop of a game from the data exported by tools/export_scene.py
	// (hierarchy, meshes, materials, textures, camera, lights). GUI planes and characters are left to the 2D UI.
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
			public bool hasEm, hasPa, hasPr;
			public EmitterData em; public AnimatorData pa; public RendererData pr;
			public float[] spin, randRot, jitter;
			public int colKind; public bool colTrig; public float[] colC, colS;
		}
		[Serializable] public class EmitterData { public bool emit, simWorld, oneShot; public float minSize, maxSize, minEnergy, maxEnergy, minEmission, maxEmission, minRange; public float[] world, local, rnd, tangent, ellipsoid; }
		[Serializable] public class AnimatorData { public bool animColor, autodestruct; public long[] colors; public float sizeGrow, damping; public float[] rnd, force, rotAxis; }
		[Serializable] public class RendererData { public bool stretch; public float maxSize, cycles; public int tx, ty; }
		[Serializable] public class Mat { public string id, name, shaderName, texture; public float[] color, scale, offset; public bool alpha; }
		[Serializable] public class PetriClip { public string name; public float[] times, xs, ys; }
		[Serializable] public class PetriData { public string texture; public float sx, sy, px, py, delayMin, delayMax, soundVol; public float[] color, soundDelays; public string[] sounds, customs; public PetriClip[] clips; }
		[Serializable] public class SharkNode { public int id, parent; public string name, mesh; public float[] pos, rot, scale, spin, initVel, force; public string[] materials; public bool hasBody, gravity, hasClick, hasSphere; public float[] sphereC; public float sphereR, hitVol; public string hitSound; public float drag, mass, clickAmount, clickLength, clickVol, clickThreshold, clickDelay; public string clickSound, wheeSound; }
		[Serializable] public class SharkData { public string crumb, yay; public float crumbVol, yayVol; public float delayMin, delayMax, freqMin, freqMax, startX, startY, startZ; public SharkNode[] nodes; }
		[Serializable] public class EggData { public int cgoal; public float outLen, inLen; public string kind, snd1, snd2; public string[] actions; public float vol1, vol2; public float ox, oy, radius, hoverDelay, flyTime, delayUntilEffect, turnOff; public int spawn, goal, parent; public SharkNode[] nodes; }
		[Serializable] public class ReactionAnim { public string name; public float[] delays; public int[] clips; public string[] text, sounds; }
		[Serializable] public class ReactionClip { public int id, wrap; public float[] delays; public string[] textures; }
		[Serializable] public class FwSpawn { public float[] delay, amount; public int[] prefabs; public bool all; }
		[Serializable] public class FwRing { public float[] amount, mag, size, energy, color; public float delay; }
		[Serializable] public class FwNode
		{
			public int id, parent, rrAxis; public string name, sound; public string[] materials;
			public float[] pos, rot, scale, vel; public bool hasEm, hasPa, hasPr, velWorld, hasBody, hasSpawn, detach, unparent, hasRing, toggle;
			public float velRnd, drag, rrAmt, destroy, stop, soundVol;
			public FwSpawn spawn; public FwRing ring; public EmitterData em; public AnimatorData pa; public RendererData pr;
		}
		[Serializable] public class FwPrefab { public FwNode[] nodes; }
		[Serializable] public class FwShooter { public int root; public float[] burstDelay, burstAmount, fireDelay; public int[] prefabs; public string whistle; public float whistleVol; }
		[Serializable] public class FwData { public FwShooter[] shooters; public FwPrefab[] lib; }
		[Serializable] public class NightNode { public int id; public string colorName; public float[] day, night; public bool auto; }
		[Serializable] public class NightData { public float toNight, toDay; public NightNode[] nodes; }
		[Serializable] public class Extras { public ReactionAnim[] reactions; public ReactionClip[] rclips; public bool hasPetri, hasShark; public PetriData petri; public SharkData shark; public EggData[] eggs; public FwData fw; public NightData night; public BoltData[] bolts; }
		[Serializable] public class BoltData { public int id, target, zigs; public float speed, scale; }
		[Serializable] public class Scene { public Node[] nodes; public Mat[] materials; public Extras extras; }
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
			var pmats = new Dictionary<string, Material>();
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
				if (n.hasEm && n.em.emit && n.materials.Length > 0 && matInfo.ContainsKey(n.materials[0] ?? "")) AddParticles(game, go, n, matInfo[n.materials[0]], pmats);
				if (n.spin != null && (n.spin[0] != 0 || n.spin[1] != 0 || n.spin[2] != 0 || n.jitter[0] != 0 || n.randRot[1] != 0))
				{
					var mo = go.AddComponent<SceneMotion>();
					mo.spin = new Vector3(n.spin[0], n.spin[1], n.spin[2]);
					mo.randomAxis = (int)n.randRot[0]; mo.randomAmount = n.randRot[1];
					mo.jitterSpeed = n.jitter[0]; mo.jitterRange = new Vector3(n.jitter[1], n.jitter[2], n.jitter[3]);
				}
				if (n.colKind != 0 && !n.colTrig)
				{
					if (n.colKind == 1) { var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(n.colC[0], n.colC[1], n.colC[2]); bc.size = new Vector3(n.colS[0], n.colS[1], n.colS[2]); }
					else if (n.colKind == 2) { var sc = go.AddComponent<SphereCollider>(); sc.center = new Vector3(n.colC[0], n.colC[1], n.colC[2]); sc.radius = n.colS[0]; }
					else { var mf = go.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; }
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
			if (scene.extras != null && (scene.extras.hasPetri || scene.extras.hasShark))
			{
				var ex = root.AddComponent<SceneExtras>();
				if (scene.extras.hasPetri)
				{
					var pd = scene.extras.petri;
					ex.game = game; ex.reactions = scene.extras.reactions; ex.rclips = scene.extras.rclips; ex.petri = pd; ex.petriTexture = Resources.Load<Texture2D>(game + "/Scene/tex_" + pd.texture);
				}
				if (scene.extras.hasShark)
				{
					var fin = BuildPrefab(game, "SharkFinPrefab", scene.extras.shark.nodes, root.transform, meshes, matInfo, mats);
					ex.game = game; ex.sharkPrefab = fin; ex.shark = scene.extras.shark;
				}
			}
			if (scene.extras != null && scene.extras.eggs != null && scene.extras.eggs.Length > 0)
			{
				var ex = root.GetComponent<SceneExtras>() ?? root.AddComponent<SceneExtras>();
				ex.game = game; ex.reactions = scene.extras.reactions; ex.rclips = scene.extras.rclips; ex.eggs = scene.extras.eggs; ex.sceneObjs = objs; ex.eggPrefabs = new GameObject[scene.extras.eggs.Length];
				for (int i = 0; i < scene.extras.eggs.Length; i++)
					ex.eggPrefabs[i] = BuildPrefab(game, "Egg_" + scene.extras.eggs[i].kind, scene.extras.eggs[i].nodes, root.transform, meshes, matInfo, mats);
			}
			if (scene.extras != null && scene.extras.night != null && scene.extras.night.nodes != null && scene.extras.night.nodes.Length > 0)
			{
				var lights = new List<Light>(); var keep = new List<NightNode>();
				foreach (var nn in scene.extras.night.nodes) { Light l; if (objs.ContainsKey(nn.id) && (l = objs[nn.id].GetComponent<Light>()) != null) { lights.Add(l); keep.Add(nn); } }
				scene.extras.night.nodes = keep.ToArray();
				var nf = root.AddComponent<NightFade>(); nf.d = scene.extras.night; nf.lights = lights.ToArray();
			}
			if (scene.extras != null && scene.extras.bolts != null)
				foreach (var b in scene.extras.bolts)
				{
					Node bn = System.Array.Find(scene.nodes, x => x.id == b.id);
					if (bn == null || !bn.hasEm || bn.materials.Length == 0 || !matInfo.ContainsKey(bn.materials[0] ?? "") || !objs.ContainsKey(b.target)) continue;
					AddParticles(game, objs[b.id], bn, matInfo[bn.materials[0]], pmats);
					var lb = objs[b.id].AddComponent<LightningBolt>(); lb.target = objs[b.target].transform; lb.zigs = b.zigs; lb.speed = b.speed; lb.scale = b.scale;
				}
			if (scene.extras != null) BuildFireworks(game, scene, objs, root.transform, matInfo, pmats);
			return root;
		}

		// Builds an inactive copy of an exported prefab hierarchy under holder; the first node is its root.
		static GameObject BuildPrefab(string game, string name, SharkNode[] nodes, Transform holder, Dictionary<string, Mesh> meshes, Dictionary<string, Mat> matInfo, Dictionary<string, Material> mats)
		{
			var top = new GameObject(name); top.transform.SetParent(holder, false); top.SetActive(false);
			var by = new Dictionary<int, GameObject>();
			GameObject rootGo = null;
			foreach (var sn in nodes)
			{
				var g = new GameObject(sn.name); by[sn.id] = g;
				if (rootGo == null) { rootGo = g; g.transform.SetParent(top.transform, false); }
				else g.transform.SetParent(sn.parent != 0 && by.ContainsKey(sn.parent) ? by[sn.parent].transform : rootGo.transform, false);
				g.transform.localPosition = new Vector3(sn.pos[0], sn.pos[1], sn.pos[2]);
				g.transform.localRotation = new Quaternion(sn.rot[0], sn.rot[1], sn.rot[2], sn.rot[3]);
				g.transform.localScale = new Vector3(sn.scale[0], sn.scale[1], sn.scale[2]);
				var mesh = string.IsNullOrEmpty(sn.mesh) ? null : GetMesh(game, sn.mesh, meshes);
				if (mesh == null) continue;
				g.AddComponent<MeshFilter>().sharedMesh = mesh;
				var list = new List<Material>();
				foreach (var key in sn.materials) { Mat info; matInfo.TryGetValue(key ?? "", out info); list.Add(GetMaterial(game, key, info, mats)); }
				if (list.Count == 0) list.Add(GetMaterial(game, null, null, mats));
				while (list.Count < mesh.subMeshCount) list.Add(list[list.Count - 1]);
				if (list.Count > mesh.subMeshCount) list.RemoveRange(mesh.subMeshCount, list.Count - mesh.subMeshCount);
				g.AddComponent<MeshRenderer>().sharedMaterials = list.ToArray();
				if (sn.spin != null && (sn.spin[0] != 0 || sn.spin[1] != 0 || sn.spin[2] != 0)) g.AddComponent<SceneMotion>().spin = new Vector3(sn.spin[0], sn.spin[1], sn.spin[2]);
			}
			return top;
		}

		// Fireworks: each exported rocket / burst prefab becomes an inactive template; the shooter on the guns node launches clones of them.
		static void BuildFireworks(string game, Scene scene, Dictionary<int, GameObject> objs, Transform holder, Dictionary<string, Mat> matInfo, Dictionary<string, Material> pmats)
		{
			var fw = scene.extras.fw;
			if (fw == null || fw.shooters == null || fw.shooters.Length == 0) return;
			var lib = new GameObject[fw.lib.Length];
			for (int i = 0; i < lib.Length; i++)
			{
				var by = new Dictionary<int, GameObject>();
				foreach (var n in fw.lib[i].nodes)
				{
					var g = new GameObject(n.name); by[n.id] = g;
					if (n.parent == 0) { g.transform.SetParent(holder, false); lib[i] = g; g.SetActive(false); }
					else g.transform.SetParent(by[n.parent].transform, false);
					g.transform.localPosition = new Vector3(n.pos[0], n.pos[1], n.pos[2]);
					g.transform.localRotation = new Quaternion(n.rot[0], n.rot[1], n.rot[2], n.rot[3]);
					g.transform.localScale = new Vector3(n.scale[0], n.scale[1], n.scale[2]);
					if (n.hasEm && n.materials.Length > 0 && matInfo.ContainsKey(n.materials[0] ?? ""))
					{
						AddParticles(game, g, new Node { em = n.em, pa = n.pa, pr = n.pr }, matInfo[n.materials[0]], pmats);
						var ps = g.GetComponent<ParticleSystem>();
						var m = ps.main; m.prewarm = false; if (n.pa.autodestruct) m.stopAction = ParticleSystemStopAction.Destroy;
						if (n.hasRing) { var e = ps.emission; e.enabled = false; var v = ps.velocityOverLifetime; v.enabled = false; var sh = ps.shape; sh.enabled = false; }
						if (!n.em.emit && !n.hasRing) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
					}
					var part = g.AddComponent<FwPart>(); part.d = n; part.lib = lib; part.game = game;
				}
			}
			foreach (var sd in fw.shooters)
			{
				if (!objs.ContainsKey(sd.root)) continue;
				var f = objs[sd.root].AddComponent<Fireworks>();
				f.d = sd; f.lib = lib; f.game = game;
			}
		}

		static Color Unpack(long v) { return new Color(((v >> 24) & 255) / 255f, ((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f); }

		// Unity 1.x ellipsoid emitter + particle animator + renderer -> a legacy-equivalent ParticleSystem.
		static void AddParticles(string game, GameObject go, Node n, Mat info, Dictionary<string, Material> cache)
		{
			var e = n.em; var a = n.pa;
			string sh = (info.shaderName ?? "").ToLowerInvariant();
			bool add = sh.Contains("add") || sh.Contains("bloom") || sh.Contains("glow");
			string key = info.id + (add ? "A" : "B");
			Material pm;
			if (!cache.TryGetValue(key, out pm))
			{
				pm = new Material(Resources.Load<Material>("Common/" + (add ? "ParticleAdd" : "ParticleAlpha")));
				pm.name = info.name;
				bool dark = info.color[0] + info.color[1] + info.color[2] < 0.01f;   // black tint with tiny alpha: the original shader ignored it
				var tint = dark ? new Color(1, 1, 1, 0.5f) : new Color(info.color[0], info.color[1], info.color[2], Mathf.Max(info.color[3], 0.25f));
				pm.SetColor("_BaseColor", tint);
				if (!string.IsNullOrEmpty(info.texture))
				{
					var tex = Resources.Load<Texture2D>(game + "/Scene/tex_" + info.texture);
					if (tex != null) pm.SetTexture("_BaseMap", tex);
				}
				cache[key] = pm;
			}
			var ps = go.AddComponent<ParticleSystem>();
			ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			var main = ps.main;
			main.loop = !e.oneShot; main.playOnAwake = true;
			main.duration = 5f;
			main.startLifetime = new ParticleSystem.MinMaxCurve(Mathf.Max(0.1f, e.minEnergy), Mathf.Max(0.1f, e.maxEnergy));
			main.startSize = new ParticleSystem.MinMaxCurve(Mathf.Max(0.01f, e.minSize), Mathf.Max(0.01f, e.maxSize));
			main.startSpeed = 0f;
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.2832f);
			main.simulationSpace = e.simWorld ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
			main.maxParticles = 400;
			main.prewarm = true;
			var em = ps.emission; em.enabled = true;
			em.rateOverTime = new ParticleSystem.MinMaxCurve(e.minEmission, e.maxEmission);
			var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 1f; shape.scale = new Vector3(Mathf.Max(0.001f, e.ellipsoid[0]), Mathf.Max(0.001f, e.ellipsoid[1]), Mathf.Max(0.001f, e.ellipsoid[2]));
			var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
			vel.x = new ParticleSystem.MinMaxCurve(e.world[0] + e.local[0] - e.rnd[0], e.world[0] + e.local[0] + e.rnd[0]);
			vel.y = new ParticleSystem.MinMaxCurve(e.world[1] + e.local[1] - e.rnd[1], e.world[1] + e.local[1] + e.rnd[1]);
			vel.z = new ParticleSystem.MinMaxCurve(e.world[2] + e.local[2] - e.rnd[2], e.world[2] + e.local[2] + e.rnd[2]);
			if (a.force[0] != 0 || a.force[1] != 0 || a.force[2] != 0)
			{
				var f = ps.forceOverLifetime; f.enabled = true; f.space = ParticleSystemSimulationSpace.World;
				f.x = a.force[0]; f.y = a.force[1]; f.z = a.force[2];
			}
			if (a.damping < 1f)
			{
				var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.0001f; lim.dampen = Mathf.Clamp01(1f - a.damping);
			}
			if (a.animColor && a.colors != null && a.colors.Length == 5)
			{
				var col = ps.colorOverLifetime; col.enabled = true;
				var g = new Gradient();
				var ck = new GradientColorKey[5]; var ak = new GradientAlphaKey[5];
				for (int i = 0; i < 5; i++) { var c = Unpack(a.colors[i]); ck[i] = new GradientColorKey(c, i / 4f); ak[i] = new GradientAlphaKey(c.a, i / 4f); }
				g.SetKeys(ck, ak);
				col.color = g;
			}
			if (Mathf.Abs(a.sizeGrow) > 0.0001f)
			{
				var sz = ps.sizeOverLifetime; sz.enabled = true;
				float end = Mathf.Clamp(1f + a.sizeGrow * 0.5f * (e.minEnergy + e.maxEnergy), 0.05f, 8f);
				sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, end));
			}
			var r = go.GetComponent<ParticleSystemRenderer>();
			r.sharedMaterial = pm;
			r.renderMode = ParticleSystemRenderMode.Billboard;
			r.maxParticleSize = Mathf.Max(0.05f, n.pr.maxSize) * 2f;
			ps.Play();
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
