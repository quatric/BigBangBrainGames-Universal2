using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BigBangBrain
{
	// The rules of Big Bang Reaction (a chain-reaction puzzle on an 8x8 board), rebuilt from the original
	// ReactionBall / Mirror / DiagonalMirror / Arrow / Wormhole / ExploderParticle / AntiParticle scripts.
	// Drops fly one cell per tick. The levels are the original 8x8 text files, two characters per cell.
	public class ReactionLogic
	{
		public const int N = 8;
		public enum Kind { Empty, Ball, Antiparticle, ArrowUp, ArrowDown, ArrowLeft, ArrowRight, Mirror, DiagRight, DiagLeft, Exploder, Wormhole }
		public static int MaxBall = 4;          // balls come in sizes 1..4; a hit on a size-4 ball bursts it
		public static bool WallsDestroy = true; // a drop leaving the board is gone

		public struct Cell { public Kind kind; public int size; public int wormhole; public int growth; }
		public struct Drop { public int r, c, dr, dc, bounces, pr, pc; }   // pr, pc: where it was a tick ago (for drawing)

		public readonly Cell[,] cells = new Cell[N, N];
		public readonly List<Drop> drops = new List<Drop>();
		public int balls;
		public int par;
		public string intro = "None";

		public static ReactionLogic Parse(string text)
		{
			var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
			var g = new ReactionLogic();
			int row = -1;
			for (int i = 0; i < lines.Length; i++)
			{
				string l = lines[i];
				if (i == 0) { var p = l.Split(':'); g.intro = p.Length > 1 ? p[1].Trim() : "None"; continue; }
				if (i == 1) { g.par = int.Parse(l.Substring(l.IndexOf(':') + 1).Trim()); continue; }
				if (i < 2 || row >= N - 1) continue;
				row++;
				l = l.PadRight(2 * N);
				for (int c = 0; c < N; c++) g.cells[row, c] = ParseCell(l.Substring(c * 2, 2));
			}
			if (row < N - 1) throw new FormatException("level has " + (row + 1) + " rows");
			foreach (var cell in g.cells) if (cell.kind == Kind.Ball) g.balls++;
			return g;
		}

		static Cell ParseCell(string t)
		{
			var c = new Cell();
			switch (t)
			{
				case "- ": case "  ": c.kind = Kind.Empty; break;
				case "b ": c.kind = Kind.Antiparticle; break;
				case "d ": c.kind = Kind.ArrowDown; break;
				case "u ": c.kind = Kind.ArrowUp; break;
				case "l ": c.kind = Kind.ArrowLeft; break;
				case "r ": c.kind = Kind.ArrowRight; break;
				case "m ": c.kind = Kind.Mirror; break;
				case "mR": c.kind = Kind.DiagRight; break;
				case "mL": c.kind = Kind.DiagLeft; break;
				case "e ": c.kind = Kind.Exploder; break;
				default:
					if (t[0] == 'w' && char.IsDigit(t[1])) { c.kind = Kind.Wormhole; c.wormhole = t[1] - '0'; }
					else if (char.IsDigit(t[0]) && t[1] == ' ') { c.kind = Kind.Ball; c.size = t[0] - '0'; }
					else throw new FormatException("unknown cell '" + t + "'");
					break;
			}
			return c;
		}

		public ReactionLogic Clone()
		{
			var g = new ReactionLogic { balls = balls, par = par, intro = intro };
			Array.Copy(cells, g.cells, cells.Length);
			g.drops.AddRange(drops);
			return g;
		}

		public bool Cleared { get { return balls <= 0; } }
		public bool Quiet { get { if (drops.Count > 0) return false; foreach (var c in cells) if (c.kind == Kind.Ball && c.growth > 0) return false; return true; } }

		// the player clicks a ball: it takes one hit
		public bool Click(int r, int c)
		{
			if (r < 0 || c < 0 || r >= N || c >= N || cells[r, c].kind != Kind.Ball) return false;
			cells[r, c].growth++;
			return true;
		}

		// One tick: balls with hits grow or burst, then every drop moves a cell and meets whatever is there.
		public void Step()
		{
			for (int r = 0; r < N; r++)
				for (int c = 0; c < N; c++)
				{
					var cell = cells[r, c];
					if (cell.kind != Kind.Ball || cell.growth <= 0) continue;
					int size = cell.size + cell.growth;
					cell.growth = 0;
					if (size <= MaxBall) { cell.size = size; cells[r, c] = cell; }
					else
					{
						cells[r, c] = new Cell();     // the ball is gone, four drops fly out
						balls--;
						drops.Add(new Drop { r = r, c = c, dr = 0, dc = 1, bounces = 10, pr = r, pc = c });
						drops.Add(new Drop { r = r, c = c, dr = 0, dc = -1, bounces = 10, pr = r, pc = c });
						drops.Add(new Drop { r = r, c = c, dr = 1, dc = 0, bounces = 10, pr = r, pc = c });
						drops.Add(new Drop { r = r, c = c, dr = -1, dc = 0, bounces = 10, pr = r, pc = c });
					}
				}
			var moving = drops.ToArray();
			drops.Clear();
			foreach (var d0 in moving)
			{
				var d = d0;
				d.pr = d.r; d.pc = d.c;
				d.r += d.dr; d.c += d.dc;
				if (d.r < 0 || d.c < 0 || d.r >= N || d.c >= N)
				{
					if (WallsDestroy) continue;
					d.r -= d.dr; d.c -= d.dc; d.dr = -d.dr; d.dc = -d.dc;
					if (--d.bounces < 0) continue;
					drops.Add(d); continue;
				}
				var cell = cells[d.r, d.c];
				switch (cell.kind)
				{
					case Kind.Empty: drops.Add(d); break;
					case Kind.Ball: cells[d.r, d.c].growth++; break;                // absorbed, the ball takes a hit
					case Kind.Antiparticle: break;                                   // destroyed
					case Kind.ArrowUp: Bounce(ref d, -1, 0); Keep(d); break;
					case Kind.ArrowDown: Bounce(ref d, 1, 0); Keep(d); break;
					case Kind.ArrowLeft: Bounce(ref d, 0, -1); Keep(d); break;
					case Kind.ArrowRight: Bounce(ref d, 0, 1); Keep(d); break;
					case Kind.Mirror: Bounce(ref d, -d.dr, -d.dc); Keep(d); break;
					case Kind.DiagRight:   // '/': up <-> right, down <-> left
						Bounce(ref d, -d.dc, -d.dr); Keep(d); break;
					case Kind.DiagLeft:    // '\': up <-> left, down <-> right
						Bounce(ref d, d.dc, d.dr); Keep(d); break;
					case Kind.Exploder:
						// the drop is destroyed and three new ones leave, none back the way it came
						for (int k = 0; k < 4; k++)
						{
							int dr = k == 0 ? 1 : k == 1 ? -1 : 0, dc = k == 2 ? 1 : k == 3 ? -1 : 0;
							if (dr == -d.dr && dc == -d.dc) continue;
							if (d.bounces - 1 < 0) continue;
							drops.Add(new Drop { r = d.r, c = d.c, dr = dr, dc = dc, bounces = d.bounces - 1, pr = d.r, pc = d.c });
						}
						break;
					case Kind.Wormhole:
						{
							int er = -1, ec = -1;
							for (int r = 0; r < N; r++) for (int c = 0; c < N; c++) if ((r != d.r || c != d.c) && cells[r, c].kind == Kind.Wormhole && cells[r, c].wormhole == cell.wormhole) { er = r; ec = c; }
							if (er < 0) { drops.Add(d); break; }                     // unpaired: passes through
							d.r = er; d.c = ec; d.pr = er; d.pc = ec; d.bounces--;
							drops.Add(d);
							break;
						}
				}
			}
		}

		void Bounce(ref Drop d, int dr, int dc) { d.dr = dr; d.dc = dc; d.bounces--; }
		void Keep(Drop d) { if (d.bounces >= 0) drops.Add(d); }

		public void Settle(int maxTicks = 400)
		{
			for (int i = 0; i < maxTicks && !Quiet; i++) Step();
		}

		public string StateKey()
		{
			var sb = new StringBuilder(N * N);
			foreach (var c in cells) sb.Append(c.kind == Kind.Ball ? (char)('0' + c.size) : '.');
			return sb.ToString();
		}

		// the shortest click sequence ((row * N + col) per click) that clears the level, or null
		public List<int> SolvePath(int limit)
		{
			var seen = new HashSet<string> { StateKey() };
			var frontier = new List<KeyValuePair<ReactionLogic, List<int>>> { new KeyValuePair<ReactionLogic, List<int>>(Clone(), new List<int>()) };
			for (int depth = 1; depth <= limit; depth++)
			{
				var next = new List<KeyValuePair<ReactionLogic, List<int>>>();
				foreach (var kv in frontier)
					for (int r = 0; r < N; r++)
						for (int c = 0; c < N; c++)
						{
							if (kv.Key.cells[r, c].kind != Kind.Ball) continue;
							var h = kv.Key.Clone();
							h.Click(r, c); h.Settle();
							var path = new List<int>(kv.Value) { r * N + c };
							if (h.Cleared) return path;
							if (seen.Add(h.StateKey())) next.Add(new KeyValuePair<ReactionLogic, List<int>>(h, path));
						}
				frontier = next;
				if (frontier.Count > 200000) return null;
			}
			return null;
		}

		// shortest number of clicks that clears the level, or -1 when none is found within the limit
		public int Solve(int limit)
		{
			var seen = new HashSet<string> { StateKey() };
			var frontier = new List<ReactionLogic> { Clone() };
			for (int depth = 1; depth <= limit; depth++)
			{
				var next = new List<ReactionLogic>();
				foreach (var g in frontier)
					for (int r = 0; r < N; r++)
						for (int c = 0; c < N; c++)
						{
							if (g.cells[r, c].kind != Kind.Ball) continue;
							var h = g.Clone();
							h.Click(r, c); h.Settle();
							if (h.Cleared) return depth;
							if (seen.Add(h.StateKey())) next.Add(h);
						}
				frontier = next;
				if (frontier.Count > 200000) return -2;
			}
			return -1;
		}
	}

	// A course folder: info.reactionInfo plus numbered .reaction files.
	public class ReactionCourse
	{
		public string name = "", description = "";
		public float difficulty;
		public List<string> levelFiles = new List<string>();
		public int Par;
		public static ReactionCourse Load(string dir)
		{
			var c = new ReactionCourse();
			int line = 0;
			foreach (var l in File.ReadAllLines(Path.Combine(dir, "info.reactionInfo")))
			{
				line++;
				if (line == 1) c.name = l.Substring(l.IndexOf(':') + 1).Trim();
				else if (line == 2) c.difficulty = float.Parse(l.Substring(l.IndexOf(':') + 1).Trim(), System.Globalization.CultureInfo.InvariantCulture);
				else if (l.TrimStart().StartsWith("description:")) c.description += l.Substring(l.IndexOf(':') + 1).Trim() + "\n";
			}
			for (int n = 1; File.Exists(Path.Combine(dir, n + ".reaction")); n++)
			{
				string f = Path.Combine(dir, n + ".reaction");
				c.levelFiles.Add(f);
				c.Par += ReactionLogic.Parse(File.ReadAllText(f)).par;
			}
			return c;
		}
		public ReactionLogic Level(int i) { return ReactionLogic.Parse(File.ReadAllText(levelFiles[i])); }
	}
}
