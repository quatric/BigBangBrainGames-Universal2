using System;
using BigBangBrain;
class P
{
	static int fails;
	static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) fails++; }
	static int Count(NovaSweeperLogic b, Func<NovaSweeperLogic.Tile, bool> f) { int n = 0; foreach (var t in b.tiles) if (f(t)) n++; return n; }
	static int Main()
	{
		foreach (NovaSweeperLogic.Difficulty d in Enum.GetValues(typeof(NovaSweeperLogic.Difficulty)))
		{
			for (int seed = 1; seed <= 200; seed++)
			{
				var b = new NovaSweeperLogic(d, seed);
				int r = seed % b.size, c = (seed * 7) % b.size;
				b.Reveal(r, c);
				if (Count(b, t => t.hasNova) != b.totalNovas) { Check(false, d + " seed " + seed + ": nova count"); break; }
				bool safe = true;
				for (int dr = -1; dr <= 1; dr++) for (int dc = -1; dc <= 1; dc++) if (b.Within(r + dr, c + dc) && b.tiles[r + dr, c + dc].hasNova) safe = false;
				if (!safe || b.outcome == NovaSweeperLogic.Outcome.Lost) { Check(false, d + " seed " + seed + ": first click not safe"); break; }
				if (seed == 200) Check(true, d + ": 200 boards, " + b.totalNovas + " novas, first click always safe");
			}
			// clear every safe tile -> win
			var w = new NovaSweeperLogic(d, 42);
			w.Reveal(0, 0);
			for (int r = 0; r < w.size; r++) for (int c = 0; c < w.size; c++) if (!w.tiles[r, c].hasNova) w.Reveal(r, c);
			Check(w.outcome == NovaSweeperLogic.Outcome.Won, d + ": clearing all safe tiles wins");
			Check(w.Score(10f) > 0, d + ": score " + w.Score(10f) + " at 10 s");
			// flag every nova -> win
			var f = new NovaSweeperLogic(d, 43);
			f.Reveal(f.size / 2, f.size / 2);
			for (int r = 0; r < f.size; r++) for (int c = 0; c < f.size; c++) if (f.tiles[r, c].hasNova) f.Flag(r, c);
			Check(f.outcome == NovaSweeperLogic.Outcome.Won, d + ": flagging every nova wins");
			// step on a nova -> lose
			var l = new NovaSweeperLogic(d, 44);
			l.Reveal(0, 0);
			for (int r = 0; r < l.size && l.outcome == NovaSweeperLogic.Outcome.Playing; r++) for (int c = 0; c < l.size && l.outcome == NovaSweeperLogic.Outcome.Playing; c++) if (l.tiles[r, c].hasNova) l.Reveal(r, c);
			Check(l.outcome == NovaSweeperLogic.Outcome.Lost, d + ": revealing a nova loses");
			Check(l.PercentageCleared() >= 0 && l.PercentageCleared() <= 1, d + ": percentage cleared " + l.PercentageCleared().ToString("F2"));
		}
		var m = new NovaSweeperLogic(NovaSweeperLogic.Difficulty.Satellite, 5);
		m.Reveal(4, 4);
		int fr = -1, fc = -1;
		for (int r = 0; r < 9 && fr < 0; r++) for (int c = 0; c < 9; c++) if (!m.tiles[r, c].revealed) { fr = r; fc = c; break; }
		Check(m.FlagsLeft == 10, "10 flags to place");
		m.Cycle(fr, fc); Check(m.tiles[fr, fc].flagged && m.FlagsLeft == 9, "cycle 1: flag");
		m.Cycle(fr, fc); Check(m.tiles[fr, fc].unsured && !m.tiles[fr, fc].flagged && m.FlagsLeft == 10, "cycle 2: question mark");
		m.Cycle(fr, fc); Check(!m.tiles[fr, fc].unsured && !m.tiles[fr, fc].flagged, "cycle 3: cleared");
		m.Flag(fr, fc); m.Reveal(fr, fc); Check(!m.tiles[fr, fc].revealed, "a flagged tile cannot be revealed");
		Check(m.Score(1e6f) == 200, "score floors at 100*2");
		Console.WriteLine(fails == 0 ? "ALL OK" : fails + " FAILED");
		return fails;
	}
}
