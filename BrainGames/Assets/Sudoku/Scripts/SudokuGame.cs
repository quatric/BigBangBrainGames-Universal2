using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BigBangBrain
{
	// A playable Big Bang Sudoku built from the original game's art, sound and rules.
	// The whole UI is created from code (uGUI) so the scene holds just this component.
	public class SudokuGame : MonoBehaviour
	{
		const float RefW = 1280f, RefH = 800f;
		const float BoardX = 60f, BoardY = 110f, BoardSize = 648f;
		const float CellSize = BoardSize / 9f;

		static readonly SudokuBoard.Difficulty[] Levels = { SudokuBoard.Difficulty.Simple, SudokuBoard.Difficulty.Easy, SudokuBoard.Difficulty.Intermediate, SudokuBoard.Difficulty.Expert };
		static readonly int[] LevelBase = { 50, 100, 150, 200 };

		enum State { Playing, Won }

		SudokuBoard board;
		State state = State.Playing;
		int level = 1;
		bool pencilMode, showErrors = true, highlightGuides = true, allowHints = true;
		int selRow = -1, selCol = -1;
		float displayedTime;
		float solTimer;

		Font font;
		Texture2D texBoard, texNumbers, texLittle, texSolNorm, texSolHappy, texSolBad, texSolBlink, texButton;
		RectTransform boardRect;
		RawImage[,] digit = new RawImage[9, 9];
		RawImage[,,] mark = new RawImage[9, 9, 9];
		Image[,] cellTint = new Image[9, 9];
		RawImage sol;
		Text timeText, infoText, solSays, levelText, pencilText, errorsText, guidesText, hintsText, bannerText;
		Text[] buttonLabels;
		AudioSource sfx, music;
		Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		List<AudioClip> goodLines = new List<AudioClip>(), badLines = new List<AudioClip>();

		// ---------------------------------------------------------------- setup

		void Awake()
		{
			Application.targetFrameRate = 60;
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			texBoard = Tex("Board"); texNumbers = Tex("Numbers"); texLittle = Tex("Little_Numbers");
			texSolNorm = Tex("sol_norm"); texSolHappy = Tex("sol_happy"); texSolBad = Tex("sol_badmove"); texSolBlink = Tex("sol_blink");
			texButton = Tex("OK_Button");
			foreach (var c in Resources.LoadAll<AudioClip>("Sudoku/Audio"))
			{
				int u = c.name.IndexOf('_');
				string key = u >= 0 && char.IsDigit(c.name[0]) ? c.name.Substring(u + 1) : c.name;
				clips[key] = c;
			}
			foreach (var k in new[] { "nicelydone2", "welldoneflare1", "ifyousayso1", "rightwrong1" }) if (clips.ContainsKey(k)) goodLines.Add(clips[k]);
			foreach (var k in new[] { "oops3", "ugh1", "ugh2", "hmph3", "punymortal1" }) if (clips.ContainsKey(k)) badLines.Add(clips[k]);
			sfx = gameObject.AddComponent<AudioSource>();
			music = gameObject.AddComponent<AudioSource>();
			music.loop = true; music.volume = 0.25f;
			if (clips.ContainsKey("Big_Bang_Brain_Games_Game_1")) { music.clip = clips["Big_Bang_Brain_Games_Game_1"]; music.Play(); }

			BuildUi();
			if (PlayerPrefs.GetInt("SudokuSavedAvailable", 0) == 1) Continue(); else NewGame();
			string shot = System.Environment.GetEnvironmentVariable("SUDOKU_SHOT");
			if (!string.IsNullOrEmpty(shot)) StartCoroutine(TestHook(shot));
		}

		Texture2D Tex(string name)
		{
			var t = Resources.Load<Texture2D>("Sudoku/Textures/" + name);
			if (t == null) Debug.LogWarning("missing texture " + name);
			return t;
		}

		void BuildUi()
		{
			var cam = Camera.main;
			if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.03f, 0.08f); cam.cullingMask = 0; }
			var scene3d = SceneImport.Load("Sudoku", cam);   // the original 3D backdrop, when its data has been imported

			var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
			canvasGo.transform.SetParent(transform, false);
			var canvas = canvasGo.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			var scaler = canvasGo.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(RefW, RefH);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // the whole layout always fits
			var root = (RectTransform)canvasGo.transform;
			if (FindFirstObjectByType<EventSystem>() == null)
				new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

			// background: a deep-space gradient
			var g = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
			for (int y = 0; y < 64; y++) { float t = y / 63f; g.SetPixel(0, y, Color.Lerp(new Color(0.01f, 0.01f, 0.04f), new Color(0.10f, 0.12f, 0.30f), t)); }
			g.Apply();
			if (scene3d == null) Img(root, g, 0, 0, RefW, RefH, Color.white);

			// board and its overlays
			var board0 = Img(root, texBoard, BoardX, BoardY, BoardSize, BoardSize, Color.white);
			boardRect = board0.rectTransform;
			for (int r = 0; r < 9; r++)
				for (int c = 0; c < 9; c++)
				{
					float x = BoardX + c * CellSize, y = BoardY + r * CellSize;
					var tint = NewImage(root, x, y, CellSize, CellSize, new Color(1, 1, 1, 0));
					tint.raycastTarget = false;
					cellTint[r, c] = tint;
					digit[r, c] = Img(root, texNumbers, x + CellSize * 0.05f, y + CellSize * 0.05f, CellSize * 0.9f, CellSize * 0.9f, Color.white);
					digit[r, c].raycastTarget = false;
					for (int m = 1; m <= 9; m++)
					{
						float sx = x + ((m - 1) % 3) * CellSize / 3f, sy = y + ((m - 1) / 3) * CellSize / 3f;
						var mk = Img(root, texLittle, sx, sy, CellSize / 3f, CellSize / 3f, Color.white);
						mk.uvRect = AtlasRect(m);
						mk.raycastTarget = false;
						mark[r, c, m - 1] = mk;
					}
				}

			// right-hand panel
			Label(root, "SUDOKU", 54, 760, 24, 480, TextAnchor.MiddleLeft, new Color(1f, 0.62f, 0.2f));
			timeText = Label(root, "Time: 00:00:00", 28, 760, 90, 480, TextAnchor.MiddleLeft, Color.white);
			infoText = Label(root, "", 22, 760, 125, 480, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			sol = Img(root, texSolNorm, 970, 140, 240, 240, Color.white);
			solSays = Label(root, "", 24, 750, 210, 190, TextAnchor.UpperLeft, new Color(1f, 0.9f, 0.5f));
			SceneExtras.Attach(sol, solSays, texSolNorm);
			BrainOverlay.Attach("Sudoku");

			float by = 392f;
			var labels = new List<Text>();
			Button(root, 760, by, 230, "New Game", NewGame);
			levelText = Button(root, 1000, by, 230, "Easy", CycleLevel);
			Button(root, 760, by + 46, 110, "Undo", Undo);
			Button(root, 880, by + 46, 110, "Redo", Redo);
			Button(root, 1000, by + 46, 110, "Erase", EraseSelected);
			hintsText = Button(root, 1120, by + 46, 110, "Hint", Hint);
			pencilText = Button(root, 760, by + 92, 230, "Pencil: off", () => { pencilMode = !pencilMode; RefreshLabels(); });
			errorsText = Button(root, 1000, by + 92, 230, "Errors: on", () => { showErrors = !showErrors; RefreshLabels(); });
			guidesText = Button(root, 760, by + 138, 230, "Guides: on", () => { highlightGuides = !highlightGuides; Refresh(); RefreshLabels(); });
			Button(root, 1000, by + 138, 230, "Hints: on", () => { allowHints = !allowHints; RefreshLabels(); });
			for (int n = 1; n <= 9; n++)
			{
				int d = n;
				float px = 760 + ((n - 1) % 3) * 80, py = by + 188 + ((n - 1) / 3) * 58;
				var b = Img(root, texButton, px, py, 72, 52, new Color(0.8f, 0.9f, 1f));
				var btn = b.gameObject.AddComponent<UnityEngine.UI.Button>();
				btn.targetGraphic = b;
				btn.onClick.AddListener(() => Place(d));
				var n1 = Img(root, texNumbers, px + 14, py + 2, 44, 48, Color.white);
				n1.uvRect = AtlasRect(n); n1.raycastTarget = false;
			}
			bannerText = Label(root, "", 40, 60, 40, 648, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f));
			Label(root, "Click a cell, then press 1-9.  Shift = pencil mark.  Arrows move.  Cmd/Ctrl+Z undo, +Shift redo.  H hint.",
				15, 60, 774, 1160, TextAnchor.MiddleLeft, new Color(0.6f, 0.7f, 0.9f));
		}

		Rect AtlasRect(int d)
		{
			return new Rect((d % 4) * 0.25f, 1f - ((d / 4) + 1) * 0.25f, 0.25f, 0.25f);
		}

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
			var go = new GameObject("tint", typeof(RectTransform), typeof(Image));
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
			rt.sizeDelta = new Vector2(w, size * 1.4f + (anchor == TextAnchor.UpperLeft ? 120 : 0));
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

		// ---------------------------------------------------------------- game flow

		void NewGame()
		{
			LightningBolt.Pulse("Asteroid Lightning Emitter", 0.6f);
			Fireworks.Set(false);
			board = new SudokuBoard(Levels[level]);
			board.totalDifficulty = TotalDifficulty();
			StartBoard("New puzzle (" + Levels[level] + "), #" + board.puzzleNumber);
			PlayClip("welcome2");
		}

		void Continue()
		{
			board = new SudokuBoard(true);
			StartBoard("Welcome back!");
		}

		void StartBoard(string say)
		{
			state = State.Playing;
			selRow = selCol = -1;
			displayedTime = board.time;
			bannerText.text = "";
			SetSol(texSolNorm, say, 3f);
			RefreshLabels();
			Refresh();
		}

		int TotalDifficulty()
		{
			return LevelBase[level] + (allowHints ? 0 : 25) + (showErrors ? 0 : 25) + (pencilMode ? 25 : 0);
		}

		void CycleLevel()
		{
			level = (level + 1) % Levels.Length;
			RefreshLabels();
		}

		void RefreshLabels()
		{
			levelText.text = Levels[level].ToString();
			pencilText.text = "Pencil: " + (pencilMode ? "on" : "off");
			errorsText.text = "Errors: " + (showErrors ? "on" : "off");
			guidesText.text = "Guides: " + (highlightGuides ? "on" : "off");
			hintsText.text = "Hint";
		}

		void Place(int d)
		{
			if (state != State.Playing || selRow < 0) return;
			bool pencil = pencilMode ^ ShiftHeld();
			if (pencil)
			{
				board.DoMarkerMove(selRow, selCol, d);
				PlayClip("pencilmark_edited");
			}
			else
			{
				int before = board.GetCell(selRow, selCol);
				board.DoCellMove(selRow, selCol, d);
				if (board.GetCell(selRow, selCol) != before) OnPlaced();
			}
			Refresh();
			CheckWin();
		}

		void OnPlaced()
		{
			PlayClip("plunk2");
			if (!showErrors) return;
			if (board.GetCell(selRow, selCol) == board.GetSolutionCell(selRow, selCol))
			{
				if (Random.value < 0.35f && goodLines.Count > 0) sfx.PlayOneShot(goodLines[Random.Range(0, goodLines.Count)], 0.8f);
				SetSol(texSolHappy, "", 1.5f);
			}
			else
			{
				if (badLines.Count > 0) sfx.PlayOneShot(badLines[Random.Range(0, badLines.Count)], 0.8f);
				board.time += 600f;
				SetSol(texSolBad, "Wrong! +10:00", 2.5f);
			}
		}

		void EraseSelected()
		{
			if (state != State.Playing || selRow < 0) return;
			board.DeleteCellMove(selRow, selCol);
			Refresh();
		}

		void Undo() { if (state == State.Playing && board.CanUndo()) { board.DoUndo(); PlayClip("undo_scratch"); Refresh(); } }
		void Redo() { if (state == State.Playing && board.CanRedo()) { board.DoRedo(); PlayClip("redo_djscratch"); Refresh(); } }

		void Hint()
		{
			if (state != State.Playing || !allowHints) return;
			var p = board.GetNextHintLocation();
			board.PerformHintAtLocation(p);
			selRow = p.row; selCol = p.col;
			board.time += 300f;
			PlayClip("mortalneedshint2");
			SetSol(texSolNorm, "Here you go. +5:00", 2.5f);
			Refresh();
			CheckWin();
		}

		void CheckWin()
		{
			if (state != State.Playing || !board.Completed()) return;
			state = State.Won;
			int score = (int)TimeToScore(board.time, board.totalDifficulty / 100f);
			PlayerPrefs.SetFloat("SudokuLastTime", board.time);
			PlayerPrefs.SetInt("SudokuLastScore", score);
			int best = PlayerPrefs.GetInt("SudokuBestScore", 0);
			bool record = score > best;
			if (record) PlayerPrefs.SetInt("SudokuBestScore", score);
			PlayerPrefs.SetInt("SudokuSavedAvailable", 0);
			float bb = BrainStats.Record("Sudoku", score, Mathf.Clamp(score * 1E-05f, 0.1f, 0.15f));
			Fireworks.Celebrate();
			bannerText.text = "Solved!  Score " + score;
			infoText.text = (record ? "New best!  " : "Best: ") + PlayerPrefs.GetInt("SudokuBestScore", 0);
			SetSol(texSolHappy, "You did it!", 6f);
			PlayClip("crowdyay3_stereo"); PlayClip("ethereal_chimes");
			Refresh();
		}

		public static float TimeToScore(float time, float difficultyMod)
		{
			time = Mathf.Max(time + 10f, 10f);
			return Mathf.Max(10000f * (Mathf.Atan(time) / Mathf.Pow(time, 0.94f) * 2000f - (time - 7000f) * 1E-05f - 1000f / time), 100f) * difficultyMod * 100f;
		}

		static string FormatTime(float time)
		{
			int s = (int)time;
			return (s / 3600).ToString("00") + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00");
		}

		// ---------------------------------------------------------------- presentation

		void PlayClip(string key, float volume = 1f)
		{
			if (clips.TryGetValue(key, out var c)) sfx.PlayOneShot(c, volume);
		}

		void SetSol(Texture2D tex, string say, float seconds)
		{
			sol.texture = tex;
			if (say != "") solSays.text = say;
			solTimer = seconds;
		}

		void Refresh()
		{
			if (board == null) return;
			for (int r = 0; r < 9; r++)
				for (int c = 0; c < 9; c++)
				{
					int v = board.GetCell(r, c);
					var d = digit[r, c];
					d.enabled = v != 0;
					if (v != 0)
					{
						d.uvRect = AtlasRect(v);
						bool given = board.IsGiven(r, c);
						bool wrong = showErrors && !given && v != board.GetSolutionCell(r, c);
						d.color = given ? Color.white : (wrong ? new Color(1f, 0.35f, 0.5f) : new Color(0.55f, 0.85f, 1f));
					}
					for (int m = 1; m <= 9; m++)
						mark[r, c, m - 1].enabled = v == 0 && board.GetMarker(r, c, m) == m;
					float a = 0f; Color col = new Color(1, 1, 1, 0);
					if (highlightGuides && selRow >= 0 && (r == selRow || c == selCol || (r / 3 == selRow / 3 && c / 3 == selCol / 3)))
					{ col = new Color(0.4f, 0.8f, 1f, 0.16f); a = 1; }
					if (r == selRow && c == selCol) col = new Color(1f, 0.95f, 0.4f, 0.38f);
					else if (highlightGuides && selRow >= 0 && v != 0 && v == board.GetCell(selRow, selCol)) col = new Color(1f, 0.6f, 0.2f, 0.28f);
					cellTint[r, c].color = a > 0 || col.a > 0 ? col : new Color(1, 1, 1, 0);
				}
		}

		static bool ShiftHeld() { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }
		static bool CmdHeld() { return Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); }

		void Update()
		{
			if (board == null) return;
			if (state == State.Playing)
			{
				board.time += Time.deltaTime;
				displayedTime = Mathf.Lerp(displayedTime, board.time, Time.deltaTime * 2f);
				timeText.text = "Time: " + FormatTime(displayedTime);
				infoText.text = Levels[level] + "   Best: " + PlayerPrefs.GetInt("SudokuBestScore", 0);
			}
			if (solTimer > 0f)
			{
				solTimer -= Time.deltaTime;
				if (solTimer <= 0f) { sol.texture = texSolNorm; solSays.text = ""; }
			}
			else if (Mathf.Repeat(Time.time, 6f) < 0.12f && texSolBlink != null) sol.texture = texSolBlink;
			else if (solTimer <= 0f) sol.texture = texSolNorm;

			HandleMouse();
			HandleKeys();
		}

		void HandleMouse()
		{
			bool left = Input.GetMouseButtonDown(0), right = Input.GetMouseButtonDown(1);
			if (!left && !right) return;
			Vector2 local;
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, Input.mousePosition, null, out local)) return;
			int c = Mathf.FloorToInt(local.x / CellSize), r = Mathf.FloorToInt(-local.y / CellSize);
			if (r < 0 || r > 8 || c < 0 || c > 8) return;
			selRow = r; selCol = c;
			if (right && state == State.Playing) board.DeleteCellMove(r, c);
			Refresh();
		}

		void HandleKeys()
		{
			if (state == State.Playing)
			{
				for (int d = 1; d <= 9; d++)
					if (Input.GetKeyDown(KeyCode.Alpha0 + d) || Input.GetKeyDown(KeyCode.Keypad0 + d)) Place(d);
				if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) EraseSelected();
				if (Input.GetKeyDown(KeyCode.Z) && CmdHeld()) { if (ShiftHeld()) Redo(); else Undo(); }
				if (Input.GetKeyDown(KeyCode.H)) Hint();
				if (Input.GetKeyDown(KeyCode.P)) { pencilMode = !pencilMode; RefreshLabels(); }
				int dr = 0, dc = 0;
				if (Input.GetKeyDown(KeyCode.UpArrow)) dr = -1;
				if (Input.GetKeyDown(KeyCode.DownArrow)) dr = 1;
				if (Input.GetKeyDown(KeyCode.LeftArrow)) dc = -1;
				if (Input.GetKeyDown(KeyCode.RightArrow)) dc = 1;
				if ((dr != 0 || dc != 0))
				{
					if (selRow < 0) { selRow = 4; selCol = 4; }
					else { selRow = Mathf.Clamp(selRow + dr, 0, 8); selCol = Mathf.Clamp(selCol + dc, 0, 8); }
					Refresh();
				}
			}
			if (Input.GetKeyDown(KeyCode.N)) NewGame();
		}

		// Test hook: SUDOKU_SHOT=<path prefix> takes screenshots and plays a few moves by itself,
		// SUDOKU_AUTOPLAY=1 then solves the puzzle. Not used in normal play.
		System.Collections.IEnumerator TestHook(string prefix)
		{
			yield return new WaitForSeconds(2f);
			ScreenCapture.CaptureScreenshot(prefix + "_1_start.png");
			yield return new WaitForSeconds(1f);
			if (System.Environment.GetEnvironmentVariable("SUDOKU_AUTOPLAY") != null)
			{
				// a pencil mark and a right digit, then a wrong digit
				int n = 0;
				for (int r = 0; r < 9 && n < 3; r++)
					for (int c = 0; c < 9 && n < 3; c++)
					{
						if (board.GetCell(r, c) != 0) continue;
						selRow = r; selCol = c;
						int sol0 = board.GetSolutionCell(r, c);
						if (n == 0) { pencilMode = true; Place(sol0); Place(sol0 % 9 + 1); pencilMode = false; }
						else if (n == 1) Place(sol0);
						else Place(sol0 % 9 + 1);
						n++;
					}
				yield return new WaitForSeconds(0.5f);
				ScreenCapture.CaptureScreenshot(prefix + "_2_moves.png");
				yield return new WaitForSeconds(1f);
				for (int r = 0; r < 9; r++)
					for (int c = 0; c < 9; c++)
					{
						selRow = r; selCol = c;
						if (board.GetCell(r, c) != board.GetSolutionCell(r, c)) Place(board.GetSolutionCell(r, c));
					}
				yield return new WaitForSeconds(1f);
				ScreenCapture.CaptureScreenshot(prefix + "_3_won.png");
				yield return new WaitForSeconds(1f);
				Debug.Log("TESTHOOK state=" + state + " completed=" + board.Completed());
			}
			Application.Quit();
		}

		void OnApplicationQuit()
		{
			if (board != null && state == State.Playing) board.Save();
			PlayerPrefs.Save();
		}
	}
}
