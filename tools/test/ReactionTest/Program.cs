using System;
using System.IO;
using BigBangBrain;
class P
{
	static int fails;
	static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) fails++; }
	static int Main()
	{
		string root = Environment.GetEnvironmentVariable("REACTION_ROOT");
		int levels = 0, courses = 0; bool wormholesPaired = true, balls = true;
		for (int i = 0; Directory.Exists(Path.Combine(root, i.ToString())); i++)
		{
			var c = ReactionCourse.Load(Path.Combine(root, i.ToString()));
			courses++;
			for (int l = 0; l < c.levelFiles.Count; l++)
			{
				var g = c.Level(l); levels++;
				var count = new int[10];
				foreach (var cell in g.cells) if (cell.kind == ReactionLogic.Kind.Wormhole) count[cell.wormhole]++;
				foreach (var k in count) if (k == 1) wormholesPaired = false;   // course 12 level 6 has three w0 cells in the original data
				if (g.balls == 0) balls = false;
			}
		}
		Check(courses == 16 && levels == 144, courses + " courses, " + levels + " levels parsed");
		Check(wormholesPaired, "every wormhole has a partner");
		Check(balls, "every level has at least one ball");
		// a lone size-4 ball bursts on the first click and its drops leave the board
		var one = ReactionLogic.Parse("intro animation: None\npar: 1\n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - 4 - - - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - ");
		one.Click(3, 3); one.Settle();
		Check(one.Cleared && one.Quiet, "a size-4 ball bursts with one click");
		// a size-1 ball needs four
		var small = ReactionLogic.Parse("intro animation: None\npar: 4\n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - 1 - - - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - ");
		int n = 0; while (!small.Cleared) { small.Click(3, 3); small.Settle(); n++; }
		Check(n == 4, "a size-1 ball needs 4 clicks (took " + n + ")");
		// a drop from a burst hits the neighbour and grows it
		var pair = ReactionLogic.Parse("intro animation: None\npar: 2\n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - 4 - 3 - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - ");
		pair.Click(3, 3); pair.Settle();
		Check(pair.cells[3, 5].kind == ReactionLogic.Kind.Ball && pair.cells[3, 5].size == 4 && pair.balls == 1, "a drop grows the ball it hits (3 -> 4)");
		// an antiparticle swallows the drop, a mirror sends it back
		var anti = ReactionLogic.Parse("intro animation: None\npar: 2\n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - 4 b 3 - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - ");
		anti.Click(3, 3); anti.Settle();
		Check(anti.cells[3, 5].size == 3, "an antiparticle blocks the drop");
		var mir = ReactionLogic.Parse("intro animation: None\npar: 2\n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n3 - - 4 m 2 - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - ");
		mir.Click(3, 3); mir.Settle();
		Check(mir.cells[3, 5].size == 2 && mir.cells[3, 0].kind == ReactionLogic.Kind.Empty, "a mirror turns the drop around: the ball behind it is untouched, the ball on the other side bursts");
		// wormhole: the drop re-emerges at the other end
		var wh = ReactionLogic.Parse("intro animation: None\npar: 2\n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- - - 4 w0- - - \n- - - - - - - - \n- - - - - - - - \n- - - - - - - - \n- w0- - - - - 3 ");
		wh.Click(3, 3); wh.Settle();
		Check(wh.cells[7, 7].size == 4, "a wormhole carries the drop to its partner and on");
		// the optimum never exceeds par on the tutorial course
		var tut = ReactionCourse.Load(Path.Combine(root, "0"));
		bool underPar = true;
		for (int i = 0; i < tut.levelFiles.Count; i++) { var l = tut.Level(i); var path = l.SolvePath(l.par); if (path == null || path.Count > l.par) underPar = false; }
		Check(underPar, "every tutorial level is clearable within par");
		Console.WriteLine(fails == 0 ? "ALL OK" : fails + " FAILED");
		return fails;
	}
}
