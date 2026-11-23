using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BigBangBrain
{
	// The original's LightningBolt: a chain of `zigs` glow particles from this node to a target, re-jittered with noise every frame
	// while on. The two glow lights at its ends are not ported.
	public class LightningBolt : MonoBehaviour
	{
		public Transform target; public int zigs = 10; public float speed = 1f, scale = 1f;
		static readonly List<LightningBolt> all = new List<LightningBolt>();
		ParticleSystem ps; ParticleSystem.Particle[] buf; bool on;

		void Awake()
		{
			all.Add(this);
			ps = GetComponent<ParticleSystem>();
			var e = ps.emission; e.enabled = false;
			var v = ps.velocityOverLifetime; v.enabled = false;
			var sh = ps.shape; sh.enabled = false;
			var m = ps.main; m.loop = false; m.startLifetime = 0.5f; m.maxParticles = zigs + 10; m.simulationSpace = ParticleSystemSimulationSpace.World; m.prewarm = false;
			buf = new ParticleSystem.Particle[zigs + 10];
			ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.Play();
		}
		void OnDestroy() { all.Remove(this); }
		void Start() { if (System.Environment.GetEnvironmentVariable("BBB_EXTRAS") == "bolt") StartCoroutine(Shot()); }   // test hook
		IEnumerator Shot() { yield return new WaitForSeconds(1f); Toggle(true); yield return new WaitForSeconds(1.5f); ScreenCapture.CaptureScreenshot(System.Environment.GetEnvironmentVariable("BOLT_SHOT") + "_" + name.Replace(' ', '_') + ".png"); yield return new WaitForSeconds(0.5f); Toggle(false); }

		public void Toggle(bool o) { on = o; if (o && ps.particleCount < zigs) ps.Emit(zigs - ps.particleCount); }

		// switches the bolt whose node name starts with `name` on for `secs`
		public static void Pulse(string name, float secs)
		{
			foreach (var b in all) if (b != null && b.name.StartsWith(name)) b.StartCoroutine(b.Run(secs));
		}
		IEnumerator Run(float secs) { Toggle(true); yield return new WaitForSeconds(secs); Toggle(false); }

		// stands in for the original's Perlin noise (-1..1)
		static float N(float a, float x, float y, float z) { return (Mathf.PerlinNoise(a + x, a + y + z * 0.7f) - 0.5f) * 2f; }

		void LateUpdate()
		{
			int n = ps.GetParticles(buf);
			if (n <= 0 || target == null) return;
			float t1 = Time.time * speed * 0.1365143f, t2 = Time.time * speed * 1.21688f, t3 = Time.time * speed * 2.5564f;
			Vector3 prev = Vector3.zero;
			for (int i = 0; i < n; i++)
			{
				if (i >= zigs) { buf[i].remainingLifetime = 0f; continue; }
				var p = Vector3.Lerp(transform.position, target.position, (float)i / zigs);
				p += new Vector3(N(t1, p.x, p.y, p.z), N(t2 + 31f, p.x, p.y, p.z), N(t3 + 67f, p.x, p.y, p.z)) * scale * ((float)i / zigs);
				buf[i].position = p; buf[i].velocity = Vector3.zero;
				if (on) buf[i].remainingLifetime = 0.5f;
				prev = p;
			}
			ps.SetParticles(buf, n);
		}
	}
}
