using System;
using System.Collections.Generic;

namespace BigBangBrain
{
	// The rules of Big Bang NovaSweeper (a minesweeper), ported from the original NovaSweeperBoard.
	// No engine types, so it can be tested outside Unity.
	public class NovaSweeperLogic
	{
		public enum Difficulty { Satellite = 0, Moon = 1, Lunatic = 2 }
		public enum Outcome { Playing, Won, Lost }

		public class Tile
		{
			public bool hasNova, revealed, flagged, unsured;
			public int adjacentNovas;
		}

		public readonly Difficulty difficulty;
		public readonly int size, totalNovas;
		public Tile[,] tiles;
		public bool created;
		public Outcome outcome = Outcome.Playing;
		public int clicks;
		readonly Random rng;

		public static int SizeOf(Difficulty d) { return d == Difficulty.Satellite ? 9 : d == Difficulty.Moon ? 14 : 20; }
		public static int NovasOf(Difficulty d) { return d == Difficulty.Satellite ? 10 : d == Difficulty.Moon ? 30 : 85; }

		public NovaSweeperLogic(Difficulty d, int seed = 0)
		{
			difficulty = d; size = SizeOf(d); totalNovas = NovasOf(d);
			rng = seed == 0 ? new Random() : new Random(seed);
			tiles = new Tile[size, size];
			for (int r = 0; r < size; r++) for (int c = 0; c < size; c++) tiles[r, c] = new Tile();
		}

		public bool Within(int r, int c) { return r >= 0 && c >= 0 && r < size && c < size; }

		// The board is laid out on the first reveal, keeping that tile and its neighbours free of novas.
		void Create(int sr, int sc)
		{
			int placed = 0;
			while (placed < totalNovas)
			{
				int r = rng.Next(size), c = rng.Next(size);
				if (Math.Abs(r - sr) <= 1 && Math.Abs(c - sc) <= 1) continue;
				if (tiles[r, c].hasNova) continue;
				tiles[r, c].hasNova = true; placed++;
			}
			for (int r = 0; r < size; r++)
				for (int c = 0; c < size; c++)
					tiles[r, c].adjacentNovas = tiles[r, c].hasNova ? -1 : Adjacent(r, c);
			created = true;
		}

		int Adjacent(int r, int c)
		{
			int n = 0;
			for (int dr = -1; dr <= 1; dr++)
				for (int dc = -1; dc <= 1; dc++)
					if ((dr != 0 || dc != 0) && Within(r + dr, c + dc) && tiles[r + dr, c + dc].hasNova) n++;
			return n;
		}

		public int FlagsLeft
		{
			get { int f = 0; foreach (var t in tiles) if (t.flagged) f++; return totalNovas - f; }
		}
		int UnsureCount { get { int u = 0; foreach (var t in tiles) if (t.unsured) u++; return u; } }

		public bool Reveal(int r, int c)
		{
			if (outcome != Outcome.Playing || !Within(r, c)) return false;
			var t = tiles[r, c];
			if (created && (t.revealed || t.flagged)) return false;
			clicks++;
			if (!created) Create(r, c);
			t.unsured = false; t.revealed = true;
			if (!t.hasNova && t.adjacentNovas == 0) Flood(r, c);
			CheckEnd();
			return true;
		}

		void Flood(int r0, int c0)
		{
			var q = new Queue<int>();
			q.Enqueue(r0 * size + c0);
			while (q.Count > 0)
			{
				int v = q.Dequeue(); int r = v / size, c = v % size;
				for (int dr = -1; dr <= 1; dr++)
					for (int dc = -1; dc <= 1; dc++)
					{
						int nr = r + dr, nc = c + dc;
						if (!Within(nr, nc)) continue;
						var n = tiles[nr, nc];
						if (n.revealed || n.hasNova) continue;
						n.revealed = true; n.flagged = false; n.unsured = false;   // the cascade clears marks, as the original does
						if (n.adjacentNovas == 0) q.Enqueue(nr * size + nc);
					}
			}
		}

		public void Flag(int r, int c) { Mark(r, c, true, false); }
		public void Unsure(int r, int c) { Mark(r, c, false, true); }
		// right click: none -> flag -> unsure -> none
		public void Cycle(int r, int c)
		{
			if (!Within(r, c) || !created) return;
			var t = tiles[r, c];
			if (t.revealed) return;
			if (t.flagged) Mark(r, c, false, true); else if (t.unsured) Mark(r, c, false, false); else Mark(r, c, true, false);
		}

		void Mark(int r, int c, bool flag, bool unsure)
		{
			if (outcome != Outcome.Playing || !Within(r, c) || !created) return;
			var t = tiles[r, c];
			if (t.revealed) return;
			clicks++;
			// pressing the same mark again clears it
			if (flag && t.flagged) { t.flagged = false; }
			else if (unsure && t.unsured) { t.unsured = false; }
			else { t.flagged = flag; t.unsured = unsure; }
			CheckEnd();
		}

		void CheckEnd()
		{
			foreach (var t in tiles) if (t.revealed && t.hasNova) { outcome = Outcome.Lost; foreach (var u in tiles) if (u.hasNova) u.revealed = true; return; }
			bool allFlagged = FlagsLeft == 0 && UnsureCount == 0, allClear = true;
			foreach (var t in tiles)
			{
				if (t.hasNova && !t.flagged) allFlagged = false;
				if (!t.hasNova && !t.revealed) allClear = false;
			}
			if (allFlagged || allClear) outcome = Outcome.Won;
		}

		// the original formula
		public int Score(float seconds)
		{
			float s;
			switch (difficulty)
			{
				case Difficulty.Satellite: s = Clamp(50000f - 600f * seconds, 100f, 50000f); break;
				case Difficulty.Moon: s = Clamp(130000f - 400f * seconds, 100f, 130000f); break;
				default: s = Clamp(250000f - 350f * seconds, 100f, 250000f); break;
			}
			return (int)(s * 2f);
		}
		static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }

		// fraction of the board cleared or correctly flagged (shown after a loss)
		public float PercentageCleared()
		{
			int n = 0;
			foreach (var t in tiles) if (t.revealed && !t.hasNova || t.flagged && t.hasNova) n++;
			return (float)n / (size * size);
		}
	}
}
