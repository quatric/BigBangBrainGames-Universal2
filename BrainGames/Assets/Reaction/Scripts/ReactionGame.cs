using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BigBangBrain
{
	// A playable Big Bang Reaction built from the original levels, art and sound (ReactionLogic).
	public class ReactionGame : MonoBehaviour
	{
		const float RefW = 1280f, RefH = 800f;
		const float BoardX = 40f, BoardY = 50f, BoardSize = 704f;
		const float Cell = BoardSize / ReactionLogic.N;

		enum Phase { Menu, Playing, Running, Between, Over }

		string coursesDir;
		List<ReactionCourse> courses = new List<ReactionCourse>();
		int courseIndex, levelIndex;
		ReactionLogic level;
		Phase phase = Phase.Menu;
		int shots, totalShots, levelRetries, pars, birdies, eagles, lastScore;
		float tickLength = 0.11f, tickTimer, solTimer, betweenTimer;
		bool autoplay; List<int> autoPath; int autoStep; float autoTimer;

		Font font;
		Texture2D texButton, texBoard, texSun, texDrop, texRing, texNorm, texHappy, texBad;
		Texture2D discBall, discAnti, texArrow, texMirror, texDiagR, texDiagL, texExploder;
		Texture2D[] ballTex = new Texture2D[5];
		RawImage[] pieces = new RawImage[ReactionLogic.N * ReactionLogic.N];
		List<RawImage> dropPool = new List<RawImage>();
		RawImage sol;
		RectTransform root;
		Text titleText, levelText, shotsText, parText, totalText, bestText, saysText, bannerText, courseText, descText, startLabel;
		GameObject startBtn, retryBtn;
		AudioSource sfx, music;
		Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		static readonly string[] Tutorial = { "sol_01-clickonatom2", "sol_05-redirectparticles1", "sol_06-mirrors2", "sol_07-diagonalmirror2", "sol_08-antiparticles2", "sol_09-supercharged1", "sol_11-spacemindbending1", "sol_12-4clicks1", "sol_13-lastone2" };

		void Awake()
		{
			Application.targetFrameRate = 60;
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			coursesDir = System.IO.Path.Combine(Application.streamingAssetsPath, "reaction/courses");
			for (int i = 0; System.IO.Directory.Exists(System.IO.Path.Combine(coursesDir, i.ToString())); i++) courses.Add(ReactionCourse.Load(System.IO.Path.Combine(coursesDir, i.ToString())));
			string fast = System.Environment.GetEnvironmentVariable("REACTION_FAST");
			if (!string.IsNullOrEmpty(fast)) tickLength *= float.Parse(fast, System.Globalization.CultureInfo.InvariantCulture);
			autoplay = System.Environment.GetEnvironmentVariable("REACTION_AUTOPLAY") != null;
			texButton = Tex("OK_Button"); texBoard = Tex("Board_2"); texSun = Tex("SunTexture_1"); texDrop = Tex("drop_billboard"); texRing = Tex("Wormhole");
			texNorm = Tex("sol_norm"); texHappy = Tex("sol_happy"); texBad = Tex("sol_badmove");
			MakeSprites();
			foreach (var c in Resources.LoadAll<AudioClip>("Reaction/Audio"))
			{
				int u = c.name.IndexOf('_');
				clips[u >= 0 && char.IsDigit(c.name[0]) ? c.name.Substring(u + 1) : c.name] = c;
			}
			sfx = gameObject.AddComponent<AudioSource>();
			music = gameObject.AddComponent<AudioSource>();
			music.loop = true; music.volume = 0.2f;
			if (clips.ContainsKey("Big_Bang_Brain_Games_Game_1")) { music.clip = clips["Big_Bang_Brain_Games_Game_1"]; music.Play(); }
			courseIndex = Mathf.Clamp(PlayerPrefs.GetInt("ReactionCourse", 0), 0, courses.Count - 1);
			BuildUi();
			ShowMenu();
			string shot = System.Environment.GetEnvironmentVariable("REACTION_SHOT");
			if (!string.IsNullOrEmpty(shot)) StartCoroutine(TestHook(shot));
		}

		Texture2D Tex(string name)
		{
			var t = Resources.Load<Texture2D>("Reaction/Textures/" + name);
			if (t == null) Debug.LogWarning("missing texture " + name);
			return t;
		}

		// ---------------------------------------------------------------- procedural pieces

		Texture2D Paint(int n, System.Func<float, float, Color> f)
		{
			var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
			var px = new Color32[n * n];
			for (int y = 0; y < n; y++)
				for (int x = 0; x < n; x++) px[y * n + x] = f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
			t.SetPixels32(px); t.Apply();
			return t;
		}

		static Color Over(Color a, Color b) { float al = b.a + a.a * (1 - b.a); if (al <= 0) return new Color(0, 0, 0, 0); return new Color((b.r * b.a + a.r * a.a * (1 - b.a)) / al, (b.g * b.a + a.g * a.a * (1 - b.a)) / al, (b.b * b.a + a.b * a.a * (1 - b.a)) / al, al); }

		void MakeSprites()
		{
			// shaded balls, one colour per size
			Color[] tint = { Color.white, new Color(0.45f, 0.75f, 1f), new Color(0.5f, 1f, 0.55f), new Color(1f, 0.9f, 0.35f), new Color(1f, 0.4f, 0.3f) };
			for (int s = 1; s <= 4; s++)
			{
				var col = tint[s];
				ballTex[s] = Paint(128, (x, y) =>
				{
					float r2 = x * x + y * y; if (r2 >= 1f) return new Color(0, 0, 0, 0);
					float z = Mathf.Sqrt(1f - r2);
					float light = Mathf.Clamp01(0.3f + 0.8f * (-x * 0.4f + y * 0.5f + z * 0.7f));
					float spec = Mathf.Pow(Mathf.Clamp01(-x * 0.35f + y * 0.45f + z * 0.82f), 22f);
					return new Color(Mathf.Clamp01(col.r * light + spec), Mathf.Clamp01(col.g * light + spec), Mathf.Clamp01(col.b * light + spec), Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 24f));
				});
			}
			discAnti = Paint(128, (x, y) =>
			{
				float r = Mathf.Sqrt(x * x + y * y); if (r >= 1f) return new Color(0, 0, 0, 0);
				float rim = Mathf.Clamp01((r - 0.7f) * 3.3f);
				return new Color(Mathf.Lerp(0.02f, 0.65f, rim), Mathf.Lerp(0.02f, 0.2f, rim), Mathf.Lerp(0.05f, 0.95f, rim), Mathf.Clamp01((1f - r) * 24f));
			});
			texExploder = Paint(128, (x, y) =>
			{
				float r = Mathf.Sqrt(x * x + y * y); float a = Mathf.Atan2(y, x);
				float star = 0.35f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2f)), 4f);
				if (r > star) return new Color(0, 0, 0, 0);
				return new Color(1f, Mathf.Lerp(1f, 0.55f, r / star), 0.1f, Mathf.Clamp01((star - r) * 12f));
			});
			texArrow = Paint(128, (x, y) =>   // points up
			{
				bool head = y > 0.05f && y < 0.85f && Mathf.Abs(x) < (0.85f - y) * 0.9f;
				bool shaft = y <= 0.05f && y > -0.8f && Mathf.Abs(x) < 0.17f;
				return head || shaft ? new Color(0.55f, 0.9f, 1f, 1f) : new Color(0, 0, 0, 0);
			});
			texMirror = Paint(128, (x, y) => Mathf.Abs(y) < 0.08f && Mathf.Abs(x) < 0.85f ? new Color(0.85f, 0.95f, 1f, 1f) : new Color(0, 0, 0, 0));   // plain mirror: a bar
			texDiagR = Paint(128, (x, y) => Mathf.Abs(y - x) < 0.1f && Mathf.Abs(x) < 0.85f ? new Color(0.85f, 0.95f, 1f, 1f) : new Color(0, 0, 0, 0));   // '/'
			texDiagL = Paint(128, (x, y) => Mathf.Abs(y + x) < 0.1f && Mathf.Abs(x) < 0.85f ? new Color(0.85f, 0.95f, 1f, 1f) : new Color(0, 0, 0, 0));   // '\'
		}

		// ---------------------------------------------------------------- ui

		void BuildUi()
		{
			var cam = Camera.main;
			if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0; }
			var scene3d = SceneImport.Load("Reaction", cam);   // the original 3D backdrop, when its data has been imported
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
			for (int y = 0; y < 64; y++) g.SetPixel(0, y, Color.Lerp(new Color(0.04f, 0.01f, 0.03f), new Color(0.28f, 0.06f, 0.08f), y / 63f));
			g.Apply();
			if (scene3d == null) Img(root, g, 0, 0, RefW, RefH, Color.white);
			NewImage(root, BoardX - 6, BoardY - 6, BoardSize + 12, BoardSize + 12, new Color(0, 0, 0.05f, 0.7f)).raycastTarget = false;
			Img(root, texBoard, BoardX, BoardY, BoardSize, BoardSize, new Color(1, 1, 1, 0.8f)).raycastTarget = false;
			for (int r = 0; r < ReactionLogic.N; r++)
				for (int c = 0; c < ReactionLogic.N; c++)
				{
					var p = Img(root, null, BoardX + c * Cell, BoardY + r * Cell, Cell, Cell, Color.white);
					int rr = r, cc = c;
					var btn = p.gameObject.AddComponent<UnityEngine.UI.Button>();
					btn.transition = Selectable.Transition.None;
					btn.onClick.AddListener(() => Click(rr, cc));
					p.rectTransform.pivot = new Vector2(0.5f, 0.5f);
					p.rectTransform.anchoredPosition = new Vector2(BoardX + (c + 0.5f) * Cell, -(BoardY + (r + 0.5f) * Cell));
					pieces[r * ReactionLogic.N + c] = p;
				}

			Label(root, "REACTION", 52, 790, 8, 450, TextAnchor.MiddleLeft, new Color(1f, 0.55f, 0.25f));
			courseText = Label(root, "", 24, 790, 66, 460, TextAnchor.UpperLeft, new Color(1f, 0.9f, 0.6f));
			descText = Label(root, "", 20, 790, 96, 460, TextAnchor.UpperLeft, new Color(0.8f, 0.85f, 1f));
			levelText = Label(root, "", 28, 790, 150, 460, TextAnchor.MiddleLeft, Color.white);
			shotsText = Label(root, "", 28, 790, 186, 460, TextAnchor.MiddleLeft, Color.white);
			parText = Label(root, "", 28, 790, 222, 460, TextAnchor.MiddleLeft, Color.white);
			totalText = Label(root, "", 24, 790, 260, 460, TextAnchor.MiddleLeft, new Color(0.75f, 0.85f, 1f));
			bestText = Label(root, "", 24, 790, 290, 460, TextAnchor.MiddleLeft, new Color(0.75f, 0.85f, 1f));
			sol = Img(root, texNorm, 1000, 330, 260, 260, Color.white);
			saysText = Label(root, "", 22, 790, 340, 200, TextAnchor.UpperLeft, new Color(1f, 0.9f, 0.5f));
			SceneExtras.Attach(sol, saysText, texNorm);
			BrainOverlay.Attach("Reaction");
			saysText.rectTransform.sizeDelta = new Vector2(200, 200);
			Button(root, 790, 620, 220, "New Game", ShowMenu);
			retryBtn = null;
			Button(root, 1030, 620, 220, "Retry Level", Retry);
			Button(root, 790, 668, 105, "< Course", () => ChangeCourse(-1));
			Button(root, 905, 668, 105, "Course >", () => ChangeCourse(1));
			startBtn = Img(root, texButton, 1030, 668, 220, 40, new Color(0.75f, 1f, 0.8f)).gameObject;
			{
				var b = startBtn.AddComponent<UnityEngine.UI.Button>();
				b.targetGraphic = startBtn.GetComponent<RawImage>(); b.onClick.AddListener(StartCourse);
			}
			startLabel = Label(root, "Start Course", 22, 1030, 672, 220, TextAnchor.MiddleCenter, Color.white);
			Label(root, "Click a ball to pop it a size larger. Big balls burst into four drops. Clear every ball in as few shots as you can.", 18, 790, 724, 470, TextAnchor.UpperLeft, new Color(0.75f, 0.8f, 0.95f));

			bannerText = Label(root, "", 56, BoardX, 300, BoardSize, TextAnchor.MiddleCenter, Color.white);
			bannerText.raycastTarget = false;
			bannerText.gameObject.AddComponent<Outline>().effectColor = Color.black;
			bannerText.enabled = false;
		}

		// ---------------------------------------------------------------- flow

		void ShowMenu()
		{
			phase = Phase.Menu; level = null;
			for (int i = 0; i < pieces.Length; i++) pieces[i].enabled = false;
			ClearDrops();
			bannerText.enabled = false;
			startBtn.SetActive(true); startLabel.enabled = true;
			shots = 0; totalShots = 0; levelRetries = 0; pars = birdies = eagles = 0;
			RefreshLabels();
			Say("Let's react!", texHappy, 4f);
			Play("sol_welcome_reaction2");
		}

		void ChangeCourse(int d)
		{
			if (phase == Phase.Playing || phase == Phase.Running || phase == Phase.Between) return;
			courseIndex = (courseIndex + d + courses.Count) % courses.Count;
			PlayerPrefs.SetInt("ReactionCourse", courseIndex);
			phase = Phase.Menu;
			startBtn.SetActive(true); startLabel.enabled = true;
			bannerText.enabled = false;
			RefreshLabels();
		}

		void StartCourse()
		{
			Fireworks.Set(false);
			if (phase != Phase.Menu && phase != Phase.Over) return;
			LightningBolt.Pulse("Asteroid Lightning Emitter", 0.6f);
			startBtn.SetActive(false); startLabel.enabled = false;
			totalShots = 0; pars = birdies = eagles = 0;
			levelIndex = 0;
			LoadLevel();
		}

		void LoadLevel()
		{
			level = courses[courseIndex].Level(levelIndex);
			shots = levelRetries = 0;
			ClearDrops();
			bannerText.enabled = false;
			phase = Phase.Playing;
			if (courseIndex == 0 && levelIndex < Tutorial.Length) { Play(Tutorial[levelIndex]); Say(TutorialText(levelIndex), texNorm, 7f); }
			Draw(0f);
			RefreshLabels();
			if (autoplay) { autoPath = level.SolvePath(level.par + 2); autoStep = 0; autoTimer = 0.6f * tickLength / 0.11f; }
		}

		static string TutorialText(int i)
		{
			switch (i)
			{
				case 0: return "Click an atom. Bigger atoms burst sooner.";
				case 1: return "Arrows redirect the drops.";
				case 2: return "Mirrors bounce drops back.";
				case 3: return "Diagonal mirrors turn them aside.";
				case 4: return "Antiparticles swallow drops.";
				default: return "";
			}
		}

		void Click(int r, int c)
		{
			if (phase != Phase.Playing || level == null) return;
			if (!level.Click(r, c)) return;
			shots++; totalShots++;
			phase = Phase.Running; tickTimer = 0;
			Play("plunk2", 0.7f);
			RefreshLabels();
		}

		void Retry()
		{
			if (level == null || phase == Phase.Menu || phase == Phase.Over || phase == Phase.Between) return;
			// each retry costs one shot, and the failed attempt's shots are forgotten (as in the original)
			levelRetries++;
			totalShots = totalShots - shots + levelRetries;
			level = courses[courseIndex].Level(levelIndex);
			shots = levelRetries;
			ClearDrops();
			bannerText.enabled = false;
			phase = Phase.Playing;
			Play("undo_scratch", 0.6f);
			Draw(0f); RefreshLabels();
			if (autoplay) { autoPath = level.SolvePath(level.par + 2); autoStep = 0; autoTimer = 0.4f; }
		}

		void Update()
		{
			if (solTimer > 0 && (solTimer -= Time.deltaTime) <= 0) sol.texture = texNorm;
			if (phase == Phase.Running)
			{
				tickTimer += Time.deltaTime;
				while (tickTimer >= tickLength && phase == Phase.Running)
				{
					tickTimer -= tickLength;
					int before = level.balls;
					level.Step();
					if (level.balls < before) Play("atomexplodes2", 0.5f);
					if (level.Cleared && level.Quiet) { LevelDone(); break; }
					if (level.Quiet) { phase = Phase.Playing; if (!level.Cleared) { Say("Nothing is moving. Click again or retry.", texNorm, 3f); } break; }
				}
				if (phase == Phase.Running) Draw(tickTimer / tickLength); else Draw(0f);
			}
			else if (phase == Phase.Between)
			{
				if ((betweenTimer -= Time.deltaTime) <= 0) NextLevel();
			}
			else if (phase == Phase.Playing && autoplay && autoPath != null && autoStep < autoPath.Count)
			{
				if ((autoTimer -= Time.deltaTime) <= 0) { int p = autoPath[autoStep++]; Click(p / ReactionLogic.N, p % ReactionLogic.N); autoTimer = 0.15f; }
			}
			if (Input.GetKeyDown(KeyCode.R)) Retry();
		}

		void LevelDone()
		{
			Draw(0f);
			int par = level.par;
			string what; string voice; Texture2D face = texHappy;
			if (shots < par - 1) { eagles++; what = "Eagle!"; voice = "sol_eagle1"; }
			else if (shots < par) { birdies++; what = "Birdie!"; voice = "sol_birdie1"; }
			else if (shots == par) { pars++; what = "Par"; voice = "sol_par1"; }
			else if (shots <= par + 1) { what = "Bogey"; voice = "sol_bogie2"; face = texBad; }
			else { what = "Over par"; voice = "sol_bogiemonster2"; face = texBad; }
			bannerText.text = what; bannerText.enabled = true;
			Say(what, face, 3f); Play(voice); Play("crowdyay2_stereo", 0.35f);
			phase = Phase.Between; betweenTimer = autoplay ? 0.4f : 2.4f;
			RefreshLabels();
		}

		void NextLevel()
		{
			bannerText.enabled = false;
			if (levelIndex + 1 >= courses[courseIndex].levelFiles.Count) { Finish(); return; }
			levelIndex++;
			LoadLevel();
		}

		void Finish()
		{
			phase = Phase.Over;
			var course = courses[courseIndex];
			lastScore = (int)Mathf.Max(1f, (1000 * (course.Par * 3 - totalShots) + 2000 * pars + 3000 * birdies + 4000 * eagles) * course.difficulty);
			string key = "ReactionBest" + courseIndex;
			int best = PlayerPrefs.GetInt(key, 0);
			bool record = lastScore > best;
			if (record) { PlayerPrefs.SetInt(key, lastScore); PlayerPrefs.Save(); }
			float bb = BrainStats.Record("Reaction", lastScore, Mathf.Clamp(Mathf.Pow(lastScore / 150000f, 0.8f), 0.1f, 2f));
			Fireworks.Celebrate();
			level = null;
			for (int i = 0; i < pieces.Length; i++) pieces[i].enabled = false;
			bannerText.text = course.name + " complete!\n" + totalShots + " shots (par " + course.Par + ")\nScore " + lastScore.ToString("N0") + (record ? "  (new best)" : "");
			bannerText.rectTransform.sizeDelta = new Vector2(BoardSize, 300);
			bannerText.enabled = true;
			Say("Excellent reactivity!", texHappy, 8f); Play("sol_excellentreactivity1");
			startBtn.SetActive(true); startLabel.enabled = true; startLabel.text = "Play Again";
			RefreshLabels();
		}

		// ---------------------------------------------------------------- drawing

		void Draw(float t)
		{
			for (int r = 0; r < ReactionLogic.N; r++)
				for (int c = 0; c < ReactionLogic.N; c++)
				{
					var img = pieces[r * ReactionLogic.N + c];
					var cell = level.cells[r, c];
					var rt = img.rectTransform;
					rt.localRotation = Quaternion.identity;
					float scale = 0.9f;
					switch (cell.kind)
					{
						case ReactionLogic.Kind.Empty: img.enabled = false; continue;
						case ReactionLogic.Kind.Ball:
							img.texture = ballTex[Mathf.Clamp(cell.size + cell.growth, 1, 4)]; scale = 0.4f + 0.14f * Mathf.Clamp(cell.size, 1, 4); img.color = Color.white; break;
						case ReactionLogic.Kind.Antiparticle: img.texture = discAnti; scale = 0.7f; img.color = Color.white; break;
						case ReactionLogic.Kind.Exploder: img.texture = texExploder; scale = 0.85f; img.color = Color.white; break;
						case ReactionLogic.Kind.Mirror: img.texture = texMirror; img.color = Color.white; rt.localRotation = Quaternion.Euler(0, 0, 0); break;
						case ReactionLogic.Kind.DiagRight: img.texture = texDiagR; img.color = Color.white; break;
						case ReactionLogic.Kind.DiagLeft: img.texture = texDiagL; img.color = Color.white; break;
						case ReactionLogic.Kind.Wormhole:
							img.texture = texRing; scale = 0.9f;
							img.color = Color.HSVToRGB((cell.wormhole * 0.19f) % 1f, 0.6f, 1f); break;
						default:   // arrows
							img.texture = texArrow; img.color = Color.white; scale = 0.8f;
							rt.localRotation = Quaternion.Euler(0, 0, cell.kind == ReactionLogic.Kind.ArrowUp ? 0 : cell.kind == ReactionLogic.Kind.ArrowLeft ? 90 : cell.kind == ReactionLogic.Kind.ArrowDown ? 180 : -90);
							break;
					}
					img.enabled = true;
					rt.sizeDelta = new Vector2(Cell * scale, Cell * scale);
				}
			// drops
			int n = level.drops.Count;
			while (dropPool.Count < n) { var d = Img(root, texDrop, 0, 0, Cell * 0.3f, Cell * 0.3f, Color.white); d.raycastTarget = false; d.rectTransform.pivot = new Vector2(0.5f, 0.5f); dropPool.Add(d); }
			for (int i = 0; i < dropPool.Count; i++)
			{
				if (i >= n) { dropPool[i].enabled = false; continue; }
				var d = level.drops[i];
				float rr = Mathf.Lerp(d.pr, d.r, t), cc = Mathf.Lerp(d.pc, d.c, t);
				dropPool[i].enabled = true;
				dropPool[i].rectTransform.anchoredPosition = new Vector2(BoardX + (cc + 0.5f) * Cell, -(BoardY + (rr + 0.5f) * Cell));
			}
		}

		void ClearDrops() { foreach (var d in dropPool) d.enabled = false; }

		void RefreshLabels()
		{
			var course = courses[courseIndex];
			courseText.text = "Course " + (courseIndex + 1) + " of " + courses.Count + ": " + course.name;
			descText.text = course.description.TrimEnd();
			levelText.text = level != null ? "Level " + (levelIndex + 1) + " of " + course.levelFiles.Count : "";
			shotsText.text = "Shots: " + shots;
			parText.text = level != null ? "Par: " + level.par : "Course par: " + course.Par;
			totalText.text = "Total Shots: " + totalShots;
			int best = PlayerPrefs.GetInt("ReactionBest" + courseIndex, 0);
			bestText.text = "Best score: " + (best > 0 ? best.ToString("N0") : "-");
			if (phase == Phase.Menu) startLabel.text = "Start Course";
		}

		void Say(string text, Texture2D face, float seconds) { saysText.text = text; sol.texture = face; solTimer = seconds; }
		void Play(string key, float volume = 1f) { if (clips.TryGetValue(key, out var c)) sfx.PlayOneShot(c, volume); }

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
			rt.sizeDelta = new Vector2(w, size * 1.4f + (anchor == TextAnchor.UpperLeft ? 50 : anchor == TextAnchor.MiddleCenter && size > 40 ? 120 : 0));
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
			return Label(parent, label, 20, x, y + 6, w, TextAnchor.MiddleCenter, Color.white);
		}

		// ---------------------------------------------------------------- self test (REACTION_SHOT=<prefix> REACTION_AUTOPLAY=1 [REACTION_FAST=0.3])

		IEnumerator TestHook(string prefix)
		{
			yield return new WaitForSeconds(1.5f);
			ScreenCapture.CaptureScreenshot(prefix + "_1_menu.png");
			if (autoplay)
			{
				string c = System.Environment.GetEnvironmentVariable("REACTION_COURSE");
				if (!string.IsNullOrEmpty(c)) { courseIndex = int.Parse(c); RefreshLabels(); }
				StartCourse();
				yield return new WaitForSeconds(1.2f);
				ScreenCapture.CaptureScreenshot(prefix + "_2_level1.png");
				float shotAt = 5f, timeout = 400f;
				while (phase != Phase.Over && (timeout -= Time.deltaTime) > 0)
				{
					if ((shotAt -= Time.deltaTime) < 0 && phase == Phase.Running) { ScreenCapture.CaptureScreenshot(prefix + "_3_running.png"); shotAt = 1e9f; }
					yield return null;
				}
				yield return new WaitForSeconds(1f);
				ScreenCapture.CaptureScreenshot(prefix + "_4_end.png");
				yield return new WaitForSeconds(0.8f);
				Debug.Log("TESTHOOK done=" + (phase == Phase.Over) + " course=" + courses[courseIndex].name + " shots=" + totalShots + " par=" + courses[courseIndex].Par + " eagles=" + eagles + " birdies=" + birdies + " pars=" + pars + " score=" + lastScore);
				Application.Quit();
			}
		}
	}
}
