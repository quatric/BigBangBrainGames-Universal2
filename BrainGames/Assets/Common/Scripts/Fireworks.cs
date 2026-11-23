using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BigBangBrain
{
	// The original's FireworksShooter: while on, it keeps launching rockets from the guns under its node.
	public class Fireworks : MonoBehaviour
	{
		public SceneImport.FwShooter d; public GameObject[] lib; public string game;
		static readonly List<Fireworks> all = new List<Fireworks>();
		static AudioSource src; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		Transform[] guns; Coroutine run;
		public static bool Debug_ = System.Environment.GetEnvironmentVariable("BBB_EXTRAS") != null;

		// Switches every shooter in the scene on or off (the games call this when you win and when a new game starts).
		public static void Set(bool on) { foreach (var f in all) if (f != null) { f.CancelInvoke("TurnOn"); f.Toggle(on); } }
		// A win: the guns open up a second or so later (the original's Invoke("ToggleFireworksOn", Random.Range(1, 1.5))).
		public static void Celebrate() { foreach (var f in all) if (f != null) f.Invoke("TurnOn", Random.Range(1f, 1.5f)); }
		void TurnOn() { Toggle(true); }
		public static bool Running { get { foreach (var f in all) if (f != null && f.run != null) return true; return false; } }

		// The original's fireworks sounds have almost no roll-off, so they play flat instead of fading with distance.
		public static void Play(string game, string stem, float vol)
		{
			if (string.IsNullOrEmpty(stem)) return;
			AudioClip c;
			if (!clips.TryGetValue(game + stem, out c)) clips[game + stem] = c = Resources.Load<AudioClip>(game + "/Scene/snd_" + stem);
			if (c == null) return;
			if (src == null) { var go = new GameObject("FireworkAudio"); src = go.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.playOnAwake = false; }
			src.PlayOneShot(c, vol);
			if (Debug_) UnityEngine.Debug.Log("FWSOUND " + stem + " vol=" + vol);
		}

		static float R(float[] r) { return Random.Range(r[0], r[1]); }

		void Awake()
		{
			all.Add(this);
			guns = new Transform[transform.childCount];
			for (int i = 0; i < guns.Length; i++) guns[i] = transform.GetChild(i);
		}
		void OnDestroy() { all.Remove(this); }
		void Start() { if (System.Environment.GetEnvironmentVariable("BBB_EXTRAS") == "fireworks") { Invoke("TurnOn", 1f); if (System.Environment.GetEnvironmentVariable("FW_SHOT") != null) StartCoroutine(Shots()); } }   // test hook
		IEnumerator Shots() { for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(i == 0 ? 3f : 0.9f); ScreenCapture.CaptureScreenshot(System.Environment.GetEnvironmentVariable("FW_SHOT") + "_" + i + ".png"); } }

		void Toggle(bool on)
		{
			if (on && run == null && guns.Length > 0) run = StartCoroutine(Shoot());
			else if (!on && run != null) { StopCoroutine(run); run = null; }
		}

		IEnumerator Shoot()
		{
			while (true)
			{
				int n = (int)R(d.burstAmount);
				for (int i = 0; i < n; i++)
				{
					var pick = lib[d.prefabs[Random.Range(0, d.prefabs.Length)]];
					var gun = guns[Random.Range(0, guns.Length)];
					Launch(pick, gun.position, gun.rotation);
					if (Random.value < 0.25f) Play(game, d.whistle, d.whistleVol);
					yield return new WaitForSeconds(R(d.fireDelay));
				}
				yield return new WaitForSeconds(R(d.burstDelay));
			}
		}

		public static GameObject Launch(GameObject template, Vector3 pos, Quaternion rot)
		{
			var go = Instantiate(template, pos, rot);
			go.SetActive(true);
			if (Debug_) { var cm = Camera.main; UnityEngine.Debug.Log("FWSPAWN " + template.name + " " + pos.ToString("F0") + " ps=" + go.GetComponentsInChildren<ParticleSystem>(true).Length + (cm != null ? " cam=" + cm.transform.position.ToString("F0") + " fwd=" + cm.transform.forward.ToString("F2") + " vp=" + cm.WorldToViewportPoint(pos).ToString("F2") : "")); }
			return go;
		}
	}

	// One node of a firework prefab: the original's InitialVelocity, InstantiateSetOfRandomAfterDelay, DestroyAfterDelay,
	// RandomRotationAtStart, StopEmittingParticleAfterDelay, UnparentAtStart, EmitRingOfExpandingParticles and its sound.
	public class FwPart : MonoBehaviour
	{
		public SceneImport.FwNode d; public GameObject[] lib; public string game;

		static float R(float[] r) { return Random.Range(r[0], r[1]); }

		void Awake()
		{
			if (d.rrAxis < 0) return;
			var e = transform.eulerAngles; var before = transform.rotation;
			int a = d.rrAxis;   // X0 Y1 Z2 XY3 XZ4 YZ5 XYZ6
			if (a == 0 || a == 3 || a == 4 || a == 6) e.x = Random.Range(0f, 360f);
			if (a == 1 || a == 3 || a == 5 || a == 6) e.y = Random.Range(0f, 360f);
			if (a == 2 || a == 4 || a == 5 || a == 6) e.z = Random.Range(0f, 360f);
			transform.eulerAngles = e;
			if (d.rrAmt != 1f) transform.rotation = Quaternion.Lerp(before, transform.rotation, d.rrAmt);
		}

		void Start()
		{
			if (d.unparent) transform.SetParent(null, true);
			if (d.hasBody)
			{
				var rb = gameObject.AddComponent<Rigidbody>(); rb.useGravity = false; rb.linearDamping = d.drag;
				var v = new Vector3(d.vel[0], d.vel[1], d.vel[2]); if (!d.velWorld) v = transform.TransformDirection(v);
				if (d.velRnd != 0f) { float m = v.magnitude, r = m * d.velRnd / 100f; v = v.normalized * (m + Random.Range(-r, r)); }
				rb.linearVelocity = v;
			}
			if (!string.IsNullOrEmpty(d.sound)) Fireworks.Play(game, d.sound, Mathf.Min(1f, d.soundVol) * 0.6f);
			if (d.hasSpawn) StartCoroutine(SpawnSet());
			if (d.destroy >= 0f) StartCoroutine(DestroyLater());
			if (d.stop >= 0f) StartCoroutine(StopLater());
			if (d.hasRing) StartCoroutine(Ring());
		}

		IEnumerator SpawnSet()
		{
			int n = (int)R(d.spawn.amount);
			var pick = lib[d.spawn.prefabs[Random.Range(0, d.spawn.prefabs.Length)]];
			float all = R(d.spawn.delay);
			for (int i = 0; i < n; i++) StartCoroutine(SpawnOne(pick, d.spawn.all ? all : R(d.spawn.delay)));
			yield return new WaitForSeconds(R(d.spawn.delay));
			foreach (var p in GetComponentsInChildren<FwPart>()) if (p.d.toggle) p.StopEmitting();   // the original's Toggle(false) broadcast
		}

		IEnumerator SpawnOne(GameObject pick, float wait)
		{
			yield return new WaitForSeconds(wait);
			Fireworks.Launch(pick, transform.position, transform.rotation);
		}

		public void StopEmitting() { var ps = GetComponent<ParticleSystem>(); if (ps != null) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting); }

		IEnumerator StopLater() { yield return new WaitForSeconds(d.stop); StopEmitting(); }

		IEnumerator DestroyLater()
		{
			yield return new WaitForSeconds(d.destroy);
			if (d.detach)
				for (int i = transform.childCount - 1; i >= 0; i--) { var c = transform.GetChild(i); c.SetParent(null, true); Destroy(c.gameObject, 10f); }
			Destroy(gameObject);
		}

		IEnumerator Ring()
		{
			if (d.ring.delay > 0f) yield return new WaitForSeconds(d.ring.delay);
			var ps = GetComponent<ParticleSystem>(); if (ps == null) yield break;
			if (!ps.isPlaying) ps.Play();
			bool world = ps.main.simulationSpace == ParticleSystemSimulationSpace.World;
			int n = (int)R(d.ring.amount); float mag = R(d.ring.mag);
			var col = new Color(d.ring.color[0], d.ring.color[1], d.ring.color[2], d.ring.color[3]);
			for (int i = 0; i < n; i++)
			{
				float a = (float)i / n * 6.283f;
				var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
				var p = transform.position + dir; var v = transform.TransformDirection(dir * mag);
				if (!world) { p = transform.InverseTransformPoint(p); v = transform.InverseTransformDirection(v); }
				var ep = new ParticleSystem.EmitParams { position = p, velocity = v, startSize = R(d.ring.size), startLifetime = R(d.ring.energy), startColor = col, applyShapeToPosition = false };
				ps.Emit(ep, 1);
			}
		}
	}

	// Echo and Fallacy: after the last question the sky lights fade to a night colour (NightMaterialFader), and back for the next game.
	public class NightFade : MonoBehaviour
	{
		public SceneImport.NightData d; public Light[] lights;
		Color[] day; static NightFade inst; Coroutine run;

		void Awake() { inst = this; }
		void Start() { day = new Color[lights.Length]; for (int i = 0; i < lights.Length; i++) day[i] = lights[i].color; if (System.Environment.GetEnvironmentVariable("BBB_EXTRAS") == "fireworks") Invoke("Night_", 3f); }
		void Night_() { Set(true); }   // test hook
		void OnDestroy() { if (inst == this) inst = null; }

		public static void Set(bool night) { if (inst != null && inst.day != null) { if (inst.run != null) inst.StopCoroutine(inst.run); inst.run = inst.StartCoroutine(inst.Fade(night)); } }

		IEnumerator Fade(bool night)
		{
			var from = new Color[lights.Length]; for (int i = 0; i < lights.Length; i++) from[i] = lights[i].color;
			float len = night ? d.toNight : d.toDay;
			for (float t = 0f; t < len; t += Time.deltaTime)
			{
				for (int i = 0; i < lights.Length; i++) lights[i].color = Color.Lerp(from[i], Goal(i, night), t / len);
				yield return null;
			}
			for (int i = 0; i < lights.Length; i++) lights[i].color = Goal(i, night);
			run = null;
		}

		Color Goal(int i, bool night) { var n = d.nodes[i].night; return night ? new Color(n[0], n[1], n[2]) : day[i]; }
	}
}
