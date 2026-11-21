using System;
using System.Collections.Generic;
using BigBangRemembrance = BigBangBrain.RemembranceLogic;
class P
{
	static int fails;
	static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) fails++; }
	static int Main()
	{
		foreach (BigBangRemembrance.Difficulty d in Enum.GetValues(typeof(BigBangRemembrance.Difficulty)))
		{
			var g = new BigBangRemembrance(d, 7);
			var count = new Dictionary<int, int>();
			foreach (var f in g.deck) { count.TryGetValue(f, out int n); count[f] = n + 1; }
			bool pairsOnly = true; foreach (var kv in count) if (kv.Value != 2) pairsOnly = false;
			Check(g.deck.Length == g.rowSize * g.rowSize && pairsOnly && count.Count == g.pairs, d + ": " + g.deck.Length + " cards, " + g.pairs + " distinct pairs");
			// a wrong guess, then solve
			int a = 0, b = -1;
			for (int i = 1; i < g.deck.Length; i++) if (g.deck[i] != g.deck[0]) { b = i; break; }
			Check(g.Flip(a) == BigBangRemembrance.Result.Turned, d + ": first flip turns a card");
			Check(g.Flip(b) == BigBangRemembrance.Result.Mismatch && g.mismatches == 1, d + ": mismatch counted");
			Check(!g.CanFlip(2), d + ": flipping is locked while a mismatch shows");
			g.HideMismatch();
			Check(!g.faceUp[a] && !g.faceUp[b] && g.CanFlip(a), d + ": mismatch turns back");
			for (int i = 0; i < g.deck.Length; i++)
				if (!g.gone[i]) for (int j = i + 1; j < g.deck.Length; j++) if (!g.gone[j] && g.deck[j] == g.deck[i]) { g.Flip(i); g.Flip(j); break; }
			Check(g.Won && g.mismatches == 1, d + ": all pairs matched wins");
			Check(g.Flip(0) == BigBangRemembrance.Result.None, d + ": matched cards cannot be flipped");
			Console.WriteLine(d + " score at 30s: " + g.Score(30f) + ", floor " + g.Score(1e6f));
		}
		Console.WriteLine(fails == 0 ? "ALL OK" : fails + " FAILED");
		return fails;
	}
}
