using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BigBangBrain
{
	// The original's two hidden visitors: the pet duck that peeks in over the screen edge (type "petri") and the shark fin
	// that cruises across the water (type "sharkysnark"). Both also turn up on their own after a long, random wait.
	public class SceneExtras : MonoBehaviour
	{
		public SceneImport.PetriData petri; public Texture2D petriTexture;
		public SceneImport.SharkData shark; public GameObject sharkPrefab;
		public SceneImport.EggData[] eggs; public GameObject[] eggPrefabs; public System.Collections.Generic.Dictionary<int, GameObject> sceneObjs;
		float[] hover; bool[] fired; GameObject[] eggLive; float born; float[] cookieOffUntil;
		public string game;
		string typed = "";
		AudioSource src;
		// plays one of the original's clips (exported next to the scene as snd_<name>)
		void Say(string clip, float vol)
		{
			if (string.IsNullOrEmpty(clip)) return;
			var c = Resources.Load<AudioClip>(game + "/Scene/snd_" + clip);
			if (c == null) return;
			if (src == null) { src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.playOnAwake = false; }
			src.PlayOneShot(c, vol);
			if (dbg) Debug.Log("SOUND " + clip + " vol=" + vol);
		}

		int fins; bool duckBusy; bool dbg = System.Environment.GetEnvironmentVariable("BBB_EXTRAS") != null;
		Canvas canvas; RectTransform duck;

		void Start()
		{
			born = Time.time;
			if (eggs != null) { hover = new float[eggs.Length]; fired = new bool[eggs.Length]; eggLive = new GameObject[eggs.Length]; cookieOffUntil = new float[eggs.Length]; }
			string tt = System.Environment.GetEnvironmentVariable("BBB_EXTRAS");
			if (eggs != null && tt != null && tt.StartsWith("egg:")) StartCoroutine(Delayed(tt.Substring(4)));
			if (petri != null && petriTexture != null) StartCoroutine(PetriLoop());
			if (shark != null && sharkPrefab != null) StartCoroutine(SharkLoop());
			string t = System.Environment.GetEnvironmentVariable("BBB_EXTRAS");   // test hook: show a visitor straight away
			if (t == "petri" && petri != null) StartCoroutine(PlayPetri());
			if (t == "shark" && shark != null) StartCoroutine(Fin());
		}

		IEnumerator Delayed(string kind)
		{
			yield return new WaitForSeconds(0.5f);
			for (int i = 0; i < eggs.Length; i++) if (eggs[i].kind == kind) { born = -100f; React(i); yield break; }
		}

		void Update()
		{
			if (eggs != null) UpdateHover();
			string s = Input.inputString;
			if (string.IsNullOrEmpty(s)) return;
			typed = (typed + s.ToLowerInvariant());
			if (typed.Length > 16) typed = typed.Substring(typed.Length - 16);
			if (petri != null && petriTexture != null && typed.EndsWith("petri")) { typed = ""; StartCoroutine(PlayPetri()); }
			if (shark != null && sharkPrefab != null && typed.EndsWith("sharkysnark")) { typed = ""; if (fins < 10) StartCoroutine(Fin()); }
		}

		IEnumerator PetriLoop()
		{
			yield return new WaitForSeconds(Random.Range(petri.delayMin, petri.delayMax));
			while (true) { yield return PlayPetri(); yield return new WaitForSeconds(Random.Range(600f, 1000f)); }
		}

		IEnumerator QuackAfter(float d)
		{
			yield return new WaitForSeconds(d);
			Say(petri.sounds[Random.Range(0, petri.sounds.Length)], petri.soundVol);
		}

		IEnumerator PlayPetri()
		{
			if (duckBusy || petri.clips == null || petri.clips.Length == 0) yield break;
			duckBusy = true;
			if (canvas == null)
			{
				var cg = new GameObject("DuckCanvas"); cg.transform.SetParent(transform, false);
				canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
				var im = new GameObject("Duck"); im.transform.SetParent(cg.transform, false);
				var raw = im.AddComponent<RawImage>(); raw.texture = petriTexture; raw.raycastTarget = false;
				raw.color = new Color(1, 1, 1, 1);
				duck = im.GetComponent<RectTransform>();
				duck.anchorMin = duck.anchorMax = Vector2.zero; duck.pivot = new Vector2(0.5f, 0.5f);
			}
			var clip = petri.clips[Random.Range(0, petri.clips.Length)];
			if (petri.sounds != null && petri.sounds.Length > 0)
			{
				int ci = System.Array.FindIndex(petri.clips, c => c == clip);
				float d = petri.soundDelays != null && ci >= 0 && ci < petri.soundDelays.Length ? petri.soundDelays[ci] : 0f;
				StartCoroutine(QuackAfter(d));
			}
			float end = clip.times[clip.times.Length - 1], t = 0f;
			duck.gameObject.SetActive(true);
			while (t <= end)
			{
				float x = Eval(clip.times, clip.xs, t), y = Eval(clip.times, clip.ys, t);
				// GUITexture: position and scale are fractions of the screen, the texture is centred on the position
				float w = Screen.width * petri.sx * 2f, h = Screen.height * petri.sy * 2f;
				duck.sizeDelta = new Vector2(w, h);
				duck.anchoredPosition = new Vector2(x * Screen.width, y * Screen.height);
				t += Time.deltaTime;
				yield return null;
			}
			duck.gameObject.SetActive(false);
			duckBusy = false;
		}

		static float Eval(float[] ts, float[] vs, float t)
		{
			if (t <= ts[0]) return vs[0];
			for (int i = 1; i < ts.Length; i++)
				if (t <= ts[i]) { float k = (t - ts[i - 1]) / Mathf.Max(1e-5f, ts[i] - ts[i - 1]); return Mathf.Lerp(vs[i - 1], vs[i], Mathf.SmoothStep(0, 1, k)); }
			return vs[vs.Length - 1];
		}

		IEnumerator SharkLoop()
		{
			yield return new WaitForSeconds(Random.Range(shark.delayMin, shark.delayMax));
			while (true) { yield return Fin(); yield return new WaitForSeconds(Random.Range(shark.freqMin, shark.freqMax)); }
		}

		IEnumerator Fin()
		{
			fins++;
			var f = Instantiate(sharkPrefab, transform);
			f.name = "SharkFin";
			f.transform.localPosition = new Vector3(shark.startX, shark.startY, shark.startZ + Random.Range(-40f, 40f));
			f.transform.localScale = Vector3.one * (1f + Random.Range(-0.3f, 0.3f));
			f.SetActive(true);
			Say(shark.crumb, shark.crumbVol);
			// the original pushed it with a constant force of -200 against a drag of 10: it settles at about 20 units a second
			float v = 0f;
			while (f.transform.position.x > -300f)
			{
				v += 200f * Time.deltaTime; v *= Mathf.Max(0f, 1f - 10f * Time.deltaTime);
				f.transform.position += Vector3.left * v * Time.deltaTime;
				if (dbg && Time.frameCount % 120 == 0 && Camera.main != null) Debug.Log("FIN x=" + f.transform.position.x + " vp=" + Camera.main.WorldToViewportPoint(f.transform.position));
				yield return null;
			}
			Destroy(f);
			fins--;
		}

		// ---- the four corner easter eggs: hover the mouse in a screen corner for half a second ----
		void UpdateHover()
		{
			var mp = Input.mousePosition;
			float W = Screen.width, H = Screen.height;
			for (int i = 0; i < eggs.Length; i++)
			{
				var e = eggs[i];
				float dx = (mp.x / W - e.ox) * (W / H), dy = mp.y / H - e.oy;
				bool inside = mp.x >= 0 && mp.y >= 0 && mp.x <= W && mp.y <= H && Mathf.Sqrt(dx * dx + dy * dy) <= e.radius;
				if (!inside) { hover[i] = 0f; fired[i] = false; continue; }
				hover[i] += Time.deltaTime;
				if (!fired[i] && hover[i] >= e.hoverDelay) { fired[i] = true; React(i); }
			}
		}

		Transform Obj(int id) { GameObject g; return sceneObjs != null && sceneObjs.TryGetValue(id, out g) ? g.transform : null; }

		GameObject Spawn(int i)
		{
			var inst = Instantiate(eggPrefabs[i], transform);
			inst.name = "Egg_" + eggs[i].kind; inst.SetActive(true);
			return inst;
		}

		void React(int i)
		{
			var e = eggs[i];
			if (e.kind == "cookie") StartCoroutine(Cookie(i));
			else if (e.kind == "flower") StartCoroutine(Flower(i));
			else if (eggLive[i] == null) StartCoroutine(Donut(i));
		}

		IEnumerator Cookie(int i)
		{
			var e = eggs[i];
			if (Time.time - born < e.delayUntilEffect || Time.time < cookieOffUntil[i]) yield break;   // the original enables it only after a while
			var sp = Obj(e.spawn); var goal = Obj(e.goal);
			if (sp == null || goal == null) yield break;
			if (eggLive[i] == null)
			{
				var inst = Spawn(i); eggLive[i] = inst;
				var t = inst.transform.GetChild(0);
				t.position = sp.position; t.rotation = sp.rotation; t.localScale = sp.lossyScale;
				cookieOffUntil[i] = Time.time + e.turnOff; Say(e.snd1, e.vol1);
				float k = 0f;
				Vector3 p0 = sp.position, p1 = goal.position; Quaternion r0 = sp.rotation, r1 = goal.rotation;
				while (k < 1f && t != null)
				{
					k += Time.deltaTime / Mathf.Max(0.1f, e.flyTime);
					float s = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k));
					t.position = Vector3.Lerp(p0, p1, s); t.rotation = Quaternion.Slerp(r0, r1, s);
					yield return null;
				}
				if (dbg && Camera.main != null) Debug.Log("COOKIE vp=" + Camera.main.WorldToViewportPoint(t.position) + " scale=" + t.lossyScale);
			}
			else
			{
				// hovering again lets it drop away
				var t = eggLive[i].transform.GetChild(0);
				var rb = t.gameObject.AddComponent<Rigidbody>(); rb.useGravity = true; rb.linearVelocity = Vector3.down * 20f;
				var go = eggLive[i]; eggLive[i] = null; Say(e.snd2, e.vol2);
				Destroy(go, 4f);
			}
		}

		IEnumerator Flower(int i)
		{
			var e = eggs[i];
			var sp = Obj(e.spawn); var par = Obj(e.parent);
			if (sp == null) yield break;
			if (eggLive[i] == null)
			{
				var inst = Spawn(i); eggLive[i] = inst;
				var t = inst.transform.GetChild(0);
				t.position = sp.position; t.rotation = sp.rotation;
				if (par != null) t.SetParent(par, true);
				Say(e.snd1, e.vol1);
				float k = 0f;
				Vector3 end = par != null ? Vector3.one : sp.lossyScale;
				t.localScale = Vector3.one * 0.0001f;
				while (k < 1f && t != null)
				{
					k += Time.deltaTime / 0.5f;
					t.localScale = Vector3.Lerp(Vector3.one * 0.0001f, end, Mathf.SmoothStep(0, 1, Mathf.Clamp01(k)));
					yield return null;
				}
			}
			else
			{
				var go = eggLive[i]; eggLive[i] = null; Say(e.snd2, e.vol2);
				var t = go.transform.GetChild(0);
				Vector3 from = t.localScale; float k = 0f;
				while (k < 1f && t != null)
				{
					k += Time.deltaTime / 0.5f;
					t.localScale = Vector3.Lerp(from, Vector3.one * 0.0001f, Mathf.Clamp01(k));
					yield return null;
				}
				Destroy(go);
			}
		}

		IEnumerator Donut(int i)
		{
			var e = eggs[i];
			var inst = Spawn(i); eggLive[i] = inst; Say(e.snd1, e.vol1);
			SceneImport.SharkNode body = null;
			foreach (var n in e.nodes) if (n.hasBody) body = n;
			if (body != null)
			{
				Transform bt = null;
				foreach (var tr in inst.GetComponentsInChildren<Transform>()) if (tr.name == body.name) bt = tr;
				if (bt != null)
				{
					var rb = bt.gameObject.AddComponent<Rigidbody>();
					rb.mass = Mathf.Max(0.01f, body.mass); rb.linearDamping = body.drag; rb.useGravity = body.gravity;
					rb.linearVelocity = bt.TransformDirection(new Vector3(body.initVel[0], body.initVel[1], body.initVel[2]));
					float t0 = Time.time;
					while (bt != null && Time.time - t0 < 60f && bt.position.magnitude < 4000f) { if (dbg && Time.frameCount % 20 == 0 && Camera.main != null) Debug.Log("DONUT vp=" + Camera.main.WorldToViewportPoint(bt.position)); yield return null; }
				}
			}
			Destroy(inst);
			eggLive[i] = null;
		}
	}
}
