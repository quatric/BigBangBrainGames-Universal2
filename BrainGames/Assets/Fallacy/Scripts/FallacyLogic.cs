using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace BigBangBrain
{
	// The data and rules of Big Bang Fallacy (a logical-fallacy quiz), ported from FallacyData and FallacyManager.
	// The content (fallacies, 20 quizzes, silly questions) is read from the original game's XML files.
	public class FallacyLogic
	{
		public class Fallacy
		{
			public string Name, DisplayName, Description;
			public Fallacy(string name, string description) { Name = name.Replace("\n", " "); DisplayName = name; Description = description; }
		}

		public class QuestionData
		{
			public string Question, Answer;
			public string[] WrongAnswers;

			// the right answer in a random slot, three different wrong ones in the others
			public string[] RandomSetOfChoices(Random rng)
			{
				var pick = new List<string>();
				int guard = 0;
				while (pick.Count < 3 && guard++ < 100000)
				{
					string w = WrongAnswers[rng.Next(WrongAnswers.Length)];
					if (!pick.Contains(w)) pick.Add(w);
				}
				var res = new string[4];
				res[rng.Next(4)] = Answer;
				int k = 0;
				for (int i = 0; i < 4; i++) if (res[i] == null) res[i] = pick[k++];
				return res;
			}
		}

		public class Quiz { public string Title; public QuestionData[] Questions; }

		public Fallacy[] Fallacies;
		public QuestionData[] Sillies;
		public Quiz[] Quizzes;
		public string IntroText = "";

		public FallacyLogic(string dir)
		{
			LoadFallacies(Path.Combine(dir, "fallacies.xml"));
			LoadSillies(Path.Combine(dir, "sillies.xml"));
			var quizzes = new List<Quiz>();
			for (int n = 1; File.Exists(Path.Combine(dir, "quiz" + n + ".xml")); n++) quizzes.Add(LoadQuiz(Path.Combine(dir, "quiz" + n + ".xml")));
			Quizzes = quizzes.ToArray();
			string intro = Path.Combine(dir, "intro.txt");
			if (File.Exists(intro)) IntroText = File.ReadAllText(intro);
		}

		public string[] FallacyNames
		{
			get { var l = new string[Fallacies.Length]; for (int i = 0; i < l.Length; i++) l[i] = Fallacies[i].Name; return l; }
		}

		public string FindDisplayName(string name)
		{
			foreach (var f in Fallacies) if (name == f.Name || name == f.DisplayName) return f.DisplayName;
			return name;
		}

		public Fallacy Find(string name)
		{
			foreach (var f in Fallacies) if (name == f.Name || name == f.DisplayName) return f;
			return null;
		}

		static XmlDocument Load(string path)
		{
			var doc = new XmlDocument();
			doc.LoadXml(File.ReadAllText(path).Replace('\r', '\n'));
			return doc;
		}

		void LoadFallacies(string path)
		{
			var list = new List<Fallacy>();
			foreach (XmlNode n in Load(path).SelectNodes("//Fallacy"))
			{
				var name = n.SelectSingleNode("Name"); var desc = n.SelectSingleNode("Description");
				if (name != null && desc != null) list.Add(new Fallacy(name.InnerText, desc.InnerText));
			}
			Fallacies = list.ToArray();
		}

		void LoadSillies(string path)
		{
			var list = new List<QuestionData>();
			foreach (XmlNode n in Load(path).SelectNodes("//Question"))
			{
				var t = n.SelectSingleNode("Text"); var a = n.SelectSingleNode("Answer");
				var wrong = new List<string>();
				foreach (XmlNode w in n.SelectNodes("WrongAnswer")) wrong.Add(w.InnerText);
				if (t != null && a != null) list.Add(new QuestionData { Question = t.InnerText, Answer = a.InnerText, WrongAnswers = wrong.ToArray() });
			}
			Sillies = list.ToArray();
		}

		// quiz answers are fallacy names; the wrong choices are every other fallacy
		Quiz LoadQuiz(string path)
		{
			var doc = Load(path);
			var t = doc.SelectSingleNode("//Title");
			var list = new List<QuestionData>();
			foreach (XmlNode n in doc.SelectNodes("//Question"))
			{
				var q = n.SelectSingleNode("Text"); var a = n.SelectSingleNode("Answer");
				if (q == null || a == null) continue;
				var wrong = new List<string>();
				foreach (var name in FallacyNames) if (name != a.InnerText) wrong.Add(name);
				list.Add(new QuestionData { Question = q.InnerText, Answer = a.InnerText, WrongAnswers = wrong.ToArray() });
			}
			return new Quiz { Title = t != null ? t.InnerText : Path.GetFileName(path), Questions = list.ToArray() };
		}
	}

	// One play-through of a quiz: the questions plus one silly question at a random position.
	public class FallacyRun
	{
		public readonly FallacyLogic data;
		public readonly FallacyLogic.Quiz quiz;
		public readonly int total;            // questions asked, silly one included
		public int current, correct, score;
		readonly int sillyAt;
		readonly Random rng;
		public FallacyLogic.QuestionData sillyQuestion;

		public FallacyRun(FallacyLogic data, int quizIndex, int seed = 0)
		{
			this.data = data; quiz = data.Quizzes[quizIndex];
			rng = seed == 0 ? new Random() : new Random(seed);
			total = quiz.Questions.Length + 1;
			sillyAt = rng.Next(total);
			sillyQuestion = data.Sillies[rng.Next(data.Sillies.Length)];
		}

		public bool Done { get { return current >= total; } }
		public bool IsSilly { get { return current == sillyAt; } }
		public int RealQuestions { get { return total - 1; } }

		public FallacyLogic.QuestionData Question
		{
			get { return IsSilly ? sillyQuestion : quiz.Questions[current < sillyAt ? current : current - 1]; }
		}

		public string[] Choices;

		public void Ask() { Choices = Question.RandomSetOfChoices(rng); }

		// +10000 for every right answer except on the silly question
		public bool Answer(int choice)
		{
			bool ok = Choices[choice] == Question.Answer;
			if (ok && !IsSilly) { correct++; score += 10000; }
			current++;
			return ok;
		}

		public string Verdict()
		{
			float p = (float)correct / RealQuestions * 100f;
			return p > 70f ? "Good" : p > 30f ? "Indifferent" : "Bad";
		}
	}
}
