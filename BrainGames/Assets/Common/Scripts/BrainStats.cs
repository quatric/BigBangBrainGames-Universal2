using System;
using UnityEngine;
using UnityEngine.UI;

namespace BigBangBrain
{
	// The original's shared score book and "Brain Usage" meter (HighscoreManager / BrainManager): every finished game adds its score
	// to a list of the last 20 (with dates) and a bonus to the brain usage percentage; both are kept in PlayerPrefs.
	public static class BrainStats
	{
		const int Saved = 20;
		public static float Usage { get { return PlayerPrefs.GetFloat("BrainUsage", 1f); } }

		public static string Line(float bonus) { return "Brain Usage: " + (bonus > 0f ? "+" : "-") + bonus.ToString("N1") + "%"; }

		public static float Record(string game, int score, float bonus)
		{
			string date = DateTime.Now.ToShortDateString();
			if (score > PlayerPrefs.GetInt(game + "BestScore", -1)) { PlayerPrefs.SetInt(game + "BestScore", score); PlayerPrefs.SetString(game + "BestDate", date); }
			int n = Count(game);
			if (n >= Saved)
			{
				for (int i = 0; i < Saved - 1; i++) { PlayerPrefs.SetInt(game + "Score" + i, PlayerPrefs.GetInt(game + "Score" + (i + 1))); PlayerPrefs.SetString(game + "Date" + i, PlayerPrefs.GetString(game + "Date" + (i + 1))); }
				n = Saved - 1;
			}
			PlayerPrefs.SetInt(game + "Score" + n, score); PlayerPrefs.SetString(game + "Date" + n, date);
			PlayerPrefs.SetFloat("BrainUsage", Usage + bonus);
			PlayerPrefs.Save();
			BrainOverlay.Refresh(Line(bonus));
			return bonus;
		}

		public static int Count(string game) { int n = 0; while (PlayerPrefs.GetInt(game + "Score" + n, -1) != -1) n++; return n; }
	}

	// Small overlay on every game: the brain usage line at the bottom left and a Scores button (or the H key) that lists the last scores.
	public class BrainOverlay : MonoBehaviour
	{
		static BrainOverlay inst;
		string game; Text usage, list; GameObject panel; float noteUntil;

		public static void Attach(string gameName)
		{
			if (inst != null) Destroy(inst.gameObject);
			var go = new GameObject("BrainOverlay");
			inst = go.AddComponent<BrainOverlay>(); inst.game = gameName; inst.Build();
		}

		public static void Refresh(string note = "") { if (inst != null) { inst.Fill(); inst.usage.text += "   (" + note.Replace("Brain Usage: ", "") + ")"; inst.noteUntil = Time.unscaledTime + 10f; } }

		Text Label(Transform p, int size, float x, float y, float w, float h, TextAnchor a)
		{
			var go = new GameObject("t", typeof(RectTransform), typeof(Text)); var rt = (RectTransform)go.transform; rt.SetParent(p, false);
			rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
			var t = go.GetComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = size; t.alignment = a; t.color = Color.white; t.raycastTarget = false;
			return t;
		}

		void Build()
		{
			var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 40;
			var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 800); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
			gameObject.AddComponent<GraphicRaycaster>();
			var root = (RectTransform)transform;
			usage = Label(root, 18, 10, 772, 400, 24, TextAnchor.MiddleLeft); usage.color = new Color(1f, 0.9f, 0.5f);
			var bt = new GameObject("Scores", typeof(RectTransform), typeof(Image), typeof(Button)); var br = (RectTransform)bt.transform; br.SetParent(root, false);
			br.anchorMin = br.anchorMax = br.pivot = new Vector2(0, 1); br.anchoredPosition = new Vector2(420, -772); br.sizeDelta = new Vector2(80, 24);
			bt.GetComponent<Image>().color = new Color(0, 0, 0, 0.5f); bt.GetComponent<Button>().onClick.AddListener(Toggle);
			var bl = Label(br, 16, 0, 0, 80, 24, TextAnchor.MiddleCenter); bl.text = "Scores";
			panel = new GameObject("Panel", typeof(RectTransform), typeof(Image)); var pr = (RectTransform)panel.transform; pr.SetParent(root, false);
			pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f); pr.sizeDelta = new Vector2(460, 620);
			panel.GetComponent<Image>().color = new Color(0, 0, 0.1f, 0.92f);
			list = Label(pr, 20, 20, 16, 420, 590, TextAnchor.UpperLeft);
			panel.SetActive(false);
			Fill();
		}

		void Fill()
		{
			usage.text = "Brain Usage: " + (int)BrainStats.Usage + "%";
			int n = BrainStats.Count(game);
			var s = new System.Text.StringBuilder(game + " scores\n");
			s.Append("Best: " + PlayerPrefs.GetInt(game + "BestScore", 0).ToString("N0") + "  (" + PlayerPrefs.GetString(game + "BestDate", "Never Played!") + ")\n\n");
			for (int i = n - 1; i >= 0; i--) s.Append(PlayerPrefs.GetString(game + "Date" + i) + "    " + PlayerPrefs.GetInt(game + "Score" + i).ToString("N0") + "\n");
			list.text = s.ToString();
		}

		void Toggle() { Fill(); panel.SetActive(!panel.activeSelf); }
		void Update() { if (noteUntil > 0f && Time.unscaledTime > noteUntil) { noteUntil = 0f; Fill(); }
			 if (panel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) panel.SetActive(false); }
	}
}
