using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BigBangBrain
{
	// A playable Big Bang Echo (Simon with four planets) built from the original art, sound and rules (EchoLogic).
	public class EchoGame : MonoBehaviour
	{
		const float RefW = 1280f, RefH = 800f;
		const int Legs = 6;                       // mini-games before the finale, as the original
		static readonly string[] PlanetNames = { "Mars", "Jupiter", "Neptune", "Moon" };
		static readonly string[] Beeps = { "planetbeep1", "planetbeep2", "planetbeep3", "planetbeep4" };
		static readonly Vector2[] SlotPos = { new Vector2(60, 330), new Vector2(330, 330), new Vector2(600, 330), new Vector2(870, 330) };
		const float PlanetSize = 250f;

		class Planet { public RawImage img; public Vector2 from, to; public float move = 1f; public float blink; public int slot; }

		EchoLogic logic;
		EchoSkill skillState = new EchoSkill();
		Planet[] planets = new Planet[4];
		Texture2D[] discs = new Texture2D[4];
		Texture2D texNorm, texSmile, texFrown, texFear, texButton, texSky;
		RawImage wiz;
		RectTransform root;
		Text scoreText, skillText, legText, saysText, bannerText, bestText;
		Font font;
		AudioSource sfx, music;
		Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		int score, leg, expectedPos, bestScore;
		float wizTimer;
		bool awaitingInput, running, gameOver;
		int inputResult;       // 0 waiting, 1 round done, 2 wrong
		float speed = 1f;
		bool autoplay; int autoFailLeg = -1;

		void Awake()
		{
			Application.targetFrameRate = 60;
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			string fast = System.Environment.GetEnvironmentVariable("ECHO_FAST");
			if (!string.IsNullOrEmpty(fast)) speed = float.Parse(fast, System.Globalization.CultureInfo.InvariantCulture);
			autoplay = System.Environment.GetEnvironmentVariable("ECHO_AUTOPLAY") != null;
			texNorm = Tex("wiz_norm"); texSmile = Tex("wiz_smile"); texFrown = Tex("wiz_frown"); texFear = Tex("wiz_fear");
			texButton = Tex("OK_Button"); texSky = Tex("Fluffy_Sky");
			for (int i = 0; i < 4; i++) discs[i] = MakeDisc(Tex(PlanetNames[i]), i);
			foreach (var c in Resources.LoadAll<AudioClip>("Echo/Audio"))
			{
				int u = c.name.IndexOf('_');
				clips[u >= 0 && char.IsDigit(c.name[0]) ? c.name.Substring(u + 1) : c.name] = c;
			}
			sfx = gameObject.AddComponent<AudioSource>();
			music = gameObject.AddComponent<AudioSource>();
			music.loop = true; music.volume = 0.2f;
			if (clips.ContainsKey("Big_Bang_Brain_Games_Game_1")) { music.clip = clips["Big_Bang_Brain_Games_Game_1"]; music.Play(); }
			skillState.skill = PlayerPrefs.GetFloat("EchoSkill", 10f);
			skillState.winningStreak = PlayerPrefs.GetInt("EchoWin", 0);
			skillState.losingStreak = PlayerPrefs.GetInt("EchoLose", 0);
			bestScore = PlayerPrefs.GetInt("EchoBest", 0);
			BuildUi();
			NewGame();
			string shot = System.Environment.GetEnvironmentVariable("ECHO_SHOT");
			if (!string.IsNullOrEmpty(shot)) StartCoroutine(TestHook(shot));
		}

		Texture2D Tex(string name)
		{
			var t = Resources.Load<Texture2D>("Echo/Textures/" + name);
			if (t == null) Debug.LogWarning("missing texture " + name);
			return t;
		}

		// planets come as flat longitude/latitude maps: wrap one onto a lit disc
		Texture2D MakeDisc(Texture2D map, int seed)
		{
			const int N = 256;
			var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
			var px = new Color32[N * N];
			Color[] src = null; int mw = 0, mh = 0;
			try { src = map.GetPixels(); mw = map.width; mh = map.height; } catch { }
			for (int y = 0; y < N; y++)
				for (int x = 0; x < N; x++)
				{
					float nx = (x + 0.5f) / N * 2f - 1f, ny = (y + 0.5f) / N * 2f - 1f;
					float r2 = nx * nx + ny * ny;
					if (r2 >= 1f) { px[y * N + x] = new Color32(0, 0, 0, 0); continue; }
					float nz = Mathf.Sqrt(1f - r2);
					float lon = Mathf.Atan2(nx, nz) / Mathf.PI * 0.5f + 0.5f + seed * 0.17f;
					float lat = Mathf.Asin(ny) / Mathf.PI + 0.5f;
					Color c = Color.gray;
					if (src != null) c = src[Mathf.Clamp((int)(lat * (mh - 1)), 0, mh - 1) * mw + Mathf.Clamp((int)((lon - Mathf.Floor(lon)) * (mw - 1)), 0, mw - 1)];
					float light = Mathf.Clamp01(0.25f + 0.85f * (-nx * 0.5f + ny * 0.5f + nz * 0.7f));
					float edge = Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 30f);
					px[y * N + x] = new Color32((byte)(c.r * light * 255), (byte)(c.g * light * 255), (byte)(c.b * light * 255), (byte)(edge * 255));
				}
			tex.SetPixels32(px); tex.Apply();
			return tex;
		}

		void BuildUi()
		{
			var cam = Camera.main;
			if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0; }
			var scene3d = SceneImport.Load("Echo", cam);   // the original 3D backdrop, when its data has been imported
			var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
			canvasGo.transform.SetParent(transform, false);
			canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
			var scaler = canvasGo.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(RefW, RefH);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
			root = (RectTransform)canvasGo.transform;
			if (FindFirstObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

			var g = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
			for (int y = 0; y < 64; y++) g.SetPixel(0, y, Color.Lerp(new Color(0.02f, 0.03f, 0.12f), new Color(0.12f, 0.20f, 0.45f), y / 63f));
			g.Apply();
			if (scene3d == null) Img(root, g, 0, 0, RefW, RefH, Color.white);
			if (texSky != null && scene3d == null) Img(root, texSky, 0, 600, RefW, 200, new Color(1, 1, 1, 0.55f));

			for (int i = 0; i < 4; i++)
			{
				var p = new Planet { slot = i };
				p.img = Img(root, discs[i], SlotPos[i].x, SlotPos[i].y, PlanetSize, PlanetSize, Color.white);
				p.img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
				p.from = p.to = SlotPos[i] + new Vector2(PlanetSize / 2, PlanetSize / 2);
				var btn = p.img.gameObject.AddComponent<UnityEngine.UI.Button>();
				btn.transition = Selectable.Transition.None;
				int id = i;
				btn.onClick.AddListener(() => Press(id));
				planets[i] = p;
				Place(p, 1f);
			}
			Label(root, "ECHO", 56, 40, 14, 400, TextAnchor.MiddleLeft, new Color(0.6f, 1f, 0.5f));
			scoreText = Label(root, "", 30, 40, 90, 500, TextAnchor.MiddleLeft, Color.white);
			skillText = Label(root, "", 24, 40, 130, 500, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			legText = Label(root, "", 24, 40, 160, 500, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			bestText = Label(root, "", 24, 40, 190, 500, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			wiz = Img(root, texNorm, 1000, 20, 260, 260, Color.white);
			saysText = Label(root, "", 28, 700, 40, 300, TextAnchor.UpperLeft, new Color(1f, 0.9f, 0.5f));
			SceneExtras.Attach(wiz, saysText, texNorm);
			BrainOverlay.Attach("Echo");
			Button(root, 40, 700, 220, "New Game", NewGame);
			Label(root, "Watch the planets, then repeat the song. Click the planets, or press 1-4.", 18, 290, 706, 700, TextAnchor.UpperLeft, new Color(0.7f, 0.8f, 0.95f));
			bannerText = Label(root, "", 60, 0, 600, RefW, TextAnchor.MiddleCenter, Color.white);
			bannerText.raycastTarget = false;
			bannerText.gameObject.AddComponent<Outline>().effectColor = Color.black;
			bannerText.enabled = false;
		}

		void Place(Planet p, float t)
		{
			var pos = Vector2.Lerp(p.from, p.to, Mathf.SmoothStep(0, 1, t));
			var rt = p.img.rectTransform;
			rt.anchoredPosition = new Vector2(pos.x, -pos.y);
		}

		void Update()
		{
			foreach (var p in planets)
			{
				if (p.move < 1f) { p.move = Mathf.Min(1f, p.move + Time.deltaTime / (0.6f * speed)); Place(p, p.move); }
				if (p.blink > 0) p.blink -= Time.deltaTime;
				float s = 1f + Mathf.Clamp01(p.blink / 0.3f) * 0.25f;
				p.img.rectTransform.localScale = new Vector3(s, s, 1);
				float b = 0.55f + Mathf.Clamp01(p.blink / 0.3f) * 0.9f;
				p.img.color = new Color(b, b, b, 1);
			}
			if (wizTimer > 0 && (wizTimer -= Time.deltaTime) <= 0) { wiz.texture = texNorm; }
			for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Press(PlanetAtSlot(i));
			if (Input.GetKeyDown(KeyCode.N)) NewGame();
		}

		int PlanetAtSlot(int slot) { foreach (var p in planets) if (p.slot == slot) return System.Array.IndexOf(planets, p); return 0; }

		// ---------------------------------------------------------------- game flow

		void NewGame()
		{
			Fireworks.Set(false); NightFade.Set(false);
			StopAllCoroutines();
			bannerText.enabled = false;
			score = 0; leg = 0; gameOver = false; awaitingInput = false;
			for (int i = 0; i < 4; i++) { planets[i].slot = i; planets[i].from = planets[i].to = SlotPos[i] + new Vector2(PlanetSize / 2, PlanetSize / 2); planets[i].move = 1f; Place(planets[i], 1f); }
			RefreshLabels();
			Say("Welcome to Echo!", texSmile, 3f);
			Voice(Random.value < 0.5f ? "welcomeecho1" : "welcomeecho2");
			StartCoroutine(Run());
		}

		IEnumerator Run()
		{
			running = true;
			yield return Wait(2.0f);
			for (leg = 1; leg <= Legs + 1; leg++)
			{
				bool finale = leg == Legs + 1;
				int type = finale ? 4 : leg <= 2 ? 0 : leg <= 4 ? Random.Range(1, 3) : 3;
				logic = new EchoLogic(EchoLogic.GameDescription.Presets[type], skillState.skill + 10f);
				RefreshLabels();
				Banner(finale ? "Finale!" : "Mini-game " + leg + " of " + Legs, 1.4f);
				yield return Wait(1.6f);
				bool failed = false;
				for (int round = 0; ; round++)
				{
					if (round > 0 && !logic.NextRound()) break;
					var type0 = logic.CurrentRound;
					if (type0 == EchoLogic.RoundType.MixEm) { Say("Time to mix it up!", texSmile, 2f); Voice("timetomixitup1"); MixPlanets(); yield return Wait(1.0f); }
					else if (type0 == EchoLogic.RoundType.Reversal) { Say("Now reverse it!", texSmile, 2.5f); Voice("nowletsreverseit1"); yield return Wait(1.8f); }
					else yield return PlayBack();
					yield return GetInput();
					if (inputResult == 2) { failed = true; break; }
					Voice(Random.value < 0.5f ? "right2" : "correct2", 0.8f);
					yield return Wait(0.5f);
				}
				if (failed)
				{
					skillState.Lost();
					Say("Not quite!", texFrown, 3f); Voice(Random.value < 0.5f ? "oops1" : "notquite2"); Play("crowd_aww1_stereo", 0.4f);
				}
				else
				{
					skillState.Won();
					Say("Well done!", texSmile, 3f); Voice(Random.value < 0.5f ? "welldone1" : "wisemove2"); Play("crowdyay1_stereo1", 0.4f);
				}
				PlayerPrefs.SetFloat("EchoSkill", skillState.skill); PlayerPrefs.SetInt("EchoWin", skillState.winningStreak); PlayerPrefs.SetInt("EchoLose", skillState.losingStreak);
				RefreshLabels();
				MixBack();
				yield return Wait(2.2f);
			}
			gameOver = true; running = false;
			bool record = score > bestScore;
			if (record) { bestScore = score; PlayerPrefs.SetInt("EchoBest", score); }
			PlayerPrefs.Save();
			float bb = BrainStats.Record("Echo", score, Mathf.Clamp(Mathf.Pow(score / 50000f, 0.8f), 0.1f, 0.15f));
			Fireworks.Set(true); NightFade.Set(true);
			Banner("Score " + score.ToString("N0") + (record ? "  (new best)" : ""), 0f);
			Say("That's a wrap!", texSmile, 20f); Voice("thatsawrap_cosmos2");
			RefreshLabels();
		}

		IEnumerator PlayBack()
		{
			awaitingInput = false;
			Say("Watch...", texNorm, 0f);
			yield return Wait(0.6f);
			foreach (int note in logic.sequence)
			{
				Blink(note);
				yield return Wait(logic.sequenceDelay);
			}
		}

		IEnumerator GetInput()
		{
			inputResult = 0; expectedPos = 0; awaitingInput = true;
			Say("Your turn!", texNorm, 0f);
			float idle = 0f;
			while (inputResult == 0)
			{
				if (autoplay)
				{
					idle += Time.deltaTime;
					if (idle > 0.25f * speed)
					{
						idle = 0f;
						int want = logic.sequence[expectedPos];
						if (leg == autoFailLeg && expectedPos == 1) want = (want + 1) % 4;
						Press(want);
					}
				}
				yield return null;
			}
			awaitingInput = false;
		}

		void Press(int note)
		{
			if (!awaitingInput || inputResult != 0) return;
			Blink(note);
			if (logic.NoteCorrect(note, expectedPos))
			{
				score += EchoLogic.NoteScore(logic.CurrentRound, skillState.skill);
				expectedPos++;
				if (expectedPos >= logic.sequence.Count) inputResult = 1;
			}
			else inputResult = 2;
			RefreshLabels();
		}

		void Blink(int note) { planets[note].blink = 0.45f; Play(Beeps[note]); }

		void MixPlanets()
		{
			var slots = new List<int> { 0, 1, 2, 3 };
			for (int i = 3; i > 0; i--) { int j = Random.Range(0, i + 1); int t = slots[i]; slots[i] = slots[j]; slots[j] = t; }
			for (int i = 0; i < 4; i++) MoveTo(planets[i], slots[i]);
		}
		void MixBack() { for (int i = 0; i < 4; i++) if (planets[i].slot != i) MoveTo(planets[i], i); }
		void MoveTo(Planet p, int slot)
		{
			p.from = p.to; p.to = SlotPos[slot] + new Vector2(PlanetSize / 2, PlanetSize / 2); p.slot = slot; p.move = 0f;
		}

		WaitForSeconds Wait(float s) { return new WaitForSeconds(s * speed); }

		void Say(string text, Texture2D face, float seconds) { saysText.text = text; wiz.texture = face; wizTimer = seconds; }
		void Banner(string text, float seconds)
		{
			bannerText.text = text; bannerText.enabled = true;
			CancelInvoke(nameof(HideBanner));
			if (seconds > 0) Invoke(nameof(HideBanner), seconds * speed);
		}
		void HideBanner() { bannerText.enabled = false; }

		void RefreshLabels()
		{
			scoreText.text = "Score: " + score.ToString("N0");
			skillText.text = "Skill: " + skillState.skill.ToString("N0") + "%";
			legText.text = leg == 0 ? "" : leg > Legs ? "Finale" : "Mini-game " + leg + " of " + Legs;
			bestText.text = "Best: " + (bestScore > 0 ? bestScore.ToString("N0") : "-");
		}

		void Play(string key, float volume = 1f) { if (clips.TryGetValue(key, out var c)) sfx.PlayOneShot(c, volume); }
		void Voice(string key, float volume = 1f) { Play(key, volume); }

		RawImage Img(RectTransform parent, Texture tex, float x, float y, float w, float h, Color color)
		{
			var go = new GameObject("img", typeof(RectTransform), typeof(RawImage));
			var rt = (RectTransform)go.transform;
			rt.SetParent(parent, false);
			rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
			rt.anchoredPosition = new Vector2(x, -y);
			rt.sizeDelta = new Vector2(w, h);
			var ri = go.GetComponent<RawImage>();
			ri.texture = tex; ri.color = color;
			return ri;
		}

		Text Label(RectTransform parent, string text, int size, float x, float y, float w, TextAnchor anchor, Color color)
		{
			var go = new GameObject("text", typeof(RectTransform), typeof(Text));
			var rt = (RectTransform)go.transform;
			rt.SetParent(parent, false);
			rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
			rt.anchoredPosition = new Vector2(x, -y);
			rt.sizeDelta = new Vector2(w, size * 1.4f + (anchor == TextAnchor.UpperLeft ? 100 : 0));
			var t = go.GetComponent<Text>();
			t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color; t.text = text;
			t.horizontalOverflow = HorizontalWrapMode.Wrap; t.raycastTarget = false;
			return t;
		}

		Text Button(RectTransform parent, float x, float y, float w, string label, UnityEngine.Events.UnityAction action)
		{
			var bg = Img(parent, texButton, x, y, w, 40, new Color(0.8f, 0.9f, 1f));
			var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
			btn.targetGraphic = bg;
			btn.onClick.AddListener(action);
			var cb = btn.colors; cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f); cb.pressedColor = new Color(0.6f, 0.7f, 0.9f); btn.colors = cb;
			return Label(parent, label, 22, x, y + 4, w, TextAnchor.MiddleCenter, Color.white);
		}

		// ---------------------------------------------------------------- self test (ECHO_SHOT=<prefix> ECHO_AUTOPLAY=1 [ECHO_FAST=0.2])

		IEnumerator TestHook(string prefix)
		{
			autoFailLeg = 2;
			yield return new WaitForSeconds(1f);
			ScreenCapture.CaptureScreenshot(prefix + "_1_start.png");
			yield return new WaitForSeconds(6f * speed);
			ScreenCapture.CaptureScreenshot(prefix + "_2_playing.png");
			float timeout = 600f;
			while (!gameOver && (timeout -= Time.deltaTime) > 0) yield return null;
			yield return new WaitForSeconds(1f);
			ScreenCapture.CaptureScreenshot(prefix + "_3_end.png");
			yield return new WaitForSeconds(1f);
			Debug.Log("TESTHOOK gameOver=" + gameOver + " score=" + score + " skill=" + skillState.skill + " legs=" + (leg - 1));
			Application.Quit();
		}
	}
}
