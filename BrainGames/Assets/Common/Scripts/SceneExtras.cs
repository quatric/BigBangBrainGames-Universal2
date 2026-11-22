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
		public SceneImport.ReactionAnim[] reactions; public SceneImport.ReactionClip[] rclips;
		// the game's talking character: its picture, its speech text and its resting picture (set by each game's UI)
		static RawImage charFace; static Text charSays; static Texture2D charIdle; static int reacting;
		public static void Attach(RawImage face, Text says, Texture2D idle) { charFace = face; charSays = says; charIdle = idle; reacting = 0; }

		// plays one of the character's custom animations (the original's "Custom/<name>" sprite animation)
		public void Act(string name)
		{
			if (charFace == null || reactions == null || reacting > 0) return;
			var a = System.Array.Find(reactions, r => r.name == name);
			if (a != null) StartCoroutine(PlayAct(a));
		}

		Texture2D RTex(string key) { return string.IsNullOrEmpty(key) ? null : Resources.Load<Texture2D>(game + "/Scene/tex_" + key); }

		Texture2D FrameTexture(SceneImport.ReactionAnim a, int i, float within)
		{
			var c = System.Array.Find(rclips, x => x.id == a.clips[i]);
			if (c == null || c.textures == null || c.textures.Length == 0) return null;
			float back = 0f;
			for (int k = i - 1; k >= 0 && a.clips[k] == a.clips[i]; k--) back += a.delays[k];
			float len = 0f; foreach (var d in c.delays) len += d;
			float t = within + back;
			t = c.wrap == 1 ? Mathf.Repeat(t, len) : c.wrap == 2 ? Mathf.PingPong(t, len) : Mathf.Clamp(t, 0f, len);
			float acc = 0f; int f = 0;
			while (f < c.delays.Length - 1 && acc + c.delays[f] < t - 0.01f) { acc += c.delays[f]; f++; }
			return RTex(c.textures[Mathf.Min(f, c.textures.Length - 1)]);
		}

		IEnumerator PlayAct(SceneImport.ReactionAnim a)
		{
			reacting++;
			if (dbg) Debug.Log("ACT " + a.name);
			for (int i = 0; i < a.delays.Length && charFace != null; i++)
			{
				if (a.text != null && i < a.text.Length && charSays != null) charSays.text = a.text[i];
				if (a.sounds != null && i < a.sounds.Length) Say(a.sounds[i], 1f);
				for (float t = 0f; t < a.delays[i] && charFace != null; t += Time.deltaTime)
				{
					var tex = FrameTexture(a, i, t); if (tex != null) { if (dbg && charFace.texture != tex) Debug.Log("ACTFRAME " + a.name + " " + i + " " + tex.name + " text=" + (charSays != null ? charSays.text.Replace('\n', '/') : "")); charFace.texture = tex; }
					yield return null;
				}
			}
			if (charFace != null) charFace.texture = charIdle;
			if (charSays != null) charSays.text = "";
			reacting--;
		}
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
			if (eggs != null) { hover = new float[eggs.Length]; fired = new bool[eggs.Length]; eggLive = new GameObject[eggs.Length]; cookieOffUntil = new float[eggs.Length]; hitObj = new GameObject[eggs.Length]; hitFrom = new Vector3[eggs.Length]; hitDone = new bool[eggs.Length]; restoring = new bool[eggs.Length]; }
			string tt = System.Environment.GetEnvironmentVariable("BBB_EXTRAS");
			if (eggs != null && tt != null && tt.StartsWith("egg:")) StartCoroutine(Delayed(tt.Substring(4)));
			if (petri != null && petriTexture != null) StartCoroutine(PetriLoop());
			if (shark != null && sharkPrefab != null) StartCoroutine(SharkLoop());
			string t = System.Environment.GetEnvironmentVariable("BBB_EXTRAS");   // test hook: show a visitor straight away
			if (t == "petri" && petri != null) StartCoroutine(PlayPetri());
			if (t == "shark" && shark != null) StartCoroutine(Fin());
			if (t != null && t.StartsWith("act:")) StartCoroutine(ActLater(t.Substring(4)));
		}

		IEnumerator ActLater(string n) { yield return new WaitForSeconds(1f); Act(n); }

		IEnumerator Delayed(string kind)
		{
			yield return new WaitForSeconds(0.5f);
			for (int i = 0; i < eggs.Length; i++) if (eggs[i].kind == kind) { born = -100f; React(i); if (System.Environment.GetEnvironmentVariable("BBB_DROP") != null) { yield return new WaitForSeconds(6f); React(i); } yield break; }
		}

		void Update()
		{
			if (eggs != null) UpdateHover();
			string s = Input.inputString;
			if (string.IsNullOrEmpty(s)) return;
			typed = (typed + s.ToLowerInvariant());
			if (typed.Length > 16) typed = typed.Substring(typed.Length - 16);
			if (petri != null && petriTexture != null && typed.EndsWith("petri")) { typed = ""; StartCoroutine(PlayPetri()); }
			if (shark != null && sharkPrefab != null && typed.EndsWith("sharkysnark")) { typed = ""; if (fins < 10) { Say(shark.crumb, shark.crumbVol); StartCoroutine(Fin()); } else Say(shark.yay, shark.yayVol); }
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
			if (petri.customs != null && petri.customs.Length > 0) Act(petri.customs[Random.Range(0, petri.customs.Length)]);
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

		void Do(SceneImport.EggData e) { if (e.actions != null && e.actions.Length > 0) Act(e.actions[Random.Range(0, e.actions.Length)]); }

		// the cookie spins faster for a few seconds each time it is clicked (ConstantRotationIncreaseOnClick)
		float spinExtra; int clickSounds; AudioSource wheeSrc;

		IEnumerator ClickSpin(int i, GameObject inst)
		{
			SceneImport.SharkNode cn = null;
			foreach (var n in eggs[i].nodes) if (n.hasClick) cn = n;
			if (cn == null) yield break;
			Transform ct = null;
			foreach (var tr in inst.GetComponentsInChildren<Transform>(true)) if (tr.name == cn.name) ct = tr;
			var motion = ct != null ? ct.GetComponent<SceneMotion>() : null;
			if (motion == null) yield break;
			Vector3 axis = motion.spin; float baseMag = axis.magnitude; if (baseMag <= 0f) yield break;
			axis /= baseMag; spinExtra = 0f;
			yield return new WaitForSeconds(cn.clickDelay);
			bool auto = dbg && System.Environment.GetEnvironmentVariable("BBB_CLICK") != null; float autoAt = Time.time + 3f; int autos = 0;
			while (inst != null)
			{
				motion.spin = axis * (baseMag + spinExtra);
				bool click = Input.GetMouseButtonDown(0) && HitScreen(inst, Input.mousePosition);
				if (auto && autos < 3 && Time.time > autoAt + autos * 0.5f) { click = true; autos++; }
				if (click) StartCoroutine(Boost(cn));
				yield return null;
			}
		}

		bool HitScreen(GameObject inst, Vector3 mouse)
		{
			var cam = Camera.main; if (cam == null) return false;
			bool any = false; Rect r = new Rect();
			foreach (var rd in inst.GetComponentsInChildren<Renderer>())
			{
				var b = rd.bounds;
				for (int k = 0; k < 8; k++)
				{
					var c = new Vector3(k % 2 == 0 ? b.min.x : b.max.x, (k / 2) % 2 == 0 ? b.min.y : b.max.y, k < 4 ? b.min.z : b.max.z);
					var sp = cam.WorldToScreenPoint(c);
					if (sp.z <= 0) continue;
					if (!any) { r = new Rect(sp.x, sp.y, 0, 0); any = true; } else r = Rect.MinMaxRect(Mathf.Min(r.xMin, sp.x), Mathf.Min(r.yMin, sp.y), Mathf.Max(r.xMax, sp.x), Mathf.Max(r.yMax, sp.y));
				}
			}
			return any && r.Contains(mouse);
		}

		IEnumerator Boost(SceneImport.SharkNode cn)
		{
			if (clickSounds < 3) { Say(cn.clickSound, cn.clickVol); clickSounds++; }
			float len = Mathf.Max(0.1f, cn.clickLength), added = 0f;
			for (float t = 0f; t < len; t += Time.deltaTime)
			{
				float d = Time.deltaTime * cn.clickAmount / len; added += d; spinExtra += d;
				if (spinExtra > cn.clickThreshold && !string.IsNullOrEmpty(cn.wheeSound) && (wheeSrc == null || !wheeSrc.isPlaying))
				{
					var c = Resources.Load<AudioClip>(game + "/Scene/snd_" + cn.wheeSound);
					if (c != null) { if (wheeSrc == null) wheeSrc = gameObject.AddComponent<AudioSource>(); wheeSrc.clip = c; wheeSrc.Play(); }
				}
				yield return null;
			}
			if (dbg) Debug.Log("CLICKSPIN peak extra=" + spinExtra);
			while (added > 0f)
			{
				float d = Time.deltaTime * cn.clickAmount / len; added -= d; spinExtra -= d;
				if (added < 0f) spinExtra -= added;
				yield return null;
			}
			clickSounds--;
		}

		// the cookie's trigger sphere: the first scene collider it touches is flung to the goal and later brought back
		class CookieHit : MonoBehaviour
		{
			public System.Action<Collider> hit;
			void OnTriggerEnter(Collider o) { hit?.Invoke(o); }
		}

		GameObject[] hitObj; Vector3[] hitFrom; bool[] hitDone, restoring;

		IEnumerator Fling(int i, Transform other)
		{
			var e = eggs[i]; var goal = Obj(e.cgoal);
			if (goal == null || other == null) yield break;
			hitObj[i] = other.gameObject; hitFrom[i] = other.position;
			SceneImport.SharkNode cn = null; foreach (var n in e.nodes) if (n.hitSound != null && n.hitSound != "") cn = n;
			if (cn != null) Say(cn.hitSound, cn.hitVol);
			if (dbg) Debug.Log("COOKIEHIT " + other.name);
			Vector3 p0 = other.position, p1 = goal.position;
			for (float t = 0f; t < Mathf.Max(0.1f, e.outLen) && other != null; t += Time.deltaTime)
			{ other.position = Vector3.Lerp(p0, p1, Mathf.Sin(t / Mathf.Max(0.1f, e.outLen) * Mathf.PI * 0.5f)); yield return null; }
			if (other != null) other.position = p1;
		}

		IEnumerator Restore(int i, GameObject cookie)
		{
			restoring[i] = true;
			var e = eggs[i]; var held = hitObj[i];
			if (held != null)
			{
				yield return new WaitForSeconds(4f);
				if (held != null)
				{
					Vector3 p0 = held.transform.position, p1 = hitFrom[i];
					for (float t = 0f; t < Mathf.Max(0.1f, e.inLen) && held != null; t += Time.deltaTime)
					{ held.transform.position = Vector3.Lerp(p0, p1, Mathf.Sin(t / Mathf.Max(0.1f, e.inLen) * Mathf.PI * 0.5f)); yield return null; }
					if (held != null) held.transform.position = p1;
				}
				if (dbg && held != null) Debug.Log("COOKIEBACK " + held.name + " " + held.transform.position);
				hitObj[i] = null;
			}
			yield return new WaitForSeconds(1f);
			if (cookie != null) Destroy(cookie);
			restoring[i] = false; hitDone[i] = false;
		}

		IEnumerator Cookie(int i)
		{
			var e = eggs[i];
			if (Time.time - born < e.delayUntilEffect || Time.time < cookieOffUntil[i] || restoring[i]) yield break;   // the original enables it only after a while
			var sp = Obj(e.spawn); var goal = Obj(e.goal);
			if (sp == null || goal == null) yield break;
			if (eggLive[i] == null)
			{
				var inst = Spawn(i); eggLive[i] = inst;
				var t = inst.transform.GetChild(0);
				t.position = sp.position; t.rotation = sp.rotation; t.localScale = sp.lossyScale;
				StartCoroutine(ClickSpin(i, inst));
				hitDone[i] = false; hitObj[i] = null;
				foreach (var n in e.nodes)
					if (n.hasSphere)
					{
						Transform nt = null; foreach (var tr in inst.GetComponentsInChildren<Transform>(true)) if (tr.name == n.name) nt = tr;
						if (nt == null) continue;
						var sc = nt.gameObject.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = n.sphereR; sc.center = new Vector3(n.sphereC[0], n.sphereC[1], n.sphereC[2]);
						var rb0 = nt.gameObject.AddComponent<Rigidbody>(); rb0.isKinematic = true; rb0.useGravity = false;
						int ii = i; nt.gameObject.AddComponent<CookieHit>().hit = o =>
						{
							if (hitDone[ii] || o.transform.IsChildOf(inst.transform) || o.transform.IsChildOf(transform) == false) return;
							hitDone[ii] = true; StartCoroutine(Fling(ii, o.transform));
						};
					}
				cookieOffUntil[i] = Time.time + e.turnOff; Say(e.snd1, e.vol1); Do(e);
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
				// hovering again lets it drop away; whatever it flung comes back after four seconds
				var go = eggLive[i]; eggLive[i] = null; Say(e.snd2, e.vol2);
				foreach (var rb in go.GetComponentsInChildren<Rigidbody>()) { rb.isKinematic = false; rb.useGravity = true; rb.linearVelocity = Vector3.down * 20f; }
				StartCoroutine(Restore(i, go));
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
				Say(e.snd1, e.vol1); Do(e);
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
