using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BigBangBrain
{
	// A playable Big Bang Remembrance built from the original art, sound and rules (RemembranceLogic).
	public class RemembranceGame : MonoBehaviour
	{
		const float RefW = 1280f, RefH = 800f;
		const float BoardX = 40f, BoardY = 70f, BoardSize = 680f;
		static readonly string[] FaceNames = { "mc_aquarius", "mc_aries", "mc_cancer", "mc_capricorn", "mc_gemini", "mc_harp", "mc_helmet", "mc_leo", "mc_libra", "mc_moon", "mc_pisces",
			"mc_sagittarius", "mc_saturn", "mc_scorpio", "mc_sol", "mc_star", "mc_sun", "mc_taco", "mc_taurus", "mc_trident", "mc_virgo", "mc_wiz" };

		enum Phase { Preview, Playing, Over }

		class Slot { public RawImage img; public float flip; public bool wantUp; public float gone = -1f; }

		RemembranceLogic logic;
		RemembranceLogic.Difficulty level = RemembranceLogic.Difficulty.Normal;
		Phase phase = Phase.Over;
		Slot[] slots = new Slot[36];
		Texture2D[] faces = new Texture2D[RemembranceLogic.Faces];
		Texture2D texBack, texButton, texMoon, texNorm, texSmile, texShock;
		Texture2D[] backdrops;
		RawImage backdrop, luna;
		RectTransform root;
		Text mismatchText, timeText, bestText, lunaSays, bannerText, levelText;
		Font font;
		AudioSource sfx, music;
		Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		float gameTime, lunaTimer, phaseTimer, hideTimer;
		int lastScore, lastBackdrop = -1;
		float cell;

		void Awake()
		{
			Application.targetFrameRate = 60;
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			for (int i = 0; i < faces.Length; i++) faces[i] = Tex(FaceNames[i]);
			texBack = Tex("Card_Backing"); texButton = Tex("OK_Button"); texMoon = Tex("Moon");
			texNorm = Tex("luna_norm"); texSmile = Tex("luna_smile"); texShock = Tex("luna_shock1");
			var list = new List<Texture2D>();
			var stars = Tex("Stars_Blue"); if (stars != null) list.Add(stars);
			backdrops = list.ToArray();
			foreach (var c in Resources.LoadAll<AudioClip>("Remembrance/Audio"))
			{
				int u = c.name.IndexOf('_');
				clips[u >= 0 && char.IsDigit(c.name[0]) ? c.name.Substring(u + 1) : c.name] = c;
			}
			sfx = gameObject.AddComponent<AudioSource>();
			music = gameObject.AddComponent<AudioSource>();
			music.loop = true; music.volume = 0.25f;
			if (clips.ContainsKey("Big_Bang_Brain_Games_Game_1")) { music.clip = clips["Big_Bang_Brain_Games_Game_1"]; music.Play(); }
			BuildUi();
			level = (RemembranceLogic.Difficulty)PlayerPrefs.GetInt("RemLevel", 0);
			NewGame();
			string shot = System.Environment.GetEnvironmentVariable("REM_SHOT");
			if (!string.IsNullOrEmpty(shot)) StartCoroutine(TestHook(shot));
		}

		Texture2D Tex(string name)
		{
			var t = Resources.Load<Texture2D>("Remembrance/Textures/" + name);
			if (t == null) Debug.LogWarning("missing texture " + name);
			return t;
		}

		void BuildUi()
		{
			var cam = Camera.main;
			if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.01f, 0.02f, 0.08f); cam.cullingMask = 0; }
			var scene3d = SceneImport.Load("Remembrance", cam);   // the original 3D backdrop, when its data has been imported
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
			for (int y = 0; y < 64; y++) g.SetPixel(0, y, Color.Lerp(new Color(0.01f, 0.01f, 0.04f), new Color(0.10f, 0.12f, 0.30f), y / 63f));
			g.Apply();
			if (scene3d == null) Img(root, g, 0, 0, RefW, RefH, Color.white);
			backdrop = Img(root, null, 0, -240, 1280, 1280, new Color(0.7f, 0.7f, 0.9f, 0.5f));
			if (scene3d != null) backdrop.enabled = false;
			backdrop.raycastTarget = false;
			NewImage(root, BoardX - 8, BoardY - 8, BoardSize + 16, BoardSize + 16, new Color(0.02f, 0.03f, 0.10f, 0.6f)).raycastTarget = false;
			for (int i = 0; i < slots.Length; i++)
			{
				var s = new Slot();
				s.img = Img(root, texBack, 0, 0, 10, 10, Color.white);
				var btn = s.img.gameObject.AddComponent<UnityEngine.UI.Button>();
				btn.transition = Selectable.Transition.None;
				int idx = i;
				btn.onClick.AddListener(() => Click(idx));
				slots[i] = s;
			}

			Img(root, texMoon, 770, 10, 60, 60, Color.white).raycastTarget = false;
			Label(root, "REMEMBRANCE", 50, 840, 14, 420, TextAnchor.MiddleLeft, new Color(1f, 0.75f, 0.3f));
			mismatchText = Label(root, "", 30, 780, 100, 460, TextAnchor.MiddleLeft, Color.white);
			timeText = Label(root, "", 30, 780, 140, 460, TextAnchor.MiddleLeft, Color.white);
			bestText = Label(root, "", 24, 780, 185, 460, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			luna = Img(root, texNorm, 960, 250, 280, 280, Color.white);
			lunaSays = Label(root, "", 24, 770, 270, 190, TextAnchor.UpperLeft, new Color(1f, 0.9f, 0.5f));
			SceneExtras.Attach(luna, lunaSays, texNorm);
			BrainOverlay.Attach("Remembrance");
			Button(root, 780, 600, 220, "New Game", NewGame);
			levelText = Button(root, 1020, 600, 220, "", CycleLevel);
			Label(root, "Remember where the cards are and match every pair.", 18, 780, 650, 470, TextAnchor.UpperLeft, new Color(0.7f, 0.8f, 0.95f));

			bannerText = Label(root, "", 64, BoardX, 300, BoardSize, TextAnchor.MiddleCenter, Color.white);
			bannerText.raycastTarget = false;
			bannerText.gameObject.AddComponent<Outline>().effectColor = Color.black;
			bannerText.enabled = false;
		}

		void NewGame()
		{
			Fireworks.Set(false);
			logic = new RemembranceLogic(level);
			gameTime = 0; hideTimer = 0;
			if (backdrops.Length > 0) { lastBackdrop = 0; backdrop.texture = backdrops[0]; }
			cell = BoardSize / logic.rowSize;
			for (int i = 0; i < slots.Length; i++)
			{
				var s = slots[i];
				s.img.enabled = i < logic.deck.Length;
				s.flip = 1f; s.wantUp = true; s.gone = -1f;       // the board opens face up for a peek
				if (i >= logic.deck.Length) continue;
				int r = i / logic.rowSize, c = i % logic.rowSize;
				var rt = s.img.rectTransform;
				rt.pivot = new Vector2(0.5f, 0.5f);     // squash around the card centre when flipping
				rt.anchoredPosition = new Vector2(BoardX + (c + 0.5f) * cell, -(BoardY + (r + 0.5f) * cell));
				rt.sizeDelta = new Vector2(cell * 0.92f, cell * 0.92f);
				rt.localScale = Vector3.one;
				s.img.color = Color.white;
			}
			bannerText.enabled = false;
			phase = Phase.Preview;
			phaseTimer = level == RemembranceLogic.Difficulty.Normal ? 3f : 5f;
			SetLuna(texNorm, "Memorise the cards!", 3f);
			PlayClip(Random.value < 0.5f ? "luna_welcomeremembrance1" : "luna_welcomeremembrance2");
			PlayClip("magical_piece_mono", 0.6f);
			RefreshLabels();
		}

		void CycleLevel()
		{
			level = (RemembranceLogic.Difficulty)(((int)level + 1) % 2);
			PlayerPrefs.SetInt("RemLevel", (int)level);
			NewGame();
		}

		void Update()
		{
			if (phase == Phase.Preview && (phaseTimer -= Time.deltaTime) <= 0)
			{
				for (int i = 0; i < logic.deck.Length; i++) slots[i].wantUp = false;
				PlayClip("cardflipdown");
				phase = Phase.Playing;
			}
			else if (phase == Phase.Playing) gameTime += Time.deltaTime;
			if (hideTimer > 0 && (hideTimer -= Time.deltaTime) <= 0)
			{
				int a = logic.first, b = logic.second;
				logic.HideMismatch();
				if (a >= 0) slots[a].wantUp = false;
				if (b >= 0) slots[b].wantUp = false;
				PlayClip("cardflipdown");
			}
			if (lunaTimer > 0 && (lunaTimer -= Time.deltaTime) <= 0) { luna.texture = texNorm; lunaSays.text = ""; }
			if (Input.GetKeyDown(KeyCode.N)) NewGame();
			Animate();
			timeText.text = "Time: " + FormatTime(gameTime);
		}

		// cards squash to a line, change face and open again
		void Animate()
		{
			for (int i = 0; i < logic.deck.Length; i++)
			{
				var s = slots[i];
				float target = s.wantUp ? 1f : 0f;
				s.flip = Mathf.MoveTowards(s.flip, target, Time.deltaTime / 0.25f);
				float shown = Mathf.Abs(s.flip - 0.5f) * 2f;      // 1 -> 0 -> 1 across the flip
				bool faceVisible = s.flip > 0.5f;
				s.img.texture = faceVisible ? faces[logic.deck[i]] : texBack;
				var rt = s.img.rectTransform;
				float f = 1f;
				if (s.gone >= 0f)
				{
					s.gone += Time.deltaTime;
					f = Mathf.Clamp01(1f - s.gone / 0.5f);
					s.img.color = new Color(1, 1, 1, f);
					if (f <= 0f) s.img.enabled = false;
				}
				rt.localScale = new Vector3(Mathf.Max(0.02f, (s.flip == target ? 1f : shown)) * f, f, 1f);
			}
		}

		public void Click(int i)
		{
			if (phase != Phase.Playing || !logic.CanFlip(i) || hideTimer > 0) return;
			var res = logic.Flip(i);
			if (res == RemembranceLogic.Result.None) return;
			slots[i].wantUp = true;
			PlayClip("cardflipup");
			if (res == RemembranceLogic.Result.Mismatch)
			{
				hideTimer = 0.85f + 0.25f;
				SetLuna(texShock, "Not that one!", 2f);
				PlayClip("luna_oopsiedaisy1", 0.8f);
			}
			else if (res == RemembranceLogic.Result.Match)
			{
				int other = -1;
				for (int k = 0; k < logic.deck.Length; k++) if (k != i && logic.gone[k] && logic.deck[k] == logic.deck[i] && slots[k].gone < 0) other = k;
				StartCoroutine(Vanish(i, other));
				SetLuna(texSmile, "Nice match!", 2f);
				PlayClip("whoop", 0.8f);
				if (logic.Won) Win();
			}
			RefreshLabels();
		}

		System.Collections.IEnumerator Vanish(int a, int b)
		{
			yield return new WaitForSeconds(0.5f);
			slots[a].gone = 0f;
			if (b >= 0) slots[b].gone = 0f;
		}

		void Win()
		{
			phase = Phase.Over;
			lastScore = logic.Score(gameTime);
			string key = "RemBest" + (int)level;
			int best = PlayerPrefs.GetInt(key, 0);
			bool record = lastScore > best;
			if (record) { PlayerPrefs.SetInt(key, lastScore); PlayerPrefs.Save(); }
			float bb = BrainStats.Record("Remembrance", lastScore, Mathf.Clamp(Mathf.Pow(lastScore / 50000f, 0.8f), 0.1f, 1.5f));
			Fireworks.Celebrate();
			bannerText.text = "Remembered!\nScore " + lastScore.ToString("N0") + (record ? "  (new best)" : "");
			bannerText.enabled = true;
			SetLuna(texSmile, "Lunatacular!", 8f);
			PlayClip("crowdyay3_stereo"); PlayClip("luna_hooray2");
			RefreshLabels();
		}

		static string FormatTime(float s) { int t = (int)s; return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }

		void RefreshLabels()
		{
			mismatchText.text = "Mismatches: " + logic.mismatches.ToString("N0");
			int best = PlayerPrefs.GetInt("RemBest" + (int)level, 0);
			bestText.text = "Best (" + level + "): " + (best > 0 ? best.ToString("N0") : "-");
			levelText.text = level + " " + logic.rowSize + "x" + logic.rowSize;
		}

		void SetLuna(Texture2D tex, string say, float seconds) { luna.texture = tex; lunaSays.text = say; lunaTimer = seconds; }
		void PlayClip(string key, float volume = 1f) { if (clips.TryGetValue(key, out var c)) sfx.PlayOneShot(c, volume); }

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

		Image NewImage(RectTransform parent, float x, float y, float w, float h, Color color)
		{
			var go = new GameObject("fill", typeof(RectTransform), typeof(Image));
			var rt = (RectTransform)go.transform;
			rt.SetParent(parent, false);
			rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
			rt.anchoredPosition = new Vector2(x, -y);
			rt.sizeDelta = new Vector2(w, h);
			var im = go.GetComponent<Image>();
			im.color = color;
			return im;
		}

		Text Label(RectTransform parent, string text, int size, float x, float y, float w, TextAnchor anchor, Color color)
		{
			var go = new GameObject("text", typeof(RectTransform), typeof(Text));
			var rt = (RectTransform)go.transform;
			rt.SetParent(parent, false);
			rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
			rt.anchoredPosition = new Vector2(x, -y);
			rt.sizeDelta = new Vector2(w, size * 1.4f + (anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleCenter && size > 40 ? 120 : 0));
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

		// ---------------------------------------------------------------- self test (REM_SHOT=<prefix> REM_AUTOPLAY=1)

		System.Collections.IEnumerator TestHook(string prefix)
		{
			yield return new WaitForSeconds(1f);
			ScreenCapture.CaptureScreenshot(prefix + "_1_preview.png");
			yield return new WaitForSeconds(phaseTimer + 1.5f);
			if (System.Environment.GetEnvironmentVariable("REM_AUTOPLAY") != null)
			{
				int a = 0, b = -1;
				for (int i = 1; i < logic.deck.Length; i++) if (logic.deck[i] != logic.deck[0]) { b = i; break; }
				Click(a); Click(b);
				yield return new WaitForSeconds(0.4f);
				ScreenCapture.CaptureScreenshot(prefix + "_2_mismatch.png");
				yield return new WaitForSeconds(2f);
				for (int i = 0; i < logic.deck.Length / 2; i++)
				{
					int x = -1, y = -1;
					for (int k = 0; k < logic.deck.Length && y < 0; k++)
						if (!logic.gone[k]) { if (x < 0) x = k; else if (logic.deck[k] == logic.deck[x]) y = k; }
					Click(x); Click(y);
					if (i == 3) { yield return new WaitForSeconds(0.3f); ScreenCapture.CaptureScreenshot(prefix + "_3_matching.png"); }
					yield return new WaitForSeconds(0.1f);
				}
				yield return new WaitForSeconds(2f);
				ScreenCapture.CaptureScreenshot(prefix + "_4_end.png");
				yield return new WaitForSeconds(1f);
				Debug.Log("TESTHOOK won=" + logic.Won + " size=" + logic.rowSize + " mismatches=" + logic.mismatches + " score=" + lastScore);
				Application.Quit();
			}
		}
	}
}
