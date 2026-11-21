using System;
using BigBangBrain;
class P
{
	static int fails;
	static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) fails++; }
	static void Main()
	{
		foreach (var d in new[] { SudokuBoard.Difficulty.Simple, SudokuBoard.Difficulty.Easy, SudokuBoard.Difficulty.Intermediate, SudokuBoard.Difficulty.Expert })
		{
			var b = new SudokuBoard(d);
			int givens = 0;
			for (int r = 0; r < 9; r++) for (int c = 0; c < 9; c++) if (b.GetCell(r, c) != 0) givens++;
			Check(givens >= 17 && givens < 81, d + ": loads puzzle #" + b.puzzleNumber + " with " + givens + " givens");
			Check(!b.Completed(), d + ": not completed at start");
			// fill every empty cell from the solution
			for (int r = 0; r < 9; r++) for (int c = 0; c < 9; c++) if (b.GetCell(r, c) == 0) b.DoCellMove(r, c, b.GetSolutionCell(r, c));
			Check(b.Completed(), d + ": completed after entering the solution");
			Check(b.CanUndo(), d + ": can undo");
			b.DoUndo();
			Check(!b.Completed(), d + ": undo reopens the puzzle");
			Check(b.CanRedo(), d + ": can redo");
			b.DoRedo();
			Check(b.Completed(), d + ": redo completes it again");
			b.DoUndoAll();
			Check(!b.Completed() && !b.CanUndo(), d + ": undo all returns to the start");
		}
		var h = new SudokuBoard(SudokuBoard.Difficulty.Easy);
		var p = h.GetNextHintLocation();
		Check(p.row >= 0 && p.row < 9 && p.col >= 0 && p.col < 9 && h.GetCell(p.row, p.col) == 0, "hint points at an empty cell (" + p.row + "," + p.col + ")");
		h.PerformHintAtLocation(p);
		Check(h.GetCell(p.row, p.col) == h.GetSolutionCell(p.row, p.col), "hint fills the right digit");
		h.DoMarkerMove(0, 0, 3);
		Check(h.GetMarkerString().Length > 0, "marker moves are recorded");
		h.Save();
		var l = new SudokuBoard(true);
		Check(l.GetCell(p.row, p.col) == h.GetCell(p.row, p.col), "save and load round-trips");
		var s = new SudokuBoard(SudokuBoard.Difficulty.Expert); s.Solve();
		Check(s.Completed(), "Solve() completes the board");
		Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
		Environment.Exit(fails == 0 ? 0 : 1);
	}
}
