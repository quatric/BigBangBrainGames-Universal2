using System;
using System.Collections.Generic;

namespace BigBangBrain
{
	// The rules of Big Bang Remembrance (concentration), ported from RemembranceManager and RemembranceCard.
	public class RemembranceLogic
	{
		public enum Difficulty { Normal = 0, Hard = 1 }
		public const int Faces = 22;     // distinct card faces in the original

		public readonly Difficulty difficulty;
		public readonly int rowSize, pairs;
		public readonly int[] deck;       // face id per slot
		public readonly bool[] faceUp, gone;
		public int mismatches, cardsLeft;
		public int first = -1, second = -1;   // currently turned cards
		public bool Won { get { return cardsLeft <= 0; } }

		public RemembranceLogic(Difficulty d, int seed = 0)
		{
			difficulty = d;
			rowSize = d == Difficulty.Normal ? 4 : 6;
			pairs = rowSize * rowSize / 2;
			var rng = seed == 0 ? new Random() : new Random(seed);
			// the original doubles the whole set and drops random pairs until the board fits
			var faces = new List<int>();
			for (int i = 0; i < Faces; i++) faces.Add(i);
			while (faces.Count > pairs) faces.RemoveAt(rng.Next(faces.Count));
			var list = new List<int>();
			foreach (var f in faces) { list.Add(f); list.Add(f); }
			for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = list[i]; list[i] = list[j]; list[j] = t; }
			deck = list.ToArray();
			faceUp = new bool[deck.Length]; gone = new bool[deck.Length];
			cardsLeft = deck.Length;
		}

		// A flip is refused while two cards are still showing, or for a card that is already up or gone.
		public bool CanFlip(int i) { return i >= 0 && i < deck.Length && !faceUp[i] && !gone[i] && second < 0; }

		public enum Result { None, Turned, Match, Mismatch }

		public Result Flip(int i)
		{
			if (!CanFlip(i)) return Result.None;
			faceUp[i] = true;
			if (first < 0) { first = i; return Result.Turned; }
			second = i;
			if (deck[first] == deck[second])
			{
				gone[first] = gone[second] = true; cardsLeft -= 2;
				first = second = -1;
				return Result.Match;
			}
			mismatches++;
			return Result.Mismatch;
		}

		// after a mismatch the two cards turn back over
		public void HideMismatch()
		{
			if (second < 0) return;
			faceUp[first] = false; faceUp[second] = false;
			first = second = -1;
		}

		public int Score(float seconds)
		{
			float s = difficulty == Difficulty.Hard ? 50000f - 95f * seconds : 50000f - 700f * seconds;
			return (int)Math.Max(100f, Math.Min(50000f, s));
		}
	}
}
