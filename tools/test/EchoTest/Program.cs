using System;
using BigBangBrain;
class P
{
	static int fails;
	static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) fails++; }
	static int Main()
	{
		for (int t = 0; t < EchoLogic.GameDescription.Presets.Length; t++)
		{
			foreach (float level in new[] { 11f, 30f, 80f })
			{
				var g = new EchoLogic(EchoLogic.GameDescription.Presets[t], level, 100 + t);
				int mix = 0, rev = 0;
				foreach (var r in g.rounds) { if (r == EchoLogic.RoundType.MixEm) mix++; if (r == EchoLogic.RoundType.Reversal) rev++; }
				bool firstNormal = g.rounds[0] == EchoLogic.RoundType.Normal && g.rounds[g.totalRounds - 1] == EchoLogic.RoundType.Normal;
				Check(g.rounds.Count == g.totalRounds && mix == g.mixEms && rev == g.reversals && firstNormal, "type " + t + " level " + level + ": " + g.totalRounds + " rounds, " + mix + " mix-em, " + rev + " reversal, delay " + g.sequenceDelay.ToString("F2"));
			}
		}
		var d = EchoLogic.GameDescription.Presets[3];
		var e = new EchoLogic(d, 30f, 5);
		int start = e.sequence.Count; int prev = start; bool grows = true, reversed = true;
		while (e.currentRound < e.totalRounds - 1)
		{
			var before = new System.Collections.Generic.List<int>(e.sequence);
			e.NextRound();
			if (e.CurrentRound == EchoLogic.RoundType.Normal) grows &= e.sequence.Count == before.Count + e.rateOfAddition;
			if (e.CurrentRound == EchoLogic.RoundType.Reversal) { before.Reverse(); reversed &= before.Count == e.sequence.Count; for (int i = 0; i < before.Count; i++) reversed &= before[i] == e.sequence[i]; }
			if (e.CurrentRound == EchoLogic.RoundType.MixEm) grows &= e.sequence.Count == before.Count;
		}
		Check(grows, "normal rounds add notes, mix-em keeps the sequence");
		Check(reversed, "a reversal round reverses the sequence");
		Check(!e.NextRound(), "NextRound is false after the last round");
		bool secondDiffers = true;
		for (int s = 1; s < 300; s++) { var x = new EchoLogic(EchoLogic.GameDescription.Presets[0], 40f, s); if (x.sequence.Count >= 2 && x.sequence[0] == x.sequence[1]) secondDiffers = false; }
		Check(secondDiffers, "the second note never repeats the first");
		Check(e.NoteCorrect(e.sequence[0], 0) && !e.NoteCorrect((e.sequence[0] + 1) % 4, 0) && !e.NoteCorrect(0, 999), "NoteCorrect");
		Check(EchoLogic.NoteScore(EchoLogic.RoundType.Reversal, 10f) == 3000 && EchoLogic.NoteScore(EchoLogic.RoundType.Normal, 10f) == 1000, "note scores 100 x weight x skill");
		var sk = new EchoSkill();
		sk.Won(); sk.Won(); sk.Won();
		Check(sk.skill == 10f + 1 + 10 + 15, "skill after three wins: " + sk.skill);
		sk.Lost(); sk.Lost(); sk.Lost();
		Check(sk.skill == 36f - 0 - 1 - 2 && sk.winningStreak == 0, "skill after three losses: " + sk.skill);
		for (int i = 0; i < 40; i++) sk.Lost();
		Check(sk.skill == 1f, "skill never drops below 1");
		Console.WriteLine(fails == 0 ? "ALL OK" : fails + " FAILED");
		return fails;
	}
}
