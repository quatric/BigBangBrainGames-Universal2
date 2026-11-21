using System;
using BigBangBrain;
class P
{
	static int fails;
	static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) fails++; }
	static int Main()
	{
		var d = new FallacyLogic(Environment.GetEnvironmentVariable("FALLACY_ROOT"));
		Check(d.Fallacies.Length >= 9, d.Fallacies.Length + " fallacies loaded");
		Check(d.Quizzes.Length == 20, d.Quizzes.Length + " quizzes loaded");
		Check(d.Sillies.Length > 0, d.Sillies.Length + " silly questions loaded");
		Check(d.IntroText.Length > 50, "intro text loaded");
		bool allKnown = true; int qs = 0;
		foreach (var q in d.Quizzes) foreach (var x in q.Questions) { qs++; if (d.Find(x.Answer) == null) { allKnown = false; Console.WriteLine("  unknown answer: " + x.Answer + " in " + q.Title); } }
		Check(allKnown, "all " + qs + " quiz answers are known fallacies");
		bool choicesOk = true;
		for (int s = 1; s <= 200; s++)
		{
			var run = new FallacyRun(d, s % d.Quizzes.Length, s);
			run.Ask();
			var set = new System.Collections.Generic.HashSet<string>(run.Choices);
			int right = 0; foreach (var c in run.Choices) if (c == run.Question.Answer) right++;
			if (run.Choices.Length != 4 || set.Count != 4 || right != 1) choicesOk = false;
		}
		Check(choicesOk, "every question offers 4 distinct choices with exactly one right answer");
		// a perfect run scores 10000 per real question and the silly one is worth nothing
		var r = new FallacyRun(d, 0, 9);
		int silly = 0;
		while (!r.Done)
		{
			r.Ask();
			if (r.IsSilly) silly++;
			int idx = Array.IndexOf(r.Choices, r.Question.Answer);
			r.Answer(idx);
		}
		Check(silly == 1 && r.correct == r.RealQuestions && r.score == 10000 * r.RealQuestions && r.Verdict() == "Good", "perfect run: " + r.correct + "/" + r.RealQuestions + ", score " + r.score + ", verdict " + r.Verdict());
		var w = new FallacyRun(d, 1, 3);
		while (!w.Done) { w.Ask(); int right = Array.IndexOf(w.Choices, w.Question.Answer); w.Answer((right + 1) % 4); }
		Check(w.correct == 0 && w.score == 0 && w.Verdict() == "Bad", "all wrong: score 0, verdict " + w.Verdict());
		Console.WriteLine(fails == 0 ? "ALL OK" : fails + " FAILED");
		return fails;
	}
}
