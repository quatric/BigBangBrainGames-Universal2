using System;
using System.Collections.Generic;

namespace BigBangBrain
{
	// The rules of Big Bang Echo (a Simon-style memory game), ported from EchoGame and EchoManager.
	// The per-level formulas live in the original scene file, which is not decoded yet: the numbers in
	// GameDescription.Presets are a reconstruction. Everything else follows the original code.
	public class EchoLogic
	{
		public enum RoundType { Normal = 0, MixEm = 1, Reversal = 2 }

		// each formula is c0 + c1 * level, as the original's PolynomialEquation
		public class Linear
		{
			public float c0, c1;
			public Linear(float c0, float c1) { this.c0 = c0; this.c1 = c1; }
			public float Evaluate(float x) { return c0 + c1 * x; }
		}

		public class GameDescription
		{
			public Linear startingNotes, notesToAdd, rateOfAddition, mixEms, reversals, sequenceDelay;

			// 0 plain, 1 with a mix-em, 2 with a reversal, 3 both, 4 finale
			public static readonly GameDescription[] Presets =
			{
				new GameDescription { startingNotes = new Linear(1.5f, 0.05f), notesToAdd = new Linear(1f, 0.12f), rateOfAddition = new Linear(1f, 0f), mixEms = new Linear(0f, 0f), reversals = new Linear(0f, 0f), sequenceDelay = new Linear(0.85f, -0.012f) },
				new GameDescription { startingNotes = new Linear(1.5f, 0.05f), notesToAdd = new Linear(1f, 0.12f), rateOfAddition = new Linear(1f, 0f), mixEms = new Linear(1f, 0f), reversals = new Linear(0f, 0f), sequenceDelay = new Linear(0.85f, -0.012f) },
				new GameDescription { startingNotes = new Linear(1.5f, 0.05f), notesToAdd = new Linear(1f, 0.12f), rateOfAddition = new Linear(1f, 0f), mixEms = new Linear(0f, 0f), reversals = new Linear(1f, 0f), sequenceDelay = new Linear(0.85f, -0.012f) },
				new GameDescription { startingNotes = new Linear(2f, 0.05f), notesToAdd = new Linear(2f, 0.12f), rateOfAddition = new Linear(1f, 0f), mixEms = new Linear(1f, 0f), reversals = new Linear(1f, 0f), sequenceDelay = new Linear(0.8f, -0.012f) },
				new GameDescription { startingNotes = new Linear(3f, 0.06f), notesToAdd = new Linear(3f, 0.15f), rateOfAddition = new Linear(1f, 0f), mixEms = new Linear(1f, 0.02f), reversals = new Linear(1f, 0.02f), sequenceDelay = new Linear(0.75f, -0.012f) },
			};
		}

		// the original's round weights: base 100; normal x1, mix-em x2, reversal x3
		public static int NoteScore(RoundType t, float skill)
		{
			float w = t == RoundType.Normal ? 1f : t == RoundType.MixEm ? 2f : 3f;
			return (int)(100f * w * skill);
		}

		public int startingNotes, notesToAdd, rateOfAddition, mixEms, reversals;
		public float sequenceDelay;
		public readonly int totalRounds;
		public int currentRound;
		public readonly List<RoundType> rounds = new List<RoundType>();
		public readonly List<int> sequence = new List<int>();
		readonly Random rng;

		public RoundType CurrentRound { get { return rounds[currentRound]; } }

		public EchoLogic(GameDescription d, float level, int seed = 0)
		{
			rng = seed == 0 ? new Random() : new Random(seed);
			startingNotes = (int)d.startingNotes.Evaluate(Math.Max(level, 1f));
			notesToAdd = (int)d.notesToAdd.Evaluate(Math.Max(level, 0f));
			rateOfAddition = Math.Max(1, (int)d.rateOfAddition.Evaluate(Math.Max(level, 1f)));
			mixEms = (int)d.mixEms.Evaluate(Math.Max(level, 0f));
			reversals = (int)d.reversals.Evaluate(Math.Max(level, 0f));
			sequenceDelay = Math.Max(0.2f, d.sequenceDelay.Evaluate(Math.Max(level, 0.01f)));
			totalRounds = notesToAdd / rateOfAddition + 1 + (notesToAdd % rateOfAddition != 0 ? 1 : 0) + mixEms + reversals;
			// mix-ems and reversals are placed in distinct rounds after the first, as in the original
			var mix = new HashSet<int>(); var rev = new HashSet<int>();
			int tries = 0;
			if (mixEms + reversals >= totalRounds) { for (int i = 0; i < totalRounds; i++) rounds.Add(RoundType.Normal); }
			else
			{
				while (mix.Count < mixEms && tries++ < 100000) mix.Add(rng.Next(1, totalRounds - 1));
				while (rev.Count < reversals && tries++ < 100000) { int r = rng.Next(1, totalRounds - 1); if (!mix.Contains(r)) rev.Add(r); }
				for (int i = 0; i < totalRounds; i++) rounds.Add(mix.Contains(i) ? RoundType.MixEm : rev.Contains(i) ? RoundType.Reversal : RoundType.Normal);
			}
			for (int i = 0; i < startingNotes; i++) AddNote();
		}

		public void AddNote()
		{
			// the second note always differs from the first
			int n = rng.Next(4);
			if (sequence.Count == 1) while (n == sequence[0]) n = rng.Next(4);
			sequence.Add(n);
		}

		// false once every round is done
		public bool NextRound()
		{
			currentRound++;
			if (currentRound >= totalRounds) return false;
			switch (CurrentRound)
			{
				case RoundType.Normal: for (int i = 0; i < rateOfAddition; i++) AddNote(); break;
				case RoundType.Reversal: sequence.Reverse(); break;
			}
			return true;
		}

		public bool NoteCorrect(int note, int pos) { return pos >= 0 && pos < sequence.Count && sequence[pos] == note; }
	}

	// skill goes up faster on a streak and slowly down on misses (EchoManager, between mini-games)
	public class EchoSkill
	{
		public float skill = 10f;
		public int winningStreak, losingStreak;
		public void Won()
		{
			winningStreak++; losingStreak = 0;
			skill += winningStreak <= 1 ? winningStreak : winningStreak * 5;
		}
		public void Lost()
		{
			winningStreak = 0;
			skill -= losingStreak;
			if (skill < 1f) skill = 1f;
			losingStreak++;
		}
	}
}
