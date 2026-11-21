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
		string typed = "";
		int fins; bool duckBusy; bool dbg = System.Environment.GetEnvironmentVariable("BBB_EXTRAS") != null;
		Canvas canvas; RectTransform duck;

		void Start()
		{
			if (petri != null && petriTexture != null) StartCoroutine(PetriLoop());
			if (shark != null && sharkPrefab != null) StartCoroutine(SharkLoop());
			string t = System.Environment.GetEnvironmentVariable("BBB_EXTRAS");   // test hook: show a visitor straight away
			if (t == "petri" && petri != null) StartCoroutine(PlayPetri());
			if (t == "shark" && shark != null) StartCoroutine(Fin());
		}

		void Update()
		{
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
	}
}
