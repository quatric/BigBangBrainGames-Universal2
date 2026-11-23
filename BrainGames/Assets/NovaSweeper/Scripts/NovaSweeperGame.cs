using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BigBangBrain
{
	// A playable Big Bang NovaSweeper built from the original art, sound and rules (NovaSweeperLogic).
	public class NovaSweeperGame : MonoBehaviour
	{
		const float RefW = 1280f, RefH = 800f;
		const float BoardX = 40f, BoardY = 70f, BoardSize = 680f;

		// Box_Font is a 4x4 atlas: 0 X, 1-9 digits, 10 raised tile, 11 flag, 12 question, 13 grey, 14 nova, 15 empty
		const int AtlasHidden = 10, AtlasFlag = 11, AtlasUnsure = 12, AtlasNova = 14, AtlasEmpty = 15;

		NovaSweeperLogic logic;
		NovaSweeperLogic.Difficulty level = NovaSweeperLogic.Difficulty.Satellite;
		bool flagCursor, unsureCursor;
		float gameTime, lunaTimer;
		bool scored;
		int lastScore;

		Font font;
		Texture2D texTiles, texButton, texMoon, texFlag, texQuestion;
		Texture2D texNorm, texSmile, texShock, texFrown, texBlink;
		Texture2D[] backdrops;
		RawImage backdrop, luna;
		RectTransform root, boardRect;
		RawImage[] tileImg = new RawImage[400];
		Text supernovasText, timeText, clicksText, bestText, lunaSays, bannerText, levelText, flagBtnText, unsureBtnText;
		AudioSource sfx, music;
		Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		int lastBackdrop = -1;
		float cell;
		GameObject nebula; Material nebulaMat;

		void Awake()
		{
			Application.targetFrameRate = 60;
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			texTiles = Tex("Box_Font"); texButton = Tex("OK_Button"); texMoon = Tex("Moon");
			texFlag = Tex("Flag"); texQuestion = Tex("Question");
			texNorm = Tex("luna_norm"); texSmile = Tex("luna_smile"); texShock = Tex("luna_shock1"); texFrown = Tex("luna_frown"); texBlink = Tex("luna_blink");
			var list = new List<Texture2D>();
			foreach (var t in Resources.LoadAll<Texture2D>("Nova/Textures")) if (t.name.Contains("_-_")) list.Add(t);
			backdrops = list.ToArray();
			foreach (var c in Resources.LoadAll<AudioClip>("Nova/Audio"))
			{
				int u = c.name.IndexOf('_');
				clips[u >= 0 && char.IsDigit(c.name[0]) ? c.name.Substring(u + 1) : c.name] = c;
			}
			sfx = gameObject.AddComponent<AudioSource>();
			music = gameObject.AddComponent<AudioSource>();
			music.loop = true; music.volume = 0.25f;
			if (clips.ContainsKey("Big_Bang_Brain_Games_Game_1")) { music.clip = clips["Big_Bang_Brain_Games_Game_1"]; music.Play(); }
			BuildUi();
			level = (NovaSweeperLogic.Difficulty)PlayerPrefs.GetInt("NovaLevel", 0);
			NewGame();
			string shot = System.Environment.GetEnvironmentVariable("NOVA_SHOT");
			if (!string.IsNullOrEmpty(shot)) StartCoroutine(TestHook(shot));
		}

		Texture2D Tex(string name)
		{
			var t = Resources.Load<Texture2D>("Nova/Textures/" + name);
			if (t == null) Debug.LogWarning("missing texture " + name);
			return t;
		}

		void BuildUi()
		{
			var cam = Camera.main;
			if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0; }
			BrainOverlay.Attach("NovaSweeper");
			var scene3d = SceneImport.Load("Nova", cam);   // the original 3D backdrop, when its data has been imported
			var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
			canvasGo.transform.SetParent(transform, false);
			canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
			var scaler = canvasGo.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(RefW, RefH);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
			root = (RectTransform)canvasGo.transform;
			if (FindFirstObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

			backdrop = Img(root, null, -100, -240, 1480, 1480, new Color(0.7f, 0.7f, 0.7f));   // a nebula, centred, dimmed
			if (scene3d != null)
			{
				backdrop.enabled = false;
				// the original game puts its nebula on a plane far behind the moon
				nebula = GameObject.CreatePrimitive(PrimitiveType.Quad);
				Destroy(nebula.GetComponent<Collider>());
				nebula.transform.SetParent(scene3d.transform, false);
				nebula.transform.position = new Vector3(0, 0, 5400); nebula.transform.localScale = new Vector3(14000, 9000, 1);
				nebulaMat = new Material(Resources.Load<Material>("Common/SceneOpaque"));
				nebulaMat.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f));
				nebula.GetComponent<MeshRenderer>().sharedMaterial = nebulaMat;
			}
			if (scene3d == null) NewImage(root, 0, 0, RefW, RefH, new Color(0, 0, 0.05f, 0.35f)).raycastTarget = false;
			NewImage(root, BoardX - 8, BoardY - 8, BoardSize + 16, BoardSize + 16, new Color(0.02f, 0.03f, 0.10f, 0.85f)).raycastTarget = false;
			boardRect = Img(root, null, BoardX, BoardY, BoardSize, BoardSize, new Color(0, 0, 0, 0)).rectTransform;
			boardRect.GetComponent<RawImage>().raycastTarget = false;
			for (int i = 0; i < tileImg.Length; i++)
			{
				var t = Img(root, texTiles, 0, 0, 10, 10, Color.white);
				t.raycastTarget = false;
				tileImg[i] = t;
			}

			Img(root, texMoon, 770, 10, 60, 60, Color.white).raycastTarget = false;
			Label(root, "NOVASWEEPER", 50, 840, 14, 420, TextAnchor.MiddleLeft, new Color(1f, 0.75f, 0.3f));
			supernovasText = Label(root, "", 30, 780, 100, 460, TextAnchor.MiddleLeft, Color.white);
			timeText = Label(root, "", 30, 780, 140, 460, TextAnchor.MiddleLeft, Color.white);
			clicksText = Label(root, "", 24, 780, 180, 460, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			bestText = Label(root, "", 24, 780, 210, 460, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			luna = Img(root, texNorm, 960, 250, 280, 280, Color.white);
			lunaSays = Label(root, "", 24, 770, 270, 190, TextAnchor.UpperLeft, new Color(1f, 0.9f, 0.5f));

			float by = 560f;
			Button(root, 780, by, 220, "New Game", NewGame);
			levelText = Button(root, 1020, by, 220, "", CycleLevel);
			flagBtnText = Button(root, 780, by + 50, 220, "Flag", () => { flagCursor = !flagCursor; unsureCursor = false; RefreshLabels(); });
			unsureBtnText = Button(root, 1020, by + 50, 220, "Question mark", () => { unsureCursor = !unsureCursor; flagCursor = false; RefreshLabels(); });
			Label(root, "Click: reveal    Right-click or Shift-click: flag, ?, clear", 18, 780, by + 100, 470, TextAnchor.UpperLeft, new Color(0.7f, 0.8f, 0.95f));

			bannerText = Label(root, "", 64, BoardX, 300, BoardSize, TextAnchor.MiddleCenter, Color.white);
			bannerText.raycastTarget = false;
			bannerText.gameObject.AddComponent<Outline>().effectColor = Color.black;
			bannerText.enabled = false;
		}

		// ---------------------------------------------------------------- flow

		void NewGame()
		{
			Fireworks.Set(false);
			logic = new NovaSweeperLogic(level);
			gameTime = 0; scored = false; flagCursor = unsureCursor = false;
			int b; do { b = Random.Range(0, backdrops.Length); } while (backdrops.Length > 1 && b == lastBackdrop);
			lastBackdrop = b; backdrop.texture = backdrops[b];
			if (nebulaMat != null) nebulaMat.SetTexture("_BaseMap", backdrops[b]);
			cell = BoardSize / logic.size;
			for (int i = 0; i < tileImg.Length; i++) tileImg[i].enabled = false;
			for (int r = 0; r < logic.size; r++)
				for (int c = 0; c < logic.size; c++)
				{
					var rt = tileImg[r * logic.size + c].rectTransform;
					rt.anchoredPosition = new Vector2(BoardX + c * cell, -(BoardY + r * cell));
					rt.sizeDelta = new Vector2(cell, cell);
				}
			bannerText.enabled = false;
			SetLuna(texNorm, "Welcome to NovaSweeper!", 4f);
			PlayClip(Random.value < 0.5f ? "luna_welcomenovasweeper1" : "luna_welcomenovasweeper2");
			RefreshLabels(); Refresh();
		}

		void CycleLevel()
		{
			level = (NovaSweeperLogic.Difficulty)(((int)level + 1) % 3);
			PlayerPrefs.SetInt("NovaLevel", (int)level);
			NewGame();
		}

		void Update()
		{
			if (logic.outcome == NovaSweeperLogic.Outcome.Playing) gameTime += Time.deltaTime;
			if (lunaTimer > 0 && (lunaTimer -= Time.deltaTime) <= 0) { luna.texture = texNorm; lunaSays.text = ""; }
			if (logic.outcome == NovaSweeperLogic.Outcome.Playing)
			{
				bool mod = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
					|| Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand) || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.Space);
				bool left = Input.GetMouseButtonDown(0), right = Input.GetMouseButtonDown(1);
				if (left || right)
				{
					int r, c;
					if (TileAt(Input.mousePosition, out r, out c))
					{
						if (right || (left && mod)) Click(r, c, 3);
						else if (flagCursor) Click(r, c, 1);
						else if (unsureCursor) Click(r, c, 2);
						else Click(r, c, 0);
					}
					else if (left) { flagCursor = unsureCursor = false; PlayClip("plunk2"); RefreshLabels(); }
				}
			}
			if (Input.GetKeyDown(KeyCode.N)) NewGame();
			Hud();
		}

		bool TileAt(Vector2 screen, out int r, out int c)
		{
			r = c = -1;
			Vector2 local;
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screen, null, out local)) return false;
			// the pivot is the top-left corner, y grows downwards in our layout
			float x = local.x, y = -local.y;
			if (x < 0 || y < 0 || x >= BoardSize || y >= BoardSize) return false;
			c = (int)(x / cell); r = (int)(y / cell);
			return r < logic.size && c < logic.size;
		}

		// kind: 0 reveal, 1 flag, 2 question mark, 3 cycle
		public void Click(int r, int c, int kind)
		{
			if (logic.outcome != NovaSweeperLogic.Outcome.Playing) return;
			if (logic.created && logic.tiles[r, c].revealed) return;
			int before = Revealed();
			switch (kind)
			{
				case 0:
					if (logic.created && logic.tiles[r, c].flagged) return;
					logic.Reveal(r, c);
					if (logic.outcome == NovaSweeperLogic.Outcome.Playing && Revealed() - before > 3) { PlayClip("whoop", 0.8f); SetLuna(texSmile, "Nice clearing!", 2.5f); }
					else if (logic.outcome == NovaSweeperLogic.Outcome.Playing) PlayClip("plunk2", 0.7f);
					break;
				case 1: if (!logic.created) { PlayClip("plunk2"); } else { logic.Flag(r, c); PlayClip("dwoop", 0.7f); } flagCursor = false; break;
				case 2: if (!logic.created) { PlayClip("plunk2"); } else { logic.Unsure(r, c); PlayClip("dwoop", 0.7f); } unsureCursor = false; break;
				case 3: logic.Cycle(r, c); PlayClip("dwoop", 0.7f); break;
			}
			if (logic.outcome == NovaSweeperLogic.Outcome.Lost) Lose();
			else if (logic.outcome == NovaSweeperLogic.Outcome.Won) Win();
			RefreshLabels(); Refresh();
		}

		int Revealed() { int n = 0; foreach (var t in logic.tiles) if (t.revealed) n++; return n; }

		void Win()
		{
			lastScore = logic.Score(gameTime);
			string key = "NovaBest" + (int)level;
			int best = PlayerPrefs.GetInt(key, 0);
			bool record = lastScore > best;
			if (record) { PlayerPrefs.SetInt(key, lastScore); PlayerPrefs.Save(); }
			float bb = BrainStats.Record("NovaSweeper", lastScore, Mathf.Clamp(Mathf.Pow(lastScore / 100000f, 0.8f), 0.1f, 0.15f));
			Fireworks.Celebrate();
			bannerText.text = "Cleared!\nScore " + lastScore.ToString("N0") + (record ? "  (new best)" : "");
			bannerText.enabled = true;
			SetLuna(texSmile, "Lunatacular!", 8f);
			PlayClip("Win_Game");
			var yays = new[] { "luna_hooray2", "luna_superb2", "luna_yay1", "luna_lunatacular2", "luna_groovy2" };
			PlayClip(yays[Random.Range(0, yays.Length)]);
			scored = true;
		}

		void Lose()
		{
			float pc = Mathf.Clamp(logic.PercentageCleared(), 0f, 1f);   // the original scores a loss by how much was cleared, and credits a token 0.01% of brain usage
			int li = (int)level; float top = li == 0 ? 50000f : li == 1 ? 130000f : 250000f, rate = li == 0 ? 600f : li == 1 ? 400f : 350f;
			float bb = BrainStats.Record("NovaSweeper", (int)(Mathf.Clamp(top - rate * gameTime, 100f, top) * pc), 0.01f);
			bannerText.text = "Supernova!\n" + (logic.PercentageCleared() * 100f).ToString("F0") + "% cleared";
			bannerText.enabled = true;
			SetLuna(texShock, "Kaboom!", 8f);
			PlayClip("thunderclap");
			var oops = new[] { "luna_kaboom1", "luna_oopsiedaisy1", "luna_yikes2", "luna_tryagain2" };
			PlayClip(oops[Random.Range(0, oops.Length)]);
		}

		// ---------------------------------------------------------------- drawing

		Rect AtlasRect(int d) { return new Rect((d % 4) * 0.25f, 1f - ((d / 4) + 1) * 0.25f, 0.25f, 0.25f); }

		void Refresh()
		{
			for (int r = 0; r < logic.size; r++)
				for (int c = 0; c < logic.size; c++)
				{
					var t = logic.tiles[r, c];
					int a;
					if (!logic.created) a = AtlasHidden;
					else if (t.revealed) a = t.hasNova ? AtlasNova : (t.adjacentNovas == 0 ? AtlasEmpty : t.adjacentNovas);
					else if (t.flagged) a = AtlasFlag;
					else if (t.unsured) a = AtlasUnsure;
					else a = AtlasHidden;
					var img = tileImg[r * logic.size + c];
					img.enabled = true;
					img.uvRect = AtlasRect(a);
				}
		}

		void Hud()
		{
			supernovasText.text = "Supernovas: " + logic.FlagsLeft.ToString("N0");
			timeText.text = "Time: " + FormatTime(gameTime);
			clicksText.text = "Total Clicks: " + logic.clicks.ToString("N0");
		}

		static string FormatTime(float s) { int t = (int)s; return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }

		void RefreshLabels()
		{
			int best = PlayerPrefs.GetInt("NovaBest" + (int)level, 0);
			bestText.text = "Best (" + level + "): " + (best > 0 ? best.ToString("N0") : "-");
			levelText.text = level + " " + logic.size + "x" + logic.size;
			flagBtnText.text = flagCursor ? "Flag: ON" : "Flag";
			unsureBtnText.text = unsureCursor ? "Question: ON" : "Question mark";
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

		// ---------------------------------------------------------------- self test (NOVA_SHOT=<prefix> [NOVA_AUTOPLAY=win|lose])

		System.Collections.IEnumerator TestHook(string prefix)
		{
			yield return new WaitForSeconds(2f);
			ScreenCapture.CaptureScreenshot(prefix + "_1_start.png");
			yield return new WaitForSeconds(1f);
			string mode = System.Environment.GetEnvironmentVariable("NOVA_AUTOPLAY");
			if (mode != null)
			{
				int mid = logic.size / 2;
				Click(mid, mid, 0);
				yield return new WaitForSeconds(0.5f);
				// flag one nova, mark another with a question mark
				int f = 0;
				for (int r = 0; r < logic.size && f < 2; r++)
					for (int c = 0; c < logic.size && f < 2; c++)
						if (logic.tiles[r, c].hasNova) { Click(r, c, f == 0 ? 1 : 2); f++; }
				yield return new WaitForSeconds(0.5f);
				ScreenCapture.CaptureScreenshot(prefix + "_2_moves.png");
				yield return new WaitForSeconds(1f);
				if (mode == "lose")
				{
					for (int r = 0; r < logic.size && logic.outcome == NovaSweeperLogic.Outcome.Playing; r++)
						for (int c = 0; c < logic.size && logic.outcome == NovaSweeperLogic.Outcome.Playing; c++)
							if (logic.tiles[r, c].hasNova && !logic.tiles[r, c].flagged) { logic.tiles[r, c].unsured = false; Click(r, c, 0); }
				}
				else
				{
					for (int r = 0; r < logic.size; r++)
						for (int c = 0; c < logic.size; c++)
							if (!logic.tiles[r, c].hasNova) Click(r, c, 0);
				}
				yield return new WaitForSeconds(1f);
				ScreenCapture.CaptureScreenshot(prefix + "_3_end.png");
				yield return new WaitForSeconds(1f);
				Debug.Log("TESTHOOK outcome=" + logic.outcome + " size=" + logic.size + " score=" + lastScore + " clicks=" + logic.clicks);
				Application.Quit();
			}
		}
	}
}
