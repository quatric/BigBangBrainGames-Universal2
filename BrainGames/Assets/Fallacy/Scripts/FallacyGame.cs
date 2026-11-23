using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BigBangBrain
{
	// A playable Big Bang Fallacy built from the original quiz data, art and sound (FallacyLogic).
	public class FallacyGame : MonoBehaviour
	{
		const float RefW = 1280f, RefH = 800f;

		enum Phase { Menu, Asking, Feedback, Over }

		FallacyLogic data;
		FallacyRun run;
		int quizIndex;
		int guideIndex = -1;
		Phase phase = Phase.Menu;
		float wizTimer, feedbackTimer;
		bool autoplay;

		Font font;
		Texture2D texNorm, texSmile, texFrown, texButton, texSky, texWhale, texOrb;
		RawImage wiz, whale;
		RectTransform root;
		Text titleText, questionText, scoreText, progressText, saysText, feedbackText, bestText, guideText, startLabel, quizLabel;
		Text[] answerLabels = new Text[4];
		GameObject[] answerObjs = new GameObject[4];
		GameObject guidePanel, startBtn;
		AudioSource sfx, music;
		Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

		void Awake()
		{
			Application.targetFrameRate = 60;
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			data = new FallacyLogic(System.IO.Path.Combine(Application.streamingAssetsPath, "fallacy"));
			autoplay = System.Environment.GetEnvironmentVariable("FAL_AUTOPLAY") != null;
			texNorm = Tex("wiz_norm"); texSmile = Tex("wiz_smile"); texFrown = Tex("wiz_frown");
			texButton = Tex("OK_Button"); texSky = Tex("Fluffy_Sky"); texWhale = Tex("whale_screwyquestion"); texOrb = Tex("Q1");
			foreach (var c in Resources.LoadAll<AudioClip>("Fallacy/Audio"))
			{
				int u = c.name.IndexOf('_');
				clips[u >= 0 && char.IsDigit(c.name[0]) ? c.name.Substring(u + 1) : c.name] = c;
			}
			sfx = gameObject.AddComponent<AudioSource>();
			music = gameObject.AddComponent<AudioSource>();
			music.loop = true; music.volume = 0.2f;
			if (clips.ContainsKey("Big_Bang_Brain_Games_Game_1")) { music.clip = clips["Big_Bang_Brain_Games_Game_1"]; music.Play(); }
			quizIndex = Mathf.Clamp(PlayerPrefs.GetInt("FallacyQuiz", 0), 0, data.Quizzes.Length - 1);
			BuildUi();
			ShowMenu();
			string shot = System.Environment.GetEnvironmentVariable("FAL_SHOT");
			if (!string.IsNullOrEmpty(shot)) StartCoroutine(TestHook(shot));
		}

		Texture2D Tex(string name)
		{
			var t = Resources.Load<Texture2D>("Fallacy/Textures/" + name);
			if (t == null) Debug.LogWarning("missing texture " + name);
			return t;
		}

		void BuildUi()
		{
			var cam = Camera.main;
			if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0; }
			var scene3d = SceneImport.Load("Fallacy", cam);   // the original 3D backdrop, when its data has been imported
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
			for (int y = 0; y < 64; y++) g.SetPixel(0, y, Color.Lerp(new Color(0.03f, 0.05f, 0.18f), new Color(0.20f, 0.35f, 0.60f), y / 63f));
			g.Apply();
			if (scene3d == null) Img(root, g, 0, 0, RefW, RefH, Color.white);
			if (texSky != null && scene3d == null) Img(root, texSky, 0, 600, RefW, 200, new Color(1, 1, 1, 0.5f));

			Label(root, "FALLACY", 56, 40, 14, 400, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.4f));
			titleText = Label(root, "", 26, 330, 28, 600, TextAnchor.MiddleLeft, new Color(0.85f, 0.92f, 1f));
			NewImage(root, 40, 90, 780, 330, new Color(0.04f, 0.05f, 0.12f, 0.8f)).raycastTarget = false;
			questionText = Label(root, "", 25, 60, 100, 740, TextAnchor.UpperLeft, Color.white);
			questionText.rectTransform.sizeDelta = new Vector2(740, 310);
			for (int i = 0; i < 4; i++)
			{
				int idx = i;
				float y = 440 + i * 62;
				var bg = Img(root, texButton, 40, y, 780, 52, new Color(0.75f, 0.88f, 1f));
				var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
				btn.targetGraphic = bg; btn.onClick.AddListener(() => Choose(idx));
				var cb = btn.colors; cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f); cb.pressedColor = new Color(0.6f, 0.7f, 0.9f); btn.colors = cb;
				answerObjs[i] = bg.gameObject;
				answerLabels[i] = Label(root, "", 24, 60, y + 9, 740, TextAnchor.MiddleLeft, Color.white);
			}
			startBtn = Img(root, texButton, 300, 440, 260, 52, new Color(0.75f, 1f, 0.8f)).gameObject;
			{
				var btn = startBtn.AddComponent<UnityEngine.UI.Button>();
				btn.targetGraphic = startBtn.GetComponent<RawImage>(); btn.onClick.AddListener(StartQuiz);
			}
			startLabel = Label(root, "Start Quiz", 26, 300, 449, 260, TextAnchor.MiddleCenter, Color.white);

			wiz = Img(root, texNorm, 960, 20, 280, 280, Color.white);
			saysText = Label(root, "", 24, 850, 100, 120, TextAnchor.UpperLeft, new Color(1f, 0.9f, 0.5f));
			SceneExtras.Attach(wiz, saysText, texNorm);
			BrainOverlay.Attach("Fallacy");
			saysText.rectTransform.sizeDelta = new Vector2(120, 200);
			whale = Img(root, texWhale, 850, 250, 140, 140, Color.white);
			whale.enabled = false; whale.raycastTarget = false;
			scoreText = Label(root, "", 30, 860, 330, 380, TextAnchor.MiddleLeft, Color.white);
			progressText = Label(root, "", 24, 860, 372, 380, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			bestText = Label(root, "", 24, 860, 402, 380, TextAnchor.MiddleLeft, new Color(0.7f, 0.85f, 1f));
			feedbackText = Label(root, "", 22, 860, 440, 390, TextAnchor.UpperLeft, new Color(1f, 0.95f, 0.7f));
			feedbackText.rectTransform.sizeDelta = new Vector2(390, 200);

			Button(root, 860, 700, 180, "New Quiz", ShowMenu);
			Button(root, 1060, 700, 190, "Fallacy Guide", ToggleGuide);
			quizLabel = Label(root, "", 20, 40, 700, 800, TextAnchor.UpperLeft, new Color(0.75f, 0.85f, 0.95f));
			Button(root, 40, 735, 110, "< Quiz", () => ChangeQuiz(-1));
			Button(root, 160, 735, 110, "Quiz >", () => ChangeQuiz(1));
			Label(root, "Click an answer, or press 1-4. Guide: left/right arrows to browse.", 17, 290, 744, 560, TextAnchor.UpperLeft, new Color(0.7f, 0.8f, 0.95f));

			guidePanel = NewImage(root, 40, 90, 1210, 600, new Color(0.03f, 0.04f, 0.10f, 0.96f)).gameObject;
			guideText = Label(guidePanel.GetComponent<RectTransform>(), "", 24, 20, 14, 1170, TextAnchor.UpperLeft, Color.white);
			guideText.rectTransform.sizeDelta = new Vector2(1170, 570);
			guidePanel.SetActive(false);
		}

		// ---------------------------------------------------------------- flow

		void ShowMenu()
		{
			phase = Phase.Menu; run = null;
			guidePanel.SetActive(false);
			questionText.text = data.IntroText;
			for (int i = 0; i < 4; i++) { answerObjs[i].SetActive(false); answerLabels[i].text = ""; }
			startBtn.SetActive(true); startLabel.enabled = true;
			feedbackText.text = ""; whale.enabled = false;
			RefreshLabels();
			Say("Shall we test wisdom?", texSmile, 4f);
			Voice(Random.value < 0.5f ? "welcomefallacy1" : "welcomefallacy2");
		}

		void ChangeQuiz(int d)
		{
			if (phase == Phase.Asking || phase == Phase.Feedback) return;
			quizIndex = (quizIndex + d + data.Quizzes.Length) % data.Quizzes.Length;
			PlayerPrefs.SetInt("FallacyQuiz", quizIndex);
			RefreshLabels();
		}

		void StartQuiz()
		{
			Fireworks.Set(false); NightFade.Set(false);
			if (phase != Phase.Menu && phase != Phase.Over) return;
			run = new FallacyRun(data, quizIndex);
			guidePanel.SetActive(false);
			startBtn.SetActive(false); startLabel.enabled = false;
			feedbackText.text = "";
			Voice("letsseehowwiseyouare1");
			Ask();
		}

		void Ask()
		{
			run.Ask();
			phase = Phase.Asking;
			questionText.text = run.Question.Question;
			for (int i = 0; i < 4; i++) { answerObjs[i].SetActive(true); answerLabels[i].text = (i + 1) + ".  " + data.FindDisplayName(run.Choices[i]).Replace("\n", " "); }
			whale.enabled = run.IsSilly;
			if (run.IsSilly) { Say("A screwy question!", texSmile, 3f); Play("whale1_stereo", 0.6f); }
			RefreshLabels();
		}

		void Choose(int i)
		{
			if (phase != Phase.Asking) return;
			bool silly = run.IsSilly;
			string answer = run.Question.Answer;
			bool ok = run.Answer(i);
			phase = Phase.Feedback;
			feedbackTimer = autoplay ? 0.2f : 2.6f;
			var f = data.Find(answer);
			string tail = (!silly && f != null) ? "\n\n" + f.DisplayName.Replace("\n", " ") + ": " + Brief(f.Description) : "";
			if (ok) { feedbackText.text = "Right!" + tail; Say("Well done!", texSmile, 2.5f); Play("crowdyay1_stereo1", 0.4f); Voice(Random.value < 0.5f ? "right2" : "righton1", 0.8f); }
			else { feedbackText.text = "Not quite. It was: " + data.FindDisplayName(answer).Replace("\n", " ") + tail; Say("Oops!", texFrown, 2.5f); Play("crowd_aww1_stereo", 0.4f); Voice(Random.value < 0.5f ? "oops1" : "notquite2", 0.8f); }
			whale.enabled = false;
			RefreshLabels();
		}

		static string Brief(string d)
		{
			d = d.Replace('\n', ' ').Replace('\t', ' ');
			while (d.Contains("  ")) d = d.Replace("  ", " ");
			return d.Length > 330 ? d.Substring(0, 330).TrimEnd() + "..." : d.Trim();
		}

		void Finish()
		{
			phase = Phase.Over;
			int best = PlayerPrefs.GetInt("FallacyBest" + quizIndex, 0);
			bool record = run.score > best;
			if (record) { PlayerPrefs.SetInt("FallacyBest" + quizIndex, run.score); PlayerPrefs.Save(); }
			string aced = "FallacyQuiz" + quizIndex + "Aced";   // a first perfect run is worth a big brain bonus, anything else almost nothing
			bool perfect = PlayerPrefs.GetInt(aced) == 0 && run.correct >= run.RealQuestions;
			if (perfect) PlayerPrefs.SetInt(aced, 1);
			float bb = BrainStats.Record("Fallacy", run.score, perfect ? 5f : 1E-05f);
			Fireworks.Set(true); NightFade.Set(true);
			questionText.text = "Quiz complete!\n\n" + run.correct + " of " + run.RealQuestions + " correct\nScore " + run.score.ToString("N0") + (record ? "  (new best)" : "") + "\n" + BrainStats.Line(bb)
				+ "\n\n" + (run.Verdict() == "Good" ? "Congratulations! You can tell the ugly arguments from the beautiful ones." : run.Verdict() == "Indifferent" ? "Not bad. A little more practice with the Fallacy Guide, mortal." : "Well... try again soon, monkey.");
			for (int i = 0; i < 4; i++) answerObjs[i].SetActive(false);
			startBtn.SetActive(true); startLabel.enabled = true; startLabel.text = "Play Again";
			if (run.Verdict() == "Good") { Say("Wise move!", texSmile, 8f); Voice("wisemove2"); Play("crowdyay3_stereo", 0.4f); }
			else if (run.Verdict() == "Indifferent") { Say("Not too shabby.", texNorm, 8f); Voice("nottooshabby2"); }
			else { Say("Better luck next time.", texFrown, 8f); Voice("tryagainsoonmonkey2"); }
			RefreshLabels();
		}

		void Update()
		{
			if (wizTimer > 0 && (wizTimer -= Time.deltaTime) <= 0) { wiz.texture = texNorm; }
			if (phase == Phase.Feedback && (feedbackTimer -= Time.deltaTime) <= 0)
			{
				if (run.Done) Finish(); else Ask();
			}
			if (phase == Phase.Asking) for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Choose(i);
			if (guidePanel.activeSelf)
			{
				if (Input.GetKeyDown(KeyCode.RightArrow)) { guideIndex = (guideIndex + 1) % data.Fallacies.Length; ShowGuide(); }
				if (Input.GetKeyDown(KeyCode.LeftArrow)) { guideIndex = (guideIndex - 1 + data.Fallacies.Length) % data.Fallacies.Length; ShowGuide(); }
			}
		}

		void ToggleGuide()
		{
			if (guidePanel.activeSelf) { guidePanel.SetActive(false); return; }
			if (guideIndex < 0) guideIndex = 0;
			ShowGuide();
			guidePanel.SetActive(true);
		}

		void ShowGuide()
		{
			var f = data.Fallacies[guideIndex];
			guideText.text = f.DisplayName.ToUpper() + "     (" + (guideIndex + 1) + "/" + data.Fallacies.Length + ", arrow keys to browse)\n\n" + f.Description.Replace('\t', ' ');
		}

		void RefreshLabels()
		{
			titleText.text = data.Quizzes[quizIndex].Title;
			quizLabel.text = "Quiz " + (quizIndex + 1) + " of " + data.Quizzes.Length + ": " + data.Quizzes[quizIndex].Title;
			scoreText.text = "Score: " + (run != null ? run.score : 0).ToString("N0");
			progressText.text = run != null && run.current < run.total ? "Question " + (run.current + 1) + " of " + run.total : run != null ? "Done" : "";
			int best = PlayerPrefs.GetInt("FallacyBest" + quizIndex, 0);
			bestText.text = "Best: " + (best > 0 ? best.ToString("N0") : "-");
			if (phase == Phase.Menu) startLabel.text = "Start Quiz";
		}

		void Say(string text, Texture2D face, float seconds) { saysText.text = text; wiz.texture = face; wizTimer = seconds; }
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
			rt.sizeDelta = new Vector2(w, size * 1.4f + (anchor == TextAnchor.UpperLeft ? 60 : 0));
			var t = go.GetComponent<Text>();
			t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color; t.text = text;
			t.horizontalOverflow = HorizontalWrapMode.Wrap; t.raycastTarget = false;
			return t;
		}

		Text Button(RectTransform parent, float x, float y, float w, string label, UnityEngine.Events.UnityAction action)
		{
			var bg = Img(parent, texButton, x, y, w, 36, new Color(0.8f, 0.9f, 1f));
			var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
			btn.targetGraphic = bg;
			btn.onClick.AddListener(action);
			var cb = btn.colors; cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f); cb.pressedColor = new Color(0.6f, 0.7f, 0.9f); btn.colors = cb;
			return Label(parent, label, 20, x, y + 4, w, TextAnchor.MiddleCenter, Color.white);
		}

		// ---------------------------------------------------------------- self test (FAL_SHOT=<prefix> FAL_AUTOPLAY=1)

		IEnumerator TestHook(string prefix)
		{
			yield return new WaitForSeconds(1.5f);
			ScreenCapture.CaptureScreenshot(prefix + "_1_menu.png");
			yield return new WaitForSeconds(1f);
			if (autoplay)
			{
				StartQuiz();
				yield return new WaitForSeconds(0.8f);
				ScreenCapture.CaptureScreenshot(prefix + "_2_question.png");
				int n = 0;
				float timeout = 120f;
				while (phase != Phase.Over && (timeout -= Time.deltaTime) > 0)
				{
					if (phase == Phase.Asking)
					{
						int right = System.Array.IndexOf(run.Choices, run.Question.Answer);
						Choose(n % 4 == 3 ? (right + 1) % 4 : right);   // every fourth answer is wrong
						n++;
						if (n == 3) { yield return new WaitForSeconds(0.1f); ScreenCapture.CaptureScreenshot(prefix + "_3_feedback.png"); }
					}
					yield return null;
				}
				yield return new WaitForSeconds(1f);
				ScreenCapture.CaptureScreenshot(prefix + "_4_end.png");
				ToggleGuide();
				yield return new WaitForSeconds(0.5f);
				ScreenCapture.CaptureScreenshot(prefix + "_5_guide.png");
				yield return new WaitForSeconds(0.5f);
				Debug.Log("TESTHOOK done=" + (phase == Phase.Over) + " correct=" + run.correct + "/" + run.RealQuestions + " score=" + run.score + " quiz=" + data.Quizzes[quizIndex].Title);
				Application.Quit();
			}
		}
	}
}
