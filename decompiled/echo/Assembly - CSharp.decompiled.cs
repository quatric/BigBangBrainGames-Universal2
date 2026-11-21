using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEngine;

[assembly: AssemblyVersion("0.0.0.0")]
public class EchoButton : MonoBehaviour
{
	private class <MixEm>__0 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoButton <>THIS;

		internal Vector3 <181:goalPosition>;

		internal Vector3 <182:startPosition>;

		internal float <183:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MixEm>__0(EchoButton @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.currentPositionIndex++;
					if (<>THIS.currentPositionIndex > 3)
					{
						<>THIS.currentPositionIndex = 0;
					}
					<>THIS.buttonNameToSwitchTo = <>THIS.planetToTheLeft.m_ButtonName;
					<181:goalPosition> = EchoManager.instance.savedPositions[<>THIS.currentPositionIndex];
					<182:startPosition> = <>THIS.transform.position;
					<183:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<183:timer> >= <>THIS.mixEmTravelLength))
					{
						<>THIS.transform.position = Vector3x.Berp(<182:startPosition>, <181:goalPosition>, <183:timer> / <>THIS.mixEmTravelLength);
						<183:timer> += Time.deltaTime;
						<>THIS.gameObject.SendMessage("UpdateBasePosition");
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.position = <181:goalPosition>;
					<>THIS.gameObject.SendMessage("UpdateBasePosition", <181:goalPosition>);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private const float minColor = 0.3f;

	private const float maxColor = 0.5f;

	public Light[] m_Lights;

	public Renderer[] m_Fallbacks;

	public bool m_Pressed;

	public string m_ButtonName = "up";

	public int noteNumber;

	public EchoButton planetToTheLeft;

	private float mixEmTravelLength = 0.75f;

	private string buttonNameToSwitchTo = "";

	private int currentPositionIndex;

	public float minGlow = 0.06f;

	public float maxGlow = 0.63f;

	private Color minLight;

	private Color maxLight;

	private float brightness;

	private Vector3[] fallBackOffsets;

	private void Start()
	{
		currentPositionIndex = noteNumber;
		maxLight = m_Lights[0].color;
		minLight = maxLight * 0.33f;
		fallBackOffsets = new Vector3[m_Fallbacks.Length];
		for (int i = 0; i < fallBackOffsets.Length; i++)
		{
			ref Vector3 reference = ref fallBackOffsets[i];
			reference = m_Fallbacks[i].transform.position - transform.position;
		}
	}

	public void Blink()
	{
		brightness = 1f;
		audio.PlayOneShot(audio.clip, 1f);
	}

	public void BlinkQuietly()
	{
		brightness = 1f;
	}

	private void OnMouseDown()
	{
		PlayerPressed();
	}

	private void PlayerPressed()
	{
		if (EchoManager.instance.AwaitingInput && StateManager.instance.State == States.Playing)
		{
			Blink();
			EchoManager.instance.Note(noteNumber);
		}
	}

	private void Update()
	{
		if (Input.GetKeyDown(m_ButtonName))
		{
			PlayerPressed();
		}
		brightness = Mathfx.Sinerp(brightness, 0f, Time.deltaTime * 2f);
		float num = Mathf.Lerp(0.3f, 0.5f, brightness);
		Color color = new Color(num, num, num, 1f);
		renderer.material.SetColor("_Illumination", color);
		Material material = renderer.material;
		Color color2 = new Color(1f, 1f, 1f, Mathf.Lerp(minGlow, maxGlow, brightness));
		material.color = color2;
		Light[] lights = m_Lights;
		int num2 = lights.Length;
		for (int i = 0; i < num2; i++)
		{
			Light light = lights[i];
			light.color = Color.Lerp(minLight, maxLight, brightness);
		}
	}

	private void LateUpdate()
	{
		int num = 0;
		Renderer[] fallbacks = m_Fallbacks;
		int num2 = fallbacks.Length;
		for (int i = 0; i < num2; i++)
		{
			Renderer renderer = fallbacks[i];
			renderer.material.color = Color.Lerp(minLight, maxLight, brightness);
			renderer.transform.position = transform.position + fallBackOffsets[num];
			num++;
		}
	}

	private IEnumerator MixEm()
	{
		return new <MixEm>__0(this, initialized: false);
	}

	public void UpdateButtonString()
	{
		m_ButtonName = buttonNameToSwitchTo;
	}
}
[Serializable]
public class EchoGame
{
	public enum RoundType
	{
		Normal = 0,
		Reversal = 2,
		MixEm = 1
	}

	public int startingNotes;

	public int notesToAdd;

	public int rateOfAddition;

	public int mixEms;

	public int reversals;

	public float sequenceDelay;

	private int totalRounds;

	private int currentRound;

	private ArrayList roundDescriptions = new ArrayList();

	private ArrayList sequence = new ArrayList();

	public int TotalRounds => totalRounds;

	public int CurrentRound => currentRound;

	public RoundType CurrentRoundDescription => (RoundType)roundDescriptions[currentRound];

	public ArrayList Sequence => sequence;

	public int SequenceLength => sequence.Count;

	public EchoGame(EchoManager.GameDescription description, float level, Range randomness)
	{
		startingNotes = (int)description.startingNotesFormula.Evaluate(Mathf.Max(level + randomness.random, 1f));
		notesToAdd = (int)description.notesToAddFormula.Evaluate(Mathf.Max(level + randomness.random, 0f));
		rateOfAddition = (int)description.rateOfAdditionFormula.Evaluate(Mathf.Max(level + randomness.random, 1f));
		mixEms = (int)description.mixEmsFormula.Evaluate(Mathf.Max(level + randomness.random, 0f));
		reversals = (int)description.reversalsFormula.Evaluate(Mathf.Max(level + randomness.random, 0f));
		sequenceDelay = description.sequenceDelayFormula.Evaluate(Mathf.Max(level + randomness.random, 0.01f));
		totalRounds = notesToAdd / rateOfAddition + 1 + ((notesToAdd % rateOfAddition != 0) ? 1 : 0) + mixEms + reversals;
		if (mixEms + reversals >= totalRounds)
		{
			int num = mixEms;
			int num2 = reversals;
			for (int i = 0; i < totalRounds; i++)
			{
				RoundType roundType = RoundType.Normal;
				if (num > 0 && num2 > 0)
				{
					roundType = ((UnityEngine.Random.value < 0.5f) ? RoundType.MixEm : RoundType.Reversal);
				}
				else if (num > 0)
				{
					roundType = RoundType.MixEm;
				}
				else if (num2 > 0)
				{
					roundType = RoundType.Reversal;
				}
				switch (roundType)
				{
				case RoundType.MixEm:
					num--;
					break;
				case RoundType.Reversal:
					num2--;
					break;
				}
				roundDescriptions.Add(roundType);
			}
		}
		else
		{
			ArrayList arrayList = new ArrayList();
			ArrayList arrayList2 = new ArrayList();
			for (int j = 0; j < mixEms; j++)
			{
				int num3 = 0;
				int num4;
				do
				{
					num4 = UnityEngine.Random.Range(1, totalRounds - 1);
					num3++;
				}
				while (arrayList.Contains(num4) && num3 < 100000);
				arrayList.Add(num4);
			}
			for (int k = 0; k < reversals; k++)
			{
				int num5 = 0;
				int num6;
				do
				{
					num6 = UnityEngine.Random.Range(1, totalRounds - 1);
				}
				while ((arrayList2.Contains(num6) || arrayList.Contains(num6)) && num5 < 100000);
				arrayList2.Add(num6);
			}
			for (int l = 0; l < totalRounds; l++)
			{
				if (arrayList.Contains(l))
				{
					roundDescriptions.Add(RoundType.MixEm);
				}
				else if (arrayList2.Contains(l))
				{
					roundDescriptions.Add(RoundType.Reversal);
				}
				else
				{
					roundDescriptions.Add(RoundType.Normal);
				}
			}
		}
		for (int m = 0; m < startingNotes; m++)
		{
			AddNoteToSequence();
		}
	}

	public EchoGame(EchoManager.GameDescription description, float level)
		: this(description, level, new Range(0f, 0f))
	{
	}

	public void AddNoteToSequence()
	{
		if (sequence.Count == 1)
		{
			int num;
			for (num = UnityEngine.Random.Range(0, 4); num == (int)sequence[0]; num = UnityEngine.Random.Range(0, 4))
			{
			}
			sequence.Add(num);
		}
		else
		{
			sequence.Add(UnityEngine.Random.Range(0, 4));
		}
	}

	public bool NextRound()
	{
		currentRound++;
		if (currentRound >= totalRounds)
		{
			return false;
		}
		switch (CurrentRoundDescription)
		{
		case RoundType.Normal:
		{
			for (int i = 0; i < rateOfAddition; i++)
			{
				AddNoteToSequence();
			}
			break;
		}
		case RoundType.Reversal:
			sequence.Reverse();
			break;
		}
		return true;
	}

	public bool NoteCorrect(int note, int songPosition)
	{
		if (songPosition < 0 || songPosition >= sequence.Count)
		{
			return false;
		}
		return note == (int)sequence[songPosition];
	}
}
public class EchoManager : MonoBehaviour
{
	[Serializable]
	public class GameDescription
	{
		public PolynomialEquation startingNotesFormula;

		public PolynomialEquation notesToAddFormula;

		public PolynomialEquation rateOfAdditionFormula;

		public PolynomialEquation mixEmsFormula;

		public PolynomialEquation reversalsFormula;

		public PolynomialEquation sequenceDelayFormula;
	}

	[Serializable]
	public class RoundTypeScoreWeights
	{
		public float normalRoundWeight = 1f;

		public float mixEmRoundWeight = 2f;

		public float reversalRoundWeight = 3f;

		public float baseScore = 100f;
	}

	[Serializable]
	public class EchoDebug
	{
		[Serializable]
		public class Skill
		{
			public bool on;

			public float skill;
		}

		[Serializable]
		public class GameType
		{
			public bool on;

			public int gameTypeToOverrideWith = 4;
		}

		public Skill skillOverride;

		public GameType gameTypeOverride;
	}

	public enum PlayerInputResult
	{
		Incomplete = 0,
		Wrong = 2,
		Success = 1
	}

	private class <Start>__1 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal int <184:hour>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__1(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					StateManager.instance.State = States.BlockingAnimation;
					<>THIS.InitSkillPreference();
					<>THIS.StartCoroutine("Attract");
					<>THIS.wizFly.gameObject.SetActiveRecursively(state: false);
					$current = new WaitForSeconds(0.05f);
					$PC = 1;
					break;
				case 1:
					AudioManager.instance.PlayTitleMusic(0.4f);
					goto case 2;
				case 2:
					if (SplashManager.instance.performing)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.wizFly.gameObject.SetActiveRecursively(state: true);
					<>THIS.wizFly.SendMessage("Fly", true);
					goto case 3;
				case 3:
					if (<>THIS.wizFly.m_IsFlying)
					{
						$current = 0;
						$PC = 3;
						break;
					}
					GUIBase.instance.StartCodeDialog();
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 4;
						break;
					}
					goto case 4;
				case 4:
					<184:hour> = DateTime.Now.Hour;
					if (<184:hour> > 0 && <184:hour> < 5)
					{
						CharacterManager.instance.PlayRandomWelcomeLate();
					}
					else if ((<184:hour> > 4) & (<184:hour> < 12))
					{
						CharacterManager.instance.PlayRandomWelcomeMorning();
					}
					else if ((<184:hour> > 11) & (<184:hour> < 17))
					{
						CharacterManager.instance.PlayRandomWelcomeAfternoon();
					}
					else
					{
						CharacterManager.instance.PlayRandomWelcomeEvening();
					}
					goto case 5;
				case 5:
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = 0;
						$PC = 5;
						break;
					}
					StateManager.instance.State = States.BetweenGames;
					<>THIS.StartCoroutine("WaitForClickAtBeginning");
					goto case 6;
				case 6:
					if (CharacterManager.instance.State == CharacterManager.States.welcome)
					{
						$current = 0;
						$PC = 6;
						break;
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
				return;
			}
			$PC = -1;
		}
	}

	private class <WaitForClickAtBeginning>__2 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal GUILayer <185:guiLayer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <WaitForClickAtBeginning>__2(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(0.1f);
					$PC = 1;
					break;
				case 1:
				case 2:
					<185:guiLayer> = Camera.main.GetComponent(typeof(GUILayer)) as GUILayer;
					if ((Input.anyKey || Input.GetMouseButton(0) || Input.GetMouseButton(2) || Input.GetMouseButton(3)) && <185:guiLayer>.HitTest(Input.mousePosition) == null)
					{
						<>THIS.StopAttract();
						EchoUIManager.instance.CloseDialogsForEndGame();
						EchoUIManager.instance.StartNewGameDialog(canQuit: false);
						$PC = -1;
						goto default;
					}
					$current = 0;
					$PC = 2;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <Attract>__3 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal int <186:length>;

		internal float <187:speed>;

		internal int <189:i>;

		internal int <190:i>;

		internal int <191:i>;

		internal int <192:i>;

		internal int <193:i>;

		internal int <194:i>;

		internal int <188:i>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Attract>__3(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(0.04f);
					$PC = 1;
					break;
				case 1:
					<186:length> = UnityEngine.Random.Range(20, 40);
					<187:speed> = 0.11415525f;
					<188:i> = 0;
					goto IL_008b;
				case 2:
					<188:i>++;
					goto IL_008b;
				case 3:
				case 4:
					<189:i>++;
					goto IL_0138;
				case 5:
					$current = new WaitForSeconds(0.456621f);
					$PC = 6;
					break;
				case 6:
					<190:i>++;
					goto IL_01ae;
				case 7:
					<191:i>--;
					goto IL_022e;
				case 8:
					<192:i>++;
					goto IL_02a4;
				case 9:
					$current = new WaitForSeconds(0.456621f);
					$PC = 10;
					break;
				case 10:
					<193:i>++;
					goto IL_031c;
				case 11:
				case 12:
					<>THIS.buttons[1].BlinkQuietly();
					<>THIS.buttons[3].BlinkQuietly();
					if (<194:i> % 8 == 0)
					{
						$current = new WaitForSeconds(0.11415525f);
						$PC = 13;
					}
					else
					{
						$current = new WaitForSeconds(0.2283105f);
						$PC = 14;
					}
					break;
				case 13:
				case 14:
					<194:i>++;
					goto IL_0445;
				default:
					{
						return false;
					}
					IL_0149:
					<186:length> = UnityEngine.Random.Range(1, 3);
					<190:i> = 0;
					goto IL_01ae;
					IL_01ae:
					if (<190:i> < <186:length>)
					{
						$current = <>THIS.StartCoroutine("MixEmQuietly");
						$PC = 5;
						break;
					}
					<186:length> = UnityEngine.Random.Range(10, 15);
					<187:speed> = 0.11415525f;
					<191:i> = <186:length>;
					goto IL_022e;
					IL_008b:
					if (<188:i> < <186:length>)
					{
						<>THIS.buttons[<188:i> % 4].BlinkQuietly();
						$current = new WaitForSeconds(<187:speed>);
						$PC = 2;
						break;
					}
					if (UnityEngine.Random.value < 0.5f)
					{
						<186:length> = UnityEngine.Random.Range(15, 30);
						<189:i> = 0;
						goto IL_0138;
					}
					goto IL_0149;
					IL_0445:
					if (<194:i> < <186:length>)
					{
						<>THIS.buttons[0].BlinkQuietly();
						<>THIS.buttons[2].BlinkQuietly();
						if (<194:i> % 8 == 0)
						{
							$current = new WaitForSeconds(0.11415525f);
							$PC = 11;
						}
						else
						{
							$current = new WaitForSeconds(0.2283105f);
							$PC = 12;
						}
						break;
					}
					goto case 1;
					IL_0138:
					if (<189:i> < <186:length>)
					{
						<>THIS.buttons[UnityEngine.Random.Range(0, 4)].BlinkQuietly();
						if (UnityEngine.Random.value < 0.25f)
						{
							$current = new WaitForSeconds(0.2283105f);
							$PC = 3;
						}
						else
						{
							$current = new WaitForSeconds(0.11415525f);
							$PC = 4;
						}
						break;
					}
					goto IL_0149;
					IL_02a4:
					if (<192:i> < <186:length>)
					{
						<>THIS.buttons[<192:i> % 4].BlinkQuietly();
						$current = new WaitForSeconds(<187:speed>);
						$PC = 8;
						break;
					}
					<186:length> = UnityEngine.Random.Range(1, 3);
					<193:i> = 0;
					goto IL_031c;
					IL_022e:
					if (<191:i> > 0)
					{
						<>THIS.buttons[<191:i> % 4].BlinkQuietly();
						$current = new WaitForSeconds(<187:speed>);
						$PC = 7;
						break;
					}
					<186:length> = UnityEngine.Random.Range(10, 15);
					<187:speed> = 0.11415525f;
					<192:i> = 0;
					goto IL_02a4;
					IL_031c:
					if (<193:i> < <186:length>)
					{
						$current = <>THIS.StartCoroutine("MixEmQuietly");
						$PC = 9;
						break;
					}
					if (UnityEngine.Random.value < 0.5f)
					{
						<186:length> = UnityEngine.Random.Range(16, 16);
						<194:i> = 0;
						goto IL_0445;
					}
					goto case 1;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
			case 9:
			case 10:
			case 11:
			case 12:
			case 13:
			case 14:
				return;
			}
			$PC = -1;
		}
	}

	private class <NewGameConfirmPressed>__4 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <NewGameConfirmPressed>__4(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("PlayGame");
					CharacterManager.instance.PlayRandomNewGame();
					goto case 1;
				case 1:
					if (CharacterManager.instance.State == CharacterManager.States.newGame)
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <InitiateNewGame>__5 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <InitiateNewGame>__5(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("MixEm");
					<>THIS.StopCoroutine("PlayBackSequence");
					<>THIS.StopCoroutine("CheckSequence");
					<>THIS.StopCoroutine("PerformMiniGame");
					<>THIS.StopCoroutine("PerformFinale");
					<>THIS.StopCoroutine("PerformRandomMiniGame");
					<>THIS.StopCoroutine("PerformBreak");
					<>THIS.StopCoroutine("PlayGame");
					<>THIS.StopAttract();
					<>THIS.game = null;
					<>THIS.currentLeg = 0;
					<>THIS.legsWon = 0;
					<>THIS.notesTotal = 0;
					<>THIS.mixEmsTotal = 0;
					<>THIS.reversalsTotal = 0;
					<>THIS.finaleMemorizedTotal = 0;
					<>THIS.currentNote = 0;
					<>THIS.awaitingInput = false;
					<>THIS.fireworksContainer.SendMessage("Toggle", false);
					<>THIS.FadeToDay();
					AudioManager.instance.PlayGameMusic(5f);
					<>THIS.newGameEffect.BroadcastMessage("Toggle", true);
					$current = new WaitForSeconds(0.75f);
					$PC = 1;
					break;
				case 1:
					<>THIS.newGameEffectOverlay.BroadcastMessage("SetVisible", true);
					$current = new WaitForSeconds(0.05f);
					$PC = 2;
					break;
				case 2:
					<>THIS.newGameEffectOverlay.BroadcastMessage("SetVisible", false);
					<>THIS.newGameZap.Play();
					<>THIS.newGameEffect.BroadcastMessage("Toggle", false);
					$current = new WaitForSeconds(1f);
					$PC = 3;
					break;
				case 3:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <DoneNewGame>__6 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DoneNewGame>__6(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StartCoroutine("PlayGame");
					$current = 0;
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <MixEm>__7 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal EchoButton[] <195:$s_1>;

		internal int <195:$s_2>;

		internal int <195:$s_3>;

		internal EchoButton <195:butt>;

		internal EchoButton[] <196:$s_4>;

		internal int <196:$s_5>;

		internal int <196:$s_6>;

		internal EchoButton <196:butt>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MixEm>__7(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					CharacterManager.instance.PlayRandomHint();
					goto case 1;
				case 1:
					if (CharacterManager.instance.State == CharacterManager.States.hint)
					{
						$current = 0;
						$PC = 1;
						break;
					}
					<195:$s_1> = <>THIS.buttons;
					<195:$s_3> = <195:$s_1>.Length;
					for (<195:$s_2> = 0; <195:$s_2> < <195:$s_3>; <195:$s_2>++)
					{
						<195:butt> = <195:$s_1>[<195:$s_2>];
						<195:butt>.StartCoroutine("MixEm");
					}
					$current = new WaitForSeconds(0.1f);
					$PC = 2;
					break;
				case 2:
					<196:$s_4> = <>THIS.buttons;
					<196:$s_6> = <196:$s_4>.Length;
					for (<196:$s_5> = 0; <196:$s_5> < <196:$s_6>; <196:$s_5>++)
					{
						<196:butt> = <196:$s_4>[<196:$s_5>];
						<196:butt>.UpdateButtonString();
					}
					$current = new WaitForSeconds(0.5f);
					$PC = 3;
					break;
				case 3:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <MixEmQuietly>__8 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal EchoButton[] <198:$s_10>;

		internal int <198:$s_11>;

		internal int <198:$s_12>;

		internal EchoButton <198:butt>;

		internal EchoButton[] <197:$s_7>;

		internal int <197:$s_8>;

		internal int <197:$s_9>;

		internal EchoButton <197:butt>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MixEmQuietly>__8(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<197:$s_7> = <>THIS.buttons;
					<197:$s_9> = <197:$s_7>.Length;
					for (<197:$s_8> = 0; <197:$s_8> < <197:$s_9>; <197:$s_8>++)
					{
						<197:butt> = <197:$s_7>[<197:$s_8>];
						<197:butt>.StartCoroutine("MixEm");
					}
					$current = new WaitForSeconds(0.11415525f);
					$PC = 1;
					break;
				case 1:
					<198:$s_10> = <>THIS.buttons;
					<198:$s_12> = <198:$s_10>.Length;
					for (<198:$s_11> = 0; <198:$s_11> < <198:$s_12>; <198:$s_11>++)
					{
						<198:butt> = <198:$s_10>[<198:$s_11>];
						<198:butt>.UpdateButtonString();
					}
					$current = new WaitForSeconds(0.11415525f);
					$PC = 2;
					break;
				case 2:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayIntervalOrClick>__9 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal float <9:timer>;

		internal float <p:delay>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayIntervalOrClick>__9(EchoManager @this, bool initialized, float delay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:delay> = delay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<9:timer> = 0f;
					goto case 1;
				case 1:
					if (<9:timer> < <p:delay> && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						<9:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <PlayBackSequence>__10 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal IEnumerator <199:$s_13>;

		internal int <199:note>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PlayBackSequence>__10(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<199:$s_13> = <>THIS.game.Sequence.GetEnumerator();
					goto case 1;
				case 1:
					if (<199:$s_13>.MoveNext())
					{
						<199:note> = (int)<199:$s_13>.Current;
						<>THIS.PlayNoteEffect(<199:note>);
						$current = new WaitForSeconds(<>THIS.game.sequenceDelay);
						$PC = 1;
						return true;
					}
					$PC = 2;
					goto case 2;
				case 2:
					(<199:$s_13> as IDisposable)?.Dispose();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 1:
				try
				{
					break;
				}
				finally
				{
					(<199:$s_13> as IDisposable)?.Dispose();
				}
			default:
				$PC = -1;
				break;
			case 0:
			case 2:
				break;
			}
		}
	}

	private class <CheckSequence>__11 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <CheckSequence>__11(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.awaitingInput = true;
					<>THIS.inputResult = PlayerInputResult.Incomplete;
					<>THIS.currentNote = 0;
					goto case 1;
				case 1:
					if (<>THIS.inputResult == PlayerInputResult.Incomplete)
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.awaitingInput = false;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <PerformMiniGame>__12 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal bool <12:successful>;

		internal int <p:goodMoveDelay>;

		internal bool <200:firstOne>;

		internal bool <201:waited>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PerformMiniGame>__12(EchoManager @this, bool initialized, int goodMoveDelay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:goodMoveDelay> = goodMoveDelay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<12:successful> = true;
					<200:firstOne> = true;
					<>THIS.finaleMemorizedTotal = 0;
					goto IL_001f;
				case 1:
					if (CharacterManager.instance.State == CharacterManager.States.goodMove)
					{
						<201:waited> = true;
						$current = 0;
						$PC = 1;
						break;
					}
					if (!<201:waited>)
					{
						$current = new WaitForSeconds(Mathf.Max(<>THIS.game.sequenceDelay * 2f, 0.3f));
						$PC = 2;
						break;
					}
					goto case 2;
				case 2:
					<200:firstOne> = false;
					switch (<>THIS.game.CurrentRoundDescription)
					{
					case EchoGame.RoundType.MixEm:
						break;
					case EchoGame.RoundType.Reversal:
						goto IL_0167;
					default:
						goto IL_01a6;
					}
					<>THIS.mixEmsTotal++;
					$current = <>THIS.StartCoroutine("MixEm");
					$PC = 3;
					break;
				case 3:
				case 4:
					goto IL_01a6;
				case 5:
					$current = <>THIS.StartCoroutine("CheckSequence");
					$PC = 6;
					break;
				case 6:
					switch (<>THIS.inputResult)
					{
					case PlayerInputResult.Success:
						<>THIS.finaleMemorizedTotal++;
						break;
					default:
						<12:successful> = false;
						break;
					}
					if (<12:successful> && <>THIS.game.NextRound())
					{
						goto IL_001f;
					}
					$PC = -1;
					goto default;
				default:
					{
						return false;
					}
					IL_01a6:
					$current = <>THIS.StartCoroutine("PlayBackSequence");
					$PC = 5;
					break;
					IL_001f:
					if (!<200:firstOne>)
					{
						PlayerInputResult inputResult = <>THIS.inputResult;
						if (inputResult == PlayerInputResult.Success)
						{
							<p:goodMoveDelay>--;
							if (<p:goodMoveDelay> < 0)
							{
								CharacterManager.instance.MadeGoodMove();
							}
							<201:waited> = false;
							goto case 1;
						}
						if (inputResult == PlayerInputResult.Wrong)
						{
						}
					}
					goto case 2;
					IL_0167:
					<>THIS.reversalsTotal++;
					$current = <>THIS.StartCoroutine("PlayCustom", "Reverse");
					$PC = 4;
					break;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
				return;
			}
			$PC = -1;
		}
	}

	private class <PerformFinale>__13 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PerformFinale>__13(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.game = new EchoGame(<>THIS.finaleGameplay, <>THIS.Skill + 10f);
					<>THIS.congratulationsText.gameObject.active = true;
					<>THIS.congratulationsText.text = "Final Round!\nMemorize as much as you can!";
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", true);
					$current = new WaitForSeconds(1.2f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.congratulationsText, 1.5f);
					$current = new WaitForSeconds(0.4f);
					$PC = 2;
					break;
				case 2:
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 3f);
					$PC = 3;
					break;
				case 3:
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", false);
					$current = <>THIS.StartCoroutine("PerformMiniGame", 4);
					$PC = 4;
					break;
				case 4:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <PerformRandomMiniGame>__14 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal int <14:gameTypeSelection>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PerformRandomMiniGame>__14(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<14:gameTypeSelection> = UnityEngine.Random.Range(0, <>THIS.gameTypes.Length);
					if (<>THIS.debug.gameTypeOverride.on)
					{
						if (<>THIS.debug.gameTypeOverride.gameTypeToOverrideWith >= <>THIS.gameTypes.Length)
						{
							<>THIS.game = new EchoGame(<>THIS.finaleGameplay, <>THIS.Skill + 10f);
						}
						else
						{
							<>THIS.game = new EchoGame(<>THIS.gameTypes[<>THIS.debug.gameTypeOverride.gameTypeToOverrideWith], <>THIS.Skill + 10f);
						}
					}
					else
					{
						<>THIS.game = new EchoGame(<>THIS.gameTypes[<14:gameTypeSelection>], <>THIS.Skill + 10f);
					}
					<>THIS.congratulationsText.gameObject.active = true;
					<>THIS.congratulationsText.text = "New Round!\n" + (<>THIS.game.notesToAdd + <>THIS.game.startingNotes).ToString("N0") + ((<>THIS.game.notesToAdd + <>THIS.game.startingNotes == 1) ? " Note" : " Notes") + ((<>THIS.game.mixEms <= 0) ? "" : (", " + <>THIS.game.mixEms.ToString("N0") + ((<>THIS.game.mixEms == 1) ? " Mix'Em" : " Mix'Ems"))) + ((<>THIS.game.reversals <= 0) ? "" : (", " + <>THIS.game.reversals.ToString("N0") + ((<>THIS.game.reversals == 1) ? " Reversal" : " Reversals")));
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", true);
					$current = new WaitForSeconds(1.2f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.congratulationsText, 1.5f);
					$current = new WaitForSeconds(0.4f);
					$PC = 2;
					break;
				case 2:
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 3f);
					$PC = 3;
					break;
				case 3:
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", false);
					$current = <>THIS.StartCoroutine("PerformMiniGame", 2);
					$PC = 4;
					break;
				case 4:
					switch (<>THIS.inputResult)
					{
					case PlayerInputResult.Success:
						<>THIS.winningStreak++;
						<>THIS.losingStreak = 0;
						<>THIS.Skill += ((<>THIS.winningStreak <= 1) ? <>THIS.winningStreak : (<>THIS.winningStreak * 5));
						<>THIS.UpdateSkillPreference();
						break;
					default:
						<>THIS.winningStreak = 0;
						<>THIS.Skill -= <>THIS.losingStreak;
						if (<>THIS.Skill < 1f)
						{
							<>THIS.Skill = 1f;
						}
						<>THIS.losingStreak++;
						<>THIS.UpdateSkillPreference();
						break;
					}
					GUITextHighlight.Highlight(<>THIS.skillTextObject, 3f);
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <PerformBreak>__15 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PerformBreak>__15(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = <>THIS.StartCoroutine("PlayCustom", "Break");
					$PC = 1;
					break;
				case 1:
					$current = new WaitForSeconds(5f);
					$PC = 2;
					break;
				case 2:
					$current = <>THIS.StartCoroutine("PlayCustom", "End Break");
					$PC = 3;
					break;
				case 3:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <WaitUntilDoneCustom>__16 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <WaitUntilDoneCustom>__16(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (CharacterManager.instance.State == CharacterManager.States.custom)
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <PlayCustom>__17 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal string <p:name>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PlayCustom>__17(EchoManager @this, bool initialized, string name)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:name> = name;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					CharacterManager.instance.PlayRandomAnimationUsingContainer(<p:name>);
					$current = <>THIS.StartCoroutine("WaitUntilDoneCustom");
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <PlayGame>__18 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoManager <>THIS;

		internal bool <202:playedBefore>;

		internal bool <203:firstOne>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PlayGame>__18(EchoManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					ScoreManager.instance.Score = 0;
					<>THIS.currentLeg = 1;
					<>THIS.legsWon = 0;
					<>THIS.notesTotal = 0;
					<>THIS.mixEmsTotal = 0;
					<>THIS.reversalsTotal = 0;
					StateManager.instance.State = States.Playing;
					CharacterManager.instance.silliesOn = false;
					$current = new WaitForSeconds(0.1f);
					$PC = 1;
					break;
				case 1:
					<202:playedBefore> = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "PlayedBefore", 0) == 1;
					if (!<202:playedBefore>)
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "Instruction");
						$PC = 2;
					}
					else
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "Start");
						$PC = 3;
					}
					break;
				case 2:
					PlayerPrefs.SetInt(GameNameManager.instance.gameName + "PlayedBefore", 1);
					goto case 3;
				case 3:
					<203:firstOne> = true;
					goto IL_01ea;
				case 4:
					<>THIS.currentLeg++;
					goto IL_01ea;
				case 5:
					<203:firstOne> = true;
					goto IL_02fd;
				case 6:
					<>THIS.currentLeg++;
					goto IL_02fd;
				case 7:
					$current = <>THIS.StartCoroutine("PerformFinale");
					$PC = 8;
					break;
				case 8:
					StateManager.instance.State = States.Won;
					EchoUIManager.instance.CloseDialogsForEndGame();
					<>THIS.UpdateSkillPreference();
					CharacterManager.instance.silliesOn = true;
					AudioManager.instance.PlayTitleMusic(0.1f);
					<>THIS.fireworksContainer.SendMessage("Toggle", true);
					<>THIS.FadeToNight();
					<>THIS.lastBrainBonus = Mathf.Clamp(Mathf.Pow((float)ScoreManager.instance.Score / 50000f, 0.8f), 0.1f, 0.15f);
					BrainManager.instance.BrainUsage += <>THIS.lastBrainBonus;
					if (<>THIS.legsWon > 3 || UnityEngine.Random.value < 0.35f)
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "End Game - Good");
						$PC = 9;
					}
					else if (<>THIS.legsWon == 3 || <>THIS.legsWon == 2)
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "End Game - Indifferent");
						$PC = 10;
					}
					else
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "End Game - Bad");
						$PC = 11;
					}
					break;
				case 9:
				case 10:
				case 11:
					<>THIS.congratulationsText.gameObject.active = true;
					<>THIS.congratulationsText.text = ((<>THIS.finaleMemorizedTotal <= 4) ? "" : "Congratulations!\n") + <>THIS.finaleMemorizedTotal.ToString("N0") + " note" + ((<>THIS.finaleMemorizedTotal == 1) ? "" : "s") + " memorized.";
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", true);
					if (<>THIS.finaleMemorizedTotal > 4)
					{
						<>THIS.PlayCheer();
					}
					else
					{
						<>THIS.PlayAww();
					}
					$current = new WaitForSeconds(1.2f);
					$PC = 12;
					break;
				case 12:
					GUITextHighlight.Highlight(<>THIS.congratulationsText, 1.5f);
					$current = new WaitForSeconds(0.4f);
					$PC = 13;
					break;
				case 13:
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 4f);
					$PC = 14;
					break;
				case 14:
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", false);
					$current = new WaitForSeconds(0.5f);
					$PC = 15;
					break;
				case 15:
					<>THIS.congratulationsText.gameObject.active = false;
					HighscoreManager.instance.AddScore();
					StateManager.instance.State = States.BetweenGames;
					EchoUIManager.instance.StartEndGameDialog();
					$PC = -1;
					goto default;
				default:
					{
						return false;
					}
					IL_02fd:
					if (<>THIS.currentLeg < <>THIS.totalNumberOfMiniGames)
					{
						if (!<203:firstOne>)
						{
							switch (<>THIS.inputResult)
							{
							case PlayerInputResult.Success:
								<>THIS.legsWon++;
								<>THIS.PlayCheer();
								<>THIS.StartCoroutine("PlayCustom", "New Harder Clump");
								break;
							default:
								<>THIS.PlayAww();
								<>THIS.StartCoroutine("PlayCustom", "Screw Up");
								break;
							}
						}
						<203:firstOne> = false;
						$current = <>THIS.StartCoroutine("PerformRandomMiniGame");
						$PC = 6;
					}
					else
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "Finale");
						$PC = 7;
					}
					break;
					IL_01ea:
					if (<>THIS.currentLeg <= <>THIS.totalNumberOfMiniGames / 2)
					{
						if (!<203:firstOne>)
						{
							switch (<>THIS.inputResult)
							{
							case PlayerInputResult.Success:
								<>THIS.legsWon++;
								<>THIS.PlayCheer();
								<>THIS.StartCoroutine("PlayCustom", "New Harder Clump");
								break;
							default:
								<>THIS.PlayAww();
								<>THIS.StartCoroutine("PlayCustom", "Screw Up");
								break;
							}
						}
						<203:firstOne> = false;
						$current = <>THIS.StartCoroutine("PerformRandomMiniGame");
						$PC = 4;
					}
					else
					{
						$current = <>THIS.StartCoroutine("PerformBreak");
						$PC = 5;
					}
					break;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
			case 9:
			case 10:
			case 11:
			case 12:
			case 13:
			case 14:
			case 15:
				return;
			}
			$PC = -1;
		}
	}

	private static EchoManager s_Instance;

	public FlyInAndOut wizFly;

	public GUIText congratulationsText;

	public EchoButton[] buttons;

	public GameObject newGameEffect;

	public GameObject newGameEffectOverlay;

	public AudioCrumb newGameZap;

	public float lastBrainBonus;

	private Vector3[] _savedPositions;

	public GameDescription gameType0;

	public GameDescription gameType1;

	public GameDescription gameType2;

	public GameDescription gameType3;

	public GameDescription[] gameTypes;

	public GameDescription finaleGameplay;

	public RoundTypeScoreWeights roundTypeScoreWeights;

	public EchoGame game;

	public int totalNumberOfMiniGames = 6;

	private int currentLeg;

	private int legsWon;

	private int notesTotal;

	private int mixEmsTotal;

	private int reversalsTotal;

	private int finaleMemorizedTotal;

	private int currentNote;

	private PlayerInputResult inputResult;

	private bool awaitingInput;

	public GUIText skillTextObject;

	private float skill = 0f;

	public EchoDebug debug;

	private int winningStreak;

	private int losingStreak;

	public AudioClip[] crowdCheerClips;

	public AudioClip[] crowdAwwClips;

	private int lastCrowdCheer = -1;

	private int lastCrowdAww = -1;

	public GameObject[] nightObjects;

	public float fadeOutToNightSpeed = 3f;

	public float fadeInToDaySpeed = 1f;

	public GameObject fireworksContainer;

	public static EchoManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(EchoManager)) as EchoManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one EchoManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public Vector3[] savedPositions
	{
		get
		{
			return _savedPositions;
		}
		set
		{
			_savedPositions = value;
		}
	}

	public int NotesTotal => notesTotal;

	public int MixEmsTotal => mixEmsTotal;

	public int ReversalsTotal => reversalsTotal;

	public bool AwaitingInput => awaitingInput;

	public float Skill
	{
		get
		{
			if (debug.skillOverride.on)
			{
				return debug.skillOverride.skill;
			}
			return skill;
		}
		set
		{
			skill = value;
			skillTextObject.text = "Skill: " + skill.ToString("N0") + "%";
		}
	}

	private void Awake()
	{
		gameTypes = new GameDescription[4];
		gameTypes[0] = gameType0;
		gameTypes[1] = gameType1;
		gameTypes[2] = gameType2;
		gameTypes[3] = gameType3;
		savedPositions = new Vector3[buttons.Length];
		for (int i = 0; i < buttons.Length; i++)
		{
			ref Vector3 reference = ref savedPositions[i];
			reference = buttons[i].transform.position;
		}
	}

	private void PlayNoteEffect(int note)
	{
		buttons[note].Blink();
	}

	private void FadeToNight()
	{
		GameObject[] array = nightObjects;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = array[i];
			gameObject.SendMessage("FadeToNight", fadeOutToNightSpeed);
		}
	}

	private void FadeToDay()
	{
		GameObject[] array = nightObjects;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = array[i];
			gameObject.SendMessage("FadeToDay", fadeInToDaySpeed);
		}
	}

	public void Note(int which)
	{
		if (game.NoteCorrect(which, currentNote))
		{
			if (game.CurrentRoundDescription == EchoGame.RoundType.Normal)
			{
				ScoreManager.instance.Score += (int)(roundTypeScoreWeights.baseScore * roundTypeScoreWeights.normalRoundWeight * Skill);
			}
			else if (game.CurrentRoundDescription == EchoGame.RoundType.MixEm)
			{
				ScoreManager.instance.Score += (int)(roundTypeScoreWeights.baseScore * roundTypeScoreWeights.mixEmRoundWeight * Skill);
			}
			else if (game.CurrentRoundDescription == EchoGame.RoundType.Reversal)
			{
				ScoreManager.instance.Score += (int)(roundTypeScoreWeights.baseScore * roundTypeScoreWeights.reversalRoundWeight * Skill);
			}
			currentNote++;
			notesTotal++;
			if (currentNote >= game.SequenceLength)
			{
				inputResult = PlayerInputResult.Success;
			}
		}
		else
		{
			inputResult = PlayerInputResult.Wrong;
		}
	}

	public void InitSkillPreference()
	{
		Skill = PlayerPrefs.GetFloat(GameNameManager.instance.gameName + "Skill", 10f);
		winningStreak = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "WinningStreak", 0);
		losingStreak = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LosingStreak", 0);
	}

	public void UpdateSkillPreference()
	{
		PlayerPrefs.SetFloat(GameNameManager.instance.gameName + "Skill", Skill);
		PlayerPrefs.SetInt(GameNameManager.instance.gameName + "WinningStreak", winningStreak);
		PlayerPrefs.SetInt(GameNameManager.instance.gameName + "LosingStreak", losingStreak);
	}

	private IEnumerator Start()
	{
		return new <Start>__1(this, initialized: false);
	}

	private IEnumerator WaitForClickAtBeginning()
	{
		return new <WaitForClickAtBeginning>__2(this, initialized: false);
	}

	public void StopAttract()
	{
		StopCoroutine("Attract");
		StopCoroutine("WaitForClickAtBeginning");
	}

	public void StartAttract()
	{
		StopCoroutine("Attract");
		StartCoroutine("Attract");
		StartCoroutine("WaitForClickAtBeginning");
	}

	private IEnumerator Attract()
	{
		return new <Attract>__3(this, initialized: false);
	}

	private IEnumerator NewGameConfirmPressed()
	{
		return new <NewGameConfirmPressed>__4(this, initialized: false);
	}

	private IEnumerator InitiateNewGame()
	{
		return new <InitiateNewGame>__5(this, initialized: false);
	}

	private IEnumerator DoneNewGame()
	{
		return new <DoneNewGame>__6(this, initialized: false);
	}

	private IEnumerator MixEm()
	{
		return new <MixEm>__7(this, initialized: false);
	}

	private IEnumerator MixEmQuietly()
	{
		return new <MixEmQuietly>__8(this, initialized: false);
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	private IEnumerator DelayIntervalOrClick(float delay)
	{
		return new <DelayIntervalOrClick>__9(this, initialized: false, delay);
	}

	private IEnumerator PlayBackSequence()
	{
		return new <PlayBackSequence>__10(this, initialized: false);
	}

	private IEnumerator CheckSequence()
	{
		return new <CheckSequence>__11(this, initialized: false);
	}

	private IEnumerator PerformMiniGame(int goodMoveDelay)
	{
		return new <PerformMiniGame>__12(this, initialized: false, goodMoveDelay);
	}

	private IEnumerator PerformFinale()
	{
		return new <PerformFinale>__13(this, initialized: false);
	}

	private IEnumerator PerformRandomMiniGame()
	{
		return new <PerformRandomMiniGame>__14(this, initialized: false);
	}

	private IEnumerator PerformBreak()
	{
		return new <PerformBreak>__15(this, initialized: false);
	}

	private IEnumerator WaitUntilDoneCustom()
	{
		return new <WaitUntilDoneCustom>__16(this, initialized: false);
	}

	private IEnumerator PlayCustom(string name)
	{
		return new <PlayCustom>__17(this, initialized: false, name);
	}

	private IEnumerator PlayGame()
	{
		return new <PlayGame>__18(this, initialized: false);
	}

	private void PlayCheer()
	{
		int num = lastCrowdCheer;
		while (num == lastCrowdCheer && crowdCheerClips.Length > 1)
		{
			num = UnityEngine.Random.Range(0, crowdCheerClips.Length);
		}
		if (num == -1)
		{
			num = 0;
		}
		lastCrowdCheer = num;
		AudioSourcex.PlayClipAtTransform(crowdCheerClips[num], Camera.main.transform, 0.33f);
	}

	private void PlayAww()
	{
		int num = lastCrowdAww;
		while (num == lastCrowdAww && crowdAwwClips.Length > 1)
		{
			num = UnityEngine.Random.Range(0, crowdAwwClips.Length);
		}
		if (num == -1)
		{
			num = 0;
		}
		lastCrowdAww = num;
		AudioSourcex.PlayClipAtTransform(crowdAwwClips[num], Camera.main.transform, 0.33f);
	}
}
public class EchoUIManager : MonoBehaviour
{
	public class Options
	{
		public float soundVolume;

		public float musicVolume;

		public bool fullScreen;

		public Options()
		{
			soundVolume = AudioManager.instance.SoundVolume;
			musicVolume = AudioManager.instance.MusicVolume;
			fullScreen = Screen.fullScreen;
		}

		public void Activate()
		{
			Screen.fullScreen = fullScreen;
		}
	}

	public class NewGame
	{
		public bool canQuit;

		public void Activate()
		{
		}
	}

	private class <HighlightEndGameDialog>__19 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <HighlightEndGameDialog>__19(EchoUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 4:
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.newPersonalBest, 2f);
					$current = new WaitForSeconds(0.33f);
					$PC = 2;
					break;
				case 2:
					GUITextHighlight.Highlight(<>THIS.finalScore, 1.33f);
					$current = new WaitForSeconds(0.33f);
					$PC = 3;
					break;
				case 3:
					GUITextHighlight.Highlight(<>THIS.brainUsage, 2f);
					$current = new WaitForSeconds(1f);
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndDialogConfirm>__20 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EchoUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndDialogConfirm>__20(EchoUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					<>THIS.endGameDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					EchoManager.instance.StartAttract();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static EchoUIManager s_Instance;

	public DialogBoxHandler exitDialogBox;

	private States exitSavedStateBeforeDialog;

	public DialogBoxHandler optionsDialogBox;

	public GUIText soundVolumeText;

	public GUIText musicVolumeText;

	public ToggleButton fullScreenCheckbox;

	private Options savedOptions;

	private States optionsSavedStateBeforeDialog;

	public DialogBoxHandler newGameDialog;

	public GameObject quitText;

	public GameObject cancelText;

	private States newGameSavedStateBeforeDialog;

	public Transform graphContainer;

	public Transform graphPrefab;

	public NewGame newGamePreferences;

	public GameObject endGameSendToAFriend;

	public DialogBoxHandler endGameDialog;

	public GUIText newPersonalBest;

	public GUIText brainUsage;

	public GUIText stats;

	public GUIText finalScore;

	private States endGameSavedStateBeforeDialog;

	public static EchoUIManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(EchoUIManager)) as EchoUIManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one EchoUIManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	private void ExitButtonPressed()
	{
		exitSavedStateBeforeDialog = StateManager.instance.State;
		PauseManager.instance.SetPaused(on: true, pauseMusicToo: false);
		StateManager.instance.State = States.DialogBox;
		exitDialogBox.SetActive(isActive: true);
	}

	private void ExitDialogCancel()
	{
		exitDialogBox.SetActive(isActive: false);
		PauseManager.instance.SetPaused(on: false, pauseMusicToo: false);
		StateManager.instance.State = exitSavedStateBeforeDialog;
	}

	private void ExitDialogConfirm()
	{
		exitDialogBox.SetActive(isActive: false);
		Application.Quit();
	}

	private void OptionsButtonPressed()
	{
		savedOptions = new Options();
		optionsSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.DialogBox;
		optionsDialogBox.SetActive(isActive: true);
		UpdateOptionsJunk();
	}

	private void UpdateOptionsJunk()
	{
		OptionsUpdateAudioTexts();
		fullScreenCheckbox.selected = savedOptions.fullScreen;
		fullScreenCheckbox.UpdateAppearance();
	}

	private void OptionsDialogCancel()
	{
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsDialogConfirm()
	{
		savedOptions.Activate();
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsSendToFriendPressed()
	{
	}

	private void OptionsMusicDecrease()
	{
		AudioManager.instance.MusicVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsMusicIncrease()
	{
		AudioManager.instance.MusicVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundDecrease()
	{
		AudioManager.instance.SoundVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundIncrease()
	{
		AudioManager.instance.SoundVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsUpdateAudioTexts()
	{
		musicVolumeText.text = "Music Volume: " + AudioManager.instance.MusicVolumeInt * 10 + "%";
		soundVolumeText.text = "Sound Volume: " + AudioManager.instance.SoundVolumeInt * 10 + "%";
	}

	private void OptionsUseFullScreenPressed()
	{
		savedOptions.fullScreen = !savedOptions.fullScreen;
	}

	public void StartNewGameDialog(bool canQuit)
	{
		EchoManager.instance.StopAttract();
		newGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.NewGameDialog;
		newGameDialog.SetActive(isActive: true);
		quitText.active = canQuit;
		cancelText.active = !canQuit;
		newGamePreferences = new NewGame();
		newGamePreferences.canQuit = canQuit;
		foreach (Transform item in graphContainer)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		Transform transform2 = UnityEngine.Object.Instantiate(graphPrefab, graphContainer.position, graphContainer.rotation) as Transform;
		transform2.parent = graphContainer;
		transform2.localScale = Vector3.one;
	}

	public void StartNewGameDialog()
	{
		StartNewGameDialog(canQuit: false);
	}

	private void NewGameCancelPressed()
	{
		StateManager.instance.State = newGameSavedStateBeforeDialog;
		if (StateManager.instance.State == States.BetweenGames)
		{
			EchoManager.instance.StartAttract();
		}
		newGameDialog.SetActive(isActive: false);
		if (newGamePreferences.canQuit)
		{
			Application.Quit();
		}
	}

	private void NewGameConfirmPressed()
	{
		StateManager.instance.State = States.BlockingAnimation;
		newGameDialog.SetActive(isActive: false);
		newGamePreferences.Activate();
	}

	public void StartEndGameDialog()
	{
		endGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.EndGameDialog;
		endGameDialog.SetActive(isActive: true);
		if (Application.platform != RuntimePlatform.OSXEditor && Application.platform != RuntimePlatform.OSXPlayer)
		{
			endGameSendToAFriend.SetActiveRecursively(state: false);
		}
		stats.text = "Total Notes Echoed: " + EchoManager.instance.NotesTotal.ToString("N0") + "\nMix'ems: " + EchoManager.instance.MixEmsTotal.ToString("N0") + "\nReversals: " + EchoManager.instance.ReversalsTotal.ToString("N0");
		float lastBrainBonus = EchoManager.instance.lastBrainBonus;
		brainUsage.text = "Brain Usage: " + ((!(lastBrainBonus > 0f)) ? "-" : "+") + lastBrainBonus.ToString("N1") + "%";
		finalScore.text = "Final Score: " + ScoreManager.instance.Score.ToString("N0");
		string text = ((PlayerPrefs.GetInt(GameNameManager.instance.gameName + "WasBestScore", 0) != 1) ? ("Only " + (PlayerPrefs.GetInt(GameNameManager.instance.gameName + "BestScore") - PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LastScore")).ToString("N0") + " points\nfrom personal best!") : "New Personal Best!");
		newPersonalBest.guiText.text = text;
		StartCoroutine("HighlightEndGameDialog");
	}

	private IEnumerator HighlightEndGameDialog()
	{
		return new <HighlightEndGameDialog>__19(this, initialized: false);
	}

	private IEnumerator EndDialogConfirm()
	{
		return new <EndDialogConfirm>__20(this, initialized: false);
	}

	private void EndDialogCancel()
	{
		StopCoroutine("HighlightEndGameDialog");
		Application.Quit();
	}

	public void CloseDialogsForEndGame()
	{
		if (newGameDialog.Active)
		{
			NewGameCancelPressed();
		}
		if (optionsDialogBox.Active)
		{
			OptionsDialogCancel();
		}
		if (endGameDialog.Active)
		{
			EndDialogConfirm();
		}
	}
}
public class NightMaterialFader : MonoBehaviour
{
	private class <Start>__21 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NightMaterialFader <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__21(NightMaterialFader @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<>THIS.autosetDayColor)
					{
						$current = new WaitForSeconds(0.1f);
						$PC = 1;
						return true;
					}
					goto IL_00bd;
				case 1:
					{
						if ((bool)<>THIS.light)
						{
							<>THIS.dayColor = <>THIS.light.color;
						}
						if (<>THIS.renderer != null && <>THIS.renderer.material != null)
						{
							<>THIS.dayColor = <>THIS.renderer.material.GetColor(<>THIS.colorName);
						}
						goto IL_00bd;
					}
					IL_00bd:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <FadeToNight>__22 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NightMaterialFader <>THIS;

		internal float <22:timer>;

		internal float <p:speed>;

		internal Color <204:startColor>;

		internal Color <205:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <FadeToNight>__22(NightMaterialFader @this, bool initialized, float speed)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:speed> = speed;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<22:timer> = 0f;
					<204:startColor> = Color.black;
					<205:goalColor> = <>THIS.nightColor;
					if ((bool)<>THIS.light)
					{
						<204:startColor> = <>THIS.light.color;
					}
					if (<>THIS.renderer != null && <>THIS.renderer.material != null)
					{
						<204:startColor> = <>THIS.renderer.material.GetColor(<>THIS.colorName);
					}
					goto case 1;
				case 1:
					if (!(<22:timer> >= <p:speed>))
					{
						if ((bool)<>THIS.light)
						{
							<>THIS.light.color = Colorx.Slerp(<204:startColor>, <205:goalColor>, <22:timer> / <p:speed>);
						}
						if (<>THIS.renderer != null && <>THIS.renderer.material != null)
						{
							<>THIS.renderer.material.SetColor(<>THIS.colorName, Colorx.Slerp(<204:startColor>, <205:goalColor>, <22:timer> / <p:speed>));
						}
						<22:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					if ((bool)<>THIS.light)
					{
						<>THIS.light.color = <205:goalColor>;
					}
					if (<>THIS.renderer != null && <>THIS.renderer.material != null)
					{
						<>THIS.renderer.material.SetColor(<>THIS.colorName, Colorx.Slerp(<204:startColor>, <205:goalColor>, <22:timer> / <p:speed>));
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <FadeToDay>__23 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NightMaterialFader <>THIS;

		internal float <23:timer>;

		internal float <p:speed>;

		internal Color <206:startColor>;

		internal Color <207:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <FadeToDay>__23(NightMaterialFader @this, bool initialized, float speed)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:speed> = speed;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<23:timer> = 0f;
					<206:startColor> = Color.black;
					<207:goalColor> = <>THIS.dayColor;
					if ((bool)<>THIS.light)
					{
						<206:startColor> = <>THIS.light.color;
					}
					if (<>THIS.renderer != null && <>THIS.renderer.material != null)
					{
						<206:startColor> = <>THIS.renderer.material.GetColor(<>THIS.colorName);
					}
					goto case 1;
				case 1:
					if (!(<23:timer> >= <p:speed>))
					{
						if ((bool)<>THIS.light)
						{
							<>THIS.light.color = Colorx.Slerp(<206:startColor>, <207:goalColor>, <23:timer> / <p:speed>);
						}
						if (<>THIS.renderer != null && <>THIS.renderer.material != null)
						{
							<>THIS.renderer.material.SetColor(<>THIS.colorName, Colorx.Slerp(<206:startColor>, <207:goalColor>, <23:timer> / <p:speed>));
						}
						<23:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					if ((bool)<>THIS.light)
					{
						<>THIS.light.color = <207:goalColor>;
					}
					if (<>THIS.renderer != null && <>THIS.renderer.material != null)
					{
						<>THIS.renderer.material.SetColor(<>THIS.colorName, Colorx.Slerp(<206:startColor>, <207:goalColor>, <23:timer> / <p:speed>));
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Color dayColor;

	public Color nightColor;

	public bool autosetDayColor = true;

	public string colorName = "_Emission";

	private IEnumerator Start()
	{
		return new <Start>__21(this, initialized: false);
	}

	private IEnumerator FadeToNight(float speed)
	{
		return new <FadeToNight>__22(this, initialized: false, speed);
	}

	private IEnumerator FadeToDay(float speed)
	{
		return new <FadeToDay>__23(this, initialized: false, speed);
	}
}
public class PlanetRotation : MonoBehaviour
{
	public Vector3 rotVector;

	public float magnitude;

	public PlanetRotation()
	{
		ref Vector3 reference = ref rotVector;
		reference = new Vector3(1f, 0f, 0f);
		magnitude = 0.01f;
		base..ctor();
	}

	private void Update()
	{
		transform.Rotate(rotVector * (magnitude * Time.deltaTime));
	}
}
public class EncyclopediaWidget : MonoBehaviour
{
	public GUITextureFader overlay;

	public GUITextTyper title;

	public GUITextTyper body;

	public AudioClip[] clips;

	public int fallacyNumber;

	private void OnMouseEnter()
	{
		if (StateManager.instance.State == States.Playing)
		{
			overlay.Visible = true;
			overlay.audio.clip = clips[UnityEngine.Random.Range(0, clips.Length)];
			if (!overlay.audio.isPlaying)
			{
				overlay.audio.Play();
			}
			title.guiText.enabled = true;
			body.guiText.enabled = true;
			title.Text = FallacyData.instance.Fallacies[fallacyNumber].Name;
			body.Text = FallacyData.instance.Fallacies[fallacyNumber].Description;
			GUITextureHighlight.Highlight(GetComponent(typeof(GUITexture)) as GUITexture, 1.5f, -0.0001f);
			AudioManager.instance.PlayDialogActivateSound();
		}
	}

	private void OnMouseExit()
	{
		if (overlay.Visible)
		{
			AudioManager.instance.PlayDialogDeactivateSound();
		}
		overlay.Visible = false;
		title.guiText.enabled = false;
		body.guiText.enabled = false;
	}
}
public class FallacyButton : MonoBehaviour
{
	private class <Emit>__24 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyButton <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Emit>__24(FallacyButton @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.emitter.emit = true;
					$current = new WaitForSeconds(0.05f);
					$PC = 1;
					return true;
				case 1:
					<>THIS.emitter.emit = false;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public int answerNumber;

	public ParticleEmitter emitter;

	private bool inside = true;

	private void OnMouseUp()
	{
		if (inside)
		{
			PlayerPressed();
		}
		AudioManager.instance.PlayMouseDownSound();
	}

	private void OnMouseDown()
	{
		AudioManager.instance.PlayMouseDownSound();
		inside = true;
	}

	private void OnMouseExit()
	{
		inside = false;
	}

	private void PlayerPressed()
	{
		if (FallacyManager.instance.AwaitingInput && StateManager.instance.State == States.Playing)
		{
			FallacyManager.instance.ChoseAnswer(answerNumber);
			StartCoroutine("Emit");
		}
	}

	private IEnumerator Emit()
	{
		return new <Emit>__24(this, initialized: false);
	}

	private void Update()
	{
		if (StateManager.instance.State != States.Playing)
		{
			inside = false;
		}
	}
}
public class FallacyData : MonoBehaviour
{
	public class Fallacy
	{
		private static int nextNumber;

		private string name;

		private string description;

		private string displayName;

		private int number;

		public string Name => name;

		public string DisplayName => displayName;

		public string Description => description;

		public int Number => number;

		public Fallacy(string name, string description)
		{
			this.name = name.Replace("\n", " ");
			this.description = description;
			displayName = name;
			number = nextNumber;
			nextNumber++;
		}

		public override string ToString()
		{
			return "Fallacy: \"" + name + "\" Number: " + number;
		}
	}

	public class QuestionData
	{
		private string question;

		private string answer;

		private string[] wrongAnswers;

		public string Question => question;

		public string Answer => answer;

		public string[] WrongAnswers => wrongAnswers;

		public string[] RandomSetOfChoices
		{
			get
			{
				string[] array = new string[4];
				array[UnityEngine.Random.Range(0, 4)] = answer;
				string text = wrongAnswers[UnityEngine.Random.Range(0, wrongAnswers.Length)];
				string text2 = wrongAnswers[UnityEngine.Random.Range(0, wrongAnswers.Length)];
				string text3 = wrongAnswers[UnityEngine.Random.Range(0, wrongAnswers.Length)];
				int num = 0;
				while (text2 == text && num < 100000)
				{
					num++;
					text2 = wrongAnswers[UnityEngine.Random.Range(0, wrongAnswers.Length)];
				}
				num = 0;
				while ((text3 == text2 || text3 == text) && num < 100000)
				{
					num++;
					text3 = wrongAnswers[UnityEngine.Random.Range(0, wrongAnswers.Length)];
				}
				for (int i = 0; i < 4; i++)
				{
					if (array[i] == null)
					{
						array[i] = text;
						break;
					}
				}
				for (int j = 0; j < 4; j++)
				{
					if (array[j] == null)
					{
						array[j] = text2;
						break;
					}
				}
				for (int k = 0; k < 4; k++)
				{
					if (array[k] == null)
					{
						array[k] = text3;
						break;
					}
				}
				return array;
			}
		}

		public QuestionData(string question, string answer, string[] wrongAnswers)
		{
			this.question = question;
			this.answer = answer;
			this.wrongAnswers = wrongAnswers;
		}
	}

	public class Quiz
	{
		private static int nextNumber;

		private QuestionData[] questions;

		private string title;

		private int number;

		public QuestionData[] Questions => questions;

		public string Title => title;

		public int Number => number;

		public Quiz(QuestionData[] questions, string title)
		{
			this.questions = questions;
			number = nextNumber;
			this.title = title;
			nextNumber++;
		}
	}

	private static FallacyData s_Instance;

	private Fallacy[] fallacies;

	public GUIText errorText;

	private QuestionData[] sillies;

	private Quiz[] quizzes;

	private string introText;

	public static FallacyData instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(FallacyData)) as FallacyData;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one FallacyData in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public Fallacy[] Fallacies => fallacies;

	public string[] FallacyNames
	{
		get
		{
			string[] array = new string[fallacies.Length];
			for (int i = 0; i < fallacies.Length; i++)
			{
				array[i] = fallacies[i].Name;
			}
			return array;
		}
	}

	public QuestionData[] Sillies => sillies;

	public Quiz[] Quizzes => quizzes;

	public string IntroText => introText;

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	public string FindDisplayName(string name)
	{
		Fallacy[] array = Fallacies;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			Fallacy fallacy = array[i];
			if (name == fallacy.Name || name == fallacy.DisplayName)
			{
				return fallacy.DisplayName;
			}
		}
		return name;
	}

	private void LoadFallacies()
	{
		using StreamReader streamReader = File.OpenText(Application.dataPath + "/fallacy/fallacies.xml");
		string text = streamReader.ReadToEnd();
		text = text.Replace('\r', '\n');
		XmlTextReader xmlTextReader = new XmlTextReader(new StringReader(text));
		ArrayList arrayList = new ArrayList();
		string text2 = null;
		string text3 = null;
		string text4 = "";
		try
		{
			xmlTextReader.MoveToContent();
			while (xmlTextReader.Read())
			{
				switch (xmlTextReader.NodeType)
				{
				case XmlNodeType.Element:
					text4 = xmlTextReader.Name;
					break;
				case XmlNodeType.Text:
				{
					string text6 = text4;
					if (text6 != null)
					{
						text6 = string.IsInterned(text6);
						if ((object)text6 == "Description")
						{
							text3 = xmlTextReader.Value;
						}
						else if ((object)text6 == "Name")
						{
							text2 = xmlTextReader.Value;
						}
					}
					break;
				}
				case XmlNodeType.EndElement:
				{
					string text5 = xmlTextReader.Name;
					if (text5 == null)
					{
						break;
					}
					text5 = string.IsInterned(text5);
					if ((object)text5 == "Fallacy")
					{
						if (text2 != null && text3 != null)
						{
							arrayList.Add(new Fallacy(text2, text3));
							text2 = null;
							text3 = null;
						}
						else
						{
							UnityEngine.Debug.Log("Name or description null in fallacies.xml item!");
						}
					}
					break;
				}
				}
			}
		}
		finally
		{
			xmlTextReader?.Close();
		}
		fallacies = new Fallacy[arrayList.Count];
		for (int i = 0; i < arrayList.Count; i++)
		{
			fallacies[i] = arrayList[i] as Fallacy;
		}
	}

	private void LoadSillies()
	{
		using StreamReader streamReader = File.OpenText(Application.dataPath + "/fallacy/sillies.xml");
		string text = streamReader.ReadToEnd();
		text = text.Replace('\r', '\n');
		XmlTextReader xmlTextReader = new XmlTextReader(new StringReader(text));
		ArrayList arrayList = new ArrayList();
		string text2 = null;
		string text3 = null;
		ArrayList arrayList2 = new ArrayList();
		string text4 = "";
		try
		{
			xmlTextReader.MoveToContent();
			while (xmlTextReader.Read())
			{
				switch (xmlTextReader.NodeType)
				{
				case XmlNodeType.Element:
					text4 = xmlTextReader.Name;
					break;
				case XmlNodeType.Text:
				{
					string text6 = text4;
					if (text6 != null)
					{
						text6 = string.IsInterned(text6);
						if ((object)text6 == "Text")
						{
							text2 = xmlTextReader.Value;
						}
						else if ((object)text6 == "Answer")
						{
							text3 = xmlTextReader.Value;
						}
						else if ((object)text6 == "WrongAnswer")
						{
							arrayList2.Add(xmlTextReader.Value);
						}
					}
					break;
				}
				case XmlNodeType.EndElement:
				{
					string text5 = xmlTextReader.Name;
					if (text5 == null)
					{
						break;
					}
					text5 = string.IsInterned(text5);
					if ((object)text5 != "Question")
					{
						break;
					}
					if (text2 != null && text3 != null && arrayList2.Count >= 3)
					{
						string[] array = new string[arrayList2.Count];
						for (int i = 0; i < arrayList2.Count; i++)
						{
							array[i] = arrayList2[i] as string;
						}
						arrayList.Add(new QuestionData(text2, text3, array));
						text2 = null;
						text3 = null;
						arrayList2.Clear();
					}
					else
					{
						UnityEngine.Debug.Log("Question null, answer null, or wrong answer count less than 3 in sillies.xml item!");
					}
					break;
				}
				}
			}
		}
		finally
		{
			xmlTextReader?.Close();
		}
		sillies = new QuestionData[arrayList.Count];
		for (int j = 0; j < arrayList.Count; j++)
		{
			sillies[j] = arrayList[j] as QuestionData;
		}
	}

	private Quiz LoadQuiz(string path)
	{
		using StreamReader streamReader = File.OpenText(path);
		string text = streamReader.ReadToEnd();
		text = text.Replace('\r', '\n');
		XmlTextReader xmlTextReader = new XmlTextReader(new StringReader(text));
		ArrayList arrayList = new ArrayList();
		string text2 = null;
		string text3 = null;
		string title = "Test Your Fallacy Knowledge";
		ArrayList arrayList2 = new ArrayList();
		string text4 = "";
		try
		{
			xmlTextReader.MoveToContent();
			while (xmlTextReader.Read())
			{
				switch (xmlTextReader.NodeType)
				{
				case XmlNodeType.Element:
					text4 = xmlTextReader.Name;
					break;
				case XmlNodeType.Text:
				{
					string text6 = text4;
					if (text6 != null)
					{
						text6 = string.IsInterned(text6);
						if ((object)text6 == "Text")
						{
							text2 = xmlTextReader.Value;
						}
						else if ((object)text6 == "Answer")
						{
							text3 = xmlTextReader.Value;
						}
						else if ((object)text6 == "WrongAnswer")
						{
							arrayList2.Add(xmlTextReader.Value);
						}
						else if ((object)text6 == "Title")
						{
							title = xmlTextReader.Value;
						}
					}
					break;
				}
				case XmlNodeType.EndElement:
				{
					string text5 = xmlTextReader.Name;
					if (text5 == null)
					{
						break;
					}
					text5 = string.IsInterned(text5);
					if ((object)text5 != "Question")
					{
						break;
					}
					if (text2 != null && text3 != null)
					{
						string[] fallacyNames = FallacyNames;
						ArrayList arrayList3 = new ArrayList();
						for (int i = 0; i < fallacyNames.Length; i++)
						{
							if (fallacyNames[i] != text3)
							{
								arrayList3.Add(fallacyNames[i]);
							}
						}
						for (int j = 0; j < arrayList2.Count; j++)
						{
							if (fallacyNames[j] != text3)
							{
								arrayList3.Add(arrayList2[j]);
							}
						}
						string[] array = new string[arrayList3.Count];
						for (int k = 0; k < arrayList3.Count; k++)
						{
							array[k] = arrayList3[k] as string;
						}
						arrayList.Add(new QuestionData(text2, text3, array));
						text2 = null;
						text3 = null;
						arrayList2.Clear();
					}
					else
					{
						UnityEngine.Debug.Log("Question null or answer null in " + path + " item!");
					}
					break;
				}
				}
			}
		}
		finally
		{
			xmlTextReader?.Close();
		}
		QuestionData[] array2 = new QuestionData[arrayList.Count];
		for (int l = 0; l < arrayList.Count; l++)
		{
			array2[l] = arrayList[l] as QuestionData;
		}
		return new Quiz(array2, title);
	}

	private void LoadQuizzes()
	{
		int num = 0;
		ArrayList arrayList = new ArrayList();
		string path = Application.dataPath + "/fallacy/quiz" + (num + 1) + ".xml";
		while (File.Exists(path))
		{
			try
			{
				Quiz quiz = LoadQuiz(path);
				if (quiz != null)
				{
					arrayList.Add(quiz);
				}
			}
			catch (Exception ex)
			{
				errorText.text = Stringx.FormatString(ex.ToString(), 55);
			}
			num++;
			path = Application.dataPath + "/fallacy/quiz" + (num + 1) + ".xml";
		}
		quizzes = new Quiz[arrayList.Count];
		for (int i = 0; i < arrayList.Count; i++)
		{
			quizzes[i] = arrayList[i] as Quiz;
		}
	}

	private void LoadIntro()
	{
		using StreamReader streamReader = File.OpenText(Application.dataPath + "/fallacy/intro.txt");
		introText = streamReader.ReadToEnd();
		introText = introText.Replace('\r', '\n');
	}

	private void Awake()
	{
		LoadFallacies();
		LoadSillies();
		LoadQuizzes();
		LoadIntro();
	}
}
public class FallacyManager : MonoBehaviour
{
	public enum PlayerInputResult
	{
		Incomplete = 0,
		Wrong = 2,
		Success = 1
	}

	private class <Start>__25 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		internal int <208:hour>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__25(FallacyManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.CurrentQuestion = <>THIS.CurrentQuestion;
					<>THIS.questionDisplay.Text = FallacyData.instance.IntroText;
					StateManager.instance.State = States.BlockingAnimation;
					<>THIS.wizFly.gameObject.SetActiveRecursively(state: false);
					$current = new WaitForSeconds(0.05f);
					$PC = 1;
					break;
				case 1:
					AudioManager.instance.PlayTitleMusic(0.4f);
					goto case 2;
				case 2:
					if (SplashManager.instance.performing)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.wizFly.gameObject.SetActiveRecursively(state: true);
					<>THIS.wizFly.SendMessage("Fly", true);
					goto case 3;
				case 3:
					if (<>THIS.wizFly.m_IsFlying)
					{
						$current = 0;
						$PC = 3;
						break;
					}
					GUIBase.instance.StartCodeDialog();
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 4;
						break;
					}
					goto case 4;
				case 4:
					<208:hour> = DateTime.Now.Hour;
					if (<208:hour> > 0 && <208:hour> < 5)
					{
						CharacterManager.instance.PlayRandomWelcomeLate();
					}
					else if ((<208:hour> > 4) & (<208:hour> < 12))
					{
						CharacterManager.instance.PlayRandomWelcomeMorning();
					}
					else if ((<208:hour> > 11) & (<208:hour> < 17))
					{
						CharacterManager.instance.PlayRandomWelcomeAfternoon();
					}
					else
					{
						CharacterManager.instance.PlayRandomWelcomeEvening();
					}
					goto case 5;
				case 5:
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = 0;
						$PC = 5;
						break;
					}
					StateManager.instance.State = States.BetweenGames;
					<>THIS.StartCoroutine("WaitForClickAtBeginning");
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
				return;
			}
			$PC = -1;
		}
	}

	private class <WaitForClickAtBeginning>__26 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		internal GUILayer <209:guiLayer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <WaitForClickAtBeginning>__26(FallacyManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					<209:guiLayer> = Camera.main.GetComponent(typeof(GUILayer)) as GUILayer;
					if ((Input.anyKey || Input.GetMouseButton(0) || Input.GetMouseButton(2) || Input.GetMouseButton(3)) && <209:guiLayer>.HitTest(Input.mousePosition) == null)
					{
						FallacyUIManager.instance.CloseDialogsForEndGame();
						FallacyUIManager.instance.StartNewGameDialog(canQuit: false);
						$PC = -1;
						break;
					}
					$current = 0;
					$PC = 1;
					return true;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <NewGameConfirmPressed>__27 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <NewGameConfirmPressed>__27(FallacyManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("PlayGame");
					<>THIS.StopCoroutine("WaitForClickAtBeginning");
					CharacterManager.instance.PlayRandomNewGame();
					goto case 1;
				case 1:
					if (CharacterManager.instance.State == CharacterManager.States.newGame)
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <InitiateNewGame>__28 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		internal int <210:i>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <InitiateNewGame>__28(FallacyManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					AudioManager.instance.PlayGameMusic(5f);
					if (<>THIS.whaleIn)
					{
						<>THIS.whaleThing.gameObject.SendMessage("Fly", false);
						<>THIS.whaleIn = false;
					}
					<>THIS.newGameEffect.BroadcastMessage("Toggle", true);
					$current = new WaitForSeconds(0.75f);
					$PC = 1;
					break;
				case 1:
					<>THIS.newGameEffectOverlay.BroadcastMessage("SetVisible", true);
					$current = new WaitForSeconds(0.05f);
					$PC = 2;
					break;
				case 2:
					<>THIS.fireworksContainer.SendMessage("Toggle", false);
					<>THIS.FadeToDay();
					<>THIS.newGameEffectOverlay.BroadcastMessage("SetVisible", false);
					<>THIS.questionDisplay.Text = "";
					for (<210:i> = 0; <210:i> < <>THIS.buttons.Length; <210:i>++)
					{
						<>THIS.buttons[<210:i>].Text = "";
					}
					<>THIS.newGameZap.Play();
					<>THIS.newGameEffect.BroadcastMessage("Toggle", false);
					$current = new WaitForSeconds(1f);
					$PC = 3;
					break;
				case 3:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <DoneNewGame>__29 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DoneNewGame>__29(FallacyManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StartCoroutine("PlayGame");
					$current = 0;
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayIntervalOrClick>__30 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		internal float <30:timer>;

		internal float <p:delay>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayIntervalOrClick>__30(FallacyManager @this, bool initialized, float delay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:delay> = delay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<30:timer> = 0f;
					goto case 1;
				case 1:
					if (<30:timer> < <p:delay> && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						<30:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <WaitUntilDoneCustom>__31 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <WaitUntilDoneCustom>__31(FallacyManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (CharacterManager.instance.State == CharacterManager.States.custom)
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <PlayCustom>__32 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		internal string <p:name>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PlayCustom>__32(FallacyManager @this, bool initialized, string name)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:name> = name;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					CharacterManager.instance.PlayRandomAnimationUsingContainer(<p:name>);
					$current = <>THIS.StartCoroutine("WaitUntilDoneCustom");
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <PlayGame>__33 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyManager <>THIS;

		internal FallacyData.Quiz <211:quiz>;

		internal int <212:sillyQuestion>;

		internal bool <213:performedSilly>;

		internal bool <214:performingSilly>;

		internal bool <219:hasAced>;

		internal float <220:percentCorrect>;

		internal int <221:i>;

		internal FallacyData.QuestionData <215:question>;

		internal string[] <216:answerStrings>;

		internal int <217:i>;

		internal int <218:i>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PlayGame>__33(FallacyManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					ScoreManager.instance.Score = 0;
					StateManager.instance.State = States.Playing;
					CharacterManager.instance.silliesOn = false;
					<>THIS.correctAnswers = 0;
					<211:quiz> = FallacyData.instance.Quizzes[<>THIS.QuizSelection];
					<>THIS.totalQuestions = <211:quiz>.Questions.Length + 1;
					<>THIS.CurrentQuestion = 0;
					$current = <>THIS.StartCoroutine("PlayCustom", "Start");
					$PC = 1;
					break;
				case 1:
					<212:sillyQuestion> = UnityEngine.Random.Range(0, <>THIS.totalQuestions);
					<213:performedSilly> = false;
					<214:performingSilly> = false;
					<>THIS.CurrentQuestion = 0;
					goto IL_0465;
				case 2:
				{
					if (<>THIS.inputResult == PlayerInputResult.Incomplete)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					PlayerInputResult inputResult = <>THIS.inputResult;
					if (inputResult != PlayerInputResult.Success)
					{
						if (inputResult != PlayerInputResult.Wrong)
						{
							goto case 4;
						}
						<>THIS.PlayAww();
						GUITextHighlight.Highlight(<>THIS.questionTextObject, 2.5f);
						$current = <>THIS.StartCoroutine("PlayCustom", "Bad Move");
						$PC = 5;
						break;
					}
					if (!<214:performingSilly>)
					{
						<>THIS.correctAnswers++;
						ScoreManager.instance.Score += 10000;
						GUITextHighlight.Highlight(ScoreManager.instance.scoreTextObject, 1.5f);
					}
					<>THIS.PlayCheer();
					$current = new WaitForSeconds(0.2f);
					$PC = 3;
					break;
				}
				case 3:
					GUITextHighlight.Highlight(<>THIS.questionTextObject, 2.5f);
					$current = <>THIS.StartCoroutine("PlayCustom", "Good Move");
					$PC = 4;
					break;
				case 4:
				case 5:
					if (<214:performingSilly>)
					{
						$current = new WaitForSeconds(0.1f);
						$PC = 6;
						break;
					}
					goto IL_0452;
				case 6:
					<>THIS.whaleThing.gameObject.SendMessage("Fly", false);
					<>THIS.whaleIn = false;
					goto IL_0452;
				case 7:
				case 8:
				case 9:
					<>THIS.congratulationsText.gameObject.active = true;
					<>THIS.congratulationsText.text = ((<>THIS.correctAnswers <= 5) ? "" : "Congratulations!\n") + <>THIS.correctAnswers.ToString("N0") + ((<>THIS.correctAnswers != 1) ? " answers" : " answer") + " correct." + ((<>THIS.correctAnswers < <>THIS.totalQuestions) ? "" : "\nAced!");
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", true);
					if (<>THIS.correctAnswers >= <>THIS.totalQuestions)
					{
						<>THIS.PlayCheer();
					}
					if (<>THIS.correctAnswers == 0)
					{
						<>THIS.PlayAww();
					}
					$current = new WaitForSeconds(1.2f);
					$PC = 10;
					break;
				case 10:
					GUITextHighlight.Highlight(<>THIS.congratulationsText, 1.5f);
					$current = new WaitForSeconds(0.4f);
					$PC = 11;
					break;
				case 11:
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 2f);
					$PC = 12;
					break;
				case 12:
					<>THIS.congratulationsText.gameObject.SendMessage("Fly", false);
					$current = new WaitForSeconds(0.5f);
					$PC = 13;
					break;
				case 13:
					<>THIS.congratulationsText.gameObject.active = false;
					HighscoreManager.instance.AddScore();
					StateManager.instance.State = States.BetweenGames;
					FallacyUIManager.instance.StartEndGameDialog();
					<>THIS.questionDisplay.Text = FallacyData.instance.IntroText;
					for (<221:i> = 0; <221:i> < <>THIS.buttons.Length; <221:i>++)
					{
						<>THIS.buttons[<221:i>].Text = "";
					}
					$PC = -1;
					goto default;
				default:
					{
						return false;
					}
					IL_0465:
					if (<>THIS.CurrentQuestion < <>THIS.totalQuestions)
					{
						<214:performingSilly> = false;
						if (<>THIS.CurrentQuestion == <212:sillyQuestion>)
						{
							<215:question> = FallacyData.instance.Sillies[UnityEngine.Random.Range(0, FallacyData.instance.Sillies.Length)];
							<213:performedSilly> = true;
							<214:performingSilly> = true;
						}
						else if (<213:performedSilly>)
						{
							<215:question> = <211:quiz>.Questions[<>THIS.CurrentQuestion - 1];
						}
						else
						{
							<215:question> = <211:quiz>.Questions[<>THIS.CurrentQuestion];
						}
						<>THIS.questionDisplay.Text = <215:question>.Question;
						<216:answerStrings> = <215:question>.RandomSetOfChoices;
						for (<217:i> = 0; <217:i> < <>THIS.buttons.Length; <217:i>++)
						{
							<>THIS.buttons[<217:i>].Text = FallacyData.instance.FindDisplayName(<216:answerStrings>[<217:i>]);
						}
						<>THIS.inputResult = PlayerInputResult.Incomplete;
						<>THIS.awaitingInput = true;
						for (<218:i> = 0; <218:i> < 4; <218:i>++)
						{
							if (<215:question>.Answer == <216:answerStrings>[<218:i>])
							{
								<>THIS.correctAnswer = <218:i>;
							}
						}
						if (<214:performingSilly>)
						{
							<>THIS.whaleThing.Play();
							<>THIS.whaleThing.gameObject.SendMessage("Fly", true);
							<>THIS.whaleIn = true;
						}
						goto case 2;
					}
					<>THIS.CurrentQuestion = <>THIS.totalQuestions - 1;
					CharacterManager.instance.silliesOn = true;
					StateManager.instance.State = States.Won;
					FallacyUIManager.instance.CloseDialogsForEndGame();
					AudioManager.instance.PlayTitleMusic(0.1f);
					<>THIS.fireworksContainer.SendMessage("Toggle", true);
					<>THIS.FadeToNight();
					<219:hasAced> = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "Quiz" + <>THIS.quizSelection + "Aced") == 1;
					<>THIS.totalQuestions--;
					<>THIS.lastBrainBonus = 1E-05f;
					if (!<219:hasAced> && <>THIS.correctAnswers >= <>THIS.totalQuestions)
					{
						<>THIS.lastBrainBonus = 5f;
						BrainManager.instance.BrainUsage += <>THIS.lastBrainBonus;
						PlayerPrefs.SetInt(GameNameManager.instance.gameName + "Quiz" + <>THIS.quizSelection + "Aced", 1);
					}
					<220:percentCorrect> = (float)<>THIS.correctAnswers / (float)<>THIS.totalQuestions * 100f;
					if (<220:percentCorrect> > 70f)
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "End Game - Good");
						$PC = 7;
					}
					else if (<220:percentCorrect> <= 70f && <220:percentCorrect> > 30f)
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "End Game - Indifferent");
						$PC = 8;
					}
					else
					{
						$current = <>THIS.StartCoroutine("PlayCustom", "End Game - Bad");
						$PC = 9;
					}
					break;
					IL_0452:
					<>THIS.CurrentQuestion++;
					goto IL_0465;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
			case 9:
			case 10:
			case 11:
			case 12:
			case 13:
				return;
			}
			$PC = -1;
		}
	}

	private static FallacyManager s_Instance;

	public FlyInAndOut wizFly;

	public GUIText congratulationsText;

	public GameObject newGameEffect;

	public GameObject newGameEffectOverlay;

	public AudioCrumb newGameZap;

	public float lastBrainBonus;

	private int quizSelection;

	private int correctAnswers;

	private int correctAnswer = -1;

	private bool awaitingInput;

	private PlayerInputResult inputResult;

	private int totalQuestions;

	public GUIText questionTextObject;

	private int currentQuestion = -1;

	public TextMeshTyper[] buttons;

	public TextMeshTyper questionDisplay;

	public AudioClip[] crowdCheerClips;

	public AudioClip[] crowdAwwClips;

	private int lastCrowdCheer = -1;

	private int lastCrowdAww = -1;

	public AudioSource whaleThing;

	private bool whaleIn;

	public GameObject[] nightObjects;

	public float fadeOutToNightSpeed = 3f;

	public float fadeInToDaySpeed = 1f;

	public GameObject fireworksContainer;

	public static FallacyManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(FallacyManager)) as FallacyManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one FallacyManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int QuizSelection
	{
		get
		{
			return quizSelection;
		}
		set
		{
			quizSelection = value;
		}
	}

	public int CorrectAnswers => correctAnswers;

	public bool AwaitingInput => awaitingInput;

	public int TotalQuestions => totalQuestions;

	public int CurrentQuestion
	{
		get
		{
			return currentQuestion;
		}
		set
		{
			currentQuestion = value;
			questionTextObject.text = "Question: " + (currentQuestion + 1).ToString("N0") + "/" + totalQuestions.ToString("N0");
		}
	}

	private IEnumerator Start()
	{
		return new <Start>__25(this, initialized: false);
	}

	private IEnumerator WaitForClickAtBeginning()
	{
		return new <WaitForClickAtBeginning>__26(this, initialized: false);
	}

	public void StopAttract()
	{
		StopCoroutine("WaitForClickAtBeginning");
	}

	private IEnumerator NewGameConfirmPressed()
	{
		return new <NewGameConfirmPressed>__27(this, initialized: false);
	}

	private void FadeToNight()
	{
		GameObject[] array = nightObjects;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = array[i];
			gameObject.SendMessage("FadeToNight", fadeOutToNightSpeed);
		}
	}

	private void FadeToDay()
	{
		GameObject[] array = nightObjects;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = array[i];
			gameObject.SendMessage("FadeToDay", fadeInToDaySpeed);
		}
	}

	private IEnumerator InitiateNewGame()
	{
		return new <InitiateNewGame>__28(this, initialized: false);
	}

	private IEnumerator DoneNewGame()
	{
		return new <DoneNewGame>__29(this, initialized: false);
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	private IEnumerator DelayIntervalOrClick(float delay)
	{
		return new <DelayIntervalOrClick>__30(this, initialized: false, delay);
	}

	private IEnumerator WaitUntilDoneCustom()
	{
		return new <WaitUntilDoneCustom>__31(this, initialized: false);
	}

	private IEnumerator PlayCustom(string name)
	{
		return new <PlayCustom>__32(this, initialized: false, name);
	}

	public void ChoseAnswer(int answerNumber)
	{
		if (answerNumber == correctAnswer)
		{
			inputResult = PlayerInputResult.Success;
		}
		else
		{
			inputResult = PlayerInputResult.Wrong;
		}
		awaitingInput = false;
	}

	private IEnumerator PlayGame()
	{
		return new <PlayGame>__33(this, initialized: false);
	}

	private void PlayCheer()
	{
		int num = lastCrowdCheer;
		while (num == lastCrowdCheer && crowdCheerClips.Length > 1)
		{
			num = UnityEngine.Random.Range(0, crowdCheerClips.Length);
		}
		if (num == -1)
		{
			num = 0;
		}
		lastCrowdCheer = num;
		AudioSourcex.PlayClipAtTransform(crowdCheerClips[num], Camera.main.transform, 0.33f);
	}

	private void PlayAww()
	{
		int num = lastCrowdAww;
		while (num == lastCrowdAww && crowdAwwClips.Length > 1)
		{
			num = UnityEngine.Random.Range(0, crowdAwwClips.Length);
		}
		if (num == -1)
		{
			num = 0;
		}
		lastCrowdAww = num;
		AudioSourcex.PlayClipAtTransform(crowdAwwClips[num], Camera.main.transform, 0.33f);
	}
}
public class FallacyUIManager : MonoBehaviour
{
	public class Options
	{
		public float soundVolume;

		public float musicVolume;

		public bool fullScreen;

		public Options()
		{
			soundVolume = AudioManager.instance.SoundVolume;
			musicVolume = AudioManager.instance.MusicVolume;
			fullScreen = Screen.fullScreen;
		}

		public void Activate()
		{
			Screen.fullScreen = fullScreen;
		}
	}

	public class NewGame
	{
		public bool canQuit;

		public int quizSelection;

		public NewGame()
		{
			quizSelection = Mathf.Clamp(PlayerPrefs.GetInt(GameNameManager.instance.gameName + "QuizSelection"), 0, FallacyData.instance.Quizzes.Length - 1);
		}

		public void Activate()
		{
			FallacyManager.instance.QuizSelection = quizSelection;
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "QuizSelection", quizSelection);
		}
	}

	private class <HighlightEndGameDialog>__34 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <HighlightEndGameDialog>__34(FallacyUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 4:
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.newPersonalBest, 2f);
					$current = new WaitForSeconds(0.33f);
					$PC = 2;
					break;
				case 2:
					GUITextHighlight.Highlight(<>THIS.finalScore, 1.33f);
					$current = new WaitForSeconds(0.33f);
					$PC = 3;
					break;
				case 3:
					GUITextHighlight.Highlight(<>THIS.brainUsage, 2f);
					$current = new WaitForSeconds(1f);
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndDialogConfirm>__35 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FallacyUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndDialogConfirm>__35(FallacyUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					<>THIS.endGameDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static FallacyUIManager s_Instance;

	public DialogBoxHandler exitDialogBox;

	private States exitSavedStateBeforeDialog;

	public DialogBoxHandler optionsDialogBox;

	public GUIText soundVolumeText;

	public GUIText musicVolumeText;

	public ToggleButton fullScreenCheckbox;

	private Options savedOptions;

	private States optionsSavedStateBeforeDialog;

	public DialogBoxHandler newGameDialog;

	public GameObject quitText;

	public GameObject cancelText;

	private States newGameSavedStateBeforeDialog;

	public Transform graphContainer;

	public Transform graphPrefab;

	public GUIText acedQuizzes;

	public GUIText quizSelectionText;

	public NewGame newGamePreferences;

	public GameObject endGameSendToAFriend;

	public DialogBoxHandler endGameDialog;

	public GUIText newPersonalBest;

	public GUIText brainUsage;

	public GUIText stats;

	public GUIText finalScore;

	private States endGameSavedStateBeforeDialog;

	public static FallacyUIManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(FallacyUIManager)) as FallacyUIManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one FallacyUIManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	private void ExitButtonPressed()
	{
		exitSavedStateBeforeDialog = StateManager.instance.State;
		PauseManager.instance.SetPaused(on: true, pauseMusicToo: false);
		StateManager.instance.State = States.DialogBox;
		exitDialogBox.SetActive(isActive: true);
	}

	private void ExitDialogCancel()
	{
		exitDialogBox.SetActive(isActive: false);
		PauseManager.instance.SetPaused(on: false, pauseMusicToo: false);
		StateManager.instance.State = exitSavedStateBeforeDialog;
	}

	private void ExitDialogConfirm()
	{
		exitDialogBox.SetActive(isActive: false);
		Application.Quit();
	}

	private void OptionsButtonPressed()
	{
		savedOptions = new Options();
		optionsSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.DialogBox;
		optionsDialogBox.SetActive(isActive: true);
		UpdateOptionsJunk();
	}

	private void UpdateOptionsJunk()
	{
		OptionsUpdateAudioTexts();
		fullScreenCheckbox.selected = savedOptions.fullScreen;
		fullScreenCheckbox.UpdateAppearance();
	}

	private void OptionsDialogCancel()
	{
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsDialogConfirm()
	{
		savedOptions.Activate();
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsSendToFriendPressed()
	{
	}

	private void OptionsMusicDecrease()
	{
		AudioManager.instance.MusicVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsMusicIncrease()
	{
		AudioManager.instance.MusicVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundDecrease()
	{
		AudioManager.instance.SoundVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundIncrease()
	{
		AudioManager.instance.SoundVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsUpdateAudioTexts()
	{
		musicVolumeText.text = "Music Volume: " + AudioManager.instance.MusicVolumeInt * 10 + "%";
		soundVolumeText.text = "Sound Volume: " + AudioManager.instance.SoundVolumeInt * 10 + "%";
	}

	private void OptionsUseFullScreenPressed()
	{
		savedOptions.fullScreen = !savedOptions.fullScreen;
	}

	public void StartNewGameDialog(bool canQuit)
	{
		newGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.NewGameDialog;
		newGameDialog.SetActive(isActive: true);
		quitText.active = canQuit;
		cancelText.active = !canQuit;
		newGamePreferences = new NewGame();
		newGamePreferences.canQuit = canQuit;
		foreach (Transform item in graphContainer)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		Transform transform2 = UnityEngine.Object.Instantiate(graphPrefab, graphContainer.position, graphContainer.rotation) as Transform;
		transform2.parent = graphContainer;
		transform2.localScale = Vector3.one;
		UpdateNewGameText();
		UpdateAcedQuizzesText();
		FallacyManager.instance.StopAttract();
	}

	public void StartNewGameDialog()
	{
		StartNewGameDialog(canQuit: false);
	}

	private void NewGameCancelPressed()
	{
		StateManager.instance.State = newGameSavedStateBeforeDialog;
		newGameDialog.SetActive(isActive: false);
		if (newGamePreferences.canQuit)
		{
			Application.Quit();
		}
	}

	private void NewGameConfirmPressed()
	{
		StateManager.instance.State = States.BlockingAnimation;
		newGameDialog.SetActive(isActive: false);
		newGamePreferences.Activate();
	}

	private void NewGameNextQuizPressed()
	{
		newGamePreferences.quizSelection++;
		if (newGamePreferences.quizSelection >= FallacyData.instance.Quizzes.Length)
		{
			newGamePreferences.quizSelection = 0;
		}
		UpdateNewGameText();
	}

	private void NewGamePreviousQuizPressed()
	{
		newGamePreferences.quizSelection--;
		if (newGamePreferences.quizSelection < 0)
		{
			newGamePreferences.quizSelection = FallacyData.instance.Quizzes.Length - 1;
		}
		UpdateNewGameText();
	}

	private void UpdateAcedQuizzesText()
	{
		acedQuizzes.text = "Quizzes Aced: ";
		int num = 0;
		for (int i = 0; i < FallacyData.instance.Quizzes.Length; i++)
		{
			if (PlayerPrefs.GetInt(GameNameManager.instance.gameName + "Quiz" + i + "Aced") == 1)
			{
				if (num != 0)
				{
					acedQuizzes.text += ", ";
				}
				if (num == 9)
				{
					acedQuizzes.text += "\n  ";
				}
				acedQuizzes.text += (i + 1).ToString("N0");
				num++;
			}
		}
		if (num == 0)
		{
			acedQuizzes.text = "Quizzes Aced: None Yet!";
		}
	}

	private void UpdateNewGameText()
	{
		quizSelectionText.text = "#" + (newGamePreferences.quizSelection + 1).ToString("N0") + ": " + FallacyData.instance.Quizzes[newGamePreferences.quizSelection].Title;
	}

	public void StartEndGameDialog()
	{
		endGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.EndGameDialog;
		endGameDialog.SetActive(isActive: true);
		if (Application.platform != RuntimePlatform.OSXEditor && Application.platform != RuntimePlatform.OSXPlayer)
		{
			endGameSendToAFriend.SetActiveRecursively(state: false);
		}
		stats.text = "Quiz Number: " + (FallacyManager.instance.QuizSelection + 1) + "\nCorrect: " + FallacyManager.instance.CorrectAnswers + "/" + FallacyManager.instance.TotalQuestions;
		float lastBrainBonus = FallacyManager.instance.lastBrainBonus;
		brainUsage.text = "Brain Usage: " + ((!(lastBrainBonus > 0f)) ? "-" : "+") + lastBrainBonus.ToString("N1") + "%";
		finalScore.text = "Final Score: " + ScoreManager.instance.Score.ToString("N0");
		string text;
		if (FallacyManager.instance.CorrectAnswers == FallacyManager.instance.TotalQuestions)
		{
			text = "Aced!";
		}
		else
		{
			text = ((PlayerPrefs.GetInt(GameNameManager.instance.gameName + "WasBestScore", 0) != 1) ? ("Only " + (PlayerPrefs.GetInt(GameNameManager.instance.gameName + "BestScore") - PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LastScore")).ToString("N0") + " points\nfrom personal best!") : "New Personal Best!");
		}
		newPersonalBest.guiText.text = text;
		StartCoroutine("HighlightEndGameDialog");
	}

	private IEnumerator HighlightEndGameDialog()
	{
		return new <HighlightEndGameDialog>__34(this, initialized: false);
	}

	private IEnumerator EndDialogConfirm()
	{
		return new <EndDialogConfirm>__35(this, initialized: false);
	}

	private void EndDialogCancel()
	{
		StopCoroutine("HighlightEndGameDialog");
		Application.Quit();
	}

	public void CloseDialogsForEndGame()
	{
		if (newGameDialog.Active)
		{
			NewGameCancelPressed();
		}
		if (optionsDialogBox.Active)
		{
			OptionsDialogCancel();
		}
		if (endGameDialog.Active)
		{
			EndDialogConfirm();
		}
	}
}
[RequireComponent(typeof(GUIText))]
public class GUITextTyper : MonoBehaviour
{
	private class <Type>__36 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextTyper <>THIS;

		internal int <222:intLetters>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Type>__36(GUITextTyper @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if ((int)<>THIS.letters < <>THIS.text.Length)
					{
						<>THIS.letters += <>THIS.lettersPerSecondToFillIn * Time.deltaTime;
						<222:intLetters> = (int)<>THIS.letters;
						if (<222:intLetters> > <>THIS.text.Length)
						{
							<222:intLetters> = <>THIS.text.Length;
						}
						<>THIS.guiText.text = <>THIS.text.Substring(0, <222:intLetters>);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.guiText.text = <>THIS.text;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float lettersPerSecondToFillIn = 60f;

	private string text;

	private float letters;

	public string Text
	{
		get
		{
			return text;
		}
		set
		{
			text = value;
			guiText.text = "";
			letters = 0f;
			StopCoroutine("Type");
			StartCoroutine("Type");
		}
	}

	private IEnumerator Type()
	{
		return new <Type>__36(this, initialized: false);
	}
}
[RequireComponent(typeof(TextMesh))]
public class TextMeshTyper : MonoBehaviour
{
	private class <Type>__37 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal TextMeshTyper <>THIS;

		internal int <223:intLetters>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Type>__37(TextMeshTyper @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<>THIS.text == null)
					{
						$PC = -1;
						break;
					}
					goto case 1;
				case 1:
					if ((int)<>THIS.letters < <>THIS.text.Length)
					{
						<>THIS.letters += <>THIS.lettersPerSecondToFillIn * Time.deltaTime;
						<223:intLetters> = (int)<>THIS.letters;
						if (<223:intLetters> > <>THIS.text.Length)
						{
							<223:intLetters> = <>THIS.text.Length;
						}
						<>THIS.textMesh.text = <>THIS.text.Substring(0, <223:intLetters>);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.textMesh.text = <>THIS.text;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float lettersPerSecondToFillIn = 60f;

	private string text;

	private float letters;

	private TextMesh textMesh;

	public string Text
	{
		get
		{
			return text;
		}
		set
		{
			text = value;
			textMesh.text = "";
			letters = 0f;
			StopCoroutine("Type");
			StartCoroutine("Type");
		}
	}

	private void Awake()
	{
		textMesh = GetComponent(typeof(TextMesh)) as TextMesh;
	}

	private IEnumerator Type()
	{
		return new <Type>__37(this, initialized: false);
	}
}
public class NovaSweeperBackground : MonoBehaviour
{
	private static NovaSweeperBackground s_Instance;

	public string[] backgroundDescriptions;

	public Texture2D[] backgroundImages;

	public static NovaSweeperBackground instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(NovaSweeperBackground)) as NovaSweeperBackground;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one NovaSweeperBackground in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}
}
public class NovaSweeperBoard : MonoBehaviour
{
	public struct Point(int row, int col)
	{
		public int row = row;

		public int col = col;
	}

	public class Tile
	{
		public bool hasNova;

		public bool revealed;

		public bool flagged;

		public bool unsured;

		public bool depressed;

		public int adjacentNovas;

		public Tile(bool hasNova, bool revealed)
		{
			this.hasNova = hasNova;
			this.revealed = revealed;
		}

		public override string ToString()
		{
			if (revealed)
			{
				if (adjacentNovas == -1)
				{
					return ">";
				}
				return adjacentNovas switch
				{
					0 => "0", 
					1 => "1", 
					2 => "2", 
					3 => "3", 
					4 => "4", 
					5 => "5", 
					6 => "6", 
					7 => "7", 
					8 => "8", 
					9 => "9", 
					_ => "9", 
				};
			}
			if (flagged)
			{
				return ";";
			}
			if (unsured)
			{
				return "<";
			}
			return ":";
		}
	}

	private enum Action
	{
		Cycle = 5,
		Flag = 3,
		Reveal = 1,
		TurnOffCursors = 2,
		Nothing = 0,
		Unsure = 4
	}

	private class <Lose>__38 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperBoard <>THIS;

		internal Transform <38:nova>;

		internal float <224:time>;

		internal float <225:speed>;

		internal Color <226:startColor>;

		internal Color <227:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Lose>__38(NovaSweeperBoard @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<38:nova> = UnityEngine.Object.Instantiate(<>THIS.novaPrefab, <>THIS.WorldPositionOfTile(<>THIS.srow, <>THIS.scol), Quaternion.identity) as Transform;
					<38:nova>.parent = <>THIS.transform;
					<224:time> = 0f;
					<225:speed> = 0.4f;
					<226:startColor> = <>THIS.boardText.font.material.GetColor("_Emission");
					ref Color reference = ref <227:goalColor>;
					reference = new Color(0.085f, 0.085f, 0.085f, 0f);
					goto case 1;
				}
				case 1:
					if (!(<224:time> >= <225:speed>))
					{
						<>THIS.boardText.font.material.SetColor("_Emission", Color.Lerp(<226:startColor>, <227:goalColor>, <224:time> / <225:speed>));
						<224:time> += Time.deltaTime;
						$current = 0;
						$PC = 1;
					}
					else
					{
						<>THIS.boardText.font.material.SetColor("_Emission", <227:goalColor>);
						$current = new WaitForSeconds(0.45f);
						$PC = 2;
					}
					break;
				case 2:
					<>THIS.RevealNovas();
					$current = new WaitForSeconds(3f);
					$PC = 3;
					break;
				case 3:
					<224:time> = 0f;
					<225:speed> = 1.5f;
					<38:nova>.BroadcastMessage("Toggle", false);
					goto case 4;
				case 4:
					if (!(<224:time> >= <225:speed>))
					{
						<>THIS.boardText.font.material.SetColor("_Emission", Color.Lerp(<227:goalColor>, <226:startColor>, <224:time> / <225:speed>));
						<224:time> += Time.deltaTime;
						$current = 0;
						$PC = 4;
						break;
					}
					<>THIS.boardText.font.material.SetColor("_Emission", <226:startColor>);
					UnityEngine.Object.Destroy(<38:nova>.gameObject, 5f);
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <Win>__39 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperBoard <>THIS;

		internal float <39:time>;

		internal float <228:speed>;

		internal Color <229:startColor>;

		internal Color <230:goalColor>;

		internal Color <231:backgroundStartColor>;

		internal Color <232:backgroundGoalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Win>__39(NovaSweeperBoard @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<39:time> = 0f;
					<228:speed> = 2f;
					<229:startColor> = <>THIS.boardText.font.material.color;
					ref Color reference = ref <230:goalColor>;
					reference = new Color(0f, 0f, 0f, 0f);
					<231:backgroundStartColor> = <>THIS.backgroundDescriptionMaterial.color;
					ref Color reference2 = ref <232:backgroundGoalColor>;
					reference2 = new Color(0f, 0f, 0f, 1f);
					goto case 1;
				}
				case 1:
					if (!(<39:time> >= <228:speed>))
					{
						<>THIS.boardText.font.material.color = Color.Lerp(<229:startColor>, <230:goalColor>, <39:time> / <228:speed>);
						<>THIS.backgroundDescriptionMaterial.color = Color.Lerp(<231:backgroundStartColor>, <232:backgroundGoalColor>, <39:time> / <228:speed>);
						<39:time> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.boardText.font.material.color = <230:goalColor>;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Transform novaPrefab;

	public AudioClip scratchSound;

	public float scratchVolume;

	public Transform debris;

	public AudioCrumb debrisCrumb;

	private Transform upperRightCorner;

	private Transform lowerLeftCorner;

	private TextMesh boardText;

	private int boardSize = 9;

	private int totalNovas = 10;

	private int srow;

	private int scol;

	private Vector3 lastMousePosition;

	private Tile[,] tiles;

	private bool boardCreated;

	private int unsureCount;

	public Material backgroundDescriptionMaterial;

	public TextMesh backgroundDescription;

	public Renderer backgroundImage;

	private int GetAdjacentNovasCount(int row, int col)
	{
		if (tiles[row, col].hasNova)
		{
			return -1;
		}
		int num = 0;
		if (row > 0 && tiles[row - 1, col].hasNova)
		{
			num++;
		}
		if (row > 0 && col > 0 && tiles[row - 1, col - 1].hasNova)
		{
			num++;
		}
		if (row > 0 && col < boardSize - 1 && tiles[row - 1, col + 1].hasNova)
		{
			num++;
		}
		if (col > 0 && tiles[row, col - 1].hasNova)
		{
			num++;
		}
		if (col > 0 && row < boardSize - 1 && tiles[row + 1, col - 1].hasNova)
		{
			num++;
		}
		if (row < boardSize - 1 && tiles[row + 1, col].hasNova)
		{
			num++;
		}
		if (row < boardSize - 1 && col < boardSize - 1 && tiles[row + 1, col + 1].hasNova)
		{
			num++;
		}
		if (col < boardSize - 1 && tiles[row, col + 1].hasNova)
		{
			num++;
		}
		return num;
	}

	private void SetupDifficulty()
	{
		switch (NovaSweeperManager.instance.difficulty)
		{
		case NovaSweeperManager.Difficulty.Satellite:
			boardSize = 9;
			totalNovas = 10;
			break;
		case NovaSweeperManager.Difficulty.Moon:
			boardSize = 14;
			totalNovas = 30;
			break;
		case NovaSweeperManager.Difficulty.Lunatic:
			boardSize = 20;
			totalNovas = 85;
			break;
		}
		upperRightCorner = transform.Find("Upper Right Corner");
		lowerLeftCorner = transform.Find("Lower Left Corner");
		boardText = transform.Find("Text").GetComponent(typeof(TextMesh)) as TextMesh;
	}

	private void Start()
	{
		SetupDifficulty();
		NovaSweeperManager.instance.Supernovas = totalNovas;
		boardText.text = GetBoardString();
		Material material = boardText.font.material;
		Color color = new Color(0f, 0f, 0f, 1f);
		material.color = color;
		Material material2 = boardText.font.material;
		Color color2 = new Color(0.5f, 0.5f, 0.5f, 0f);
		material2.SetColor("_Emission", color2);
		int num = -1;
		int num2 = GameNameManager.GetInt("LastImage", -1);
		do
		{
			num = UnityEngine.Random.Range(0, NovaSweeperBackground.instance.backgroundImages.Length);
		}
		while (num == num2);
		GameNameManager.SetInt("LastImage", num);
		backgroundDescription.text = NovaSweeperBackground.instance.backgroundDescriptions[num];
		backgroundImage.material.mainTexture = NovaSweeperBackground.instance.backgroundImages[num];
		Material material3 = backgroundDescriptionMaterial;
		Color color3 = new Color(0f, 0f, 0f, 0f);
		material3.color = color3;
		Material material4 = backgroundDescriptionMaterial;
		Color color4 = new Color(0.5f, 0.5f, 0.5f, 0f);
		material4.SetColor("_Emission", color4);
	}

	private void CreateBoard(Point safePoint)
	{
		tiles = new Tile[boardSize, boardSize];
		Point[] array = new Point[totalNovas];
		for (int i = 0; i < totalNovas; i++)
		{
			int num = -1;
			int num2 = -1;
			bool flag = false;
			while (!flag)
			{
				num = UnityEngine.Random.Range(0, boardSize);
				num2 = UnityEngine.Random.Range(0, boardSize);
				if ((num == safePoint.row && num2 == safePoint.col) || (num == safePoint.row - 1 && num2 == safePoint.col - 1) || (num == safePoint.row - 1 && num2 == safePoint.col) || (num == safePoint.row - 1 && num2 == safePoint.col + 1) || (num == safePoint.row && num2 == safePoint.col - 1) || (num == safePoint.row && num2 == safePoint.col + 1) || (num == safePoint.row + 1 && num2 == safePoint.col - 1) || (num == safePoint.row + 1 && num2 == safePoint.col) || (num == safePoint.row + 1 && num2 == safePoint.col + 1))
				{
					continue;
				}
				flag = true;
				for (int j = 0; j < i; j++)
				{
					if (array[j].row == num && array[j].col == num2)
					{
						flag = false;
					}
				}
			}
			ref Point reference = ref array[i];
			reference = new Point(num, num2);
		}
		for (int k = 0; k < boardSize; k++)
		{
			for (int l = 0; l < boardSize; l++)
			{
				if (safePoint.row == k && safePoint.col == l)
				{
					tiles[k, l] = new Tile(hasNova: false, revealed: false);
					continue;
				}
				bool hasNova = false;
				Point[] array2 = array;
				int num3 = array2.Length;
				for (int m = 0; m < num3; m++)
				{
					Point point = array2[m];
					if (point.row == k && point.col == l)
					{
						hasNova = true;
					}
				}
				tiles[k, l] = new Tile(hasNova, revealed: false);
			}
		}
		for (int n = 0; n < boardSize; n++)
		{
			for (int num4 = 0; num4 < boardSize; num4++)
			{
				tiles[n, num4].adjacentNovas = GetAdjacentNovasCount(n, num4);
			}
		}
		Reveal(safePoint.row, safePoint.col);
		boardCreated = true;
	}

	private bool WithinBoard(int row, int col)
	{
		return row >= 0 && row <= boardSize - 1 && col >= 0 && col <= boardSize - 1;
	}

	private bool ModifierHeld()
	{
		return Input.GetKey("left shift") || Input.GetKey("right shift") || Input.GetKey("left ctrl") || Input.GetKey("right ctrl") || Input.GetKey("left cmd") || Input.GetKey("right cmd") || Input.GetKey("left alt") || Input.GetKey("right alt") || Input.GetKey("[0]") || Input.GetKey("space");
	}

	private void Update()
	{
		if (StateManager.instance.State != States.Playing)
		{
			return;
		}
		HandleMouseMovement();
		Action action = Action.Nothing;
		if (Input.GetMouseButtonDown(0) && !ModifierHeld())
		{
			if (WithinBoard(srow, scol))
			{
				if (!boardCreated || !tiles[srow, scol].revealed)
				{
					action = (NovaSweeperManager.instance.FlagCursorOn ? Action.Flag : ((!NovaSweeperManager.instance.UnsureCursorOn) ? Action.Reveal : Action.Unsure));
					NovaSweeperManager.instance.TotalClicks++;
				}
			}
			else
			{
				action = Action.TurnOffCursors;
			}
		}
		else if ((Input.GetMouseButtonDown(1) || (Input.GetMouseButtonDown(0) && ModifierHeld())) && WithinBoard(srow, scol) && (!boardCreated || !tiles[srow, scol].revealed))
		{
			action = Action.Cycle;
			NovaSweeperManager.instance.TotalClicks++;
		}
		switch (action)
		{
		case Action.Reveal:
			if (boardCreated)
			{
				Reveal(srow, scol);
				CheckGameOver();
			}
			else
			{
				Point safePoint = new Point(srow, scol);
				CreateBoard(safePoint);
			}
			break;
		case Action.TurnOffCursors:
			NovaSweeperManager.instance.TurnOffCursors();
			AudioManager.instance.PlayMouseDownSound();
			break;
		case Action.Flag:
			if (boardCreated)
			{
				AudioSourcex.PlayClipAtTransform(scratchSound, Camera.main.transform, scratchVolume);
				Flag(srow, scol);
			}
			else
			{
				AudioManager.instance.PlayMouseDownSound();
				NovaSweeperManager.instance.TurnOffCursors();
			}
			break;
		case Action.Unsure:
			if (boardCreated)
			{
				Unsure(srow, scol);
				AudioSourcex.PlayClipAtTransform(scratchSound, Camera.main.transform, scratchVolume);
			}
			else
			{
				AudioManager.instance.PlayMouseDownSound();
				NovaSweeperManager.instance.TurnOffCursors();
			}
			break;
		case Action.Cycle:
			if (boardCreated)
			{
				AudioSourcex.PlayClipAtTransform(scratchSound, Camera.main.transform, scratchVolume);
				Cycle(srow, scol);
			}
			break;
		}
		boardText.text = GetBoardString();
	}

	private void Flag(int row, int col)
	{
		Tile tile = tiles[row, col];
		if (tile.flagged)
		{
			tile.flagged = false;
			tile.unsured = false;
			NovaSweeperManager.instance.Supernovas++;
		}
		else
		{
			tile.flagged = true;
			if (tile.unsured)
			{
				unsureCount--;
			}
			tile.unsured = false;
			NovaSweeperManager.instance.Supernovas--;
		}
		NovaSweeperManager.instance.TurnOffCursors();
		CheckGameOver();
	}

	private void Unsure(int row, int col)
	{
		Tile tile = tiles[row, col];
		if (tile.unsured)
		{
			tile.flagged = false;
			tile.unsured = false;
			unsureCount++;
		}
		else
		{
			if (tile.flagged)
			{
				NovaSweeperManager.instance.Supernovas++;
			}
			tile.flagged = false;
			tile.unsured = true;
			unsureCount--;
		}
		NovaSweeperManager.instance.TurnOffCursors();
		CheckGameOver();
	}

	private void Cycle(int row, int col)
	{
		Tile tile = tiles[row, col];
		if (tile.flagged)
		{
			tile.flagged = false;
			tile.unsured = true;
			NovaSweeperManager.instance.Supernovas++;
			unsureCount++;
		}
		else if (tile.unsured)
		{
			tile.unsured = false;
			tile.flagged = false;
			unsureCount--;
		}
		else
		{
			tile.flagged = true;
			tile.unsured = false;
			NovaSweeperManager.instance.Supernovas--;
		}
		NovaSweeperManager.instance.TurnOffCursors();
		CheckGameOver();
	}

	private bool Reveal(int row, int col)
	{
		if (tiles[row, col].revealed || tiles[row, col].flagged)
		{
			return false;
		}
		if (tiles[row, col].unsured)
		{
			unsureCount--;
			tiles[row, col].unsured = false;
		}
		tiles[row, col].revealed = true;
		if (tiles[row, col].hasNova)
		{
			return true;
		}
		CharacterManager.instance.MadeGoodMove();
		if (tiles[row, col].adjacentNovas != 0)
		{
			return false;
		}
		Queue queue = new Queue(boardSize * boardSize);
		int num = 0;
		Point point = new Point(row, col);
		queue.Enqueue(point);
		tiles[row, col].revealed = false;
		ArrayList arrayList = new ArrayList(boardSize * boardSize);
		while (queue.Count > 0)
		{
			num++;
			if (num > boardSize * boardSize * boardSize)
			{
				UnityEngine.Debug.Log("Reveal failsafe triggered!");
				break;
			}
			Point point2 = (Point)queue.Dequeue();
			if (tiles[point2.row, point2.col].adjacentNovas == 0 && !tiles[point2.row, point2.col].revealed)
			{
				Point point3 = new Point(point2.row, Mathf.Clamp(point2.col - 1, 0, boardSize - 1));
				queue.Enqueue(point3);
				Point point4 = new Point(point2.row, Mathf.Clamp(point2.col + 1, 0, boardSize - 1));
				queue.Enqueue(point4);
				Point point5 = new Point(Mathf.Clamp(point2.row - 1, 0, boardSize - 1), point2.col);
				queue.Enqueue(point5);
				Point point6 = new Point(Mathf.Clamp(point2.row + 1, 0, boardSize - 1), point2.col);
				queue.Enqueue(point6);
				Point point7 = new Point(Mathf.Clamp(point2.row + 1, 0, boardSize - 1), Mathf.Clamp(point2.col + 1, 0, boardSize - 1));
				queue.Enqueue(point7);
				Point point8 = new Point(Mathf.Clamp(point2.row - 1, 0, boardSize - 1), Mathf.Clamp(point2.col + 1, 0, boardSize - 1));
				queue.Enqueue(point8);
				Point point9 = new Point(Mathf.Clamp(point2.row + 1, 0, boardSize - 1), Mathf.Clamp(point2.col - 1, 0, boardSize - 1));
				queue.Enqueue(point9);
				Point point10 = new Point(Mathf.Clamp(point2.row - 1, 0, boardSize - 1), Mathf.Clamp(point2.col - 1, 0, boardSize - 1));
				queue.Enqueue(point10);
				Point point11 = new Point(point2.row, point2.col);
				arrayList.Add(point11);
			}
			tiles[point2.row, point2.col].revealed = true;
			if (tiles[point2.row, point2.col].unsured)
			{
				unsureCount--;
				tiles[point2.row, point2.col].unsured = false;
			}
			if (tiles[point2.row, point2.col].flagged)
			{
				NovaSweeperManager.instance.Supernovas++;
				tiles[point2.row, point2.col].flagged = false;
			}
		}
		foreach (object item in arrayList)
		{
			Point point12 = (Point)item;
			Transform original = debris;
			Vector3 vector = WorldPositionOfTile(point12.row, point12.col);
			Vector3 vector2 = new Vector3(0f, 0f, 0.1f);
			UnityEngine.Object.Instantiate(original, vector - vector2, Quaternion.identity);
		}
		AudioSourcex.PlayCrumbAtTransform(debrisCrumb, Camera.main.transform);
		return false;
	}

	private void CheckGameOver()
	{
		for (int i = 0; i < boardSize; i++)
		{
			for (int j = 0; j < boardSize; j++)
			{
				if (tiles[i, j].revealed && tiles[i, j].hasNova)
				{
					NovaSweeperManager.instance.gameObject.SendMessage("Lose");
					StartCoroutine("Lose");
				}
			}
		}
		bool flag = false;
		if (NovaSweeperManager.instance.Supernovas == 0 && unsureCount == 0)
		{
			flag = true;
			for (int k = 0; k < boardSize; k++)
			{
				for (int l = 0; l < boardSize; l++)
				{
					if (tiles[k, l].hasNova && !tiles[k, l].flagged)
					{
						flag = false;
					}
				}
			}
		}
		bool flag2 = true;
		for (int m = 0; m < boardSize; m++)
		{
			for (int n = 0; n < boardSize; n++)
			{
				if (!tiles[m, n].revealed && !tiles[m, n].hasNova)
				{
					flag2 = false;
				}
			}
		}
		if (flag || flag2)
		{
			NovaSweeperManager.instance.gameObject.SendMessage("Win");
			StartCoroutine("Win");
		}
	}

	private void RevealNovas()
	{
		for (int i = 0; i < boardSize; i++)
		{
			for (int j = 0; j < boardSize; j++)
			{
				if (!tiles[i, j].revealed && tiles[i, j].hasNova)
				{
					tiles[i, j].revealed = true;
				}
			}
		}
		boardText.text = GetBoardString();
	}

	private IEnumerator Lose()
	{
		return new <Lose>__38(this, initialized: false);
	}

	private IEnumerator Win()
	{
		return new <Win>__39(this, initialized: false);
	}

	public float PercentageRevealed()
	{
		int num = boardSize * boardSize;
		int num2 = 0;
		for (int i = 0; i < boardSize; i++)
		{
			for (int j = 0; j < boardSize; j++)
			{
				if ((!tiles[i, j].revealed && tiles[i, j].hasNova && tiles[i, j].flagged) || (tiles[i, j].revealed && !tiles[i, j].hasNova))
				{
					num2++;
				}
			}
		}
		return (float)num2 / (float)num;
	}

	private string GetBoardString()
	{
		StringBuilder stringBuilder = new StringBuilder(boardSize * boardSize + boardSize * 2);
		if (boardCreated)
		{
			for (int i = 0; i < boardSize; i++)
			{
				for (int j = 0; j < boardSize; j++)
				{
					stringBuilder.Append(tiles[i, j].ToString());
				}
				stringBuilder.Append("\n");
			}
		}
		else
		{
			string text = "\n";
			text = text.PadLeft(boardSize + 1, ":"[0]);
			for (int k = 0; k < boardSize; k++)
			{
				stringBuilder.Append(text);
			}
		}
		return stringBuilder.ToString();
	}

	private void HandleMouseMovement()
	{
		Vector3 vector = Camera.main.ScreenToViewportPoint(Input.mousePosition);
		if (!(lastMousePosition == vector))
		{
			Vector3 vector2 = Camera.main.WorldToViewportPoint(upperRightCorner.position);
			Vector3 vector3 = Camera.main.WorldToViewportPoint(lowerLeftCorner.position);
			Vector3 vector4 = (vector - vector3) * boardSize;
			Vector3 vector5 = vector2 - vector3;
			vector4 = new Vector3(vector4.x / vector5.x, vector4.y / vector5.y, 0f);
			if (vector4.x < 0f)
			{
				scol = -1;
			}
			else
			{
				scol = (int)vector4.x;
			}
			if (vector4.y < 0f)
			{
				srow = -1;
			}
			else
			{
				srow = boardSize - 1 - (int)vector4.y;
			}
			lastMousePosition = vector;
		}
	}

	public Vector3 WorldPositionOfTile(int row, int col)
	{
		row = boardSize - 1 - row;
		Vector3 position = upperRightCorner.position;
		Vector3 position2 = lowerLeftCorner.position;
		Vector3 vector = (position - position2) * (1f / (float)boardSize);
		return new Vector3(position2.x + vector.x * (float)col + vector.x * 0.5f, position2.y + vector.y * (float)row + vector.y * 0.5f, position2.z);
	}
}
public class NovaSweeperMaker : MonoBehaviour
{
	private class <Start>__40 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperMaker <>THIS;

		internal NovaSweeperManager.Difficulty <40:diff>;

		internal NovaSweeperBoard <40:boardPrefab>;

		internal NovaSweeperBoard <233:board>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__40(NovaSweeperMaker @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<40:diff> = NovaSweeperManager.instance.difficulty;
					switch (<40:diff>)
					{
					case NovaSweeperManager.Difficulty.Satellite:
						<40:boardPrefab> = <>THIS.smallBoardPrefab;
						break;
					case NovaSweeperManager.Difficulty.Moon:
						<40:boardPrefab> = <>THIS.mediumBoardPrefab;
						break;
					case NovaSweeperManager.Difficulty.Lunatic:
						<40:boardPrefab> = <>THIS.largeBoardPrefab;
						break;
					default:
						<40:boardPrefab> = <>THIS.smallBoardPrefab;
						break;
					}
					<233:board> = UnityEngine.Object.Instantiate(<40:boardPrefab>, <>THIS.transform.position, <>THIS.transform.rotation) as NovaSweeperBoard;
					NovaSweeperManager.instance.board = <233:board>;
					GameObject gameObject = <233:board>.gameObject;
					MovementData movementData = new MovementData(null, "Foreground", 1.5f, InterpolationType.Sinusoidal, 0f, worldSpace: true, skippable: false);
					gameObject.SendMessage("MoveTo", movementData);
					$current = new WaitForSeconds(<>THIS.wooshDelay);
					$PC = 1;
					return true;
				}
				case 1:
					AudioSourcex.PlayClipAtTransform(<>THIS.woosh, Camera.main.transform, <>THIS.wooshVolume);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public NovaSweeperBoard smallBoardPrefab;

	public NovaSweeperBoard mediumBoardPrefab;

	public NovaSweeperBoard largeBoardPrefab;

	public AudioClip woosh;

	public float wooshVolume = 1f;

	public float wooshDelay = 0.4f;

	private IEnumerator Start()
	{
		return new <Start>__40(this, initialized: false);
	}
}
public class NovaSweeperManager : MonoBehaviour
{
	public enum Difficulty
	{
		Moon = 1,
		Lunatic = 2,
		Satellite = 0
	}

	private class <DelayIntervalOrClick>__41 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		internal float <41:timer>;

		internal float <p:delay>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayIntervalOrClick>__41(NovaSweeperManager @this, bool initialized, float delay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:delay> = delay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<41:timer> = 0f;
					goto case 1;
				case 1:
					if (<41:timer> < <p:delay> && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						<41:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayClick>__42 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayClick>__42(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (!Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Start>__43 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		internal int <234:hour>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__43(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.GameTime = 0f;
					<>THIS.Supernovas = 0;
					<>THIS.TotalClicks = 0;
					AudioManager.instance.PlayTitleMusic(0f);
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
				case 2:
					if (SplashManager.instance.performing)
					{
						$current = 0;
						$PC = 2;
					}
					else
					{
						<>THIS.lunaFly.SendMessage("Fly", true);
						$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 1f);
						$PC = 3;
					}
					break;
				case 3:
					<>THIS.StartCoroutine("MoonSpin");
					$current = new WaitForSeconds(0.1f);
					$PC = 4;
					break;
				case 4:
					GUIBase.instance.StartCodeDialog();
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 5;
						break;
					}
					goto case 5;
				case 5:
					<234:hour> = DateTime.Now.Hour;
					if (<234:hour> > 0 && <234:hour> < 5)
					{
						CharacterManager.instance.PlayRandomWelcomeLate();
					}
					else if ((<234:hour> > 4) & (<234:hour> < 12))
					{
						CharacterManager.instance.PlayRandomWelcomeMorning();
					}
					else if ((<234:hour> > 11) & (<234:hour> < 17))
					{
						CharacterManager.instance.PlayRandomWelcomeAfternoon();
					}
					else
					{
						CharacterManager.instance.PlayRandomWelcomeEvening();
					}
					goto case 6;
				case 6:
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = 0;
						$PC = 6;
					}
					else
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 7;
					}
					break;
				case 7:
					StateManager.instance.State = States.BetweenGames;
					NovaSweeperUIManager.instance.StartNewGameDialog(canQuit: false);
					$current = 0;
					$PC = 8;
					break;
				case 8:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
				return;
			}
			$PC = -1;
		}
	}

	private class <MoonSpin>__44 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		internal float <235:timer>;

		internal float <236:effectLengthHalf>;

		internal float <237:effectIntensity>;

		internal ConstantRotation <238:spin>;

		internal float <239:startIntensity>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MoonSpin>__44(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.moonRise.SendMessage("Fly", true);
					<235:timer> = 0f;
					<236:effectLengthHalf> = <>THIS.moonSpinInDuration.random / 2f;
					<237:effectIntensity> = <>THIS.moonSpinInMagnitude;
					<238:spin> = <>THIS.moonGlobe.GetComponent(typeof(ConstantRotation)) as ConstantRotation;
					if (!<238:spin>)
					{
						$PC = -1;
						goto default;
					}
					<239:startIntensity> = <238:spin>.magnitude;
					goto case 1;
				case 1:
					if (!(<235:timer> >= <236:effectLengthHalf>))
					{
						<238:spin>.magnitude = Mathfx.Berp(<239:startIntensity>, <237:effectIntensity>, <235:timer> / <236:effectLengthHalf>);
						<235:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						break;
					}
					<235:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<235:timer> >= <236:effectLengthHalf>))
					{
						<238:spin>.magnitude = Mathf.Lerp(<237:effectIntensity>, <239:startIntensity>, <235:timer> / <236:effectLengthHalf>);
						<235:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<238:spin>.magnitude = <239:startIntensity>;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <ClearBoard>__45 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		internal InterpolatedMovement <240:boardMove>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ClearBoard>__45(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					AudioSourcex.PlayClipAtTransform(<>THIS.falloutSound, Camera.main.transform, 0.5f);
					GameObject gameObject = <>THIS.board.gameObject;
					MovementData movementData = new MovementData(null, "Fallout", 1.5f, InterpolationType.Hermite, 0.1f, worldSpace: true, skippable: false);
					gameObject.SendMessage("MoveTo", movementData);
					<240:boardMove> = <>THIS.board.GetComponent(typeof(InterpolatedMovement)) as InterpolatedMovement;
					goto case 1;
				}
				case 1:
					if (<240:boardMove>.Moving)
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					UnityEngine.Object.Destroy(<>THIS.board.gameObject);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <NewGameSignal>__46 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <NewGameSignal>__46(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if ((bool)<>THIS.board)
					{
						$current = <>THIS.StartCoroutine("ClearBoard");
						$PC = 1;
						return true;
					}
					goto case 1;
				case 1:
					<>THIS.gameObject.SendMessage("PlayRandomNewGame");
					<>THIS.fireworksGuns.SendMessage("Toggle", false);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <MoonFlare>__47 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		internal float <47:timer>;

		internal GlowEffect <241:glow>;

		internal float <242:startIntensity>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MoonFlare>__47(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<47:timer> = 0f;
					<241:glow> = Camera.main.GetComponent(typeof(GlowEffect)) as GlowEffect;
					if (!<241:glow>)
					{
						$PC = -1;
						goto default;
					}
					<242:startIntensity> = <241:glow>.glowIntensity;
					goto case 1;
				case 1:
					if (!(<47:timer> >= 1f))
					{
						<241:glow>.glowIntensity = Mathfx.Sinerp(<242:startIntensity>, 2f, <47:timer> / 1f);
						<47:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						break;
					}
					<47:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<47:timer> >= 1f))
					{
						<241:glow>.glowIntensity = Mathf.Lerp(2f, <242:startIntensity>, <47:timer> / 1f);
						<47:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<241:glow>.glowIntensity = <242:startIntensity>;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <Win>__48 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Win>__48(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					StateManager.instance.State = States.Won;
					AudioSourcex.PlayCrumbAtTransform(<>THIS.winSound, Camera.main.transform);
					switch (<>THIS.difficulty)
					{
					case Difficulty.Satellite:
						<>THIS.lastScore = (int)(Mathf.Clamp(50000f - 600f * <>THIS.GameTime, 100f, 50000f) * 2f);
						break;
					case Difficulty.Moon:
						<>THIS.lastScore = (int)(Mathf.Clamp(130000f - 400f * <>THIS.GameTime, 100f, 130000f) * 2f);
						break;
					case Difficulty.Lunatic:
						<>THIS.lastScore = (int)(Mathf.Clamp(250000f - 350f * <>THIS.GameTime, 100f, 250000f) * 2f);
						break;
					}
					<>THIS.lastDidWin = true;
					<>THIS.lastBrainBonus = Mathf.Clamp(Mathf.Pow((float)<>THIS.lastScore / 100000f, 0.8f), 0.1f, 0.15f);
					BrainManager.instance.BrainUsage += <>THIS.lastBrainBonus;
					<>THIS.gameObject.SendMessage("PlayRandomWin");
					AudioManager.instance.PlayTitleMusic(0.25f);
					<>THIS.Invoke("ToggleFireworksOn", UnityEngine.Random.Range(1f, 1.5f));
					<>THIS.congratsObject.active = true;
					<>THIS.congratsObject.SendMessage("Fly", true);
					$current = new WaitForSeconds(1.5f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.congratsObject.guiText, 1.5f);
					$current = new WaitForSeconds(1.5f);
					$PC = 2;
					break;
				case 2:
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 5f);
					$PC = 3;
					break;
				case 3:
					<>THIS.congratsObject.SendMessage("Fly", false);
					$current = <>THIS.StartCoroutine("ClearBoard");
					$PC = 4;
					break;
				case 4:
					<>THIS.congratsObject.active = false;
					HighscoreManager.instance.AddScore(<>THIS.lastScore);
					StateManager.instance.State = States.BetweenGames;
					<>THIS.gameObject.SendMessage("StartEndGameDialog", true);
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <Lose>__49 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperManager <>THIS;

		internal float <49:percentageCleared>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Lose>__49(NovaSweeperManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<49:percentageCleared> = <>THIS.board.PercentageRevealed();
					StateManager.instance.State = States.GameOver;
					<>THIS.gameObject.SendMessage("PlayRandomBadMoveOverride");
					Camera.main.gameObject.SendMessage("Waver");
					$current = new WaitForSeconds(0.5f);
					$PC = 1;
					break;
				case 1:
					AudioManager.instance.PlayTitleMusic(0.25f);
					$current = new WaitForSeconds(2f);
					$PC = 2;
					break;
				case 2:
					$current = <>THIS.StartCoroutine("DelayClick");
					$PC = 3;
					break;
				case 3:
					$current = <>THIS.StartCoroutine("ClearBoard");
					$PC = 4;
					break;
				case 4:
					StateManager.instance.State = States.BetweenGames;
					<>THIS.lastBrainBonus = 0.01f;
					BrainManager.instance.BrainUsage += <>THIS.lastBrainBonus;
					<>THIS.lastPercentageCleared = Mathf.Clamp(<49:percentageCleared> * 100f, 0f, 100f);
					switch (<>THIS.difficulty)
					{
					case Difficulty.Satellite:
						<>THIS.lastScore = (int)(Mathf.Clamp(50000f - 600f * <>THIS.GameTime, 100f, 50000f) * <49:percentageCleared>);
						break;
					case Difficulty.Moon:
						<>THIS.lastScore = (int)(Mathf.Clamp(130000f - 400f * <>THIS.GameTime, 100f, 130000f) * <49:percentageCleared>);
						break;
					case Difficulty.Lunatic:
						<>THIS.lastScore = (int)(Mathf.Clamp(250000f - 350f * <>THIS.GameTime, 100f, 250000f) * <49:percentageCleared>);
						break;
					}
					<>THIS.lastDidWin = false;
					HighscoreManager.instance.AddScore(<>THIS.lastScore);
					<>THIS.gameObject.SendMessage("StartEndGameDialog", true);
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private static NovaSweeperManager s_Instance;

	public GUIText SupernovasTextObject;

	private int supernovas;

	public GUIText GameTimeTextObject;

	private float gameTime;

	public GUIText TotalClicksTextObject;

	private int totalClicks;

	public FlyInAndOut lunaFly;

	public FlyInAndOut moonRise;

	public ConstantRotation moonGlobe;

	public Range moonSpinInDuration = new Range(6f, 8f);

	public float moonSpinInMagnitude = 100f;

	public AudioClip falloutSound;

	public AudioCrumb winSound;

	public Difficulty difficulty;

	public int lastScore;

	public float lastBrainBonus;

	public bool lastDidWin;

	public float lastPercentageCleared;

	public GameObject magicSparklePrefab;

	public NovaSweeperBoard board;

	private bool flagCursorOn;

	private bool unsureCursorOn;

	public GUITextureFader flagCursor;

	public GUITextureFader unsureCursor;

	public GameObject fireworksGuns;

	public GameObject congratsObject;

	public static NovaSweeperManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(NovaSweeperManager)) as NovaSweeperManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one NovaSweeperManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int Supernovas
	{
		get
		{
			return supernovas;
		}
		set
		{
			supernovas = value;
			SupernovasTextObject.text = "Supernovas: " + supernovas.ToString("N0");
			if (value != 0)
			{
				GUITextHighlight.Highlight(SupernovasTextObject, 1.5f);
			}
		}
	}

	public float GameTime
	{
		get
		{
			return gameTime;
		}
		set
		{
			gameTime = value;
			GameTimeTextObject.text = "Time: " + Timex.FormatTime(gameTime);
		}
	}

	public int TotalClicks
	{
		get
		{
			return totalClicks;
		}
		set
		{
			totalClicks = value;
			if ((bool)TotalClicksTextObject)
			{
				TotalClicksTextObject.text = "Total Clicks: " + totalClicks.ToString("N0");
			}
		}
	}

	public bool FlagCursorOn => flagCursorOn;

	public bool UnsureCursorOn => unsureCursorOn;

	public string GetDifficultyText(Difficulty diff)
	{
		return diff switch
		{
			Difficulty.Satellite => "Satellite (9x9 and 10 supernovas)", 
			Difficulty.Moon => "Moon (14x14 and 35 supernovas)", 
			_ => "Lunatic (20x20 and 85 supernovas)", 
		};
	}

	private IEnumerator DelayIntervalOrClick(float delay)
	{
		return new <DelayIntervalOrClick>__41(this, initialized: false, delay);
	}

	private IEnumerator DelayClick()
	{
		return new <DelayClick>__42(this, initialized: false);
	}

	private IEnumerator Start()
	{
		return new <Start>__43(this, initialized: false);
	}

	private IEnumerator MoonSpin()
	{
		return new <MoonSpin>__44(this, initialized: false);
	}

	private void Update()
	{
		if (StateManager.instance.State == States.Playing)
		{
			GameTime += Time.deltaTime;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	private IEnumerator ClearBoard()
	{
		return new <ClearBoard>__45(this, initialized: false);
	}

	private IEnumerator NewGameSignal()
	{
		return new <NewGameSignal>__46(this, initialized: false);
	}

	private void InitiateNewGame()
	{
		UnityEngine.Object.Instantiate(magicSparklePrefab);
		AudioManager.instance.PlayGameMusic(5f);
		GameTime = 0f;
		TotalClicks = 0;
	}

	private void StartGame()
	{
		StateManager.instance.State = States.Playing;
	}

	private IEnumerator MoonFlare()
	{
		return new <MoonFlare>__47(this, initialized: false);
	}

	private void UnsureButtonPressed()
	{
		unsureCursorOn = true;
		flagCursorOn = false;
		unsureCursor.Visible = true;
		flagCursor.Visible = false;
	}

	private void FlagButtonPressed()
	{
		unsureCursorOn = false;
		flagCursorOn = true;
		unsureCursor.Visible = false;
		flagCursor.Visible = true;
	}

	public void TurnOffCursors()
	{
		unsureCursorOn = false;
		flagCursorOn = false;
		unsureCursor.Visible = false;
		flagCursor.Visible = false;
	}

	private IEnumerator Win()
	{
		return new <Win>__48(this, initialized: false);
	}

	private void ToggleFireworksOn()
	{
		fireworksGuns.SendMessage("Toggle", true);
	}

	private IEnumerator Lose()
	{
		return new <Lose>__49(this, initialized: false);
	}
}
public class NovaSweeperNova : MonoBehaviour
{
	private class <Start>__50 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperNova <>THIS;

		internal int <243:i>;

		internal float <244:speed>;

		internal float <245:timer>;

		internal Vector3 <246:startScale>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__50(NovaSweeperNova @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<243:i> = 0;
					goto IL_017c;
				case 1:
					{
						if (!(<245:timer> >= <244:speed>))
						{
							switch (<>THIS.lerpTypes[<243:i>])
							{
							case 0:
								<>THIS.transform.localScale = Vector3x.Berp(<246:startScale>, <>THIS.scales[<243:i>], <245:timer> / <244:speed>);
								break;
							case 1:
								<>THIS.transform.localScale = Vector3x.Sinerp(<246:startScale>, <>THIS.scales[<243:i>], <245:timer> / <244:speed>);
								break;
							}
							<245:timer> += Time.deltaTime;
							$current = 0;
							$PC = 1;
							return true;
						}
						<>THIS.transform.localScale = <>THIS.scales[<243:i>];
						<243:i>++;
						goto IL_017c;
					}
					IL_017c:
					if (<243:i> < <>THIS.scales.Length)
					{
						<244:speed> = <>THIS.delays[<243:i>];
						<245:timer> = 0f;
						<246:startScale> = <>THIS.transform.localScale;
						goto case 1;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Vector3[] scales;

	public float[] delays;

	public int[] lerpTypes;

	private IEnumerator Start()
	{
		return new <Start>__50(this, initialized: false);
	}
}
public class NovaSweeperUIManager : MonoBehaviour
{
	public class Options
	{
		public float soundVolume;

		public float musicVolume;

		public bool fullScreen;

		public Options()
		{
			soundVolume = AudioManager.instance.SoundVolume;
			musicVolume = AudioManager.instance.MusicVolume;
			fullScreen = Screen.fullScreen;
		}

		public void Activate()
		{
			Screen.fullScreen = fullScreen;
		}
	}

	public class NewGame
	{
		public bool canQuit;

		public NovaSweeperManager.Difficulty difficulty;

		public NewGame()
		{
			difficulty = (NovaSweeperManager.Difficulty)PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LastDifficulty", 1);
		}

		public void Activate()
		{
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "LastDifficulty", (int)difficulty);
			NovaSweeperManager.instance.difficulty = difficulty;
		}
	}

	private class <HighlightEndGameDialog>__51 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <HighlightEndGameDialog>__51(NovaSweeperUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 4:
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.newPersonalBest, 2f);
					$current = new WaitForSeconds(0.33f);
					$PC = 2;
					break;
				case 2:
					GUITextHighlight.Highlight(<>THIS.finalScore, 1.33f);
					$current = new WaitForSeconds(0.33f);
					$PC = 3;
					break;
				case 3:
					GUITextHighlight.Highlight(<>THIS.brainUsage, 2f);
					$current = new WaitForSeconds(1f);
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndDialogConfirm>__52 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NovaSweeperUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndDialogConfirm>__52(NovaSweeperUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					<>THIS.endGameDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static NovaSweeperUIManager s_Instance;

	public GameObject pausedIndicator;

	public DialogBoxHandler exitDialogBox;

	private States exitSavedStateBeforeDialog;

	public DialogBoxHandler optionsDialogBox;

	public GUIText soundVolumeText;

	public GUIText musicVolumeText;

	public ToggleButton fullScreenCheckbox;

	private Options savedOptions;

	private States optionsSavedStateBeforeDialog;

	public DialogBoxHandler newGameDialog;

	public GameObject quitText;

	public GameObject cancelText;

	private States newGameSavedStateBeforeDialog;

	public Transform graphContainer;

	public Transform graphPrefab;

	public GUIText challengeText;

	public NewGame newGamePreferences;

	public GameObject endGameSendToAFriend;

	public DialogBoxHandler endGameDialog;

	public GUIText title;

	public GUIText newPersonalBest;

	public GUIText brainUsage;

	public GUIText stats;

	public GUIText finalScore;

	private States endGameSavedStateBeforeDialog;

	public static NovaSweeperUIManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(NovaSweeperUIManager)) as NovaSweeperUIManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one NovaSweeperUIManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}

	private void PauseButtonPressed()
	{
		PauseManager.instance.Paused = true;
		pausedIndicator.BroadcastMessage("SetVisible", true);
		pausedIndicator.BroadcastMessage("ResetButton");
	}

	private void ResumeButtonPressed()
	{
		PauseManager.instance.Paused = false;
		pausedIndicator.BroadcastMessage("SetVisible", false);
	}

	private void ExitButtonPressed()
	{
		exitSavedStateBeforeDialog = StateManager.instance.State;
		PauseManager.instance.SetPaused(on: true, pauseMusicToo: false);
		StateManager.instance.State = States.DialogBox;
		exitDialogBox.SetActive(isActive: true);
	}

	private void ExitDialogCancel()
	{
		exitDialogBox.SetActive(isActive: false);
		PauseManager.instance.SetPaused(on: false, pauseMusicToo: false);
		StateManager.instance.State = exitSavedStateBeforeDialog;
	}

	private void ExitDialogConfirm()
	{
		exitDialogBox.SetActive(isActive: false);
		Application.Quit();
	}

	private void OptionsButtonPressed()
	{
		savedOptions = new Options();
		optionsSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.DialogBox;
		optionsDialogBox.SetActive(isActive: true);
		UpdateOptionsJunk();
	}

	private void UpdateOptionsJunk()
	{
		OptionsUpdateAudioTexts();
		fullScreenCheckbox.selected = savedOptions.fullScreen;
		fullScreenCheckbox.UpdateAppearance();
	}

	private void OptionsDialogCancel()
	{
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsDialogConfirm()
	{
		savedOptions.Activate();
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsSendToFriendPressed()
	{
	}

	private void OptionsMusicDecrease()
	{
		AudioManager.instance.MusicVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsMusicIncrease()
	{
		AudioManager.instance.MusicVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundDecrease()
	{
		AudioManager.instance.SoundVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundIncrease()
	{
		AudioManager.instance.SoundVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsUpdateAudioTexts()
	{
		musicVolumeText.text = "Music Volume: " + AudioManager.instance.MusicVolumeInt * 10 + "%";
		soundVolumeText.text = "Sound Volume: " + AudioManager.instance.SoundVolumeInt * 10 + "%";
	}

	private void OptionsUseFullScreenPressed()
	{
		savedOptions.fullScreen = !savedOptions.fullScreen;
	}

	public void StartNewGameDialog(bool canQuit)
	{
		newGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.NewGameDialog;
		newGameDialog.SetActive(isActive: true);
		quitText.active = false;
		cancelText.active = true;
		newGamePreferences = new NewGame();
		newGamePreferences.canQuit = false;
		foreach (Transform item in graphContainer)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		Transform transform2 = UnityEngine.Object.Instantiate(graphPrefab, graphContainer.position, graphContainer.rotation) as Transform;
		transform2.parent = graphContainer;
		transform2.localScale = Vector3.one;
		UpdateChallengeText();
	}

	private void UpdateChallengeText()
	{
		challengeText.text = NovaSweeperManager.instance.GetDifficultyText(newGamePreferences.difficulty);
	}

	public void StartNewGameDialog()
	{
		StartNewGameDialog(canQuit: false);
	}

	private void NewGameCancelPressed()
	{
		StateManager.instance.State = newGameSavedStateBeforeDialog;
		newGameDialog.SetActive(isActive: false);
		if (newGamePreferences.canQuit)
		{
			Application.Quit();
		}
	}

	private void NewGameConfirmPressed()
	{
		StateManager.instance.State = States.BlockingAnimation;
		newGameDialog.SetActive(isActive: false);
		newGamePreferences.Activate();
		gameObject.SendMessage("NewGameSignal");
	}

	private void NewGameDifficultyIncrease()
	{
		if (newGamePreferences.difficulty == NovaSweeperManager.Difficulty.Satellite)
		{
			newGamePreferences.difficulty = NovaSweeperManager.Difficulty.Moon;
		}
		else if (newGamePreferences.difficulty == NovaSweeperManager.Difficulty.Moon)
		{
			newGamePreferences.difficulty = NovaSweeperManager.Difficulty.Lunatic;
		}
		else
		{
			newGamePreferences.difficulty = NovaSweeperManager.Difficulty.Satellite;
		}
		UpdateChallengeText();
	}

	private void NewGameDifficultyDecrease()
	{
		if (newGamePreferences.difficulty == NovaSweeperManager.Difficulty.Satellite)
		{
			newGamePreferences.difficulty = NovaSweeperManager.Difficulty.Lunatic;
		}
		else if (newGamePreferences.difficulty == NovaSweeperManager.Difficulty.Moon)
		{
			newGamePreferences.difficulty = NovaSweeperManager.Difficulty.Satellite;
		}
		else
		{
			newGamePreferences.difficulty = NovaSweeperManager.Difficulty.Moon;
		}
		UpdateChallengeText();
	}

	public void StartEndGameDialog()
	{
		endGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.EndGameDialog;
		endGameDialog.SetActive(isActive: true);
		if (Application.platform != RuntimePlatform.OSXEditor && Application.platform != RuntimePlatform.OSXPlayer)
		{
			endGameSendToAFriend.SetActiveRecursively(state: false);
		}
		if (NovaSweeperManager.instance.lastDidWin)
		{
			stats.text = NovaSweeperManager.instance.GetDifficultyText(NovaSweeperManager.instance.difficulty) + "\nTotal Clicks: " + NovaSweeperManager.instance.TotalClicks.ToString("N0");
			title.text = "You Won!";
			finalScore.text = "Final Time: " + Timex.FormatTime(NovaSweeperManager.instance.GameTime) + "\n   = " + NovaSweeperManager.instance.lastScore.ToString("N0");
		}
		else
		{
			stats.text = NovaSweeperManager.instance.GetDifficultyText(NovaSweeperManager.instance.difficulty) + "\nTotal Clicks: " + NovaSweeperManager.instance.TotalClicks.ToString("N0");
			title.text = "Try Again!";
			finalScore.text = "Percentage Cleared: " + NovaSweeperManager.instance.lastPercentageCleared.ToString("N0") + "%\n   = " + NovaSweeperManager.instance.lastScore.ToString("N0");
		}
		float lastBrainBonus = NovaSweeperManager.instance.lastBrainBonus;
		brainUsage.text = "Brain Usage: " + ((!(lastBrainBonus > 0f)) ? "-" : "+") + lastBrainBonus.ToString("N1") + "%";
		string text = ((PlayerPrefs.GetInt(GameNameManager.instance.gameName + "WasBestScore", 0) != 1) ? ("Only " + (PlayerPrefs.GetInt(GameNameManager.instance.gameName + "BestScore") - PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LastScore")).ToString("N0") + " points\nfrom personal best!") : "New Personal Best!");
		newPersonalBest.guiText.text = text;
		StartCoroutine("HighlightEndGameDialog");
	}

	private IEnumerator HighlightEndGameDialog()
	{
		return new <HighlightEndGameDialog>__51(this, initialized: false);
	}

	private IEnumerator EndDialogConfirm()
	{
		return new <EndDialogConfirm>__52(this, initialized: false);
	}

	private void EndDialogCancel()
	{
		StopCoroutine("HighlightEndGameDialog");
		Application.Quit();
	}

	public void CloseDialogsForEndGame()
	{
		if (newGameDialog.Active)
		{
			NewGameCancelPressed();
		}
		if (optionsDialogBox.Active)
		{
			OptionsDialogCancel();
		}
		if (endGameDialog.Active)
		{
			EndDialogConfirm();
		}
	}
}
public class PeriodicEventPulsate : MonoBehaviour
{
	private class <Start>__53 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal PeriodicEventPulsate <>THIS;

		internal float <247:timer>;

		internal float <248:eventDuration>;

		internal Vector3 <249:originalScale>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__53(PeriodicEventPulsate @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(UnityEngine.Random.Range(<>THIS.minPeriod, <>THIS.maxPeriod));
					$PC = 1;
					break;
				case 1:
					<247:timer> = 0f;
					<248:eventDuration> = UnityEngine.Random.Range(<>THIS.minEventDuration, <>THIS.maxEventDuration);
					<249:originalScale> = <>THIS.transform.localScale;
					goto case 2;
				case 2:
					if (!(<247:timer> >= <248:eventDuration>))
					{
						<>THIS.transform.Rotate(<>THIS.rotationAxis * <>THIS.rotationSpeed * Time.deltaTime);
						<>THIS.transform.localScale = Vector3.Lerp(<249:originalScale>, <249:originalScale> * <>THIS.scaleAmount, Mathf.PingPong(<247:timer> * 2f, <248:eventDuration>));
						<247:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.transform.localScale = <249:originalScale>;
					goto case 0;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public float minPeriod = 1f;

	public float maxPeriod = 10f;

	public float minEventDuration = 1f;

	public float maxEventDuration = 2f;

	public float rotationSpeed = 1f;

	public Vector3 rotationAxis = Vector3.up;

	public float scaleAmount = 2f;

	private IEnumerator Start()
	{
		return new <Start>__53(this, initialized: false);
	}
}
public class Border : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			other.gameObject.SendMessage("Destroy");
		}
	}
}
public class Drop : MonoBehaviour
{
	public int bouncesLeft = 10;

	public GameObject explosionEffect;

	private bool alive = true;

	public void DidBounce()
	{
		bouncesLeft--;
		if (bouncesLeft < 0)
		{
			Destroy();
		}
	}

	public void SetBouncesLeft(int left)
	{
		bouncesLeft = left;
		if (bouncesLeft < 0)
		{
			Destroy();
		}
	}

	public void Destroy()
	{
		if (alive)
		{
			UnityEngine.Object.Destroy(gameObject);
			alive = false;
			UnityEngine.Object.Instantiate(explosionEffect, transform.position, transform.rotation);
		}
	}
}
public class DropCenter : MonoBehaviour
{
	public float offset = 0.25f;

	private void LateUpdate()
	{
		transform.position = transform.parent.position + (Camera.main.transform.position - transform.parent.position).normalized * offset;
	}
}
public class ReactionAntiParticle : MonoBehaviour
{
	private class <Start>__54 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionAntiParticle <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__54(ReactionAntiParticle @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.gameObject.BroadcastMessage("Toggle", true);
					goto case 1;
				case 1:
					if (!(<>THIS.transform.localScale.x >= 0.99f))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<>THIS.transform.localScale, Vector3.one, Time.deltaTime * <>THIS.growSpeed);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.localScale = Vector3.one;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Transform explosionEffect;

	public float growSpeed = 5f;

	public AudioClip soundEffect;

	public float loudness = 0.5f;

	private IEnumerator Start()
	{
		return new <Start>__54(this, initialized: false);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			other.gameObject.SendMessage("Destroy");
			UnityEngine.Object.Instantiate(explosionEffect, transform.position, transform.rotation);
			AudioSource.PlayClipAtPoint(soundEffect, transform.position, loudness);
		}
	}
}
public class ReactionArrow : MonoBehaviour
{
	private class <Start>__55 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionArrow <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__55(ReactionArrow @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (!(<>THIS.transform.localScale.x >= 0.99f))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<>THIS.transform.localScale, Vector3.one, Time.deltaTime * <>THIS.growSpeed);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.localScale = Vector3.one;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Vector3 arrowDirection = Vector3.left;

	public ArrayList ignoreList = new ArrayList();

	public float growSpeed = 5f;

	public AudioClip soundEffect;

	public float loudness = 0.5f;

	private IEnumerator Start()
	{
		return new <Start>__55(this, initialized: false);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Drop") && !ignoreList.Contains(other))
		{
			Rigidbody rigidbody = other.rigidbody;
			float magnitude = rigidbody.velocity.magnitude;
			rigidbody.velocity = transform.TransformDirection(arrowDirection * magnitude);
			other.transform.position = transform.position;
			ignoreList.Add(other);
			other.gameObject.SendMessage("DidBounce");
			AudioSource.PlayClipAtPoint(soundEffect, transform.position, loudness);
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			int num = ignoreList.IndexOf(other);
			if (num != -1)
			{
				ignoreList.RemoveAt(num);
			}
		}
	}
}
public class ReactionBall : MonoBehaviour
{
	private class <Start>__56 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionBall <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__56(ReactionBall @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.transform.localScale = Vector3.one * <>THIS.startScale;
					goto case 1;
				case 1:
					if (!(<>THIS.transform.localScale.x >= 0.99f))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<>THIS.transform.localScale, Vector3.one, Time.deltaTime * <>THIS.ballGrowSpeed);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.localScale = Vector3.one;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public ReactionBall largerBall;

	public Rigidbody drop;

	public float dropspeed = 1f;

	public float ballGrowSpeed = 5f;

	public float enlargeScale = 0.5f;

	public float startScale = 0.01f;

	public GameObject explosionEffect;

	public AudioClip soundEffect;

	public float loudness = 0.5f;

	private int growth;

	private IEnumerator Start()
	{
		return new <Start>__56(this, initialized: false);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			Physics.IgnoreCollision(collider, other);
			other.gameObject.SendMessage("Destroy");
			growth++;
		}
	}

	private void OnMouseDown()
	{
		if (StateManager.instance.State == States.Playing)
		{
			ReactionManager.instance.Shots++;
			ReactionManager.instance.TotalShots++;
			GUITextHighlight.Highlight(ReactionManager.instance.shotsTextObject);
			growth++;
		}
	}

	private void Update()
	{
		if (growth <= 0)
		{
			return;
		}
		UnityEngine.Object.Destroy(gameObject);
		AudioSource.PlayClipAtPoint(soundEffect, transform.position, loudness);
		ReactionBall reactionBall = largerBall;
		for (int i = 1; i < growth; i++)
		{
			if (reactionBall != null)
			{
				reactionBall = reactionBall.largerBall;
			}
		}
		if ((bool)reactionBall)
		{
			ReactionBall reactionBall2 = UnityEngine.Object.Instantiate(reactionBall, transform.position, transform.rotation) as ReactionBall;
			reactionBall2.transform.parent = transform.parent;
			reactionBall2.startScale = enlargeScale;
		}
		else
		{
			ReactionManager.instance.BallCount--;
			if (ReactionManager.instance.BallCount <= 0)
			{
				ReactionManager.instance.gameObject.SendMessage("LevelComplete");
			}
			Rigidbody rigidbody = (Rigidbody)UnityEngine.Object.Instantiate(drop, transform.position, transform.rotation);
			rigidbody.velocity = transform.TransformDirection(Vector3.right * dropspeed);
			rigidbody.transform.parent = ReactionManager.instance.DropSack;
			Rigidbody rigidbody2 = (Rigidbody)UnityEngine.Object.Instantiate(drop, transform.position, transform.rotation);
			rigidbody2.velocity = transform.TransformDirection(Vector3.left * dropspeed);
			rigidbody2.transform.parent = ReactionManager.instance.DropSack;
			Rigidbody rigidbody3 = (Rigidbody)UnityEngine.Object.Instantiate(drop, transform.position, transform.rotation);
			rigidbody3.velocity = transform.TransformDirection(Vector3.down * dropspeed);
			rigidbody3.transform.parent = ReactionManager.instance.DropSack;
			Rigidbody rigidbody4 = (Rigidbody)UnityEngine.Object.Instantiate(drop, transform.position, transform.rotation);
			rigidbody4.velocity = transform.TransformDirection(Vector3.up * dropspeed);
			rigidbody4.transform.parent = ReactionManager.instance.DropSack;
			Physics.IgnoreCollision(rigidbody.collider, rigidbody2.collider);
			Physics.IgnoreCollision(rigidbody.collider, rigidbody3.collider);
			Physics.IgnoreCollision(rigidbody.collider, rigidbody4.collider);
			Physics.IgnoreCollision(rigidbody2.collider, rigidbody3.collider);
			Physics.IgnoreCollision(rigidbody2.collider, rigidbody4.collider);
			Physics.IgnoreCollision(rigidbody3.collider, rigidbody4.collider);
			UnityEngine.Object.Instantiate(explosionEffect, transform.position, transform.rotation);
		}
		growth = 0;
	}
}
public class ReactionDiagonalMirror : MonoBehaviour
{
	public enum MirrorType
	{
		UpFacesLeft = 1,
		UpFacesRight = 0
	}

	private class <Start>__57 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionDiagonalMirror <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__57(ReactionDiagonalMirror @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (!(<>THIS.transform.localScale.x >= 0.99f))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<>THIS.transform.localScale, Vector3.one, Time.deltaTime * <>THIS.growSpeed);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.localScale = Vector3.one;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public ArrayList ignoreList = new ArrayList();

	public MirrorType mirrorType;

	public float growSpeed = 5f;

	public AudioClip soundEffect;

	public float loudness = 0.5f;

	private IEnumerator Start()
	{
		return new <Start>__57(this, initialized: false);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!other.CompareTag("Drop") || ignoreList.Contains(other))
		{
			return;
		}
		Rigidbody rigidbody = other.rigidbody;
		int num = -1;
		Vector3 vector = transform.InverseTransformDirection(rigidbody.velocity);
		float magnitude = vector.magnitude;
		if ((int)vector.x == 0 && (int)vector.y > 0)
		{
			num = 0;
		}
		if ((int)vector.x == 0 && (int)vector.y < 0)
		{
			num = 1;
		}
		if ((int)vector.x > 0 && (int)vector.y == 0)
		{
			num = 2;
		}
		if ((int)vector.x < 0 && (int)vector.y == 0)
		{
			num = 3;
		}
		other.transform.position = transform.position;
		if (mirrorType == MirrorType.UpFacesRight)
		{
			switch (num)
			{
			case 0:
				rigidbody.velocity = transform.TransformDirection(Vector3.right * magnitude);
				break;
			case 1:
				rigidbody.velocity = transform.TransformDirection(Vector3.left * magnitude);
				break;
			case 2:
				rigidbody.velocity = transform.TransformDirection(Vector3.up * magnitude);
				break;
			case 3:
				rigidbody.velocity = transform.TransformDirection(Vector3.down * magnitude);
				break;
			}
		}
		else
		{
			switch (num)
			{
			case 0:
				rigidbody.velocity = transform.TransformDirection(Vector3.left * magnitude);
				break;
			case 1:
				rigidbody.velocity = transform.TransformDirection(Vector3.right * magnitude);
				break;
			case 2:
				rigidbody.velocity = transform.TransformDirection(Vector3.down * magnitude);
				break;
			case 3:
				rigidbody.velocity = transform.TransformDirection(Vector3.up * magnitude);
				break;
			}
		}
		ignoreList.Add(other);
		other.gameObject.SendMessage("DidBounce");
		AudioSource.PlayClipAtPoint(soundEffect, transform.position, loudness);
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			int num = ignoreList.IndexOf(other);
			if (num != -1)
			{
				ignoreList.RemoveAt(num);
			}
		}
	}
}
public class ReactionExploderParticle : MonoBehaviour
{
	private class <Start>__58 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionExploderParticle <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__58(ReactionExploderParticle @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.gameObject.BroadcastMessage("Toggle", true);
					goto case 1;
				case 1:
					if (!(<>THIS.transform.localScale.x >= 0.99f))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<>THIS.transform.localScale, Vector3.one, Time.deltaTime * <>THIS.growSpeed);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.localScale = Vector3.one;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Rigidbody drop;

	public ParticleRenderer explosionEffect;

	public ArrayList ignoreList = new ArrayList();

	public float growSpeed = 5f;

	public AudioClip soundEffect;

	public float loudness = 0.5f;

	private IEnumerator Start()
	{
		return new <Start>__58(this, initialized: false);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Drop") && !ignoreList.Contains(other))
		{
			Rigidbody rigidbody = other.rigidbody;
			float magnitude = rigidbody.velocity.magnitude;
			Physics.IgnoreCollision(collider, other);
			UnityEngine.Object.Destroy(other.gameObject);
			Drop drop = other.GetComponent(typeof(Drop)) as Drop;
			int num = -1;
			Vector3 vector = transform.InverseTransformDirection(rigidbody.velocity);
			if ((int)vector.x == 0 && (int)vector.y > 0)
			{
				num = 2;
			}
			if ((int)vector.x == 0 && (int)vector.y < 0)
			{
				num = 3;
			}
			if ((int)vector.x > 0 && (int)vector.y == 0)
			{
				num = 1;
			}
			if ((int)vector.x < 0 && (int)vector.y == 0)
			{
				num = 0;
			}
			UnityEngine.Object.Instantiate(explosionEffect, transform.position, transform.rotation);
			AudioSource.PlayClipAtPoint(soundEffect, transform.position, loudness);
			if (num != 0)
			{
				Rigidbody rigidbody2 = (Rigidbody)UnityEngine.Object.Instantiate(this.drop, transform.position, transform.rotation);
				rigidbody2.gameObject.SendMessage("SetBouncesLeft", drop.bouncesLeft - 1);
				rigidbody2.velocity = transform.TransformDirection(Vector3.right * magnitude);
				rigidbody2.transform.parent = ReactionManager.instance.DropSack;
				ignoreList.Add(rigidbody2.collider);
			}
			if (num != 1)
			{
				Rigidbody rigidbody3 = (Rigidbody)UnityEngine.Object.Instantiate(this.drop, transform.position, transform.rotation);
				rigidbody3.gameObject.SendMessage("SetBouncesLeft", drop.bouncesLeft - 1);
				rigidbody3.velocity = transform.TransformDirection(Vector3.left * magnitude);
				rigidbody3.transform.parent = ReactionManager.instance.DropSack;
				ignoreList.Add(rigidbody3.collider);
			}
			if (num != 2)
			{
				Rigidbody rigidbody4 = (Rigidbody)UnityEngine.Object.Instantiate(this.drop, transform.position, transform.rotation);
				rigidbody4.gameObject.SendMessage("SetBouncesLeft", drop.bouncesLeft - 1);
				rigidbody4.velocity = transform.TransformDirection(Vector3.down * magnitude);
				rigidbody4.transform.parent = ReactionManager.instance.DropSack;
				ignoreList.Add(rigidbody4.collider);
			}
			if (num != 3)
			{
				Rigidbody rigidbody5 = (Rigidbody)UnityEngine.Object.Instantiate(this.drop, transform.position, transform.rotation);
				rigidbody5.gameObject.SendMessage("SetBouncesLeft", drop.bouncesLeft - 1);
				rigidbody5.velocity = transform.TransformDirection(Vector3.up * magnitude);
				rigidbody5.transform.parent = ReactionManager.instance.DropSack;
				ignoreList.Add(rigidbody5.collider);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			int num = ignoreList.IndexOf(other);
			if (num != -1)
			{
				ignoreList.RemoveAt(num);
			}
		}
	}
}
public class ReactionLevelManager : MonoBehaviour
{
	public class Level
	{
		public GameObject[,] pieces;

		public int par;

		public string animationName;

		public Level(GameObject[,] pieces, int par, string animationName)
		{
			this.pieces = pieces;
			this.par = par;
			this.animationName = animationName;
		}
	}

	public class Course
	{
		private string pieceTokenRegex = "";

		private Hashtable pieceTable = new Hashtable();

		public ArrayList levels = new ArrayList();

		public float difficulty;

		public int coursePar;

		public string description = "";

		public string name = "";

		public int numberOfLevels => levels.Count;

		public Course(string pathToCourseFolder, string[] pieceTokens, GameObject[] piecePrefabs)
		{
			StringBuilder stringBuilder = new StringBuilder(pieceTokens.Length * 4);
			stringBuilder.Append("(");
			for (int i = 0; i < pieceTokens.Length; i++)
			{
				stringBuilder.Append(pieceTokens[i] + ((i != pieceTokens.Length - 1) ? "|" : ""));
			}
			stringBuilder.Append(")");
			pieceTokenRegex = stringBuilder.ToString();
			if (pieceTokens.Length == piecePrefabs.Length)
			{
				for (int j = 0; j < pieceTokens.Length; j++)
				{
					pieceTable.Add(pieceTokens[j], piecePrefabs[j]);
				}
			}
			else
			{
				UnityEngine.Debug.Log("Error: Piece Tokens array length must match Piece Prefabs array length!");
			}
			using (StreamReader streamReader = File.OpenText(pathToCourseFolder + "/info.reactionInfo"))
			{
				int num = 0;
				string text = null;
				Match match = null;
				while ((text = streamReader.ReadLine()) != null)
				{
					num++;
					switch (num)
					{
					case 1:
						match = Regex.Match(text, "^\\s*name:\\s*(.*$)");
						if (match.Success)
						{
							name += match.Groups[1].Value;
						}
						break;
					case 2:
						match = Regex.Match(text, "^\\s*difficulty:\\s*([-+]?[0-9]*\\.?[0-9]+)\\s*$");
						if (match.Success)
						{
							difficulty = Convert.ToSingle(match.Groups[1].Value);
							break;
						}
						UnityEngine.Debug.Log("Line " + num + " of course info \"" + pathToCourseFolder + "\" incorrect.");
						break;
					default:
						match = Regex.Match(text, "^\\s*description:\\s*(.*$)");
						if (match.Success)
						{
							description += match.Groups[1].Value + "\n";
						}
						break;
					}
				}
			}
			AddLevels(pathToCourseFolder);
		}

		public void AddLevels(string pathToCourseFolder)
		{
			int num = 1;
			bool flag = false;
			while (!flag)
			{
				string text = pathToCourseFolder + "/" + num + ".reaction";
				if (File.Exists(text))
				{
					flag = !AddLevel(text);
					num++;
				}
				else
				{
					flag = true;
				}
			}
		}

		public bool AddLevel(string filePath)
		{
			if (!File.Exists(filePath))
			{
				return false;
			}
			using (StreamReader streamReader = File.OpenText(filePath))
			{
				string text = null;
				int num = 0;
				string animationName = "";
				int num2 = 0;
				Match match = null;
				string[,] array = new string[8, 8];
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("^\\s*");
				for (int i = 0; i < 8; i++)
				{
					stringBuilder.Append(pieceTokenRegex);
				}
				stringBuilder.Append("\\s*$");
				string pattern = stringBuilder.ToString();
				while ((text = streamReader.ReadLine()) != null)
				{
					num++;
					switch (num)
					{
					case 1:
						match = Regex.Match(text, "^\\s*intro animation:\\s*(.*$)");
						if (match.Success)
						{
							animationName = match.Groups[1].Value;
							continue;
						}
						UnityEngine.Debug.Log("Line " + num + " of level \"" + filePath + "\" incorrect.");
						return false;
					case 2:
						match = Regex.Match(text, "^\\s*par:\\s*([-+]?[0-9]+)\\s*$");
						if (match.Success)
						{
							num2 = Convert.ToInt32(match.Groups[1].Value);
							continue;
						}
						UnityEngine.Debug.Log("Line " + num + " of level \"" + filePath + "\" incorrect.");
						return false;
					}
					if (num >= 3 && num < 11)
					{
						match = Regex.Match(text, pattern);
						if (!match.Success)
						{
							UnityEngine.Debug.Log("Line " + num + " of level \"" + filePath + "\" incorrect.");
							return false;
						}
						for (int j = 0; j < 8; j++)
						{
							array[num - 3, j] = match.Groups[j + 1].Value;
						}
					}
				}
				if (num >= 10)
				{
					GameObject[,] array2 = new GameObject[8, 8];
					for (int k = 0; k < 8; k++)
					{
						for (int l = 0; l < 8; l++)
						{
							array2[k, l] = (GameObject)pieceTable[array[k, l]];
						}
					}
					levels.Add(new Level(array2, num2, animationName));
					coursePar += num2;
					return true;
				}
				UnityEngine.Debug.Log("Level \"" + filePath + "\" incomplete.");
			}
			return false;
		}
	}

	public const string realNumberRegex = "([-+]?[0-9]*\\.?[0-9]+)";

	public const string integerRegex = "([-+]?[0-9]+)";

	public const string nameRegex = "([A-Za-z0-9_]+)";

	public const string unsignedIntegerRegex = "([0-9]+)";

	public const string startOfLineRegex = "^\\s*";

	public const string endOfLineRegex = "\\s*$";

	public const string spaceRegex = "\\s*";

	public const string restOfLineRegex = "(.*$)";

	public const int boardSize = 8;

	private static ReactionLevelManager s_Instance;

	public string[] pieceTokens = new string[1] { "  " };

	public GameObject[] piecePrefabs;

	public ArrayList courses = new ArrayList();

	public static ReactionLevelManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(ReactionLevelManager)) as ReactionLevelManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one ReactionLevelManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int NumberOfCourses => courses.Count;

	private void Awake()
	{
		int num = 0;
		bool flag = false;
		while (!flag)
		{
			string text = Application.dataPath + "/reaction/courses/" + num;
			if (Directory.Exists(text))
			{
				courses.Add(new Course(text, pieceTokens, piecePrefabs));
				num++;
			}
			else
			{
				flag = true;
			}
		}
	}

	public Level GetLevelOfCourse(int courseNumber, int levelNumber)
	{
		if (courseNumber < 0 || courseNumber > courses.Count - 1)
		{
			return null;
		}
		if (!(courses[courseNumber] is Course course))
		{
			return null;
		}
		if (levelNumber < 0 || levelNumber > course.levels.Count - 1)
		{
			return null;
		}
		return course.levels[levelNumber] as Level;
	}

	public Level GetLevelOfCourse(Course course, int levelNumber)
	{
		if (course == null)
		{
			return null;
		}
		if (levelNumber < 0 || levelNumber > course.levels.Count - 1)
		{
			return null;
		}
		return course.levels[levelNumber] as Level;
	}

	public int NumberOfLevelsInCourse(int courseNumber)
	{
		if (courseNumber < 0 || courseNumber > courses.Count - 1)
		{
			return 0;
		}
		if (!(courses[courseNumber] is Course course))
		{
			return 0;
		}
		return course.levels.Count;
	}

	public Course GetCourse(int courseNumber)
	{
		if (courseNumber < 0 || courseNumber > courses.Count - 1)
		{
			return null;
		}
		return courses[courseNumber] as Course;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class ReactionManager : MonoBehaviour
{
	private class <Start>__59 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal int <250:hour>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__59(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					AudioManager.instance.PlayMusic(<>THIS.titleMusic, 0f, 0.4f);
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
				case 2:
					if (SplashManager.instance.performing)
					{
						$current = 0;
						$PC = 2;
					}
					else
					{
						<>THIS.sunFly.SendMessage("Fly", true);
						$current = new WaitForSeconds(0.2f);
						$PC = 3;
					}
					break;
				case 3:
				case 4:
					if (<>THIS.sunFly.m_IsFlying)
					{
						$current = 0;
						$PC = 4;
						break;
					}
					GUIBase.instance.StartCodeDialog();
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 5;
						break;
					}
					goto case 5;
				case 5:
					<250:hour> = DateTime.Now.Hour;
					if (<250:hour> > 0 && <250:hour> < 5)
					{
						CharacterManager.instance.PlayRandomWelcomeLate();
					}
					else if ((<250:hour> > 4) & (<250:hour> < 12))
					{
						CharacterManager.instance.PlayRandomWelcomeMorning();
					}
					else if ((<250:hour> > 11) & (<250:hour> < 17))
					{
						CharacterManager.instance.PlayRandomWelcomeAfternoon();
					}
					else
					{
						CharacterManager.instance.PlayRandomWelcomeEvening();
					}
					goto case 6;
				case 6:
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = 0;
						$PC = 6;
					}
					else
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 7;
					}
					break;
				case 7:
					StateManager.instance.State = States.BetweenGames;
					ReactionUIManager.instance.StartNewGameDialog(canQuit: false);
					$current = 0;
					$PC = 8;
					break;
				case 8:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayIntervalOrClick>__60 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal float <60:timer>;

		internal float <p:delay>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayIntervalOrClick>__60(ReactionManager @this, bool initialized, float delay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:delay> = delay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<60:timer> = 0f;
					goto case 1;
				case 1:
					if (<60:timer> < <p:delay> && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						<60:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayClickOrFinishedPlaying>__61 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal Animation <p:anim>;

		internal IEnumerator <251:$s_14>;

		internal AnimationState <251:animationState>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayClickOrFinishedPlaying>__61(ReactionManager @this, bool initialized, Animation anim)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:anim> = anim;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (<p:anim>.isPlaying && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						$current = 0;
						$PC = 1;
						break;
					}
					if (<p:anim>.isPlaying)
					{
						<251:$s_14> = <p:anim>.GetEnumerator();
						try
						{
							while (<251:$s_14>.MoveNext())
							{
								<251:animationState> = (AnimationState)<251:$s_14>.Current;
								<251:animationState>.speed *= 10f;
							}
						}
						finally
						{
							(<251:$s_14> as IDisposable)?.Dispose();
						}
					}
					goto case 2;
				case 2:
					if (<p:anim>.isPlaying)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <Win>__62 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal int <252:personalBest>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Win>__62(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					StateManager.instance.State = States.Won;
					<>THIS.lastScore = <>THIS.GetScore();
					<>THIS.lastBrainBonus = Mathf.Clamp(Mathf.Pow((float)<>THIS.lastScore / 150000f, 0.8f), 0.1f, 2f);
					BrainManager.instance.BrainUsage += <>THIS.lastBrainBonus;
					<252:personalBest> = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "PersonalBest" + <>THIS.course.name, 99999999);
					if (<>THIS.TotalShots < <252:personalBest>)
					{
						PlayerPrefs.SetInt(GameNameManager.instance.gameName + "PersonalBest" + <>THIS.course.name, <>THIS.TotalShots);
					}
					<>THIS.gameObject.SendMessage("PlayRandomWin");
					AudioManager.instance.PlayMusic(<>THIS.titleMusic, 0.25f, 0.4f);
					<>THIS.Invoke("ToggleFireworksOn", UnityEngine.Random.Range(1f, 1.5f));
					<>THIS.congratsObject.active = true;
					<>THIS.congratsObject.SendMessage("Fly", true);
					$current = <>THIS.StartCoroutine("FloatAwayBoard");
					$PC = 1;
					break;
				case 1:
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 5f);
					$PC = 2;
					break;
				case 2:
					<>THIS.congratsObject.SendMessage("Fly", false);
					$current = new WaitForSeconds(0.5f);
					$PC = 3;
					break;
				case 3:
					HighscoreManager.instance.AddScore(<>THIS.lastScore);
					<>THIS.congratsObject.active = false;
					StateManager.instance.State = States.BetweenGames;
					<>THIS.gameObject.SendMessage("StartEndGameDialog", true);
					if (<>THIS.courseSelection == 0)
					{
						PlayerPrefs.SetInt(GameNameManager.instance.gameName + "CourseSelection", <>THIS.courseSelection + 1);
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <InitiateNewGame>__63 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal BoardMover <253:boardM>;

		internal Transform <254:boardDiscard>;

		internal GameObject <255:ballSackGO>;

		internal GameObject <256:dropSackGO>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <InitiateNewGame>__63(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.fireworksGuns.SendMessage("Toggle", false);
					<>THIS.asteroidLightningEmitter.SendMessage("SetTarget", <>THIS.asteroidLightningTarget);
					<>THIS.asteroidLightningEmitter.BroadcastMessage("Toggle", true);
					$current = new WaitForSeconds(0.6f);
					$PC = 1;
					break;
				case 1:
					<253:boardM> = UnityEngine.Object.Instantiate(<>THIS.boardPrefab, <>THIS.gameAsteroid.position, <>THIS.gameAsteroid.rotation) as BoardMover;
					<253:boardM>.transform.parent = <>THIS.gameAsteroid;
					<253:boardM>.transform.localPosition = Vector3.zero;
					<253:boardM>.transform.localScale = Vector3.one;
					<>THIS.currentBoard = <253:boardM>.gameObject;
					<254:boardDiscard> = UnityEngine.Object.Instantiate(<>THIS.boardDiscardHalfPrefab, <>THIS.gameAsteroid.position, <>THIS.gameAsteroid.rotation) as Transform;
					<254:boardDiscard>.transform.parent = <>THIS.gameAsteroid;
					<254:boardDiscard>.transform.localPosition = Vector3.zero;
					<254:boardDiscard>.transform.localScale = Vector3.one;
					<255:ballSackGO> = GameObject.FindWithTag("Ball Sack");
					if ((bool)<255:ballSackGO>)
					{
						<>THIS.ballSack = <255:ballSackGO>.transform;
					}
					else
					{
						UnityEngine.Debug.Log("Error: Cannot find ball sack.");
					}
					<256:dropSackGO> = GameObject.FindWithTag("Drop Sack");
					if ((bool)<256:dropSackGO>)
					{
						<>THIS.dropSack = <256:dropSackGO>.transform;
					}
					else
					{
						UnityEngine.Debug.Log("Error: Cannot find drop sack.");
					}
					<>THIS.fullAsteroid.gameObject.active = false;
					<>THIS.asteroidLightningEmitter.BroadcastMessage("Toggle", false);
					AudioManager.instance.PlayMusic(<>THIS.gameMusic, 7f);
					$current = new WaitForSeconds(3.5f);
					$PC = 2;
					break;
				case 2:
					<>THIS.floatInCrumb.Play();
					$current = new WaitForSeconds(2f);
					$PC = 3;
					break;
				case 3:
					LevelManager.instance.Level = 1;
					<>THIS.TotalShots = 0;
					<>THIS.Shots = 0;
					<>THIS.BallCount = 0;
					<>THIS.pars = 0;
					<>THIS.birdies = 0;
					<>THIS.eagles = 0;
					<>THIS.course = ReactionLevelManager.instance.GetCourse(<>THIS.courseSelection);
					LevelManager.instance.postfix = " / " + <>THIS.course.numberOfLevels;
					<>THIS.LoadBoard(<>THIS.courseSelection, LevelManager.instance.Level - 1);
					<>THIS.levelRetries = 0;
					<>THIS.fullAsteroid.gameObject.active = true;
					StateManager.instance.State = States.Playing;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <FloatAwayBoard>__64 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <FloatAwayBoard>__64(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if ((bool)<>THIS.currentBoard)
					{
						<>THIS.StopCoroutine("LevelComplete");
						<>THIS.StopCoroutine("RetryLevel");
						$current = <>THIS.StartCoroutine("DisposeGamePieces");
						$PC = 1;
						break;
					}
					goto IL_00bf;
				case 1:
					<>THIS.floatAwayCrumb.Play();
					<>THIS.currentBoard.AddComponent(typeof(Rigidbody));
					$current = new WaitForSeconds(3f);
					$PC = 2;
					break;
				case 2:
					UnityEngine.Object.Destroy(<>THIS.currentBoard);
					<>THIS.currentBoard = null;
					goto IL_00bf;
				default:
					{
						return false;
					}
					IL_00bf:
					$PC = -1;
					goto default;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <DisposeCurrentGame>__65 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DisposeCurrentGame>__65(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = <>THIS.StartCoroutine("FloatAwayBoard");
					$PC = 1;
					return true;
				case 1:
					CharacterManager.instance.PlayRandomNewGame();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <LevelComplete>__66 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal IEnumerator <257:$s_15>;

		internal Transform <257:child>;

		internal IEnumerator <258:$s_16>;

		internal Transform <258:child>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <LevelComplete>__66(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<>THIS.levelCompleteLock)
					{
						$PC = -1;
						goto default;
					}
					ReactionUIManager.instance.CloseDialogsForEndGame();
					if (LevelManager.instance.Level == ReactionLevelManager.instance.NumberOfLevelsInCourse(<>THIS.courseSelection))
					{
						StateManager.instance.State = States.Won;
					}
					$current = new WaitForSeconds(0.33f);
					$PC = 1;
					break;
				case 1:
					if (<>THIS.levelCompleteLock)
					{
						$PC = -1;
						goto default;
					}
					if (<>THIS.Shots < <>THIS.Par - 1)
					{
						CharacterManager.instance.PlayRandomExcellentMove();
						goto case 2;
					}
					if (<>THIS.Shots < <>THIS.Par)
					{
						CharacterManager.instance.PlayRandomGoodMove();
						goto case 3;
					}
					if (<>THIS.Shots == <>THIS.Par)
					{
						CharacterManager.instance.PlayRandomIndifferentMove();
						goto case 4;
					}
					if (<>THIS.Shots <= <>THIS.Par + 1)
					{
						CharacterManager.instance.PlayRandomBadMove();
						goto case 5;
					}
					CharacterManager.instance.PlayRandomHorribleMove();
					goto case 6;
				case 2:
					if (CharacterManager.instance.State == CharacterManager.States.excellentMove)
					{
						if (<>THIS.levelCompleteLock)
						{
							$PC = -1;
							goto default;
						}
						$current = 0;
						$PC = 2;
						break;
					}
					goto IL_02b7;
				case 3:
					if (CharacterManager.instance.State == CharacterManager.States.goodMove)
					{
						if (<>THIS.levelCompleteLock)
						{
							$PC = -1;
							goto default;
						}
						$current = 0;
						$PC = 3;
						break;
					}
					goto IL_02b7;
				case 4:
					if (CharacterManager.instance.State == CharacterManager.States.indifferentMove)
					{
						if (<>THIS.levelCompleteLock)
						{
							$PC = -1;
							goto default;
						}
						$current = 0;
						$PC = 4;
						break;
					}
					goto IL_02b7;
				case 5:
					if (CharacterManager.instance.State == CharacterManager.States.badMove)
					{
						if (<>THIS.levelCompleteLock)
						{
							$PC = -1;
							goto default;
						}
						$current = 0;
						$PC = 5;
						break;
					}
					goto IL_02b7;
				case 6:
					if (CharacterManager.instance.State != CharacterManager.States.horribleMove)
					{
						goto IL_02b7;
					}
					if (<>THIS.levelCompleteLock)
					{
						$PC = -1;
						goto default;
					}
					$current = 0;
					$PC = 6;
					break;
				case 7:
					<257:$s_15> = <>THIS.DropSack.GetEnumerator();
					try
					{
						while (<257:$s_15>.MoveNext())
						{
							<257:child> = (Transform)<257:$s_15>.Current;
							<257:child>.gameObject.SendMessage("Destroy");
						}
					}
					finally
					{
						(<257:$s_15> as IDisposable)?.Dispose();
					}
					$current = 0;
					$PC = 8;
					break;
				case 8:
					<258:$s_16> = <>THIS.DropSack.GetEnumerator();
					try
					{
						while (<258:$s_16>.MoveNext())
						{
							<258:child> = (Transform)<258:$s_16>.Current;
							<258:child>.gameObject.SendMessage("Destroy");
						}
					}
					finally
					{
						(<258:$s_16> as IDisposable)?.Dispose();
					}
					if (LevelManager.instance.Level == ReactionLevelManager.instance.NumberOfLevelsInCourse(<>THIS.courseSelection))
					{
						<>THIS.StartCoroutine("Win");
					}
					else
					{
						LevelManager.instance.Level++;
						GUITextHighlight.Highlight(LevelManager.instance.levelTextObject, 1.5f);
						<>THIS.levelRetries = 0;
						<>THIS.Shots = 0;
						<>THIS.LoadBoard(<>THIS.courseSelection, LevelManager.instance.Level - 1);
					}
					<>THIS.retryLock = false;
					$PC = -1;
					goto default;
				default:
					{
						return false;
					}
					IL_02b7:
					if (<>THIS.levelCompleteLock)
					{
						$PC = -1;
						goto default;
					}
					<>THIS.retryLock = true;
					if (<>THIS.Shots < <>THIS.Par - 1)
					{
						<>THIS.eagles++;
					}
					else if (<>THIS.Shots < <>THIS.Par)
					{
						<>THIS.birdies++;
					}
					else if (<>THIS.Shots == <>THIS.Par)
					{
						<>THIS.pars++;
					}
					$current = <>THIS.StartCoroutine("DisposeGamePieces");
					$PC = 7;
					break;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
				return;
			}
			$PC = -1;
		}
	}

	private class <RetryLevel>__67 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <RetryLevel>__67(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<>THIS.retryLock)
					{
						$PC = -1;
						goto default;
					}
					<>THIS.levelCompleteLock = true;
					AudioSourcex.PlayCrumbAtTransform(<>THIS.retryCrumb, Camera.main.transform);
					<>THIS.DisposeGamePiecesNow();
					$current = 0;
					$PC = 1;
					break;
				case 1:
					<>THIS.DisposeGamePiecesNow();
					$current = new WaitForSeconds(0.1f);
					$PC = 2;
					break;
				case 2:
					<>THIS.DisposeGamePiecesNow();
					<>THIS.TotalShots -= <>THIS.Shots - <>THIS.levelRetries;
					<>THIS.levelRetries++;
					<>THIS.Shots = <>THIS.levelRetries;
					<>THIS.TotalShots++;
					GUITextHighlight.Highlight(<>THIS.totalShotsTextObject, 2f);
					<>THIS.LoadBoard(<>THIS.courseSelection, LevelManager.instance.Level - 1);
					<>THIS.levelCompleteLock = false;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <DisposeGamePieces>__68 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal float <68:timer>;

		internal float <259:effectLength>;

		internal IEnumerator <261:$s_18>;

		internal Transform <261:child>;

		internal IEnumerator <262:$s_19>;

		internal Transform <262:child>;

		internal IEnumerator <260:$s_17>;

		internal Transform <260:child>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DisposeGamePieces>__68(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<68:timer> = 0f;
					<259:effectLength> = 0.5f;
					<260:$s_17> = <>THIS.DropSack.GetEnumerator();
					try
					{
						while (<260:$s_17>.MoveNext())
						{
							<260:child> = (Transform)<260:$s_17>.Current;
							<260:child>.gameObject.SendMessage("Destroy");
						}
					}
					finally
					{
						(<260:$s_17> as IDisposable)?.Dispose();
					}
					goto case 1;
				case 1:
					if (!(<68:timer> >= <259:effectLength>))
					{
						<68:timer> += Time.deltaTime;
						<261:$s_18> = <>THIS.ballSack.GetEnumerator();
						try
						{
							while (<261:$s_18>.MoveNext())
							{
								<261:child> = (Transform)<261:$s_18>.Current;
								Transform transform = <261:child>;
								Vector3 one = Vector3.one;
								Vector3 to = new Vector3(0.01f, 0.01f, 0.01f);
								transform.localScale = Vector3.Lerp(one, to, <68:timer> / <259:effectLength>);
							}
						}
						finally
						{
							(<261:$s_18> as IDisposable)?.Dispose();
						}
						$current = 0;
						$PC = 1;
						return true;
					}
					<262:$s_19> = <>THIS.ballSack.GetEnumerator();
					try
					{
						while (<262:$s_19>.MoveNext())
						{
							<262:child> = (Transform)<262:$s_19>.Current;
							UnityEngine.Object.Destroy(<262:child>.gameObject);
						}
					}
					finally
					{
						(<262:$s_19> as IDisposable)?.Dispose();
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <SunFlare>__69 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		internal float <263:timer>;

		internal GlowEffect <264:glow>;

		internal float <265:startIntensity>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <SunFlare>__69(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.sunFlareCrumb.Play();
					<263:timer> = 0f;
					<264:glow> = Camera.main.GetComponent(typeof(GlowEffect)) as GlowEffect;
					if (!<264:glow>)
					{
						$PC = -1;
						goto default;
					}
					<265:startIntensity> = <264:glow>.glowIntensity;
					goto case 1;
				case 1:
					if (!(<263:timer> >= 0.75f))
					{
						<264:glow>.glowIntensity = Mathfx.Berp(<265:startIntensity>, 1.75f, <263:timer> / 0.75f);
						<263:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						break;
					}
					<263:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<263:timer> >= 0.75f))
					{
						<264:glow>.glowIntensity = Mathf.Lerp(1.75f, <265:startIntensity>, <263:timer> / 0.75f);
						<263:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<264:glow>.glowIntensity = <265:startIntensity>;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <BoardIntroAnimation>__70 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <BoardIntroAnimation>__70(ReactionManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (CharacterManager.instance.State == CharacterManager.States.newGame)
					{
						$current = 0;
						$PC = 1;
						break;
					}
					CharacterManager.instance.PlayNamedAnimationOfNamedType("Level Intro", <>THIS.level.animationName);
					goto case 2;
				case 2:
					if (CharacterManager.instance.State == CharacterManager.States.custom)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private static ReactionManager s_Instance;

	private int boardSize = 8;

	private float spacing = 0.44f;

	private GameObject currentBoard;

	public ReactionBall[] ballPrefabs;

	public Transform ballSack;

	public GameObject fireworksGuns;

	public FlyInAndOut sunFly;

	public GameObject asteroidLightningEmitter;

	public Transform asteroidLightningTarget;

	public Transform gameAsteroid;

	public Transform fullAsteroid;

	public BoardMover boardPrefab;

	public Transform boardDiscardHalfPrefab;

	private bool gameUpToDispose;

	public AudioClip titleMusic;

	public AudioClip gameMusic;

	public GameObject congratsObject;

	public int ballCount;

	private Transform dropSack;

	public GUIText totalShotsTextObject;

	private int totalShots;

	public GUIText shotsTextObject;

	private int shots;

	public GUIText parTextObject;

	private int par;

	public TextButton retryLevelButton;

	public int courseSelection;

	public float lastBrainBonus;

	public int pars;

	public int birdies;

	public int eagles;

	public int lastScore;

	public ReactionLevelManager.Course course;

	private int levelRetries;

	public AudioCrumb retryCrumb;

	public AudioCrumb floatInCrumb;

	public AudioCrumb floatAwayCrumb;

	public AudioCrumb sunFlareCrumb;

	private bool retryLock;

	private bool levelCompleteLock;

	private ReactionLevelManager.Level level;

	public static ReactionManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(ReactionManager)) as ReactionManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one ReactionManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int BallCount
	{
		get
		{
			return ballCount;
		}
		set
		{
			ballCount = value;
		}
	}

	public Transform DropSack
	{
		get
		{
			if (!dropSack)
			{
				dropSack = GameObject.FindGameObjectWithTag("Drop Sack").transform;
			}
			return dropSack;
		}
	}

	public int TotalShots
	{
		get
		{
			return totalShots;
		}
		set
		{
			totalShots = value;
			totalShotsTextObject.text = "Total Shots: " + totalShots.ToString("N0");
		}
	}

	public int Shots
	{
		get
		{
			return shots;
		}
		set
		{
			shots = value;
			shotsTextObject.text = "Shots: " + shots.ToString("N0");
		}
	}

	public int Par
	{
		get
		{
			return par;
		}
		set
		{
			par = value;
			parTextObject.text = "Par: " + par.ToString("N0");
		}
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}

	private IEnumerator Start()
	{
		return new <Start>__59(this, initialized: false);
	}

	private IEnumerator DelayIntervalOrClick(float delay)
	{
		return new <DelayIntervalOrClick>__60(this, initialized: false, delay);
	}

	private IEnumerator DelayClickOrFinishedPlaying(Animation anim)
	{
		return new <DelayClickOrFinishedPlaying>__61(this, initialized: false, anim);
	}

	private IEnumerator Win()
	{
		return new <Win>__62(this, initialized: false);
	}

	private void ToggleFireworksOn()
	{
		fireworksGuns.SendMessage("Toggle", true);
	}

	private IEnumerator InitiateNewGame()
	{
		return new <InitiateNewGame>__63(this, initialized: false);
	}

	private int GetScore()
	{
		return (int)Mathf.Max(1f, (float)(1000 * (course.coursePar * 3 - TotalShots) + 2000 * pars + 3000 * birdies + 4000 * eagles) * course.difficulty);
	}

	private IEnumerator FloatAwayBoard()
	{
		return new <FloatAwayBoard>__64(this, initialized: false);
	}

	private IEnumerator DisposeCurrentGame()
	{
		return new <DisposeCurrentGame>__65(this, initialized: false);
	}

	private void DoneNewGame()
	{
		gameUpToDispose = true;
	}

	private IEnumerator LevelComplete()
	{
		return new <LevelComplete>__66(this, initialized: false);
	}

	private IEnumerator RetryLevel()
	{
		return new <RetryLevel>__67(this, initialized: false);
	}

	private void RetryLevelPressed()
	{
		if (StateManager.instance.State == States.Playing)
		{
			StartCoroutine("RetryLevel");
		}
	}

	private IEnumerator DisposeGamePieces()
	{
		return new <DisposeGamePieces>__68(this, initialized: false);
	}

	private void DisposeGamePiecesNow()
	{
		foreach (Transform item in DropSack)
		{
			item.gameObject.SendMessage("Destroy");
		}
		foreach (Transform item2 in ballSack)
		{
			UnityEngine.Object.Destroy(item2.gameObject);
		}
	}

	private IEnumerator SunFlare()
	{
		return new <SunFlare>__69(this, initialized: false);
	}

	private bool IsABall(GameObject go)
	{
		ReactionBall[] array = ballPrefabs;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			ReactionBall reactionBall = array[i];
			if (go == reactionBall.gameObject)
			{
				return true;
			}
		}
		return false;
	}

	private void LoadBoard(int courseNumber, int levelNumber)
	{
		level = ReactionLevelManager.instance.GetLevelOfCourse(courseNumber, levelNumber);
		if (level == null)
		{
			UnityEngine.Debug.Log("Cannot find level " + levelNumber + " in course number " + courseNumber);
			return;
		}
		Par = level.par;
		LevelManager.instance.Level = levelNumber + 1;
		BallCount = 0;
		for (int i = 0; i < 8; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				Vector3 vector = new Vector3((float)j * spacing, (float)i * (0f - spacing), 0f);
				if (IsABall(level.pieces[i, j]))
				{
					BallCount++;
				}
				GameObject gameObject = UnityEngine.Object.Instantiate(level.pieces[i, j], ballSack.transform.TransformDirection(vector), ballSack.transform.rotation) as GameObject;
				gameObject.transform.parent = ballSack;
				gameObject.transform.localPosition = vector;
			}
		}
		StartCoroutine("BoardIntroAnimation");
	}

	private IEnumerator BoardIntroAnimation()
	{
		return new <BoardIntroAnimation>__70(this, initialized: false);
	}
}
public class ReactionMirror : MonoBehaviour
{
	private class <Start>__71 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionMirror <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__71(ReactionMirror @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (!(<>THIS.transform.localScale.x >= 0.99f))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<>THIS.transform.localScale, Vector3.one, Time.deltaTime * <>THIS.growSpeed);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.localScale = Vector3.one;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public ArrayList ignoreList = new ArrayList();

	public float growSpeed = 5f;

	public AudioClip soundEffect;

	public float loudness = 0.5f;

	private IEnumerator Start()
	{
		return new <Start>__71(this, initialized: false);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Drop") && !ignoreList.Contains(other))
		{
			Rigidbody rigidbody = other.rigidbody;
			Vector3 velocity = rigidbody.velocity;
			rigidbody.velocity = velocity * -1f;
			ignoreList.Add(other);
			other.gameObject.SendMessage("DidBounce");
			AudioSource.PlayClipAtPoint(soundEffect, transform.position, loudness);
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			int num = ignoreList.IndexOf(other);
			if (num != -1)
			{
				ignoreList.RemoveAt(num);
			}
		}
	}
}
public class ReactionUIManager : MonoBehaviour
{
	public class Options
	{
		public float soundVolume;

		public float musicVolume;

		public bool fullScreen;

		public Options()
		{
			soundVolume = AudioManager.instance.SoundVolume;
			musicVolume = AudioManager.instance.MusicVolume;
			fullScreen = Screen.fullScreen;
		}

		public void Activate()
		{
			Screen.fullScreen = fullScreen;
		}
	}

	public class NewGame
	{
		public bool canQuit;

		public int courseSelection;

		public NewGame()
		{
			courseSelection = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "CourseSelection");
		}

		public void Activate()
		{
			ReactionManager.instance.courseSelection = courseSelection;
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "CourseSelection", courseSelection);
		}
	}

	private class <ScoresButtonPressed>__72 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionUIManager <>THIS;

		internal Transform <267:newThing>;

		internal IEnumerator <266:$s_20>;

		internal Transform <266:child>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ScoresButtonPressed>__72(ReactionUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (StateManager.instance.State == States.NewGameDialog)
					{
						StateManager.instance.State = <>THIS.newGameSavedStateBeforeDialog;
						<>THIS.newGameDialog.SetActive(isActive: false);
						$current = new WaitForSeconds(0.2f);
						$PC = 1;
						return true;
					}
					goto case 1;
				case 1:
					<>THIS.scoresSavedStateBeforeDialog = StateManager.instance.State;
					<266:$s_20> = <>THIS.graphContainer.GetEnumerator();
					try
					{
						while (<266:$s_20>.MoveNext())
						{
							<266:child> = (Transform)<266:$s_20>.Current;
							UnityEngine.Object.Destroy(<266:child>.gameObject);
						}
					}
					finally
					{
						(<266:$s_20> as IDisposable)?.Dispose();
					}
					<267:newThing> = UnityEngine.Object.Instantiate(<>THIS.graphPrefab, <>THIS.graphContainer.position, <>THIS.graphContainer.rotation) as Transform;
					<267:newThing>.parent = <>THIS.graphContainer;
					<267:newThing>.localScale = Vector3.one;
					StateManager.instance.State = States.ScoresDialog;
					<>THIS.scoresDialog.SetActive(isActive: true);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <ScoresNewGamePressed>__73 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ScoresNewGamePressed>__73(ReactionUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					StateManager.instance.State = <>THIS.scoresSavedStateBeforeDialog;
					<>THIS.scoresDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					<>THIS.StartNewGameDialog(<>THIS.newGameSavedStateBeforeDialog != States.Playing && <>THIS.scoresSavedStateBeforeDialog != States.Playing);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <HighlightEndGameDialog>__74 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <HighlightEndGameDialog>__74(ReactionUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 4:
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.newPersonalBest, 2f);
					$current = new WaitForSeconds(0.33f);
					$PC = 2;
					break;
				case 2:
					GUITextHighlight.Highlight(<>THIS.finalScore, 1.33f);
					$current = new WaitForSeconds(0.33f);
					$PC = 3;
					break;
				case 3:
					GUITextHighlight.Highlight(<>THIS.brainUsage, 2f);
					$current = new WaitForSeconds(1f);
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndDialogConfirm>__75 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndDialogConfirm>__75(ReactionUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					<>THIS.endGameDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndDialogScores>__76 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndDialogScores>__76(ReactionUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					<>THIS.endGameDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					<>THIS.StartCoroutine("ScoresButtonPressed");
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static ReactionUIManager s_Instance;

	public DialogBoxHandler exitDialogBox;

	private States exitSavedStateBeforeDialog;

	public GameObject pausedIndicator;

	public DialogBoxHandler optionsDialogBox;

	public GUIText soundVolumeText;

	public GUIText musicVolumeText;

	public ToggleButton fullScreenCheckbox;

	private Options savedOptions;

	private States optionsSavedStateBeforeDialog;

	public DialogBoxHandler newGameDialog;

	public GameObject quitText;

	public GameObject cancelText;

	public GUIText courseStats;

	public GUIText courseDescription;

	private States newGameSavedStateBeforeDialog;

	public NewGame newGamePreferences;

	public DialogBoxHandler scoresDialog;

	public Transform graphPrefab;

	public Transform graphContainer;

	private States scoresSavedStateBeforeDialog;

	public GameObject endGameSendToAFriend;

	public DialogBoxHandler endGameDialog;

	public GUIText newPersonalBest;

	public GUIText brainUsage;

	public GUIText stats;

	public GUIText finalScore;

	private States endGameSavedStateBeforeDialog;

	public static ReactionUIManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(ReactionUIManager)) as ReactionUIManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one ReactionUIManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}

	private void ExitButtonPressed()
	{
		exitSavedStateBeforeDialog = StateManager.instance.State;
		PauseManager.instance.SetPaused(on: true, pauseMusicToo: false);
		StateManager.instance.State = States.DialogBox;
		exitDialogBox.SetActive(isActive: true);
	}

	private void ExitDialogCancel()
	{
		exitDialogBox.SetActive(isActive: false);
		PauseManager.instance.SetPaused(on: false, pauseMusicToo: false);
		StateManager.instance.State = exitSavedStateBeforeDialog;
	}

	private void ExitDialogConfirm()
	{
		Application.Quit();
		exitDialogBox.SetActive(isActive: false);
	}

	private void PauseButtonPressed()
	{
		PauseManager.instance.Paused = true;
		pausedIndicator.BroadcastMessage("SetVisible", true);
		pausedIndicator.BroadcastMessage("ResetButton");
	}

	private void ResumeButtonPressed()
	{
		PauseManager.instance.Paused = false;
		pausedIndicator.BroadcastMessage("ResetButton");
		pausedIndicator.BroadcastMessage("SetVisible", false);
	}

	private void OptionsButtonPressed()
	{
		savedOptions = new Options();
		optionsSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.DialogBox;
		optionsDialogBox.SetActive(isActive: true);
		UpdateOptionsJunk();
	}

	private void UpdateOptionsJunk()
	{
		OptionsUpdateAudioTexts();
		fullScreenCheckbox.selected = savedOptions.fullScreen;
		fullScreenCheckbox.UpdateAppearance();
	}

	private void OptionsDialogCancel()
	{
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsDialogConfirm()
	{
		optionsDialogBox.SetActive(isActive: false);
		savedOptions.Activate();
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsMusicDecrease()
	{
		AudioManager.instance.MusicVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsMusicIncrease()
	{
		AudioManager.instance.MusicVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundDecrease()
	{
		AudioManager.instance.SoundVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundIncrease()
	{
		AudioManager.instance.SoundVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsUpdateAudioTexts()
	{
		musicVolumeText.text = "Music Volume: " + AudioManager.instance.MusicVolumeInt * 10 + "%";
		soundVolumeText.text = "Sound Volume: " + AudioManager.instance.SoundVolumeInt * 10 + "%";
	}

	private void OptionsUseFullScreenPressed()
	{
		savedOptions.fullScreen = !savedOptions.fullScreen;
	}

	public void StartNewGameDialog(bool canQuit)
	{
		newGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.NewGameDialog;
		newGameDialog.SetActive(isActive: true);
		quitText.active = canQuit;
		cancelText.active = !canQuit;
		newGamePreferences = new NewGame();
		newGamePreferences.canQuit = canQuit;
		UpdateNewGameText();
	}

	public void StartNewGameDialog()
	{
		StartNewGameDialog(canQuit: false);
	}

	private void NewGameCancelPressed()
	{
		StateManager.instance.State = newGameSavedStateBeforeDialog;
		newGameDialog.SetActive(isActive: false);
		if (newGamePreferences.canQuit)
		{
			Application.Quit();
		}
	}

	private void NewGameConfirmPressed()
	{
		StateManager.instance.State = States.BlockingAnimation;
		newGameDialog.SetActive(isActive: false);
		newGamePreferences.Activate();
		gameObject.SendMessage("DisposeCurrentGame");
	}

	private void NewGameNextCoursePressed()
	{
		newGamePreferences.courseSelection++;
		if (newGamePreferences.courseSelection >= ReactionLevelManager.instance.NumberOfCourses)
		{
			newGamePreferences.courseSelection = 0;
		}
		UpdateNewGameText();
	}

	private void NewGamePreviousCoursePressed()
	{
		newGamePreferences.courseSelection--;
		if (newGamePreferences.courseSelection < 0)
		{
			newGamePreferences.courseSelection = ReactionLevelManager.instance.NumberOfCourses - 1;
		}
		UpdateNewGameText();
	}

	private void UpdateNewGameText()
	{
		if (newGamePreferences.courseSelection >= ReactionLevelManager.instance.NumberOfCourses)
		{
			newGamePreferences.courseSelection = 0;
		}
		if (newGamePreferences.courseSelection < 0)
		{
			newGamePreferences.courseSelection = ReactionLevelManager.instance.NumberOfCourses - 1;
		}
		ReactionLevelManager.Course course = ReactionLevelManager.instance.GetCourse(newGamePreferences.courseSelection);
		int num = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "PersonalBest" + course.name, 0);
		courseDescription.text = course.description;
		courseStats.text = course.name + "\nLevels: " + course.numberOfLevels.ToString("N0") + "\nCourse Par: " + course.coursePar + "\nDifficulty: " + (course.difficulty * 100f).ToString("N0") + "%\nPersonal Best: " + ((num == 0) ? "N/A" : (num.ToString("N0") + " Shots"));
	}

	private IEnumerator ScoresButtonPressed()
	{
		return new <ScoresButtonPressed>__72(this, initialized: false);
	}

	private void ScoresDonePressed()
	{
		scoresDialog.SetActive(isActive: false);
		StateManager.instance.State = scoresSavedStateBeforeDialog;
	}

	private IEnumerator ScoresNewGamePressed()
	{
		return new <ScoresNewGamePressed>__73(this, initialized: false);
	}

	public void CloseDialogsForEndGame()
	{
		if (scoresDialog.Active)
		{
			ScoresDonePressed();
		}
		if (newGameDialog.Active)
		{
			NewGameCancelPressed();
		}
		if (optionsDialogBox.Active)
		{
			OptionsDialogCancel();
		}
		if (endGameDialog.Active)
		{
			EndDialogConfirm();
		}
	}

	public void StartEndGameDialog()
	{
		CloseDialogsForEndGame();
		endGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.EndGameDialog;
		endGameDialog.SetActive(isActive: true);
		if (Application.platform != RuntimePlatform.OSXEditor && Application.platform != RuntimePlatform.OSXPlayer)
		{
			endGameSendToAFriend.SetActiveRecursively(state: false);
		}
		stats.text = "Course Played: " + ReactionManager.instance.course.name + "\n Total Shots: " + ReactionManager.instance.TotalShots.ToString("N0") + "\n  Pars: " + ReactionManager.instance.pars.ToString("N0") + ", Birdies: " + ReactionManager.instance.birdies.ToString("N0") + ", Eagles: " + ReactionManager.instance.eagles.ToString("N0") + "\n Course Par: " + ReactionManager.instance.course.coursePar.ToString("N0") + "\n Course Difficulty: " + (ReactionManager.instance.course.difficulty * 100f).ToString("N0") + "%";
		finalScore.text = "Final Score: " + ReactionManager.instance.lastScore.ToString("N0");
		float lastBrainBonus = ReactionManager.instance.lastBrainBonus;
		brainUsage.text = "Brain Usage: " + ((!(lastBrainBonus > 0f)) ? "-" : "+") + lastBrainBonus.ToString("N1") + "%";
		string text = ((PlayerPrefs.GetInt(GameNameManager.instance.gameName + "WasBestScore", 0) != 1) ? ("Only " + (PlayerPrefs.GetInt(GameNameManager.instance.gameName + "BestScore") - PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LastScore")).ToString("N0") + " points\nfrom personal best!") : "New Personal Best!");
		newPersonalBest.guiText.text = text;
		StartCoroutine("HighlightEndGameDialog");
	}

	private IEnumerator HighlightEndGameDialog()
	{
		return new <HighlightEndGameDialog>__74(this, initialized: false);
	}

	private IEnumerator EndDialogConfirm()
	{
		return new <EndDialogConfirm>__75(this, initialized: false);
	}

	private IEnumerator EndDialogScores()
	{
		return new <EndDialogScores>__76(this, initialized: false);
	}
}
public class ReactionWormhole : MonoBehaviour
{
	private class <Start>__77 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ReactionWormhole <>THIS;

		internal ReactionWormhole[] <77:wormholes>;

		internal ReactionWormhole[] <268:$s_21>;

		internal int <268:$s_22>;

		internal int <268:$s_23>;

		internal ReactionWormhole <268:wormhole>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__77(ReactionWormhole @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<77:wormholes> = UnityEngine.Object.FindObjectsOfType(typeof(ReactionWormhole)) as ReactionWormhole[];
					<268:$s_21> = <77:wormholes>;
					<268:$s_23> = <268:$s_21>.Length;
					for (<268:$s_22> = 0; <268:$s_22> < <268:$s_23>; <268:$s_22>++)
					{
						<268:wormhole> = <268:$s_21>[<268:$s_22>];
						if (<268:wormhole>.wormholeNumber == <>THIS.wormholeNumber && <268:wormhole> != <>THIS)
						{
							<>THIS.otherEnd = <268:wormhole>;
							break;
						}
					}
					goto case 1;
				case 1:
					if (!(<>THIS.transform.localScale.x >= 0.99f))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<>THIS.transform.localScale, Vector3.one, Time.deltaTime * <>THIS.growSpeed);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.transform.localScale = Vector3.one;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public ReactionWormhole otherEnd;

	public Rigidbody drop;

	public int wormholeNumber;

	public ArrayList ignoreList = new ArrayList();

	public AudioClip soundEffect;

	public float loudness = 0.5f;

	public float growSpeed = 5f;

	private IEnumerator Start()
	{
		return new <Start>__77(this, initialized: false);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (otherEnd == null || !other.CompareTag("Drop") || ignoreList.Contains(other))
		{
			return;
		}
		Rigidbody rigidbody = other.rigidbody;
		Vector3 direction = transform.InverseTransformDirection(rigidbody.velocity);
		Drop drop = other.GetComponent(typeof(Drop)) as Drop;
		UnityEngine.Object.Destroy(rigidbody.gameObject);
		Rigidbody rigidbody2 = (Rigidbody)UnityEngine.Object.Instantiate(this.drop, otherEnd.transform.position, otherEnd.transform.rotation);
		if (drop != null)
		{
			Drop drop2 = rigidbody2.GetComponent(typeof(Drop)) as Drop;
			if ((bool)drop2)
			{
				drop2.bouncesLeft = drop.bouncesLeft - 1;
			}
		}
		rigidbody2.transform.parent = ReactionManager.instance.DropSack;
		rigidbody2.velocity = otherEnd.transform.TransformDirection(direction);
		otherEnd.ignoreList.Add(rigidbody2.collider);
		AudioSource.PlayClipAtPoint(soundEffect, transform.position, loudness);
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Drop"))
		{
			int num = ignoreList.IndexOf(other);
			if (num != -1)
			{
				ignoreList.RemoveAt(num);
			}
		}
	}
}
public class RemembranceCard : MonoBehaviour
{
	private class <Flip>__78 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceCard <>THIS;

		internal float <269:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Flip>__78(RemembranceCard @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.flipping = true;
					<269:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<269:timer> >= <>THIS.cardFlipLength))
					{
						<269:timer> += Time.deltaTime;
						if (<>THIS.faceUp)
						{
							<>THIS.transform.localRotation = Quaternion.Slerp(<>THIS.faceDownRotation, <>THIS.faceUpRotation, <269:timer> / <>THIS.cardFlipLength);
						}
						else
						{
							<>THIS.transform.localRotation = Quaternion.Slerp(<>THIS.faceUpRotation, <>THIS.faceDownRotation, <269:timer> / <>THIS.cardFlipLength);
						}
						$current = 0;
						$PC = 1;
						return true;
					}
					if (<>THIS.faceUp)
					{
						<>THIS.transform.localRotation = <>THIS.faceUpRotation;
					}
					else
					{
						<>THIS.transform.localRotation = <>THIS.faceDownRotation;
					}
					<>THIS.flipping = false;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public int cardNumber;

	private float cardFlipLength = 0.25f;

	private bool faceUp;

	private Quaternion faceDownRotation = Quaternion.identity;

	private Quaternion faceUpRotation;

	private bool flipping;

	public bool locked;

	public RemembranceCard()
	{
		ref Quaternion reference = ref faceUpRotation;
		reference = new Quaternion(1f, 0f, 0f, 0f);
		base..ctor();
	}

	private void OnMouseDown()
	{
		if (!flipping && !locked && !RemembranceManager.instance.allCardsLocked && StateManager.instance.State == States.Playing)
		{
			faceUp = !faceUp;
			StartCoroutine("Flip");
			if (faceUp)
			{
				RemembranceManager.instance.StartCoroutine("FlippedCard", this);
			}
		}
	}

	private void PseudoFlip()
	{
		faceUp = !faceUp;
		StartCoroutine("Flip");
	}

	private IEnumerator Flip()
	{
		return new <Flip>__78(this, initialized: false);
	}
}
public class RemembranceManager : MonoBehaviour
{
	public enum Difficulty
	{
		Hard = 1,
		Normal = 0
	}

	private class <Start>__79 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal int <270:hour>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__79(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.GameTime = 0f;
					<>THIS.Mismatches = 0;
					AudioManager.instance.PlayMusic(<>THIS.titleMusic, 0f, 0.4f);
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
				case 2:
					if (SplashManager.instance.performing)
					{
						$current = 0;
						$PC = 2;
					}
					else
					{
						<>THIS.lunaFly.SendMessage("Fly", true);
						$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 1f);
						$PC = 3;
					}
					break;
				case 3:
					<>THIS.StartCoroutine("MoonSpin");
					$current = new WaitForSeconds(0.2f);
					$PC = 4;
					break;
				case 4:
					GUIBase.instance.StartCodeDialog();
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 5;
						break;
					}
					goto case 5;
				case 5:
					<270:hour> = DateTime.Now.Hour;
					if (<270:hour> > 0 && <270:hour> < 5)
					{
						CharacterManager.instance.PlayRandomWelcomeLate();
					}
					else if ((<270:hour> > 4) & (<270:hour> < 12))
					{
						CharacterManager.instance.PlayRandomWelcomeMorning();
					}
					else if ((<270:hour> > 11) & (<270:hour> < 17))
					{
						CharacterManager.instance.PlayRandomWelcomeAfternoon();
					}
					else
					{
						CharacterManager.instance.PlayRandomWelcomeEvening();
					}
					goto case 6;
				case 6:
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = 0;
						$PC = 6;
					}
					else
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 7;
					}
					break;
				case 7:
					StateManager.instance.State = States.BetweenGames;
					RemembranceUIManager.instance.StartNewGameDialog(canQuit: false);
					$current = 0;
					$PC = 8;
					break;
				case 8:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayIntervalOrClick>__80 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal float <80:timer>;

		internal float <p:delay>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayIntervalOrClick>__80(RemembranceManager @this, bool initialized, float delay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:delay> = delay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<80:timer> = 0f;
					goto case 1;
				case 1:
					if (<80:timer> < <p:delay> && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						<80:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayClickOrFinishedPlaying>__81 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal Animation <p:anim>;

		internal IEnumerator <271:$s_24>;

		internal AnimationState <271:animationState>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayClickOrFinishedPlaying>__81(RemembranceManager @this, bool initialized, Animation anim)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:anim> = anim;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (<p:anim>.isPlaying && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						$current = 0;
						$PC = 1;
						break;
					}
					if (<p:anim>.isPlaying)
					{
						<271:$s_24> = <p:anim>.GetEnumerator();
						try
						{
							while (<271:$s_24>.MoveNext())
							{
								<271:animationState> = (AnimationState)<271:$s_24>.Current;
								<271:animationState>.speed *= 10f;
							}
						}
						finally
						{
							(<271:$s_24> as IDisposable)?.Dispose();
						}
					}
					goto case 2;
				case 2:
					if (<p:anim>.isPlaying)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <ClearBoard>__82 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal IEnumerator <272:$s_25>;

		internal Transform <272:child>;

		internal IEnumerator <273:$s_26>;

		internal Transform <273:child>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ClearBoard>__82(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<>THIS.cardSack.childCount > 0)
					{
						$current = new WaitForSeconds(0.9f);
						$PC = 1;
						break;
					}
					goto IL_01d7;
				case 1:
					AudioSourcex.PlayCrumbAtTransform(<>THIS.boardClearCrumb, Camera.main.transform);
					$current = new WaitForSeconds(0.1f);
					$PC = 2;
					break;
				case 2:
					<272:$s_25> = <>THIS.cardSack.GetEnumerator();
					try
					{
						while (<272:$s_25>.MoveNext())
						{
							<272:child> = (Transform)<272:$s_25>.Current;
							if (!<272:child>.rigidbody)
							{
								<272:child>.gameObject.AddComponent(typeof(Rigidbody));
							}
							<272:child>.rigidbody.AddTorque(UnityEngine.Random.onUnitSphere, ForceMode.VelocityChange);
							<272:child>.rigidbody.AddForce(UnityEngine.Random.onUnitSphere, ForceMode.VelocityChange);
							UnityEngine.Object.Instantiate(<>THIS.bigSparkleEffect, <272:child>.position, Quaternion.identity);
						}
					}
					finally
					{
						(<272:$s_25> as IDisposable)?.Dispose();
					}
					$current = new WaitForSeconds(3f);
					$PC = 3;
					break;
				case 3:
					<273:$s_26> = <>THIS.cardSack.GetEnumerator();
					try
					{
						while (<273:$s_26>.MoveNext())
						{
							<273:child> = (Transform)<273:$s_26>.Current;
							UnityEngine.Object.Destroy(<273:child>.gameObject);
						}
					}
					finally
					{
						(<273:$s_26> as IDisposable)?.Dispose();
					}
					goto IL_01d7;
				default:
					{
						return false;
					}
					IL_01d7:
					$PC = -1;
					goto default;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <NewGameSignal>__83 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <NewGameSignal>__83(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = <>THIS.StartCoroutine("ClearBoard");
					$PC = 1;
					return true;
				case 1:
					<>THIS.StartCoroutine("NewGame");
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Win>__84 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Win>__84(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					StateManager.instance.State = States.Won;
					if (<>THIS.m_Difficulty == Difficulty.Hard)
					{
						<>THIS.lastScore = (int)Mathf.Clamp(50000f - 95f * <>THIS.GameTime, 100f, 50000f);
					}
					else
					{
						<>THIS.lastScore = (int)Mathf.Clamp(50000f - 700f * <>THIS.GameTime, 100f, 50000f);
					}
					<>THIS.lastBrainBonus = Mathf.Clamp(Mathf.Pow((float)<>THIS.lastScore / 50000f, 0.8f), 0.1f, 1.5f);
					BrainManager.instance.BrainUsage += <>THIS.lastBrainBonus;
					<>THIS.gameObject.SendMessage("PlayRandomWin");
					AudioManager.instance.PlayMusic(<>THIS.titleMusic, 0.25f, 0.4f);
					<>THIS.Invoke("ToggleFireworksOn", UnityEngine.Random.Range(1f, 1.5f));
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 5f);
					$PC = 1;
					return true;
				case 1:
					HighscoreManager.instance.AddScore(<>THIS.lastScore);
					StateManager.instance.State = States.BetweenGames;
					<>THIS.gameObject.SendMessage("StartEndGameDialog", true);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <FlippedCard>__85 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal RemembranceCard <p:card>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <FlippedCard>__85(RemembranceManager @this, bool initialized, RemembranceCard card)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:card> = card;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					AudioSourcex.PlayCrumbAtTransform(<>THIS.cardFlipUpCrumb, Camera.main.transform);
					if (!<>THIS.selectedCard1)
					{
						<>THIS.selectedCard1 = <p:card>;
						<p:card>.locked = true;
					}
					else if (!<>THIS.selectedCard2)
					{
						<>THIS.selectedCard2 = <p:card>;
						<p:card>.locked = true;
						if (<>THIS.selectedCard1.cardNumber == <>THIS.selectedCard2.cardNumber)
						{
							$current = new WaitForSeconds(0.08f);
							$PC = 1;
							break;
						}
						<>THIS.allCardsLocked = true;
						CharacterManager.instance.MadeBadMove();
						<>THIS.Mismatches++;
						$current = new WaitForSeconds(0.85f);
						$PC = 2;
						break;
					}
					goto IL_0353;
				case 1:
					AudioSourcex.PlayCrumbAtTransform(<>THIS.matchCardCrumb, <>THIS.selectedCard2.transform);
					CharacterManager.instance.MadeGoodMove();
					UnityEngine.Object.Instantiate(<>THIS.correctEffect, <>THIS.selectedCard1.transform.position, Quaternion.identity);
					UnityEngine.Object.Instantiate(<>THIS.correctEffect, <>THIS.selectedCard2.transform.position, Quaternion.identity);
					<>THIS.selectedCard1.gameObject.AddComponent(typeof(Rigidbody));
					<>THIS.selectedCard1.rigidbody.AddForce(Vector3.forward, ForceMode.VelocityChange);
					<>THIS.selectedCard1.rigidbody.AddTorque(UnityEngine.Random.onUnitSphere * 3f, ForceMode.VelocityChange);
					<>THIS.selectedCard2.gameObject.AddComponent(typeof(Rigidbody));
					<>THIS.selectedCard2.rigidbody.AddForce(Vector3.forward, ForceMode.VelocityChange);
					<>THIS.selectedCard2.rigidbody.AddTorque(UnityEngine.Random.onUnitSphere * 3f, ForceMode.VelocityChange);
					UnityEngine.Object.Destroy(<>THIS.selectedCard1.gameObject, 6f);
					UnityEngine.Object.Destroy(<>THIS.selectedCard2.gameObject, 6f);
					<>THIS.cardsLeft -= 2;
					if (<>THIS.cardsLeft <= 0)
					{
						<>THIS.StartCoroutine("Win");
					}
					goto IL_033b;
				case 2:
					<>THIS.allCardsLocked = false;
					<>THIS.selectedCard1.locked = false;
					<>THIS.selectedCard2.locked = false;
					<>THIS.selectedCard1.gameObject.SendMessage("OnMouseDown");
					<>THIS.selectedCard2.gameObject.SendMessage("OnMouseDown");
					AudioSourcex.PlayCrumbAtTransform(<>THIS.cardFlipDownCrumb, Camera.main.transform);
					goto IL_033b;
				default:
					{
						return false;
					}
					IL_0353:
					$PC = -1;
					goto default;
					IL_033b:
					<>THIS.selectedCard1 = null;
					<>THIS.selectedCard2 = null;
					goto IL_0353;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <DoneNewGame>__86 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DoneNewGame>__86(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = 0;
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <InitiateNewGame>__87 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal int <274:numPairs>;

		internal ArrayList <275:deck>;

		internal RemembranceCard[] <276:$s_27>;

		internal int <276:$s_28>;

		internal int <276:$s_29>;

		internal RemembranceCard <276:card>;

		internal int <277:randomCard>;

		internal int <278:i>;

		internal int <279:j>;

		internal int <280:cardIndex>;

		internal RemembranceCard <281:selectedCard>;

		internal Vector3 <282:cardOutPos>;

		internal Vector3 <283:cardInPos>;

		internal RemembranceCard <284:newCard>;

		internal FlyInAndOut <285:newCard_Fly>;

		internal ZoomInOut <286:newCard_Zoom>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <InitiateNewGame>__87(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.fireworksGuns.SendMessage("Toggle", false);
					<>THIS.InitializeDifficulty();
					AudioManager.instance.PlayMusic(<>THIS.gameMusic, 5f);
					<>THIS.GameTime = 0f;
					<>THIS.Mismatches = 0;
					<274:numPairs> = (int)Mathf.Round(Mathf.Pow(<>THIS.rowSize, 2f) / 2f);
					<275:deck> = new ArrayList();
					<276:$s_27> = <>THIS.cardPrefabs;
					<276:$s_29> = <276:$s_27>.Length;
					for (<276:$s_28> = 0; <276:$s_28> < <276:$s_29>; <276:$s_28>++)
					{
						<276:card> = <276:$s_27>[<276:$s_28>];
						<275:deck>.Add(<276:card>);
						<275:deck>.Add(<276:card>);
					}
					while (<275:deck>.Count > <274:numPairs> * 2)
					{
						<277:randomCard> = UnityEngine.Random.Range(0, <275:deck>.Count / 2) * 2;
						<275:deck>.RemoveRange(<277:randomCard>, 2);
					}
					<>THIS.cardsLeft = 0;
					<278:i> = 0;
					goto IL_0472;
				case 1:
					<285:newCard_Fly>.SendMessage("Fly", true);
					<286:newCard_Zoom>.SendMessage("Zoom", true);
					<279:j>++;
					goto IL_044e;
				case 2:
					if (CharacterManager.instance.State == CharacterManager.States.newGame)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					CharacterManager.instance.PlayNamedAnimationOfNamedType("Show Cards", "Show Cards");
					goto case 3;
				case 3:
					if (CharacterManager.instance.State == CharacterManager.States.custom)
					{
						$current = 0;
						$PC = 3;
						break;
					}
					$PC = -1;
					goto default;
				default:
					{
						return false;
					}
					IL_044e:
					if (<279:j> < <>THIS.rowSize)
					{
						<280:cardIndex> = UnityEngine.Random.Range(0, <275:deck>.Count);
						<281:selectedCard> = <275:deck>[<280:cardIndex>] as RemembranceCard;
						<275:deck>.RemoveAt(<280:cardIndex>);
						<282:cardOutPos> = <>THIS.cardSpawnPoint.transform.position;
						ref Vector3 reference = ref <283:cardInPos>;
						reference = new Vector3((float)<278:i> * <>THIS.cardSpacing - (float)<>THIS.rowSize * <>THIS.cardSpacing * 0.5f, (float)<279:j> * <>THIS.cardSpacing - (float)<>THIS.rowSize * <>THIS.cardSpacing * 0.5f, 0f);
						<284:newCard> = UnityEngine.Object.Instantiate(<281:selectedCard>, <>THIS.cardSpawnPoint.transform.position, <>THIS.cardSack.transform.rotation) as RemembranceCard;
						<>THIS.cardsLeft++;
						<284:newCard>.transform.localScale = Vector3.one * <>THIS.cardSpawnScale;
						<284:newCard>.transform.parent = <>THIS.cardSack;
						<285:newCard_Fly> = <284:newCard>.GetComponent(typeof(FlyInAndOut)) as FlyInAndOut;
						<285:newCard_Fly>.m_OutPosition = <282:cardOutPos>;
						<285:newCard_Fly>.m_InPosition = <>THIS.cardSack.transform.TransformPoint(<283:cardInPos>);
						<285:newCard_Fly>.m_TravelTime = <>THIS.cardTravelTime;
						<285:newCard_Fly>.m_DelayToStartTravelingAfterMessageReceived = 0f;
						<286:newCard_Zoom> = <284:newCard>.GetComponent(typeof(ZoomInOut)) as ZoomInOut;
						<286:newCard_Zoom>.m_vecOutScale = Vector3.one * <>THIS.cardSpawnScale;
						<286:newCard_Zoom>.m_vecInScale = Vector3.one * <>THIS.cardFinalScale;
						<286:newCard_Zoom>.m_TravelTime = <>THIS.cardTravelTime;
						AudioSourcex.PlayCrumbAtTransform(<>THIS.cardFlyCrumb, <284:newCard>.transform);
						$current = new WaitForSeconds(0.08f);
						$PC = 1;
						break;
					}
					<278:i>++;
					goto IL_0472;
					IL_0472:
					if (<278:i> < <>THIS.rowSize)
					{
						<279:j> = 0;
						goto IL_044e;
					}
					goto case 2;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <NewGame>__88 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <NewGame>__88(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					CharacterManager.instance.PlayRandomNewGame();
					$current = 0;
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <MoonFlare>__89 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal float <89:timer>;

		internal GlowEffect <287:glow>;

		internal float <288:startIntensity>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MoonFlare>__89(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<89:timer> = 0f;
					<287:glow> = Camera.main.GetComponent(typeof(GlowEffect)) as GlowEffect;
					if (!<287:glow>)
					{
						$PC = -1;
						goto default;
					}
					<288:startIntensity> = <287:glow>.glowIntensity;
					goto case 1;
				case 1:
					if (!(<89:timer> >= 1.25f))
					{
						<287:glow>.glowIntensity = Mathfx.Sinerp(<288:startIntensity>, 2f, <89:timer> / 1.25f);
						<89:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						break;
					}
					<89:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<89:timer> >= 1.25f))
					{
						<287:glow>.glowIntensity = Mathf.Lerp(2f, <288:startIntensity>, <89:timer> / 1.25f);
						<89:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<287:glow>.glowIntensity = <288:startIntensity>;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <MoonSpin>__90 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceManager <>THIS;

		internal float <289:timer>;

		internal float <290:effectLengthHalf>;

		internal float <291:effectIntensity>;

		internal ConstantRotation <292:spin>;

		internal float <293:startIntensity>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MoonSpin>__90(RemembranceManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.moonRise.SendMessage("Fly", true);
					<289:timer> = 0f;
					<290:effectLengthHalf> = <>THIS.moonSpinInDuration.random / 2f;
					<291:effectIntensity> = <>THIS.moonSpinInMagnitude;
					<292:spin> = <>THIS.moonGlobe.GetComponent(typeof(ConstantRotation)) as ConstantRotation;
					if (!<292:spin>)
					{
						$PC = -1;
						goto default;
					}
					<293:startIntensity> = <292:spin>.magnitude;
					goto case 1;
				case 1:
					if (!(<289:timer> >= <290:effectLengthHalf>))
					{
						<292:spin>.magnitude = Mathfx.Berp(<293:startIntensity>, <291:effectIntensity>, <289:timer> / <290:effectLengthHalf>);
						<289:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						break;
					}
					<289:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<289:timer> >= <290:effectLengthHalf>))
					{
						<292:spin>.magnitude = Mathf.Lerp(<291:effectIntensity>, <293:startIntensity>, <289:timer> / <290:effectLengthHalf>);
						<289:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<292:spin>.magnitude = <293:startIntensity>;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private static RemembranceManager s_Instance;

	public FlyInAndOut lunaFly;

	public FlyInAndOut moonRise;

	public ConstantRotation moonGlobe;

	public Range moonSpinInDuration = new Range(6f, 8f);

	public float moonSpinInMagnitude = 100f;

	public RemembranceCard[] cardPrefabs;

	public Difficulty m_Difficulty;

	public Transform cardSack;

	public Transform cardSpawnPoint;

	public float cardSpawnScale = 0.01f;

	public float cardTravelTime = 0.3f;

	private float cardSpacing;

	private float cardFinalScale;

	private int rowSize;

	public AudioClip titleMusic;

	public AudioClip gameMusic;

	public int cardsLeft;

	public RemembranceCard selectedCard1;

	public RemembranceCard selectedCard2;

	public GameObject bigSparkleEffect;

	public GameObject correctEffect;

	public bool allCardsLocked;

	public GUIText MismatchesTextObject;

	public GameObject fireworksGuns;

	public int lastScore;

	public float lastBrainBonus;

	public AudioCrumb cardFlyCrumb;

	public AudioCrumb boardClearCrumb;

	public AudioCrumb matchCardCrumb;

	public AudioCrumb cloudActivateCrumb;

	public AudioCrumb cardFlipUpCrumb;

	public AudioCrumb cardFlipDownCrumb;

	public AudioCrumb showAllCrumb;

	public ParticleEmitter cardCloud;

	private int mismatches;

	public GUIText GameTimeTextObject;

	private float gameTime;

	public static RemembranceManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(RemembranceManager)) as RemembranceManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one RemembranceManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int Mismatches
	{
		get
		{
			return mismatches;
		}
		set
		{
			mismatches = value;
			MismatchesTextObject.text = "Mismatches: " + mismatches.ToString("N0");
		}
	}

	public float GameTime
	{
		get
		{
			return gameTime;
		}
		set
		{
			gameTime = value;
			GameTimeTextObject.text = "Time: " + Timex.FormatTime(gameTime);
		}
	}

	public string GetDifficultyText(Difficulty diff)
	{
		if (diff == Difficulty.Normal)
		{
			return "Normal (4x4)";
		}
		return "Hard (6x6)";
	}

	private void Awake()
	{
		s_Instance = null;
	}

	private IEnumerator Start()
	{
		return new <Start>__79(this, initialized: false);
	}

	private IEnumerator DelayIntervalOrClick(float delay)
	{
		return new <DelayIntervalOrClick>__80(this, initialized: false, delay);
	}

	private IEnumerator DelayClickOrFinishedPlaying(Animation anim)
	{
		return new <DelayClickOrFinishedPlaying>__81(this, initialized: false, anim);
	}

	private IEnumerator ClearBoard()
	{
		return new <ClearBoard>__82(this, initialized: false);
	}

	private IEnumerator NewGameSignal()
	{
		return new <NewGameSignal>__83(this, initialized: false);
	}

	private IEnumerator Win()
	{
		return new <Win>__84(this, initialized: false);
	}

	private void ToggleFireworksOn()
	{
		fireworksGuns.SendMessage("Toggle", true);
	}

	private IEnumerator FlippedCard(RemembranceCard card)
	{
		return new <FlippedCard>__85(this, initialized: false, card);
	}

	private IEnumerator DoneNewGame()
	{
		return new <DoneNewGame>__86(this, initialized: false);
	}

	private IEnumerator InitiateNewGame()
	{
		return new <InitiateNewGame>__87(this, initialized: false);
	}

	private void DoneFlipCards()
	{
		StateManager.instance.State = States.Playing;
	}

	private IEnumerator NewGame()
	{
		return new <NewGame>__88(this, initialized: false);
	}

	private void FlipCards()
	{
		AudioSourcex.PlayCrumbAtTransform(showAllCrumb, Camera.main.transform);
		cardSack.BroadcastMessage("PseudoFlip");
	}

	private void ActivateCloud()
	{
		AudioSourcex.PlayCrumbAtTransform(cloudActivateCrumb, cardCloud.transform);
		cardCloud.emit = true;
	}

	private void DeactivateCloud()
	{
		cardCloud.emit = false;
	}

	private void InitializeDifficulty()
	{
		switch (m_Difficulty)
		{
		case Difficulty.Normal:
			rowSize = 4;
			cardSpacing = 4.3f;
			cardFinalScale = 2f;
			break;
		case Difficulty.Hard:
			rowSize = 6;
			cardSpacing = 3f;
			cardFinalScale = 1.4f;
			break;
		}
	}

	private IEnumerator MoonFlare()
	{
		return new <MoonFlare>__89(this, initialized: false);
	}

	private IEnumerator MoonSpin()
	{
		return new <MoonSpin>__90(this, initialized: false);
	}

	private void Update()
	{
		if (StateManager.instance.State == States.Playing)
		{
			GameTime += Time.deltaTime;
		}
	}
}
public class RemembranceUIManager : MonoBehaviour
{
	public class Options
	{
		public float soundVolume;

		public float musicVolume;

		public bool fullScreen;

		public Options()
		{
			soundVolume = AudioManager.instance.SoundVolume;
			musicVolume = AudioManager.instance.MusicVolume;
			fullScreen = Screen.fullScreen;
		}

		public void Activate()
		{
			Screen.fullScreen = fullScreen;
		}
	}

	public class NewGame
	{
		public bool canQuit;

		public RemembranceManager.Difficulty difficulty;

		public NewGame()
		{
			difficulty = (RemembranceManager.Difficulty)PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LastDifficulty", 1);
		}

		public void Activate()
		{
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "LastDifficulty", (int)difficulty);
			RemembranceManager.instance.m_Difficulty = difficulty;
		}
	}

	private class <HighlightEndGameDialog>__91 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <HighlightEndGameDialog>__91(RemembranceUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 4:
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.newPersonalBest, 2f);
					$current = new WaitForSeconds(0.33f);
					$PC = 2;
					break;
				case 2:
					GUITextHighlight.Highlight(<>THIS.finalScore, 1.33f);
					$current = new WaitForSeconds(0.33f);
					$PC = 3;
					break;
				case 3:
					GUITextHighlight.Highlight(<>THIS.brainUsage, 2f);
					$current = new WaitForSeconds(1f);
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndDialogConfirm>__92 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal RemembranceUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndDialogConfirm>__92(RemembranceUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.endGameDialog.SetActive(isActive: false);
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static RemembranceUIManager s_Instance;

	public GameObject pausedIndicator;

	public DialogBoxHandler exitDialogBox;

	private States exitSavedStateBeforeDialog;

	public DialogBoxHandler optionsDialogBox;

	public GUIText soundVolumeText;

	public GUIText musicVolumeText;

	public ToggleButton fullScreenCheckbox;

	private Options savedOptions;

	private States optionsSavedStateBeforeDialog;

	public DialogBoxHandler newGameDialog;

	public GameObject quitText;

	public GameObject cancelText;

	private States newGameSavedStateBeforeDialog;

	public Transform graphContainer;

	public Transform graphPrefab;

	public GUIText challengeText;

	public NewGame newGamePreferences;

	public GameObject endGameSendToAFriend;

	public DialogBoxHandler endGameDialog;

	public GUIText newPersonalBest;

	public GUIText brainUsage;

	public GUIText stats;

	public GUIText finalScore;

	private States endGameSavedStateBeforeDialog;

	public static RemembranceUIManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(RemembranceUIManager)) as RemembranceUIManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one RemembranceUIManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}

	private void PauseButtonPressed()
	{
		PauseManager.instance.Paused = true;
		pausedIndicator.BroadcastMessage("SetVisible", true);
		pausedIndicator.BroadcastMessage("ResetButton");
	}

	private void ResumeButtonPressed()
	{
		PauseManager.instance.Paused = false;
		pausedIndicator.BroadcastMessage("SetVisible", false);
	}

	private void ExitButtonPressed()
	{
		exitSavedStateBeforeDialog = StateManager.instance.State;
		PauseManager.instance.SetPaused(on: true, pauseMusicToo: false);
		StateManager.instance.State = States.DialogBox;
		exitDialogBox.SetActive(isActive: true);
	}

	private void ExitDialogCancel()
	{
		exitDialogBox.SetActive(isActive: false);
		PauseManager.instance.SetPaused(on: false, pauseMusicToo: false);
		StateManager.instance.State = exitSavedStateBeforeDialog;
	}

	private void ExitDialogConfirm()
	{
		exitDialogBox.SetActive(isActive: false);
		Application.Quit();
	}

	private void OptionsButtonPressed()
	{
		savedOptions = new Options();
		optionsSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.DialogBox;
		optionsDialogBox.SetActive(isActive: true);
		UpdateOptionsJunk();
	}

	private void UpdateOptionsJunk()
	{
		OptionsUpdateAudioTexts();
		fullScreenCheckbox.selected = savedOptions.fullScreen;
		fullScreenCheckbox.UpdateAppearance();
	}

	private void OptionsDialogCancel()
	{
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsDialogConfirm()
	{
		savedOptions.Activate();
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsSendToFriendPressed()
	{
	}

	private void OptionsMusicDecrease()
	{
		AudioManager.instance.MusicVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsMusicIncrease()
	{
		AudioManager.instance.MusicVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundDecrease()
	{
		AudioManager.instance.SoundVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundIncrease()
	{
		AudioManager.instance.SoundVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsUpdateAudioTexts()
	{
		musicVolumeText.text = "Music Volume: " + AudioManager.instance.MusicVolumeInt * 10 + "%";
		soundVolumeText.text = "Sound Volume: " + AudioManager.instance.SoundVolumeInt * 10 + "%";
	}

	private void OptionsUseFullScreenPressed()
	{
		savedOptions.fullScreen = !savedOptions.fullScreen;
	}

	public void StartNewGameDialog(bool canQuit)
	{
		newGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.NewGameDialog;
		newGameDialog.SetActive(isActive: true);
		quitText.active = canQuit;
		cancelText.active = !canQuit;
		newGamePreferences = new NewGame();
		newGamePreferences.canQuit = canQuit;
		foreach (Transform item in graphContainer)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		Transform transform2 = UnityEngine.Object.Instantiate(graphPrefab, graphContainer.position, graphContainer.rotation) as Transform;
		transform2.parent = graphContainer;
		transform2.localScale = Vector3.one;
		UpdateChallengeText();
	}

	private void UpdateChallengeText()
	{
		challengeText.text = "Challenge: " + RemembranceManager.instance.GetDifficultyText(newGamePreferences.difficulty);
	}

	public void StartNewGameDialog()
	{
		StartNewGameDialog(canQuit: false);
	}

	private void NewGameCancelPressed()
	{
		StateManager.instance.State = newGameSavedStateBeforeDialog;
		newGameDialog.SetActive(isActive: false);
		if (newGamePreferences.canQuit)
		{
			Application.Quit();
		}
	}

	private void NewGameConfirmPressed()
	{
		StateManager.instance.State = States.BlockingAnimation;
		newGameDialog.SetActive(isActive: false);
		newGamePreferences.Activate();
		gameObject.SendMessage("NewGameSignal");
	}

	private void NewGameDifficultyIncrease()
	{
		if (newGamePreferences.difficulty == RemembranceManager.Difficulty.Normal)
		{
			newGamePreferences.difficulty = RemembranceManager.Difficulty.Hard;
		}
		else
		{
			newGamePreferences.difficulty = RemembranceManager.Difficulty.Normal;
		}
		UpdateChallengeText();
	}

	private void NewGameDifficultyDecrease()
	{
		if (newGamePreferences.difficulty == RemembranceManager.Difficulty.Normal)
		{
			newGamePreferences.difficulty = RemembranceManager.Difficulty.Hard;
		}
		else
		{
			newGamePreferences.difficulty = RemembranceManager.Difficulty.Normal;
		}
		UpdateChallengeText();
	}

	public void StartEndGameDialog()
	{
		endGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.EndGameDialog;
		endGameDialog.SetActive(isActive: true);
		if (Application.platform != RuntimePlatform.OSXEditor && Application.platform != RuntimePlatform.OSXPlayer)
		{
			endGameSendToAFriend.SetActiveRecursively(state: false);
		}
		stats.text = "Challenge: " + RemembranceManager.instance.GetDifficultyText(RemembranceManager.instance.m_Difficulty) + "\nMismatches: " + RemembranceManager.instance.Mismatches.ToString("N0");
		float lastBrainBonus = RemembranceManager.instance.lastBrainBonus;
		brainUsage.text = "Brain Usage: " + ((!(lastBrainBonus > 0f)) ? "-" : "+") + lastBrainBonus.ToString("N1") + "%";
		finalScore.text = "Final Time: " + Timex.FormatTime(RemembranceManager.instance.GameTime) + "\n   = " + RemembranceManager.instance.lastScore.ToString("N0");
		string text = ((PlayerPrefs.GetInt(GameNameManager.instance.gameName + "WasBestScore", 0) != 1) ? ("Only " + (PlayerPrefs.GetInt(GameNameManager.instance.gameName + "BestScore") - PlayerPrefs.GetInt(GameNameManager.instance.gameName + "LastScore")).ToString("N0") + " points\nfrom personal best!") : "New Personal Best!");
		newPersonalBest.guiText.text = text;
		StartCoroutine("HighlightEndGameDialog");
	}

	private IEnumerator HighlightEndGameDialog()
	{
		return new <HighlightEndGameDialog>__91(this, initialized: false);
	}

	private IEnumerator EndDialogConfirm()
	{
		return new <EndDialogConfirm>__92(this, initialized: false);
	}

	private void EndDialogCancel()
	{
		StopCoroutine("HighlightEndGameDialog");
		Application.Quit();
	}

	public void CloseDialogsForEndGame()
	{
		if (newGameDialog.Active)
		{
			NewGameCancelPressed();
		}
		if (optionsDialogBox.Active)
		{
			OptionsDialogCancel();
		}
		if (endGameDialog.Active)
		{
			EndDialogConfirm();
		}
	}
}
public class BoardMover : MonoBehaviour
{
	private class <Start>__93 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal BoardMover <>THIS;

		internal Vector3 <294:startPosition>;

		internal Quaternion <295:startRotation>;

		internal float <296:currentRatio>;

		internal float <297:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__93(BoardMover @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.delayToStart);
					$PC = 1;
					break;
				case 1:
					UnityEngine.Object.Destroy(<>THIS.rigidbody);
					<294:startPosition> = <>THIS.transform.position;
					<295:startRotation> = <>THIS.transform.rotation;
					<296:currentRatio> = Mathf.Min((float)Screen.width / (float)Screen.height, 1.6f);
					<>THIS.goalPosition += <>THIS.Ratio16To10Offset * 3.7453184f * (<296:currentRatio> - 1.333f);
					<297:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<297:timer> >= <>THIS.flyLength))
					{
						<>THIS.transform.position = Vector3x.Sinerp(<294:startPosition>, <>THIS.goalPosition, <297:timer> / <>THIS.flyLength);
						<>THIS.transform.rotation = Quaternionx.Sinerp(<295:startRotation>, <>THIS.goalRotation, <297:timer> / <>THIS.flyLength);
						<297:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.transform.position = <>THIS.goalPosition;
					<>THIS.transform.rotation = <>THIS.goalRotation;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public float delayToStart = 4f;

	public float flyLength = 1f;

	public Vector3 goalPosition;

	public Quaternion goalRotation;

	public SudokuBoardDisplay board;

	public Vector3 Ratio16To10Offset;

	public BoardMover()
	{
		ref Vector3 reference = ref goalPosition;
		reference = new Vector3(-9.454178f, 1.148841f, 3.103178f);
		ref Quaternion reference2 = ref goalRotation;
		reference2 = new Quaternion(0f, 0.7071068f, 0f, -0.7071068f);
		ref Vector3 ratio16To10Offset = ref Ratio16To10Offset;
		ratio16To10Offset = new Vector3(-1.553132f, 0f, 0f);
		base..ctor();
	}

	private IEnumerator Start()
	{
		return new <Start>__93(this, initialized: false);
	}

	[ContextMenu("Go To Goal Position and Rotation")]
	private void GoToGoal()
	{
		transform.position = goalPosition;
		transform.rotation = goalRotation;
	}
}
[Serializable]
public class SudokuBoard
{
	public struct Point(int row, int col)
	{
		public int row = row;

		public int col = col;
	}

	public class Move
	{
		public int[,] markers;

		public int[,] cells;

		public bool isJustMarker;

		public Move(int[,] markers, int[,] cells, bool isJustMarker)
		{
			this.markers = new int[27, 27];
			for (int i = 0; i < 27; i++)
			{
				for (int j = 0; j < 27; j++)
				{
					this.markers[i, j] = markers[i, j];
				}
			}
			this.cells = new int[9, 9];
			for (int k = 0; k < 9; k++)
			{
				for (int l = 0; l < 9; l++)
				{
					this.cells[k, l] = cells[k, l];
				}
			}
			this.isJustMarker = isJustMarker;
		}
	}

	public enum Difficulty
	{
		Simple,
		Easy,
		Intermediate,
		Expert
	}

	private const int c_BoardSize = 9;

	private const int c_BoardSizeSquared = 81;

	private int[,] m_Pieces = new int[9, 9];

	private int[,] m_Givens = new int[9, 9];

	private int[,] m_Markers = new int[27, 27];

	private int[,] m_Solution = new int[9, 9];

	private ArrayList m_Moves = new ArrayList();

	private int currentSpotInHistory = -1;

	private int totalMovesInHistory = -1;

	public int score;

	public float time;

	public int puzzleNumber;

	public int totalDifficulty;

	private static int[,] GetBoxMapper = new int[9, 9]
	{
		{ 0, 0, 0, 1, 1, 1, 2, 2, 2 },
		{ 0, 0, 0, 1, 1, 1, 2, 2, 2 },
		{ 0, 0, 0, 1, 1, 1, 2, 2, 2 },
		{ 3, 3, 3, 4, 4, 4, 5, 5, 5 },
		{ 3, 3, 3, 4, 4, 4, 5, 5, 5 },
		{ 3, 3, 3, 4, 4, 4, 5, 5, 5 },
		{ 6, 6, 6, 7, 7, 7, 8, 8, 8 },
		{ 6, 6, 6, 7, 7, 7, 8, 8, 8 },
		{ 6, 6, 6, 7, 7, 7, 8, 8, 8 }
	};

	private static int[,,] GetCellAtBoxAndIndexMapper = new int[9, 9, 2]
	{
		{
			{ 0, 0 },
			{ 0, 1 },
			{ 0, 2 },
			{ 1, 0 },
			{ 1, 1 },
			{ 1, 2 },
			{ 2, 0 },
			{ 2, 1 },
			{ 2, 2 }
		},
		{
			{ 0, 3 },
			{ 0, 4 },
			{ 0, 5 },
			{ 1, 3 },
			{ 1, 4 },
			{ 1, 5 },
			{ 2, 3 },
			{ 2, 4 },
			{ 2, 5 }
		},
		{
			{ 0, 6 },
			{ 0, 7 },
			{ 0, 8 },
			{ 1, 6 },
			{ 1, 7 },
			{ 1, 8 },
			{ 2, 6 },
			{ 2, 7 },
			{ 2, 8 }
		},
		{
			{ 3, 0 },
			{ 3, 1 },
			{ 3, 2 },
			{ 4, 0 },
			{ 4, 1 },
			{ 4, 2 },
			{ 5, 0 },
			{ 5, 1 },
			{ 5, 2 }
		},
		{
			{ 3, 3 },
			{ 3, 4 },
			{ 3, 5 },
			{ 4, 3 },
			{ 4, 4 },
			{ 4, 5 },
			{ 5, 3 },
			{ 5, 4 },
			{ 5, 5 }
		},
		{
			{ 3, 6 },
			{ 3, 7 },
			{ 3, 8 },
			{ 4, 6 },
			{ 4, 7 },
			{ 4, 8 },
			{ 5, 6 },
			{ 5, 7 },
			{ 5, 8 }
		},
		{
			{ 6, 0 },
			{ 6, 1 },
			{ 6, 2 },
			{ 7, 0 },
			{ 7, 1 },
			{ 7, 2 },
			{ 8, 0 },
			{ 8, 1 },
			{ 8, 2 }
		},
		{
			{ 6, 3 },
			{ 6, 4 },
			{ 6, 5 },
			{ 7, 3 },
			{ 7, 4 },
			{ 7, 5 },
			{ 8, 3 },
			{ 8, 4 },
			{ 8, 5 }
		},
		{
			{ 6, 6 },
			{ 6, 7 },
			{ 6, 8 },
			{ 7, 6 },
			{ 7, 7 },
			{ 7, 8 },
			{ 8, 6 },
			{ 8, 7 },
			{ 8, 8 }
		}
	};

	public SudokuBoard(string boardString)
	{
		SetBoardFromString(boardString);
		RecordHistory(justMarker: false);
	}

	public SudokuBoard(bool loadFromSave)
	{
		if (loadFromSave && PlayerPrefs.GetInt("SudokuSavedAvailable", 0) == 1)
		{
			score = PlayerPrefs.GetInt("SudokuSavedScore", 0);
			time = PlayerPrefs.GetFloat("SudokuSavedTime", 0f);
			totalDifficulty = PlayerPrefs.GetInt("SudokuSavedTotalDifficulty", 0);
			string text = PlayerPrefs.GetString("SudokuSavedHistory", "");
			totalMovesInHistory = PlayerPrefs.GetInt("SudokuSavedMoves", 0);
			if (text.Length < (totalMovesInHistory + 1) * 811)
			{
				return;
			}
			string boardFromString = PlayerPrefs.GetString("SudokuSavedGivens", "");
			string solutionFromString = PlayerPrefs.GetString("SudokuSavedSolution", "");
			SetSolutionFromString(solutionFromString);
			SetBoardFromString(boardFromString);
			totalMovesInHistory = PlayerPrefs.GetInt("SudokuSavedMoves", 0);
			currentSpotInHistory = PlayerPrefs.GetInt("SudokuSavedSpot", 0);
			int num = 0;
			for (int i = 0; i < totalMovesInHistory + 1; i++)
			{
				if (text.Length < 811 + num)
				{
					break;
				}
				string text2 = text.Substring(0 + num, 1);
				string text3 = text.Substring(1 + num, 81);
				string text4 = text.Substring(82 + num, 729);
				num += 811;
				int[,] array = new int[27, 27];
				int[,] array2 = new int[9, 9];
				int num2 = 0;
				for (int j = 0; j < 9; j++)
				{
					for (int k = 0; k < 9; k++)
					{
						array2[j, k] = Convert.ToInt32(text3[num2]) - 48;
						num2++;
					}
				}
				num2 = 0;
				for (int l = 0; l < 27; l++)
				{
					for (int m = 0; m < 27; m++)
					{
						array[l, m] = Convert.ToInt32(text4[num2]) - 48;
						num2++;
					}
				}
				m_Moves.Add(new Move(array, array2, text2 == "1"));
			}
			RestoreCurrentMove();
		}
		else
		{
			UnityEngine.Debug.Log("No Save Available");
		}
	}

	public SudokuBoard(Difficulty difficulty)
	{
		string text = Application.dataPath + "/puzzles/";
		int max = 12500;
		switch (difficulty)
		{
		case Difficulty.Simple:
			text += "Simple.csv";
			break;
		case Difficulty.Easy:
			text += "Easy.csv";
			break;
		case Difficulty.Intermediate:
			text += "Intermediate.csv";
			break;
		case Difficulty.Expert:
			text += "Expert.csv";
			max = 12501;
			break;
		}
		int num = (puzzleNumber = UnityEngine.Random.Range(0, max));
		try
		{
			using FileStream fileStream = new FileStream(text, FileMode.Open, FileAccess.Read);
			fileStream.Position = 165 * num;
			using StreamReader streamReader = new StreamReader(fileStream);
			string text2 = streamReader.ReadLine();
			SetBoardFromString(text2.Substring(0, 81));
			SetSolutionFromString(text2.Substring(82, 81));
		}
		catch (Exception ex)
		{
			throw ex;
		}
		RecordHistory(justMarker: false);
	}

	public bool InBounds(int row, int col, int num)
	{
		return row >= 0 && row < 9 && col >= 0 && col < 9 && num >= 0 && num <= 9;
	}

	public void DeleteCellMove(int row, int col)
	{
		if (m_Givens[row, col] == 0)
		{
			m_Pieces[row, col] = 0;
			RecordHistory(justMarker: false);
		}
	}

	public void DoCellMove(int row, int col, int val)
	{
		if (!InBounds(row, col, val))
		{
			return;
		}
		if (m_Givens[row, col] == 0 && m_Pieces[row, col] != val)
		{
			int num = row * 3;
			int num2 = col * 3;
			for (int i = num; i < num + 3; i++)
			{
				for (int j = num2; j < num2 + 3; j++)
				{
					m_Markers[i, j] = 0;
				}
			}
			m_Pieces[row, col] = val;
			RecordHistory(justMarker: false);
		}
		else
		{
			DeleteCellMove(row, col);
		}
	}

	public void DoMarkerMove(int row, int col, int mark)
	{
		if (InBounds(row, col, mark) && m_Pieces[row, col] == 0)
		{
			Point point = CellToMarkerMatrix(row, col, mark);
			int row2 = point.row;
			int col2 = point.col;
			if (m_Markers[row2, col2] == mark)
			{
				m_Markers[row2, col2] = 0;
			}
			else
			{
				m_Markers[row2, col2] = mark;
			}
			RecordHistory(justMarker: true);
		}
	}

	public void EraseMarkers()
	{
		for (int i = 0; i < 27; i++)
		{
			for (int j = 0; j < 27; j++)
			{
				m_Markers[i, j] = 0;
			}
		}
		RecordHistory(justMarker: true);
	}

	public Point CellToMarkerMatrix(int row, int col, int mark)
	{
		if (!InBounds(row, col, mark))
		{
			return new Point(-1, -1);
		}
		int num = row * 3;
		int num2 = col * 3;
		if (mark == 2 || mark == 5 || mark == 8)
		{
			num2++;
		}
		if (mark == 3 || mark == 6 || mark == 9)
		{
			num2 += 2;
		}
		if (mark == 4 || mark == 5 || mark == 6)
		{
			num++;
		}
		if (mark == 7 || mark == 8 || mark == 9)
		{
			num += 2;
		}
		return new Point(num, num2);
	}

	public ArrayList RevisitHistory(int offset)
	{
		int[,] array = new int[9, 9];
		ArrayList arrayList = new ArrayList();
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				array[i, j] = m_Pieces[i, j];
			}
		}
		if (currentSpotInHistory + offset >= 0 && currentSpotInHistory + offset <= totalMovesInHistory)
		{
			currentSpotInHistory += offset;
			RestoreCurrentMove();
			for (int k = 0; k < 9; k++)
			{
				for (int l = 0; l < 9; l++)
				{
					if (array[k, l] != m_Pieces[k, l])
					{
						Point point = new Point(k, l);
						arrayList.Add(point);
					}
				}
			}
			return arrayList;
		}
		return arrayList;
	}

	public ArrayList DoUndo()
	{
		return RevisitHistory(-1);
	}

	public ArrayList DoUndoAll()
	{
		return RevisitHistory(-currentSpotInHistory);
	}

	public ArrayList DoRedo()
	{
		return RevisitHistory(1);
	}

	public ArrayList DoRedoAll()
	{
		return RevisitHistory(totalMovesInHistory - currentSpotInHistory);
	}

	public bool CanUndo()
	{
		return currentSpotInHistory > 0;
	}

	public bool CanRedo()
	{
		return currentSpotInHistory < totalMovesInHistory;
	}

	public void RestoreCurrentMove()
	{
		Move move = m_Moves[currentSpotInHistory] as Move;
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				m_Pieces[i, j] = move.cells[i, j];
			}
		}
		for (int k = 0; k < 27; k++)
		{
			for (int l = 0; l < 27; l++)
			{
				m_Markers[k, l] = move.markers[k, l];
			}
		}
	}

	public void RecordHistory(bool justMarker)
	{
		if (currentSpotInHistory < totalMovesInHistory)
		{
			m_Moves.RemoveRange(currentSpotInHistory + 1, totalMovesInHistory - currentSpotInHistory);
			totalMovesInHistory -= totalMovesInHistory - currentSpotInHistory;
		}
		currentSpotInHistory++;
		totalMovesInHistory++;
		m_Moves.Add(new Move(m_Markers, m_Pieces, justMarker));
	}

	public void Save()
	{
		PlayerPrefs.SetInt("SudokuSavedAvailable", 1);
		PlayerPrefs.SetInt("SudokuSavedMoves", totalMovesInHistory);
		PlayerPrefs.SetInt("SudokuSavedSpot", currentSpotInHistory);
		PlayerPrefs.SetInt("SudokuSavedScore", score);
		PlayerPrefs.SetFloat("SudokuSavedTime", time);
		PlayerPrefs.SetInt("SudokuSavedTotalDifficulty", totalDifficulty);
		string text = "";
		StringBuilder stringBuilder = new StringBuilder((totalMovesInHistory + 1) * 811);
		foreach (Move move in m_Moves)
		{
			stringBuilder.Append((!move.isJustMarker) ? "0" : "1");
			for (int i = 0; i < 9; i++)
			{
				for (int j = 0; j < 9; j++)
				{
					stringBuilder.Append(move.cells[i, j]);
				}
			}
			for (int k = 0; k < 27; k++)
			{
				for (int l = 0; l < 27; l++)
				{
					stringBuilder.Append(move.markers[k, l]);
				}
			}
		}
		text = stringBuilder.ToString();
		PlayerPrefs.SetString("SudokuSavedHistory", text);
		string text2 = "";
		for (int m = 0; m < 9; m++)
		{
			for (int n = 0; n < 9; n++)
			{
				text2 = string.Concat(text2, "" + m_Solution[m, n]);
			}
		}
		PlayerPrefs.SetString("SudokuSavedSolution", text2);
		string text3 = "";
		for (int num = 0; num < 9; num++)
		{
			for (int num2 = 0; num2 < 9; num2++)
			{
				text3 = string.Concat(text3, "" + m_Givens[num, num2]);
			}
		}
		PlayerPrefs.SetString("SudokuSavedGivens", text3);
	}

	private void SetBoardFromString(string boardString)
	{
		string text = "";
		for (int i = 0; i < boardString.Length; i++)
		{
			text = ((boardString[i] != "."[0]) ? (text + boardString[i]) : (text + "0"));
		}
		boardString = text;
		for (int j = 0; j < 9; j++)
		{
			for (int k = 0; k < 9; k++)
			{
				m_Pieces[j, k] = Convert.ToInt32(boardString[j * 9 + k]) - 48;
				m_Givens[j, k] = m_Pieces[j, k];
			}
		}
	}

	private void SetSolutionFromString(string solString)
	{
		string text = "";
		for (int i = 0; i < solString.Length; i++)
		{
			text = ((solString[i] != "."[0]) ? (text + solString[i]) : (text + "0"));
		}
		solString = text;
		for (int j = 0; j < 9; j++)
		{
			for (int k = 0; k < 9; k++)
			{
				m_Solution[j, k] = Convert.ToInt32(solString[j * 9 + k]) - 48;
			}
		}
	}

	public int GetCell(int row, int col)
	{
		if (row >= 0 && row < 9 && col >= 0 && col < 9)
		{
			return m_Pieces[row, col];
		}
		return 0;
	}

	public int GetSolutionCell(int row, int col)
	{
		if (row >= 0 && row < 9 && col >= 0 && col < 9)
		{
			return m_Solution[row, col];
		}
		return 0;
	}

	public string GetAutoMarkString()
	{
		int num = 0;
		for (num = 0; num < 27; num++)
		{
			for (int i = 0; i < 27; i++)
			{
				m_Markers[num, i] = 0;
			}
		}
		for (int j = 0; j < 9; j++)
		{
			for (int k = 0; k < 9; k++)
			{
				if (m_Pieces[j, k] == 0)
				{
					int[] array = new int[10] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
					for (num = 0; num < 9; num++)
					{
						array[m_Pieces[num, k]] = 0;
					}
					for (num = 0; num < 9; num++)
					{
						array[m_Pieces[j, num]] = 0;
					}
					int box = GetBox(j, k);
					for (num = 0; num < 9; num++)
					{
						Point point = CoordinatesOfBoxAtIndex(box, num);
						array[(m_Pieces[point.row, point.col] == m_Solution[point.row, point.col]) ? m_Pieces[point.row, point.col] : 0] = 0;
					}
					for (num = 1; num < 10; num++)
					{
						Point point2 = CellToMarkerMatrix(j, k, num);
						m_Markers[point2.row, point2.col] = array[num];
					}
				}
			}
		}
		return GetMarkerString();
	}

	public Point GetNextHintLocation()
	{
		int row = 0;
		int col = 0;
		int num = 10;
		int num2 = 0;
		while (num2 < 100)
		{
			num2++;
			int num3 = UnityEngine.Random.Range(0, 9);
			int num4 = UnityEngine.Random.Range(0, 9);
			if (m_Pieces[num3, num4] == 0 || m_Pieces[num3, num4] != m_Solution[num3, num4])
			{
				int[] array = new int[10] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
				for (int i = 0; i < 9; i++)
				{
					array[(m_Pieces[i, num4] == m_Solution[i, num4]) ? m_Pieces[i, num4] : 0] = 0;
				}
				for (int i = 0; i < 9; i++)
				{
					array[(m_Pieces[num3, i] == m_Solution[num3, i]) ? m_Pieces[num3, i] : 0] = 0;
				}
				int box = GetBox(num3, num4);
				for (int i = 0; i < 9; i++)
				{
					Point point = CoordinatesOfBoxAtIndex(box, i);
					array[(m_Pieces[point.row, point.col] == m_Solution[point.row, point.col]) ? m_Pieces[point.row, point.col] : 0] = 0;
				}
				int num5 = 0;
				for (int i = 1; i < 10; i++)
				{
					num5 += ((array[i] != 0) ? 1 : 0);
				}
				if (num5 < num)
				{
					num = num5;
					row = num3;
					col = num4;
				}
			}
		}
		if (num > 2)
		{
			for (int j = 0; j < 9; j++)
			{
				for (int k = 0; k < 9; k++)
				{
					if (m_Pieces[j, k] == 0 || m_Pieces[j, k] != m_Solution[j, k])
					{
						int[] array2 = new int[10] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
						for (int i = 0; i < 9; i++)
						{
							array2[(m_Pieces[i, k] == m_Solution[i, k]) ? m_Pieces[i, k] : 0] = 0;
						}
						for (int i = 0; i < 9; i++)
						{
							array2[(m_Pieces[j, i] == m_Solution[j, i]) ? m_Pieces[j, i] : 0] = 0;
						}
						int box2 = GetBox(j, k);
						for (int i = 0; i < 9; i++)
						{
							Point point2 = CoordinatesOfBoxAtIndex(box2, i);
							array2[(m_Pieces[point2.row, point2.col] == m_Solution[point2.row, point2.col]) ? m_Pieces[point2.row, point2.col] : 0] = 0;
						}
						int num6 = 0;
						for (int i = 1; i < 10; i++)
						{
							num6 += ((array2[i] != 0) ? 1 : 0);
						}
						if (num6 < num)
						{
							num = num6;
							row = j;
							col = k;
						}
					}
				}
			}
		}
		if (num == 10 || num == 0)
		{
			col = -1;
			row = -1;
		}
		return new Point(row, col);
	}

	public void PerformHintAtLocation(Point point)
	{
		DoCellMove(point.row, point.col, m_Solution[point.row, point.col]);
		time += 300f;
	}

	private static int GetBox(int row, int col)
	{
		return GetBoxMapper[row, col];
	}

	private Point CoordinatesOfBoxAtIndex(int box, int index)
	{
		return new Point(GetCellAtBoxAndIndexMapper[box, index, 0], GetCellAtBoxAndIndexMapper[box, index, 1]);
	}

	public void TestCoordinatesOfBoxAtIndex()
	{
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				Point point = CoordinatesOfBoxAtIndex(i, j);
				UnityEngine.Debug.Log("Box:" + i + " Index:" + j + " row:" + point.row + " col:" + point.col);
			}
		}
	}

	public bool Completed()
	{
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				if (m_Pieces[i, j] != m_Solution[i, j] && m_Givens[i, j] == 0)
				{
					return false;
				}
			}
		}
		return true;
	}

	public void Solve()
	{
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				if (m_Pieces[i, j] != m_Solution[i, j])
				{
					DoCellMove(i, j, m_Solution[i, j]);
				}
			}
		}
	}

	public override string ToString()
	{
		string text = "";
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				text = ((m_Pieces[i, j] != 0) ? (text + m_Pieces[i, j]) : (text + ":"));
			}
			text += "\n";
		}
		return text;
	}

	public string GivensToString()
	{
		string text = "";
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				text = ((m_Givens[i, j] != 0) ? (text + m_Givens[i, j]) : (text + ":"));
			}
			text += "\n";
		}
		return text;
	}

	public string PiecesToString()
	{
		string text = "";
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				text = ((m_Pieces[i, j] != 0 && m_Pieces[i, j] != m_Givens[i, j]) ? (text + m_Pieces[i, j]) : (text + ":"));
			}
			text += "\n";
		}
		return text;
	}

	public string GetMarkerString()
	{
		string text = "";
		for (int i = 0; i < 27; i++)
		{
			for (int j = 0; j < 27; j++)
			{
				text = ((m_Markers[i, j] != 0) ? (text + m_Markers[i, j]) : (text + " "));
			}
			text += "\n";
		}
		return text;
	}
}
public class SudokuBoardDisplay : MonoBehaviour
{
	private static SudokuBoardDisplay s_Instance;

	public SudokuBoard board;

	public Transform lowerLeftCorner;

	public Transform upperRightCorner;

	public TextMesh numbers;

	public TextMesh markers;

	public TextMesh markersSelect;

	public TextMesh highlight;

	public TextMesh givens;

	public static bool highlightGuides = true;

	public static bool showErrors = true;

	public static bool autoMark = true;

	public static bool allowHints = true;

	public static SudokuBoard.Difficulty difficulty;

	public static int totalDifficulty;

	private Vector3 lastMousePosition;

	private int srow;

	private int scol;

	private int mrow;

	private int mcol;

	private int markToPlace;

	public GUIText timeObject;

	private GUIText iqObject;

	private float displayedTime;

	public AudioCrumb moveCrumb;

	public AudioCrumb markerMoveCrumb;

	public AudioClip[] badMoveClips;

	private int lastBadMoveClip = -1;

	public float talkTickInterval = 15f;

	private float timeLastTalked = -100f;

	private float downKeyLength;

	private float upKeyLength;

	private float rightKeyLength;

	private float leftKeyLength;

	public float keyDelayUntilRepeat = 0.2f;

	public float keyRepeatInterval = 0.06f;

	private bool doneNotifyWon;

	private bool updatedOnce;

	private int lastClickedsrow = -1;

	private int lastClickedscol = -1;

	private float doubleClickTime;

	private float doubleClickMaxTime = 0.33f;

	private bool lastMoveWasMouse;

	public static SudokuBoardDisplay instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(SudokuBoardDisplay)) as SudokuBoardDisplay;
			}
			return s_Instance;
		}
	}

	public static bool HighlightGuides
	{
		get
		{
			return PlayerPrefs.GetInt("SudokuHighlightGuides", 1) == 1;
		}
		set
		{
			PlayerPrefs.SetInt("SudokuHighlightGuides", value ? 1 : 0);
			highlightGuides = value;
		}
	}

	public static bool ShowErrors
	{
		get
		{
			return PlayerPrefs.GetInt("SudokuShowErrors", 0) == 1;
		}
		set
		{
			PlayerPrefs.SetInt("SudokuShowErrors", value ? 1 : 0);
			showErrors = value;
		}
	}

	public static bool AutoMark
	{
		get
		{
			return PlayerPrefs.GetInt("SudokuAutoMark", 0) == 1;
		}
		set
		{
			PlayerPrefs.SetInt("SudokuAutoMark", value ? 1 : 0);
			autoMark = value;
		}
	}

	public static bool AllowHints
	{
		get
		{
			return PlayerPrefs.GetInt("SudokuAllowHints", 0) == 1;
		}
		set
		{
			PlayerPrefs.SetInt("SudokuAllowHints", value ? 1 : 0);
			allowHints = value;
		}
	}

	public static SudokuBoard.Difficulty Difficulty
	{
		get
		{
			difficulty = (SudokuBoard.Difficulty)PlayerPrefs.GetInt("SudokuDifficulty", 0);
			return difficulty;
		}
		set
		{
			PlayerPrefs.SetInt("SudokuDifficulty", (int)value);
			difficulty = value;
		}
	}

	public static int TotalDifficulty
	{
		get
		{
			totalDifficulty = PlayerPrefs.GetInt("SudokuTotalDifficulty", 0);
			return totalDifficulty;
		}
		set
		{
			PlayerPrefs.SetInt("SudokuTotalDifficulty", value);
			totalDifficulty = value;
		}
	}

	private void Awake()
	{
		s_Instance = this;
	}

	private void Start()
	{
		UpdatePreferences();
		if (SudokuManager.instance.continueGame)
		{
			board = new SudokuBoard(loadFromSave: true);
		}
		else
		{
			board = new SudokuBoard(Difficulty);
		}
		timeObject = GameObject.FindWithTag("Time Object").guiText;
		iqObject = GameObject.FindWithTag("IQ Score Object").guiText;
		displayedTime = board.time;
		UpdateBrainUsage();
	}

	private void UpdatePreferences()
	{
		HighlightGuides = HighlightGuides;
		ShowErrors = ShowErrors;
		AutoMark = AutoMark;
		AllowHints = AllowHints;
		Difficulty = Difficulty;
		TotalDifficulty = TotalDifficulty;
	}

	private bool PlaceModifier()
	{
		return Input.GetKey("left shift") || Input.GetKey("right shift") || Input.GetKey("left ctrl") || Input.GetKey("right ctrl") || Input.GetKey("left cmd") || Input.GetKey("right cmd") || Input.GetKey("left alt") || Input.GetKey("right alt") || Input.GetKey("0") || Input.GetKey("[0]") || Input.GetKey("space");
	}

	public bool WithinBoard()
	{
		return srow >= 0 && srow < 9 && scol >= 0 && scol < 9;
	}

	public static string FormatTime(float time)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		while (!(time <= 3600f))
		{
			num++;
			time -= 3600f;
		}
		while (!(time <= 60f))
		{
			num2++;
			time -= 60f;
		}
		num3 = (int)time;
		string text = "" + num;
		while (text.Length < 2)
		{
			text = "0" + text;
		}
		string text2 = "" + num2;
		while (text2.Length < 2)
		{
			text2 = "0" + text2;
		}
		string text3 = "" + num3;
		while (text3.Length < 2)
		{
			text3 = "0" + text3;
		}
		return text + ":" + text2 + ":" + text3;
	}

	public Vector3 WorldPositionOfCell(int row, int col)
	{
		row = 8 - row;
		Vector3 position = upperRightCorner.position;
		Vector3 position2 = lowerLeftCorner.position;
		Vector3 vector = (position - position2) * (1f / 9f);
		return new Vector3(position2.x + vector.x * (float)col + vector.x * 0.5f, position2.y + vector.y * (float)row + vector.y * 0.5f, position2.z);
	}

	public void Save()
	{
		if (board != null)
		{
			board.Save();
		}
	}

	private void HandleDoubleClick(int srow, int scol, int number)
	{
		if (doubleClickTime < doubleClickMaxTime && srow == lastClickedsrow && scol == lastClickedscol)
		{
			DoMove(srow, scol, number);
		}
		doubleClickTime = 0f;
		lastClickedscol = scol;
		lastClickedsrow = srow;
	}

	private void Update()
	{
		if (doubleClickTime < 10f)
		{
			doubleClickTime += Time.deltaTime;
		}
		if (board == null)
		{
			return;
		}
		bool flag = true;
		if (Input.GetKey("left cmd") && Input.GetKeyDown("s") && Application.isEditor)
		{
			board.Solve();
			flag = true;
		}
		if (StateManager.instance.State == States.Playing)
		{
			board.time += Time.deltaTime;
			displayedTime = Mathf.Lerp(displayedTime, board.time, Time.deltaTime * 2f);
			timeObject.text = "Time: " + FormatTime(displayedTime);
			HandleSelectorMovement();
			HandleHighlightGuides();
			if (HandleMouseInput())
			{
				flag = true;
			}
			int numberDown = GetNumberDown();
			if (Input.GetKeyDown("delete") || Input.GetKeyDown("backspace"))
			{
				board.DeleteCellMove(srow, scol);
				flag = true;
			}
			else if (numberDown != 0 && WithinBoard())
			{
				if (PlaceModifier() || autoMark)
				{
					flag = true;
					DoMove(srow, scol, numberDown);
					moveCrumb.Play();
				}
				else if (!autoMark)
				{
					board.DoMarkerMove(srow, scol, numberDown);
					markerMoveCrumb.Play();
					flag = true;
				}
			}
			else if ((Input.GetKey("left ctrl") || Input.GetKey("right ctrl") || Input.GetKey("left cmd") || Input.GetKey("right cmd")) && Input.GetKeyDown("z"))
			{
				if (Input.GetKey("left shift") || Input.GetKey("right shift"))
				{
					if (Input.GetKey("left alt") || Input.GetKey("right alt"))
					{
						board.DoRedoAll();
					}
					else
					{
						board.DoRedo();
					}
					flag = true;
				}
				else
				{
					if (Input.GetKey("left alt") || Input.GetKey("right alt"))
					{
						board.DoUndoAll();
					}
					else
					{
						board.DoUndo();
					}
					flag = true;
				}
			}
		}
		else
		{
			highlight.text = "";
			markersSelect.text = "";
		}
		numbers.text = board.PiecesToString();
		givens.text = board.GivensToString();
		if (autoMark)
		{
			markers.text = board.GetAutoMarkString();
		}
		else
		{
			markers.text = board.GetMarkerString();
		}
		if (flag && !doneNotifyWon && board.Completed())
		{
			int num = (int)SudokuManager.TimeToScore(board.time, (float)TotalDifficulty / 100f);
			StateManager.instance.State = States.Won;
			doneNotifyWon = true;
			PlayerPrefs.SetFloat("SudokuLastTime", board.time);
			PlayerPrefs.SetInt("SudokuLastScore", num);
			PlayerPrefs.SetInt("SudokuLastDifficulty", totalDifficulty);
			PlayerPrefs.SetFloat("BrainUsage", PlayerPrefs.GetFloat("BrainUsage", 1f) + Mathf.Clamp((float)num * 1E-05f, 0.1f, 0.15f));
			PlayerPrefs.SetFloat("SudokuLastBrainUsage", Mathf.Clamp((float)num * 1E-05f, 0.1f, 0.15f));
			UpdateBrainUsage();
			HighscoreManager.instance.AddScore(num);
		}
	}

	private void UpdateBrainUsage()
	{
		iqObject.text = "Brain Usage: " + (int)PlayerPrefs.GetFloat("BrainUsage", 1f) + "%";
	}

	private void DoMove(int row, int col, int mark)
	{
		int cell = board.GetCell(row, col);
		board.DoCellMove(row, col, mark);
		if (cell == board.GetCell(row, col))
		{
			return;
		}
		if (showErrors)
		{
			if (board.GetCell(row, col) == board.GetSolutionCell(row, col))
			{
				if (timeLastTalked + talkTickInterval < Time.time)
				{
					SudokuManager.instance.gameObject.BroadcastMessage("MadeGoodMove");
					timeLastTalked = Time.time;
				}
				return;
			}
			if (timeLastTalked + talkTickInterval < Time.time)
			{
				SudokuManager.instance.gameObject.BroadcastMessage("MadeBadMove");
				timeLastTalked = Time.time;
			}
			int num = lastBadMoveClip;
			while (num == lastBadMoveClip && badMoveClips.Length > 1)
			{
				num = UnityEngine.Random.Range(0, badMoveClips.Length);
			}
			if (num == -1)
			{
				num = 0;
			}
			lastBadMoveClip = num;
			AudioSourcex.PlayClipAtTransform(badMoveClips[num], Camera.main.transform, 0.33f);
			board.time += 600f;
			GUITextHighlight.Highlight(timeObject, 2.5f);
		}
		else if (timeLastTalked + talkTickInterval < Time.time)
		{
			SudokuManager.instance.gameObject.BroadcastMessage("MadeIndifferentMove");
			timeLastTalked = Time.time;
		}
	}

	private bool HandleMouseInput()
	{
		bool result = false;
		if (Input.GetMouseButtonDown(0) && WithinBoard())
		{
			if (PlaceModifier() || autoMark)
			{
				moveCrumb.Play();
				DoMove(srow, scol, markToPlace);
				result = true;
			}
			else if (!autoMark)
			{
				markerMoveCrumb.Play();
				board.DoMarkerMove(srow, scol, markToPlace);
				HandleDoubleClick(srow, scol, markToPlace);
			}
		}
		else if (Input.GetMouseButtonDown(1) && WithinBoard())
		{
			moveCrumb.Play();
			DoMove(srow, scol, markToPlace);
			result = true;
		}
		return result;
	}

	private void HandleHighlightGuides()
	{
		int[,] array = new int[9, 9];
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				array[i, j] = -1;
			}
		}
		if (srow >= 0 && srow < 9 && scol >= 0 && scol < 9 && highlightGuides)
		{
			for (int k = 0; k < 9; k++)
			{
				array[srow, k] = 1;
			}
			for (int l = 0; l < 9; l++)
			{
				array[l, scol] = 1;
			}
		}
		if (showErrors)
		{
			for (int m = 0; m < 9; m++)
			{
				for (int n = 0; n < 9; n++)
				{
					if (board.GetCell(m, n) != board.GetSolutionCell(m, n) && board.GetCell(m, n) != 0)
					{
						array[m, n] = 3;
					}
				}
			}
		}
		if (srow >= 0 && srow < 9 && scol >= 0 && scol < 9)
		{
			if (PlaceModifier())
			{
				array[srow, scol] = 2;
			}
			else
			{
				array[srow, scol] = 0;
			}
		}
		highlight.text = MatrixToBoardText(array);
		string text = "";
		if (board.GetCell(srow, scol) == 0 && lastMoveWasMouse)
		{
			for (int num = 0; num < 27; num++)
			{
				for (int num2 = 0; num2 < 27; num2++)
				{
					text = ((num != mrow || num2 != mcol) ? (text + " ") : string.Concat(text, "" + markToPlace));
				}
				text += "\n";
			}
		}
		markersSelect.text = text;
	}

	private void HandleSelectorMovement()
	{
		Vector3 vector = Camera.main.ScreenToViewportPoint(Input.mousePosition);
		if (vector != lastMousePosition)
		{
			Vector3 vector2 = Camera.main.WorldToViewportPoint(upperRightCorner.position);
			Vector3 vector3 = Camera.main.WorldToViewportPoint(lowerLeftCorner.position);
			Vector3 vector4 = (vector - vector3) * 9f;
			Vector3 vector5 = vector2 - vector3;
			vector4 = new Vector3(vector4.x / vector5.x, vector4.y / vector5.y, 0f);
			if (vector4.x < 0f)
			{
				scol = -1;
			}
			else
			{
				scol = (int)vector4.x;
			}
			if (vector4.y < 0f)
			{
				srow = -1;
			}
			else
			{
				srow = 8 - (int)vector4.y;
			}
			mrow = srow * 3;
			mcol = scol * 3;
			int num = 0;
			int num2 = 0;
			float num3 = vector4.y - (float)(8 - srow);
			float num4 = vector4.x - (float)scol;
			if (num3 < 0.66f)
			{
				num++;
			}
			if (num3 < 0.33f)
			{
				num++;
			}
			if (num4 > 0.33f)
			{
				num2++;
			}
			if (num4 > 0.66f)
			{
				num2++;
			}
			markToPlace = num * 3 + num2 + 1;
			mrow += num;
			mcol += num2;
			lastMoveWasMouse = true;
		}
		else
		{
			if (Input.GetKeyDown("up") || Input.GetKeyDown("w") || Input.GetKeyDown("i"))
			{
				srow--;
				srow = Mathf.Clamp(srow, 0, 8);
				scol = Mathf.Clamp(scol, 0, 8);
				upKeyLength = 0f;
				lastMoveWasMouse = false;
			}
			if (Input.GetKeyDown("down") || Input.GetKeyDown("s") || Input.GetKeyDown("k"))
			{
				srow++;
				scol = Mathf.Clamp(scol, 0, 8);
				srow = Mathf.Clamp(srow, 0, 8);
				downKeyLength = 0f;
				lastMoveWasMouse = false;
			}
			if (Input.GetKeyDown("left") || Input.GetKeyDown("a") || Input.GetKeyDown("j"))
			{
				scol--;
				srow = Mathf.Clamp(srow, 0, 8);
				scol = Mathf.Clamp(scol, 0, 8);
				leftKeyLength = 0f;
				lastMoveWasMouse = false;
			}
			if (Input.GetKeyDown("right") || Input.GetKeyDown("d") || Input.GetKeyDown("l"))
			{
				scol++;
				srow = Mathf.Clamp(srow, 0, 8);
				scol = Mathf.Clamp(scol, 0, 8);
				rightKeyLength = 0f;
				lastMoveWasMouse = false;
			}
			if (Input.GetKey("up") || Input.GetKey("w") || Input.GetKey("i"))
			{
				upKeyLength += Time.deltaTime;
				if (upKeyLength > keyDelayUntilRepeat)
				{
					scol = Mathf.Clamp(scol, 0, 8);
					srow = Mathf.Clamp(srow - 1, 0, 8);
					upKeyLength = keyDelayUntilRepeat - keyRepeatInterval;
					lastMoveWasMouse = false;
				}
			}
			if (Input.GetKey("down") || Input.GetKey("s") || Input.GetKey("k"))
			{
				downKeyLength += Time.deltaTime;
				if (downKeyLength > keyDelayUntilRepeat)
				{
					scol = Mathf.Clamp(scol, 0, 8);
					srow = Mathf.Clamp(srow + 1, 0, 8);
					downKeyLength = keyDelayUntilRepeat - keyRepeatInterval;
					lastMoveWasMouse = false;
				}
			}
			if (Input.GetKey("left") || Input.GetKey("a") || Input.GetKey("j"))
			{
				leftKeyLength += Time.deltaTime;
				if (leftKeyLength > keyDelayUntilRepeat)
				{
					srow = Mathf.Clamp(srow, 0, 8);
					scol = Mathf.Clamp(scol - 1, 0, 8);
					leftKeyLength = keyDelayUntilRepeat - keyRepeatInterval;
					lastMoveWasMouse = false;
				}
			}
			if (Input.GetKey("right") || Input.GetKey("d") || Input.GetKey("l"))
			{
				rightKeyLength += Time.deltaTime;
				if (rightKeyLength > keyDelayUntilRepeat)
				{
					srow = Mathf.Clamp(srow, 0, 8);
					scol = Mathf.Clamp(scol + 1, 0, 8);
					rightKeyLength = keyDelayUntilRepeat - keyRepeatInterval;
					lastMoveWasMouse = false;
				}
			}
		}
		lastMousePosition = vector;
	}

	private string MatrixToBoardText(int[,] m)
	{
		string text = "";
		for (int i = 0; i < 9; i++)
		{
			for (int j = 0; j < 9; j++)
			{
				text = ((m[i, j] != -1) ? string.Concat(text, "" + m[i, j]) : (text + " "));
			}
			text += "\n";
		}
		return text;
	}

	private void OnApplicationQuit()
	{
	}

	private int GetNumberDown()
	{
		if (Input.GetKeyDown("1") || Input.GetKeyDown("[1]"))
		{
			return 1;
		}
		if (Input.GetKeyDown("2") || Input.GetKeyDown("[2]"))
		{
			return 2;
		}
		if (Input.GetKeyDown("3") || Input.GetKeyDown("[3]"))
		{
			return 3;
		}
		if (Input.GetKeyDown("4") || Input.GetKeyDown("[4]"))
		{
			return 4;
		}
		if (Input.GetKeyDown("5") || Input.GetKeyDown("[5]"))
		{
			return 5;
		}
		if (Input.GetKeyDown("6") || Input.GetKeyDown("[6]"))
		{
			return 6;
		}
		if (Input.GetKeyDown("7") || Input.GetKeyDown("[7]"))
		{
			return 7;
		}
		if (Input.GetKeyDown("8") || Input.GetKeyDown("[8]"))
		{
			return 8;
		}
		if (Input.GetKeyDown("9") || Input.GetKeyDown("[9]"))
		{
			return 9;
		}
		return 0;
	}
}
public class SudokuManager : MonoBehaviour
{
	private class <Start>__94 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		internal int <298:hour>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__94(SudokuManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.UpdateBrainUsage();
					AudioManager.instance.PlayTitleMusic(0f);
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
				case 2:
					if (SplashManager.instance.performing)
					{
						$current = 0;
						$PC = 2;
					}
					else
					{
						<>THIS.sunFly.SendMessage("Fly", true);
						$current = new WaitForSeconds(0.2f);
						$PC = 3;
					}
					break;
				case 3:
				case 4:
					if (<>THIS.sunFly.m_IsFlying)
					{
						$current = 0;
						$PC = 4;
						break;
					}
					GUIBase.instance.StartCodeDialog();
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 5;
						break;
					}
					goto case 5;
				case 5:
					<298:hour> = DateTime.Now.Hour;
					if (<298:hour> > 0 && <298:hour> < 5)
					{
						CharacterManager.instance.PlayRandomWelcomeLate();
					}
					else if ((<298:hour> > 4) & (<298:hour> < 12))
					{
						CharacterManager.instance.PlayRandomWelcomeMorning();
					}
					else if ((<298:hour> > 11) & (<298:hour> < 17))
					{
						CharacterManager.instance.PlayRandomWelcomeAfternoon();
					}
					else
					{
						CharacterManager.instance.PlayRandomWelcomeEvening();
					}
					goto case 6;
				case 6:
					if (StateManager.instance.State == States.CodeBox)
					{
						$current = 0;
						$PC = 6;
					}
					else
					{
						$current = new WaitForSeconds(0.15f);
						$PC = 7;
					}
					break;
				case 7:
					StateManager.instance.State = States.BetweenGames;
					SudokuUIManager.instance.StartNewGameDialog(canQuit: false);
					$current = 0;
					$PC = 8;
					break;
				case 8:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayIntervalOrClick>__95 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		internal float <95:timer>;

		internal float <p:delay>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayIntervalOrClick>__95(SudokuManager @this, bool initialized, float delay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:delay> = delay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<95:timer> = 0f;
					goto case 1;
				case 1:
					if (<95:timer> < <p:delay> && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						<95:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayClickOrFinishedPlaying>__96 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		internal Animation <p:anim>;

		internal IEnumerator <299:$s_30>;

		internal AnimationState <299:animationState>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayClickOrFinishedPlaying>__96(SudokuManager @this, bool initialized, Animation anim)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:anim> = anim;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (<p:anim>.isPlaying && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						$current = 0;
						$PC = 1;
						break;
					}
					if (<p:anim>.isPlaying)
					{
						<299:$s_30> = <p:anim>.GetEnumerator();
						try
						{
							while (<299:$s_30>.MoveNext())
							{
								<299:animationState> = (AnimationState)<299:$s_30>.Current;
								<299:animationState>.speed *= 10f;
							}
						}
						finally
						{
							(<299:$s_30> as IDisposable)?.Dispose();
						}
					}
					goto case 2;
				case 2:
					if (<p:anim>.isPlaying)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <Win>__97 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Win>__97(SudokuManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					PlayerPrefs.SetInt("SudokuSavedAvailable", 0);
					<>THIS.gameObject.SendMessage("PlayRandomWin");
					AudioManager.instance.PlayTitleMusic(0.25f);
					<>THIS.Invoke("ToggleFireworksOn", UnityEngine.Random.Range(1f, 1.5f));
					<>THIS.congratsObject.active = true;
					<>THIS.congratsObject.SendMessage("Fly", true);
					$current = <>THIS.StartCoroutine("FloatAwayBoard");
					$PC = 1;
					break;
				case 1:
					$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 5f);
					$PC = 2;
					break;
				case 2:
					<>THIS.congratsObject.SendMessage("Fly", false);
					$current = new WaitForSeconds(0.5f);
					$PC = 3;
					break;
				case 3:
					<>THIS.congratsObject.active = false;
					StateManager.instance.State = States.BetweenGames;
					<>THIS.gameObject.SendMessage("StartEndGameDialog", true);
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <InitiateNewGame>__98 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		internal BoardMover <300:boardM>;

		internal Transform <301:boardDiscard>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <InitiateNewGame>__98(SudokuManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.fireworksGuns.SendMessage("Toggle", false);
					<>THIS.asteroidLightningEmitter.SendMessage("SetTarget", <>THIS.asteroidLightningTarget);
					<>THIS.asteroidLightningEmitter.BroadcastMessage("Toggle", true);
					$current = new WaitForSeconds(0.6f);
					$PC = 1;
					break;
				case 1:
					<300:boardM> = UnityEngine.Object.Instantiate(<>THIS.boardPrefab, <>THIS.gameAsteroid.position, <>THIS.gameAsteroid.rotation) as BoardMover;
					<300:boardM>.transform.parent = <>THIS.gameAsteroid;
					<300:boardM>.transform.localPosition = Vector3.zero;
					<300:boardM>.transform.localScale = Vector3.one;
					<>THIS.board = <300:boardM>.board;
					<301:boardDiscard> = UnityEngine.Object.Instantiate(<>THIS.boardDiscardHalfPrefab, <>THIS.gameAsteroid.position, <>THIS.gameAsteroid.rotation) as Transform;
					<301:boardDiscard>.transform.parent = <>THIS.gameAsteroid;
					<301:boardDiscard>.transform.localPosition = Vector3.zero;
					<301:boardDiscard>.transform.localScale = Vector3.one;
					<>THIS.fullAsteroid.gameObject.active = false;
					<>THIS.asteroidLightningEmitter.BroadcastMessage("Toggle", false);
					AudioManager.instance.PlayGameMusic(7f);
					$current = new WaitForSeconds(3.5f);
					$PC = 2;
					break;
				case 2:
					AudioSourcex.PlayCrumbAtTransform(<>THIS.floatInCrumb, Camera.main.transform);
					$current = new WaitForSeconds(2f);
					$PC = 3;
					break;
				case 3:
					<>THIS.fullAsteroid.gameObject.active = true;
					StateManager.instance.State = States.Playing;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <FloatAwayBoard>__99 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <FloatAwayBoard>__99(SudokuManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<>THIS.gameUpToDispose)
					{
						AudioSourcex.PlayCrumbAtTransform(<>THIS.floatAwayCrumb, Camera.main.transform);
						SudokuBoardDisplay.instance.transform.parent.gameObject.AddComponent(typeof(Rigidbody));
						$current = new WaitForSeconds(3f);
						$PC = 1;
						return true;
					}
					goto IL_0095;
				case 1:
					{
						UnityEngine.Object.Destroy(SudokuBoardDisplay.instance.transform.parent.gameObject);
						<>THIS.gameUpToDispose = false;
						goto IL_0095;
					}
					IL_0095:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <DisposeCurrentGame>__100 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DisposeCurrentGame>__100(SudokuManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = <>THIS.StartCoroutine("FloatAwayBoard");
					$PC = 1;
					return true;
				case 1:
					CharacterManager.instance.PlayRandomNewGame();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <HintHandler>__101 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		internal SudokuBoard.Point <101:point>;

		internal Vector3 <302:position>;

		internal Transform <303:hintLocation>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <HintHandler>__101(SudokuManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<101:point> = <>THIS.board.board.GetNextHintLocation();
					if (<101:point>.row != -1)
					{
						<302:position> = SudokuBoardDisplay.instance.WorldPositionOfCell(<101:point>.row, <101:point>.col);
						<303:hintLocation> = new GameObject("Hint Location").transform;
						<303:hintLocation>.position = <302:position>;
						<>THIS.hintLightningEmitter.SendMessage("SetTarget", <303:hintLocation>);
						<>THIS.hintLightningEmitter.BroadcastMessage("Toggle", true);
						AudioSourcex.PlayCrumbAtTransform(<>THIS.hintCrumb, Camera.main.transform);
						$current = new WaitForSeconds(0.3f);
						$PC = 1;
						return true;
					}
					goto IL_0170;
				case 1:
					{
						UnityEngine.Object.Instantiate(<>THIS.hintEffect, <303:hintLocation>.position, <303:hintLocation>.rotation);
						<>THIS.board.board.PerformHintAtLocation(<101:point>);
						GUITextHighlight.Highlight(SudokuBoardDisplay.instance.timeObject, 2f);
						<>THIS.hintLightningEmitter.BroadcastMessage("Toggle", false);
						UnityEngine.Object.Destroy(<303:hintLocation>.gameObject, 5f);
						goto IL_0170;
					}
					IL_0170:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <SunFlare>__102 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuManager <>THIS;

		internal float <304:timer>;

		internal GlowEffect <305:glow>;

		internal float <306:startIntensity>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <SunFlare>__102(SudokuManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					AudioSourcex.PlayCrumbAtTransform(<>THIS.sunFlareCrumb, Camera.main.transform);
					<304:timer> = 0f;
					<305:glow> = Camera.main.GetComponent(typeof(GlowEffect)) as GlowEffect;
					if (!<305:glow>)
					{
						$PC = -1;
						goto default;
					}
					<306:startIntensity> = <305:glow>.glowIntensity;
					goto case 1;
				case 1:
					if (!(<304:timer> >= 0.75f))
					{
						<305:glow>.glowIntensity = Mathfx.Berp(<306:startIntensity>, 1.75f, <304:timer> / 0.75f);
						<304:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						break;
					}
					<304:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<304:timer> >= 0.75f))
					{
						<305:glow>.glowIntensity = Mathf.Lerp(1.75f, <306:startIntensity>, <304:timer> / 0.75f);
						<304:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<305:glow>.glowIntensity = <306:startIntensity>;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private static SudokuManager s_Instance;

	public FlyInAndOut sunFly;

	public GameObject asteroidLightningEmitter;

	public Transform asteroidLightningTarget;

	public Transform gameAsteroid;

	public Transform fullAsteroid;

	public BoardMover boardPrefab;

	public SudokuBoardDisplay board;

	public Transform boardDiscardHalfPrefab;

	public GameObject hintLightningEmitter;

	public GameObject hintEffect;

	public GameObject historyChangeEffect;

	private bool gameUpToDispose;

	public AudioClip titleMusic;

	public AudioClip gameMusic;

	public bool continueGame;

	public GameObject congratsObject;

	public GUIText brainUsageObject;

	public AudioCrumb undoCrumb;

	public AudioCrumb redoCrumb;

	public AudioCrumb hintCrumb;

	public AudioCrumb sunFlareCrumb;

	public AudioCrumb floatAwayCrumb;

	public AudioCrumb floatInCrumb;

	public GameObject fireworksGuns;

	public static SudokuManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(SudokuManager)) as SudokuManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one SudokuManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public static float TimeToScore(float time, float difficultyMod)
	{
		time = Mathf.Max(time + 10f, 10f);
		return Mathf.Max(10000f * (Mathf.Atan(time) / Mathf.Pow(time, 0.94f) * 2000f - (time - 7000f) * 1E-05f - 1000f / time), 100f) * difficultyMod * 100f;
	}

	private void UpdateBrainUsage()
	{
		float num = PlayerPrefs.GetFloat("BrainUsage", 0f);
		if (num == 0f)
		{
			brainUsageObject.text = "Brain Usage: ??";
		}
		else
		{
			brainUsageObject.text = "Brain Usage: " + (int)PlayerPrefs.GetFloat("BrainUsage", 0f) + "%";
		}
	}

	private IEnumerator Start()
	{
		return new <Start>__94(this, initialized: false);
	}

	private void Update()
	{
		if (StateManager.instance.State == States.Won)
		{
			StateManager.instance.State = States.BlockingAnimation;
			StartCoroutine("Win");
		}
	}

	private IEnumerator DelayIntervalOrClick(float delay)
	{
		return new <DelayIntervalOrClick>__95(this, initialized: false, delay);
	}

	private IEnumerator DelayClickOrFinishedPlaying(Animation anim)
	{
		return new <DelayClickOrFinishedPlaying>__96(this, initialized: false, anim);
	}

	private IEnumerator Win()
	{
		return new <Win>__97(this, initialized: false);
	}

	private void ToggleFireworksOn()
	{
		fireworksGuns.SendMessage("Toggle", true);
	}

	private IEnumerator InitiateNewGame()
	{
		return new <InitiateNewGame>__98(this, initialized: false);
	}

	private IEnumerator FloatAwayBoard()
	{
		return new <FloatAwayBoard>__99(this, initialized: false);
	}

	private IEnumerator DisposeCurrentGame()
	{
		return new <DisposeCurrentGame>__100(this, initialized: false);
	}

	private void DoneNewGame()
	{
		gameUpToDispose = true;
	}

	private void Awake()
	{
		s_Instance = this;
	}

	private void OnApplicationQuit()
	{
		Save();
	}

	private void UndoButtonPressed()
	{
		AudioSourcex.PlayCrumbAtTransform(undoCrumb, Camera.main.transform);
		ArrayList arrayList = board.board.DoUndo();
		foreach (object item in arrayList)
		{
			SudokuBoard.Point point = (SudokuBoard.Point)item;
			Vector3 position = SudokuBoardDisplay.instance.WorldPositionOfCell(point.row, point.col);
			UnityEngine.Object.Instantiate(historyChangeEffect, position, Quaternion.identity);
		}
	}

	private void UndoAllButtonPressed()
	{
		AudioSourcex.PlayCrumbAtTransform(undoCrumb, Camera.main.transform);
		ArrayList arrayList = board.board.DoUndoAll();
		foreach (object item in arrayList)
		{
			SudokuBoard.Point point = (SudokuBoard.Point)item;
			Vector3 position = SudokuBoardDisplay.instance.WorldPositionOfCell(point.row, point.col);
			UnityEngine.Object.Instantiate(historyChangeEffect, position, Quaternion.identity);
		}
	}

	private void RedoButtonPressed()
	{
		AudioSourcex.PlayCrumbAtTransform(redoCrumb, Camera.main.transform);
		ArrayList arrayList = board.board.DoRedo();
		foreach (object item in arrayList)
		{
			SudokuBoard.Point point = (SudokuBoard.Point)item;
			Vector3 position = SudokuBoardDisplay.instance.WorldPositionOfCell(point.row, point.col);
			UnityEngine.Object.Instantiate(historyChangeEffect, position, Quaternion.identity);
		}
	}

	private void RedoAllButtonPressed()
	{
		AudioSourcex.PlayCrumbAtTransform(redoCrumb, Camera.main.transform);
		ArrayList arrayList = board.board.DoRedoAll();
		foreach (object item in arrayList)
		{
			SudokuBoard.Point point = (SudokuBoard.Point)item;
			Vector3 position = SudokuBoardDisplay.instance.WorldPositionOfCell(point.row, point.col);
			UnityEngine.Object.Instantiate(historyChangeEffect, position, Quaternion.identity);
		}
	}

	private void PerformHintEffect()
	{
		StartCoroutine("HintHandler");
	}

	private IEnumerator HintHandler()
	{
		return new <HintHandler>__101(this, initialized: false);
	}

	private IEnumerator SunFlare()
	{
		return new <SunFlare>__102(this, initialized: false);
	}

	private void Save()
	{
		if (SudokuBoardDisplay.instance != null)
		{
			SudokuBoardDisplay.instance.Save();
		}
	}
}
public class SudokuUIManager : MonoBehaviour
{
	public class Options
	{
		public float soundVolume;

		public float musicVolume;

		public bool highlightGuides;

		public bool fullScreen;

		public Options()
		{
			highlightGuides = SudokuBoardDisplay.HighlightGuides;
			fullScreen = Screen.fullScreen;
		}

		public void Activate()
		{
			SudokuBoardDisplay.HighlightGuides = highlightGuides;
		}
	}

	public class NewGame
	{
		public int difficulty;

		public bool allowHints;

		public bool showErrors;

		public bool autoMark;

		public bool canQuit;

		public int totalDifficulty;

		public NewGame()
		{
			difficulty = (int)SudokuBoardDisplay.Difficulty;
			allowHints = SudokuBoardDisplay.AllowHints;
			showErrors = SudokuBoardDisplay.ShowErrors;
			autoMark = SudokuBoardDisplay.AutoMark;
			totalDifficulty = SudokuBoardDisplay.TotalDifficulty;
		}

		public void Activate()
		{
			SudokuBoardDisplay.Difficulty = (SudokuBoard.Difficulty)difficulty;
			SudokuBoardDisplay.AllowHints = allowHints;
			SudokuBoardDisplay.ShowErrors = showErrors;
			SudokuBoardDisplay.AutoMark = autoMark;
			SudokuBoardDisplay.TotalDifficulty = totalDifficulty;
		}
	}

	private class <HighlightEndGameDialog>__103 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <HighlightEndGameDialog>__103(SudokuUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 4:
					$current = new WaitForSeconds(1f);
					$PC = 1;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.newPersonalBest.guiText, 2f);
					$current = new WaitForSeconds(0.33f);
					$PC = 2;
					break;
				case 2:
					GUITextHighlight.Highlight(<>THIS.finalScore, 1.33f);
					$current = new WaitForSeconds(0.33f);
					$PC = 3;
					break;
				case 3:
					GUITextHighlight.Highlight(<>THIS.brainUsage, 2f);
					$current = new WaitForSeconds(1f);
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndDialogConfirm>__104 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndDialogConfirm>__104(SudokuUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					<>THIS.endGameDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <EndGameDialogScoresPressed>__105 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndGameDialogScoresPressed>__105(SudokuUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("HighlightEndGameDialog");
					<>THIS.endGameDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					StateManager.instance.State = <>THIS.endGameSavedStateBeforeDialog;
					<>THIS.StartCoroutine("ScoresButtonPressed");
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <ScoresButtonPressed>__106 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuUIManager <>THIS;

		internal IEnumerator <307:$s_31>;

		internal Transform <307:child>;

		internal Transform <308:newThing>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ScoresButtonPressed>__106(SudokuUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (StateManager.instance.State == States.NewGameDialog)
					{
						StateManager.instance.State = <>THIS.newGameSavedStateBeforeDialog;
						<>THIS.newGameDialog.SetActive(isActive: false);
						$current = new WaitForSeconds(0.2f);
						$PC = 1;
						return true;
					}
					goto case 1;
				case 1:
					<>THIS.scoresSavedStateBeforeDialog = StateManager.instance.State;
					<307:$s_31> = <>THIS.graphContainer.GetEnumerator();
					try
					{
						while (<307:$s_31>.MoveNext())
						{
							<307:child> = (Transform)<307:$s_31>.Current;
							UnityEngine.Object.Destroy(<307:child>.gameObject);
						}
					}
					finally
					{
						(<307:$s_31> as IDisposable)?.Dispose();
					}
					<308:newThing> = UnityEngine.Object.Instantiate(<>THIS.graphPrefab, <>THIS.graphContainer.position, <>THIS.graphContainer.rotation) as Transform;
					<308:newThing>.parent = <>THIS.graphContainer;
					<308:newThing>.localScale = Vector3.one;
					StateManager.instance.State = States.ScoresDialog;
					<>THIS.scoresDialog.SetActive(isActive: true);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <ScoresNewGamePressed>__107 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SudokuUIManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ScoresNewGamePressed>__107(SudokuUIManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					StateManager.instance.State = <>THIS.scoresSavedStateBeforeDialog;
					<>THIS.scoresDialog.SetActive(isActive: false);
					$current = new WaitForSeconds(0.2f);
					$PC = 1;
					return true;
				case 1:
					<>THIS.StartNewGameDialog(canQuit: false);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static SudokuUIManager s_Instance;

	public DialogBoxHandler exitDialogBox;

	private States exitSavedStateBeforeDialog;

	public GameObject pausedIndicator;

	public DialogBoxHandler optionsDialogBox;

	public GUIText soundVolumeText;

	public GUIText musicVolumeText;

	public ToggleButton highlightGuidesCheckbox;

	public Button eraseMarksButton;

	public ToggleButton fullScreenCheckbox;

	private Options savedOptions;

	private States optionsSavedStateBeforeDialog;

	public DialogBoxHandler newGameDialog;

	public GUIText difficultyText;

	public GUIText challengeText;

	public GameObject savedGamePresentSet;

	public GameObject savedGameNotPresentSet;

	public GameObject quitText;

	public GameObject cancelText;

	public ToggleButton allowHintsButton;

	public ToggleButton showErrorsButton;

	public ToggleButton autoMarkButton;

	private States newGameSavedStateBeforeDialog;

	public NewGame newGamePreferences;

	public GameObject endGameSendToAFriend;

	public DialogBoxHandler endGameDialog;

	public GameObject newPersonalBest;

	public GUIText brainUsage;

	public GUIText stats;

	public GUIText finalScore;

	private States endGameSavedStateBeforeDialog;

	public DialogBoxHandler scoresDialog;

	public Transform graphPrefab;

	public Transform graphContainer;

	private States scoresSavedStateBeforeDialog;

	public static SudokuUIManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(SudokuUIManager)) as SudokuUIManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one SudokuUIManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void Awake()
	{
		s_Instance = this;
	}

	private void OnApplicationQuit()
	{
	}

	private void ExitButtonPressed()
	{
		exitSavedStateBeforeDialog = StateManager.instance.State;
		PauseManager.instance.SetPaused(on: true, pauseMusicToo: false);
		StateManager.instance.State = States.DialogBox;
		exitDialogBox.SetActive(isActive: true);
	}

	private void ExitDialogCancel()
	{
		exitDialogBox.SetActive(isActive: false);
		PauseManager.instance.SetPaused(on: false, pauseMusicToo: false);
		StateManager.instance.State = exitSavedStateBeforeDialog;
	}

	private void ExitDialogConfirm()
	{
		gameObject.SendMessage("Save");
		exitDialogBox.SetActive(isActive: false);
		Application.Quit();
	}

	private void PauseButtonPressed()
	{
		PauseManager.instance.Paused = true;
		pausedIndicator.BroadcastMessage("SetVisible", true);
		pausedIndicator.BroadcastMessage("ResetButton");
	}

	private void ResumeButtonPressed()
	{
		PauseManager.instance.Paused = false;
		pausedIndicator.BroadcastMessage("SetVisible", false);
	}

	private void HintButtonPressed()
	{
		if (CharacterManager.instance.State != CharacterManager.States.hint && SudokuBoardDisplay.AllowHints)
		{
			CharacterManager.instance.PlayRandomHint();
		}
	}

	private void OptionsButtonPressed()
	{
		savedOptions = new Options();
		optionsSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.DialogBox;
		optionsDialogBox.SetActive(isActive: true);
		UpdateOptionsJunk();
	}

	private void UpdateOptionsJunk()
	{
		eraseMarksButton.SetEnabledOverride(!SudokuBoardDisplay.AutoMark);
		highlightGuidesCheckbox.selected = savedOptions.highlightGuides;
		highlightGuidesCheckbox.UpdateAppearance();
		OptionsUpdateAudioTexts();
		fullScreenCheckbox.selected = savedOptions.fullScreen;
		fullScreenCheckbox.UpdateAppearance();
	}

	private void OptionsDialogCancel()
	{
		savedOptions.Activate();
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsDialogConfirm()
	{
		Screen.fullScreen = savedOptions.fullScreen;
		optionsDialogBox.SetActive(isActive: false);
		StateManager.instance.State = optionsSavedStateBeforeDialog;
	}

	private void OptionsSendToFriendPressed()
	{
	}

	private void OptionsEraseMarksPressed()
	{
		SudokuBoardDisplay.instance.board.EraseMarkers();
	}

	private void OptionsMusicDecrease()
	{
		AudioManager.instance.MusicVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsMusicIncrease()
	{
		AudioManager.instance.MusicVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundDecrease()
	{
		AudioManager.instance.SoundVolumeInt--;
		OptionsUpdateAudioTexts();
	}

	private void OptionsSoundIncrease()
	{
		AudioManager.instance.SoundVolumeInt++;
		OptionsUpdateAudioTexts();
	}

	private void OptionsUpdateAudioTexts()
	{
		musicVolumeText.text = "Music Volume: " + AudioManager.instance.MusicVolumeInt * 10 + "%";
		soundVolumeText.text = "Sound Volume: " + AudioManager.instance.SoundVolumeInt * 10 + "%";
	}

	private void OptionsHighlightGuidesPressed()
	{
		SudokuBoardDisplay.HighlightGuides = highlightGuidesCheckbox.selected;
	}

	private void OptionsUseFullScreenPressed()
	{
		savedOptions.fullScreen = !savedOptions.fullScreen;
	}

	public void StartNewGameDialog(bool canQuit)
	{
		newGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.NewGameDialog;
		newGameDialog.SetActive(isActive: true);
		quitText.active = canQuit;
		cancelText.active = !canQuit;
		if (PlayerPrefs.GetInt("SudokuSavedAvailable", 0) == 1 && SudokuBoardDisplay.instance == null)
		{
			savedGameNotPresentSet.SetActiveRecursively(state: false);
			savedGamePresentSet.SetActiveRecursively(state: true);
		}
		else
		{
			savedGameNotPresentSet.SetActiveRecursively(state: true);
			savedGamePresentSet.SetActiveRecursively(state: false);
		}
		newGamePreferences = new NewGame();
		newGamePreferences.canQuit = canQuit;
		autoMarkButton.selected = newGamePreferences.autoMark;
		autoMarkButton.UpdateAppearance();
		allowHintsButton.selected = newGamePreferences.allowHints;
		allowHintsButton.UpdateAppearance();
		showErrorsButton.selected = newGamePreferences.showErrors;
		showErrorsButton.UpdateAppearance();
		NewGameUpdateTexts();
	}

	public void StartNewGameDialog()
	{
		StartNewGameDialog(canQuit: false);
	}

	private void NewGameCancelPressed()
	{
		StateManager.instance.State = newGameSavedStateBeforeDialog;
		newGameDialog.SetActive(isActive: false);
		if (newGamePreferences.canQuit)
		{
			Application.Quit();
		}
	}

	private void NewGameConfirmPressed()
	{
		StateManager.instance.State = States.BlockingAnimation;
		newGameDialog.SetActive(isActive: false);
		newGamePreferences.Activate();
		SudokuManager.instance.continueGame = false;
		gameObject.SendMessage("DisposeCurrentGame");
	}

	private void NewGameAllowHintsPressed()
	{
		newGamePreferences.allowHints = allowHintsButton.selected;
		NewGameUpdateTexts();
	}

	private void NewGameShowErrorsPressed()
	{
		newGamePreferences.showErrors = showErrorsButton.selected;
		NewGameUpdateTexts();
	}

	private void NewGameAutoMarkPressed()
	{
		newGamePreferences.autoMark = autoMarkButton.selected;
		NewGameUpdateTexts();
	}

	private void NewGameDifficultyDecrease()
	{
		newGamePreferences.difficulty--;
		if (newGamePreferences.difficulty < 0)
		{
			newGamePreferences.difficulty = 0;
		}
		NewGameUpdateTexts();
	}

	private void NewGameDifficultyIncrease()
	{
		newGamePreferences.difficulty++;
		if (newGamePreferences.difficulty > 3)
		{
			newGamePreferences.difficulty = 3;
		}
		NewGameUpdateTexts();
	}

	private void NewGameContinueLastGame()
	{
		StateManager.instance.State = States.BlockingAnimation;
		newGameDialog.SetActive(isActive: false);
		SudokuManager.instance.continueGame = true;
		gameObject.SendMessage("DisposeCurrentGame");
	}

	private void NewGameUpdateTexts()
	{
		int num = 0;
		int num2 = 0;
		switch (newGamePreferences.difficulty)
		{
		case 0:
			difficultyText.text = "1: Easy Breezy";
			num = 1;
			break;
		case 1:
			difficultyText.text = "2: Medium Mayhem";
			num = 2;
			break;
		case 2:
			difficultyText.text = "3: Hard... Shmard?";
			num = 3;
			break;
		case 3:
			difficultyText.text = "4: Diabolical";
			num = 4;
			break;
		}
		if (!newGamePreferences.showErrors)
		{
			num2++;
		}
		if (!newGamePreferences.allowHints)
		{
			num2++;
		}
		if (!newGamePreferences.autoMark)
		{
			num2++;
		}
		switch (num)
		{
		case 1:
			if (num2 == 0)
			{
				challengeText.text = "Total Challenge: 1%";
			}
			if (num2 == 1)
			{
				challengeText.text = "Total Challenge: 5%";
			}
			if (num2 == 2)
			{
				challengeText.text = "Total Challenge: 10%";
			}
			if (num2 == 3)
			{
				challengeText.text = "Total Challenge: 15%";
			}
			break;
		case 2:
			if (num2 == 0)
			{
				challengeText.text = "Total Challenge: 35%";
			}
			if (num2 == 1)
			{
				challengeText.text = "Total Challenge: 40%";
			}
			if (num2 == 2)
			{
				challengeText.text = "Total Challenge: 45%";
			}
			if (num2 == 3)
			{
				challengeText.text = "Total Challenge: 50%";
			}
			break;
		case 3:
			if (num2 == 0)
			{
				challengeText.text = "Total Challenge: 65%";
			}
			if (num2 == 1)
			{
				challengeText.text = "Total Challenge: 70%";
			}
			if (num2 == 2)
			{
				challengeText.text = "Total Challenge: 75%";
			}
			if (num2 == 3)
			{
				challengeText.text = "Total Challenge: 80%";
			}
			break;
		case 4:
			if (num2 == 0)
			{
				challengeText.text = "Total Challenge: 90%";
			}
			if (num2 == 1)
			{
				challengeText.text = "Total Challenge: 95%";
			}
			if (num2 == 2)
			{
				challengeText.text = "Total Challenge: 100%";
			}
			if (num2 == 3)
			{
				challengeText.text = "Total Challenge: Big Bangus (125%)";
			}
			break;
		default:
			challengeText.text = "Total Challenge: Mega";
			break;
		}
		switch (num)
		{
		case 1:
			if (num2 == 0)
			{
				newGamePreferences.totalDifficulty = 1;
			}
			if (num2 == 1)
			{
				newGamePreferences.totalDifficulty = 5;
			}
			if (num2 == 2)
			{
				newGamePreferences.totalDifficulty = 10;
			}
			if (num2 == 3)
			{
				newGamePreferences.totalDifficulty = 15;
			}
			break;
		case 2:
			if (num2 == 0)
			{
				newGamePreferences.totalDifficulty = 35;
			}
			if (num2 == 1)
			{
				newGamePreferences.totalDifficulty = 40;
			}
			if (num2 == 2)
			{
				newGamePreferences.totalDifficulty = 45;
			}
			if (num2 == 3)
			{
				newGamePreferences.totalDifficulty = 50;
			}
			break;
		case 3:
			if (num2 == 0)
			{
				newGamePreferences.totalDifficulty = 65;
			}
			if (num2 == 1)
			{
				newGamePreferences.totalDifficulty = 70;
			}
			if (num2 == 2)
			{
				newGamePreferences.totalDifficulty = 75;
			}
			if (num2 == 3)
			{
				newGamePreferences.totalDifficulty = 80;
			}
			break;
		case 4:
			if (num2 == 0)
			{
				newGamePreferences.totalDifficulty = 90;
			}
			if (num2 == 1)
			{
				newGamePreferences.totalDifficulty = 95;
			}
			if (num2 == 2)
			{
				newGamePreferences.totalDifficulty = 100;
			}
			if (num2 == 3)
			{
				newGamePreferences.totalDifficulty = 125;
			}
			break;
		}
	}

	public void StartEndGameDialog()
	{
		endGameSavedStateBeforeDialog = StateManager.instance.State;
		StateManager.instance.State = States.EndGameDialog;
		endGameDialog.SetActive(isActive: true);
		if (Application.platform != RuntimePlatform.OSXEditor && Application.platform != RuntimePlatform.OSXPlayer)
		{
			endGameSendToAFriend.SetActiveRecursively(state: false);
		}
		stats.text = "Finish Time: " + SudokuBoardDisplay.FormatTime(PlayerPrefs.GetFloat("SudokuLastTime")) + "\nDifficulty: " + PlayerPrefs.GetInt("SudokuLastDifficulty") + "%";
		float num = PlayerPrefs.GetFloat("SudokuLastBrainUsage");
		brainUsage.text = "Brain Usage: " + ((!(num > 0f)) ? "-" : "+") + num.ToString("N1") + "%";
		finalScore.text = "Final Score: " + PlayerPrefs.GetInt("SudokuLastScore").ToString("N0");
		string text = ((PlayerPrefs.GetInt("SudokuWasBestScore", 0) != 1) ? ("Only " + (PlayerPrefs.GetInt("SudokuBestScore") - PlayerPrefs.GetInt("SudokuLastScore")).ToString("N0") + " points\nfrom personal best!") : "New Personal Best!");
		newPersonalBest.guiText.text = text;
		StartCoroutine("HighlightEndGameDialog");
	}

	private IEnumerator HighlightEndGameDialog()
	{
		return new <HighlightEndGameDialog>__103(this, initialized: false);
	}

	private IEnumerator EndDialogConfirm()
	{
		return new <EndDialogConfirm>__104(this, initialized: false);
	}

	private IEnumerator EndGameDialogScoresPressed()
	{
		return new <EndGameDialogScoresPressed>__105(this, initialized: false);
	}

	private IEnumerator ScoresButtonPressed()
	{
		return new <ScoresButtonPressed>__106(this, initialized: false);
	}

	private void ScoresDonePressed()
	{
		scoresDialog.SetActive(isActive: false);
		StateManager.instance.State = scoresSavedStateBeforeDialog;
	}

	private IEnumerator ScoresNewGamePressed()
	{
		return new <ScoresNewGamePressed>__107(this, initialized: false);
	}

	public void CloseDialogsForEndGame()
	{
		if (newGameDialog.Active)
		{
			NewGameCancelPressed();
		}
		if (optionsDialogBox.Active)
		{
			OptionsDialogCancel();
		}
		if (endGameDialog.Active)
		{
			EndDialogConfirm();
		}
		if (scoresDialog.Active)
		{
			ScoresDonePressed();
		}
	}
}
[RequireComponent(typeof(MeshFilter))]
[AddComponentMenu("Nature/Grass On Mesh Generator")]
public class GrassOnMeshGenerator : MonoBehaviour
{
	[Serializable]
	public class HeightMapGrassParam
	{
		public float width = 1.5f;

		public float height = 1.5f;

		public float heightRandom = 0.3f;

		public float heightRandomSpread = 0.3f;

		public float waveAmount = 1f;

		public float waveAmountRandom = 0.9f;
	}

	public class GrassPatchData
	{
		public int x;

		public int y;

		public MeshFilter patch;

		public bool used;

		public bool complete;

		public float priority = 0f;

		public int sortIndex;

		public int targetSortIndex;

		public bool NeedsUpdate()
		{
			if (used && !complete)
			{
				return true;
			}
			if (sortIndex != targetSortIndex && targetSortIndex != 4)
			{
				return true;
			}
			return false;
		}

		public bool AlwaysNeedsResort()
		{
			return complete && used && targetSortIndex == 4;
		}
	}

	public struct PrecomputedPatchData
	{
		public float totalArea;

		public float weightedArea;

		public ArrayList preprocessTriangles;

		public int[] triangles;

		public Bounds bounds;
	}

	public class Perlin
	{
		private static int[] p = new int[512]
		{
			151, 160, 137, 91, 90, 15, 131, 13, 201, 95,
			96, 53, 194, 233, 7, 225, 140, 36, 103, 30,
			69, 142, 8, 99, 37, 240, 21, 10, 23, 190,
			6, 148, 247, 120, 234, 75, 0, 26, 197, 62,
			94, 252, 219, 203, 117, 35, 11, 32, 57, 177,
			33, 88, 237, 149, 56, 87, 174, 20, 125, 136,
			171, 168, 68, 175, 74, 165, 71, 134, 139, 48,
			27, 166, 77, 146, 158, 231, 83, 111, 229, 122,
			60, 211, 133, 230, 220, 105, 92, 41, 55, 46,
			245, 40, 244, 102, 143, 54, 65, 25, 63, 161,
			1, 216, 80, 73, 209, 76, 132, 187, 208, 89,
			18, 169, 200, 196, 135, 130, 116, 188, 159, 86,
			164, 100, 109, 198, 173, 186, 3, 64, 52, 217,
			226, 250, 124, 123, 5, 202, 38, 147, 118, 126,
			255, 82, 85, 212, 207, 206, 59, 227, 47, 16,
			58, 17, 182, 189, 28, 42, 223, 183, 170, 213,
			119, 248, 152, 2, 44, 154, 163, 70, 221, 153,
			101, 155, 167, 43, 172, 9, 129, 22, 39, 253,
			19, 98, 108, 110, 79, 113, 224, 232, 178, 185,
			112, 104, 218, 246, 97, 228, 251, 34, 242, 193,
			238, 210, 144, 12, 191, 179, 162, 241, 81, 51,
			145, 235, 249, 14, 239, 107, 49, 192, 214, 31,
			181, 199, 106, 157, 184, 84, 204, 176, 115, 121,
			50, 45, 127, 4, 150, 254, 138, 236, 205, 93,
			222, 114, 67, 29, 24, 72, 243, 141, 128, 195,
			78, 66, 215, 61, 156, 180, 151, 160, 137, 91,
			90, 15, 131, 13, 201, 95, 96, 53, 194, 233,
			7, 225, 140, 36, 103, 30, 69, 142, 8, 99,
			37, 240, 21, 10, 23, 190, 6, 148, 247, 120,
			234, 75, 0, 26, 197, 62, 94, 252, 219, 203,
			117, 35, 11, 32, 57, 177, 33, 88, 237, 149,
			56, 87, 174, 20, 125, 136, 171, 168, 68, 175,
			74, 165, 71, 134, 139, 48, 27, 166, 77, 146,
			158, 231, 83, 111, 229, 122, 60, 211, 133, 230,
			220, 105, 92, 41, 55, 46, 245, 40, 244, 102,
			143, 54, 65, 25, 63, 161, 1, 216, 80, 73,
			209, 76, 132, 187, 208, 89, 18, 169, 200, 196,
			135, 130, 116, 188, 159, 86, 164, 100, 109, 198,
			173, 186, 3, 64, 52, 217, 226, 250, 124, 123,
			5, 202, 38, 147, 118, 126, 255, 82, 85, 212,
			207, 206, 59, 227, 47, 16, 58, 17, 182, 189,
			28, 42, 223, 183, 170, 213, 119, 248, 152, 2,
			44, 154, 163, 70, 221, 153, 101, 155, 167, 43,
			172, 9, 129, 22, 39, 253, 19, 98, 108, 110,
			79, 113, 224, 232, 178, 185, 112, 104, 218, 246,
			97, 228, 251, 34, 242, 193, 238, 210, 144, 12,
			191, 179, 162, 241, 81, 51, 145, 235, 249, 14,
			239, 107, 49, 192, 214, 31, 181, 199, 106, 157,
			184, 84, 204, 176, 115, 121, 50, 45, 127, 4,
			150, 254, 138, 236, 205, 93, 222, 114, 67, 29,
			24, 72, 243, 141, 128, 195, 78, 66, 215, 61,
			156, 180
		};

		public static float NoiseNormalized(float x, float y)
		{
			float num = Noise(x, y);
			return (num + 0.69f) / 1.483f;
		}

		public static float Noise(float x, float y)
		{
			int num = (int)Mathf.Floor(x) & 0xFF;
			int num2 = (int)Mathf.Floor(y) & 0xFF;
			x -= Mathf.Floor(x);
			y -= Mathf.Floor(y);
			float t = fade(x);
			float t2 = fade(y);
			int num3 = p[num] + num2;
			int num4 = p[num3];
			int num5 = p[num3 + 1];
			int num6 = p[num + 1] + num2;
			int num7 = p[num6];
			int num8 = p[num6 + 1];
			return lerp(t2, lerp(t, grad2(p[num4], x, y), grad2(p[num7], x - 1f, y)), lerp(t, grad2(p[num5], x, y - 1f), grad2(p[num8], x - 1f, y - 1f)));
		}

		private static float fade(float t)
		{
			return t * t * t * (t * (t * 6f - 15f) + 10f);
		}

		private static float lerp(float t, float a, float b)
		{
			return a + t * (b - a);
		}

		private static float grad(int hash, float x, float y, float z)
		{
			int num = hash & 0xF;
			float num2 = ((num >= 8) ? y : x);
			float num3;
			if (num < 4)
			{
				num3 = y;
			}
			else
			{
				num3 = ((num != 12 && num != 14) ? z : x);
			}
			return (((num & 1) != 0) ? (0f - num2) : num2) + (((num & 2) != 0) ? (0f - num3) : num3);
		}

		private static float grad2(int hash, float x, float y)
		{
			int num = hash & 0xF;
			float num2 = ((num >= 8) ? y : x);
			float num3;
			if (num < 4)
			{
				num3 = y;
			}
			else
			{
				num3 = ((num != 12 && num != 14) ? 0f : x);
			}
			return (((num & 1) != 0) ? (0f - num2) : num2) + (((num & 2) != 0) ? (0f - num3) : num3);
		}
	}

	public enum InfluenceType
	{
		PrimaryUV = 0,
		VertexColor = 2,
		SecondaryUV = 1
	}

	public enum RenderMode
	{
		DoublePassClose = 1,
		SortEverything = 3,
		DoublePassEverything = 2,
		AlphaCutoff = 0
	}

	private const bool kDistributeEvenly = true;

	private const float kBladesPerPatch = 400f;

	private const int kInsideBoundsDirection = 4;

	public float m_VisibleDistance = 30f;

	public float m_FadeLength = 4f;

	public float m_BladesPerMeter = 3f;

	public Texture2D m_GrassTexture;

	public Texture2D m_GrassControlMap;

	public Texture2D m_LightMap;

	public InfluenceType m_ControlUvSet = InfluenceType.SecondaryUV;

	public Color m_HealthyColor;

	public Color m_DryColor;

	public Color m_WavingTint;

	public RenderMode m_RenderMode;

	public float m_WindSpeed;

	public float m_GrassTypeCount;

	public HeightMapGrassParam m_Grass0;

	public HeightMapGrassParam m_Grass1;

	public HeightMapGrassParam m_Grass2;

	public HeightMapGrassParam m_Grass3;

	public bool m_PreloadSurroundingPatches;

	public Shader m_ShaderBlend;

	public Shader m_ShaderBlendLightmap;

	public Shader m_ShaderCutoff;

	public Shader m_ShaderCutoffLightmap;

	public Shader m_ShaderTwoPass;

	public Shader m_ShaderTwoPassLightmap;

	private Material m_FarAwayMaterial;

	private Material m_CloseMaterial;

	private ArrayList m_Patches;

	private PrecomputedPatchData[,] m_Precomputed;

	private int m_VisiblePatchCount;

	private float m_PatchSize;

	private Vector3[] m_Vertices;

	private Vector2[] m_LightmapUV;

	private Color[] m_ControlColor;

	private Vector3 m_BasePosition;

	private Vector3 m_WorldToPatch;

	private float m_InvMaxWaveAmount;

	private float m_InvMaxHeight;

	private float m_InvMaxWidth;

	private Transform m_GeneratedGrass;

	private float m_SqrCullDistance;

	private static Vector3[] kSortDirections;

	public GrassOnMeshGenerator()
	{
		ref Color healthyColor = ref m_HealthyColor;
		healthyColor = new Color(67f / 255f, 249f / 255f, 42f / 255f, 1f);
		ref Color dryColor = ref m_DryColor;
		dryColor = new Color(205f / 255f, 188f / 255f, 26f / 255f, 0f);
		ref Color wavingTint = ref m_WavingTint;
		wavingTint = new Color(200f / 255f, 200f / 255f, 200f / 255f, 0f);
		m_RenderMode = RenderMode.DoublePassClose;
		m_WindSpeed = 3f;
		m_GrassTypeCount = 1f;
		m_PreloadSurroundingPatches = true;
		m_Patches = new ArrayList();
		base..ctor();
	}

	static GrassOnMeshGenerator()
	{
		Vector3[] array = new Vector3[9];
		ref Vector3 reference = ref array[0];
		Vector3 vector = new Vector3(-1f, 0f, 1f);
		reference = vector;
		ref Vector3 reference2 = ref array[1];
		Vector3 vector2 = new Vector3(0f, 0f, 1f);
		reference2 = vector2;
		ref Vector3 reference3 = ref array[2];
		Vector3 vector3 = new Vector3(1f, 0f, 1f);
		reference3 = vector3;
		ref Vector3 reference4 = ref array[3];
		Vector3 vector4 = new Vector3(-1f, 0f, 0f);
		reference4 = vector4;
		ref Vector3 reference5 = ref array[4];
		Vector3 vector5 = new Vector3(0f, 0f, 0f);
		reference5 = vector5;
		ref Vector3 reference6 = ref array[5];
		Vector3 vector6 = new Vector3(1f, 0f, 0f);
		reference6 = vector6;
		ref Vector3 reference7 = ref array[6];
		Vector3 vector7 = new Vector3(-1f, 0f, -1f);
		reference7 = vector7;
		ref Vector3 reference8 = ref array[7];
		Vector3 vector8 = new Vector3(0f, 0f, -1f);
		reference8 = vector8;
		ref Vector3 reference9 = ref array[8];
		Vector3 vector9 = new Vector3(1f, 0f, -1f);
		reference9 = vector9;
		kSortDirections = array;
	}

	private void PreLoadSurroundingPatches()
	{
		Vector3 direction = Camera.main.transform.TransformDirection(Vector3.forward);
		Vector3 position = Camera.main.transform.position;
		int num = (m_VisiblePatchCount + 1) * (m_VisiblePatchCount + 1);
		for (int i = 0; i < num; i++)
		{
			GeneratePatchesAroundCamera(position, direction);
		}
	}

	private void OnDisable()
	{
		for (int i = 0; i < m_Patches.Count; i++)
		{
			GrassPatchData grassPatchData = (GrassPatchData)m_Patches[i];
			if ((bool)grassPatchData.patch)
			{
				UnityEngine.Object.DestroyImmediate(grassPatchData.patch.sharedMesh);
				UnityEngine.Object.DestroyImmediate(grassPatchData.patch.gameObject);
			}
		}
		m_Patches = null;
		if ((bool)m_GeneratedGrass)
		{
			UnityEngine.Object.Destroy(m_GeneratedGrass.gameObject);
		}
	}

	private void OnEnable()
	{
		m_Patches = new ArrayList();
		if (!m_ShaderTwoPass.isSupported || !m_ShaderTwoPassLightmap.isSupported)
		{
			if (Application.isEditor)
			{
				UnityEngine.Debug.Log("The grass rendering script requires a vertex shader capable graphics card. Radeon 8500 or Geforce 3 and up.");
			}
			enabled = false;
			return;
		}
		m_PatchSize = Mathf.Sqrt(400f / m_BladesPerMeter);
		m_VisiblePatchCount = (int)(m_VisibleDistance / m_PatchSize);
		if (m_VisiblePatchCount <= 1)
		{
			m_VisiblePatchCount = 1;
		}
		m_GeneratedGrass = new GameObject("Generated grass").transform;
		m_GrassTypeCount = Mathf.Clamp(m_GrassTypeCount, 1, 4);
		HeightMapGrassParam[] array = new HeightMapGrassParam[4] { m_Grass0, m_Grass1, m_Grass2, m_Grass3 };
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		for (int i = 0; !((float)i >= m_GrassTypeCount); i++)
		{
			num = Mathf.Max(num, array[i].waveAmount + array[i].waveAmountRandom);
			num2 = Mathf.Max(num, array[i].height + array[i].heightRandom);
			num3 = Mathf.Max(num, array[i].width);
		}
		m_InvMaxHeight = 1f / num2;
		m_InvMaxWidth = 1f / num3;
		m_InvMaxWaveAmount = 1f / num;
		Mesh sharedMesh = ((MeshFilter)GetComponent(typeof(MeshFilter))).sharedMesh;
		PreprocessPatches(sharedMesh, renderer.bounds, transform.localToWorldMatrix);
		float num4 = (float)m_VisiblePatchCount * m_PatchSize;
		m_SqrCullDistance = num4 * num4;
		m_CloseMaterial = InitializeMaterial(faraway: false, num4);
		m_FarAwayMaterial = InitializeMaterial(faraway: true, num4);
	}

	private Material InitializeMaterial(bool faraway, float fadeDistance)
	{
		Shader shader = null;
		if (m_RenderMode != RenderMode.AlphaCutoff)
		{
			if (m_RenderMode == RenderMode.SortEverything || (faraway && m_RenderMode == RenderMode.DoublePassClose))
			{
				shader = ((!(m_LightMap != null)) ? m_ShaderBlend : m_ShaderBlendLightmap);
			}
			else
			{
				shader = ((!(m_LightMap != null)) ? m_ShaderTwoPass : m_ShaderTwoPassLightmap);
			}
		}
		else
		{
			shader = ((!(m_LightMap != null)) ? m_ShaderCutoff : m_ShaderCutoffLightmap);
		}
		Material material = new Material(shader);
		if ((bool)m_LightMap)
		{
			material.SetTexture("_LightTex", m_LightMap);
		}
		material.SetFloat("_fadeDistance", fadeDistance);
		material.mainTexture = m_GrassTexture;
		material.SetFloat("_waveAmountScale", 1f / m_InvMaxWaveAmount);
		return material;
	}

	private void UpdateMaterial(Material grassMaterial)
	{
		Transform transform = Camera.main.transform;
		Vector3 vector = transform.TransformDirection(Vector3.right);
		vector.y = 0f;
		vector = vector.normalized;
		Vector3 vector2 = transform.TransformDirection(Vector3.up);
		Vector4 vector3 = new Vector4(vector.x, vector.y, vector.z, 0f);
		grassMaterial.SetVector("_CameraRight", vector3 / m_InvMaxWidth);
		Vector4 vector4 = new Vector4(vector2.x, vector2.y, vector2.z, 0f);
		grassMaterial.SetVector("_CameraUp", vector4 / m_InvMaxHeight);
		grassMaterial.SetVector("_CameraPos", transform.position);
		grassMaterial.SetColor("_HealthyColor", m_HealthyColor);
		grassMaterial.SetColor("_DryColor", m_DryColor);
		grassMaterial.SetColor("_WavingTint", m_WavingTint);
		grassMaterial.SetFloat("_waveSpeed", m_WindSpeed);
		grassMaterial.SetFloat("_fadeLength", m_FadeLength);
	}

	private void LateUpdate()
	{
		if (m_PreloadSurroundingPatches && Time.time == 0f)
		{
			PreLoadSurroundingPatches();
		}
		if (m_Precomputed == null)
		{
			Mesh sharedMesh = ((MeshFilter)GetComponent(typeof(MeshFilter))).sharedMesh;
			PreprocessPatches(sharedMesh, renderer.bounds, transform.localToWorldMatrix);
		}
		Vector3 direction = Camera.main.transform.TransformDirection(Vector3.forward);
		Vector3 position = Camera.main.transform.position;
		GeneratePatchesAroundCamera(position, direction);
		UpdateMaterial(m_FarAwayMaterial);
		UpdateMaterial(m_CloseMaterial);
	}

	private void GeneratePatchesAroundCamera(Vector3 position, Vector3 direction)
	{
		CalculatePatch(position, out var x, out var y);
		int num = m_VisiblePatchCount * 2 + 1;
		x -= m_VisiblePatchCount;
		y -= m_VisiblePatchCount;
		foreach (GrassPatchData patch in m_Patches)
		{
			patch.used = false;
		}
		int num2 = Math.Min(m_Precomputed.GetLength(0), x + num);
		int num3 = Math.Min(m_Precomputed.GetLength(1), y + num);
		for (int i = Math.Max(0, y); i < num3; i++)
		{
			for (int j = Math.Max(0, x); j < num2; j++)
			{
				RequestPatch(j, i, position, direction);
			}
		}
		GrassPatchData grassPatchData2 = null;
		float num4 = float.NegativeInfinity;
		for (int k = 0; k < m_Patches.Count; k++)
		{
			GrassPatchData grassPatchData3 = (GrassPatchData)m_Patches[k];
			if (grassPatchData3.NeedsUpdate() && grassPatchData3.priority > num4)
			{
				num4 = grassPatchData3.priority;
				grassPatchData2 = grassPatchData3;
			}
		}
		if (grassPatchData2 != null)
		{
			if (!grassPatchData2.complete)
			{
				CachePatch(grassPatchData2);
				CalculateTargetSortIndex(grassPatchData2, position, direction);
				if (grassPatchData2.targetSortIndex != 4)
				{
					SortFarAwayPatch(grassPatchData2);
				}
				else
				{
					SortNearPatch(grassPatchData2, position, direction);
				}
			}
			else
			{
				SortFarAwayPatch(grassPatchData2);
			}
		}
		for (int l = 0; l < m_Patches.Count; l++)
		{
			GrassPatchData grassPatchData4 = (GrassPatchData)m_Patches[l];
			if (!grassPatchData4.used)
			{
				if (grassPatchData4.complete)
				{
					UnityEngine.Object.DestroyImmediate(grassPatchData4.patch.sharedMesh);
					UnityEngine.Object.DestroyImmediate(grassPatchData4.patch.gameObject);
				}
				m_Patches.RemoveAt(l);
				l--;
			}
			else if (grassPatchData4.complete && grassPatchData4.AlwaysNeedsResort())
			{
				SortNearPatch(grassPatchData4, position, direction);
			}
		}
	}

	private void SortFarAwayPatch(GrassPatchData patch)
	{
		patch.patch.renderer.material = m_FarAwayMaterial;
		if (m_RenderMode == RenderMode.DoublePassClose || m_RenderMode == RenderMode.SortEverything)
		{
			Vector3 normalized = kSortDirections[patch.targetSortIndex].normalized;
			if (patch.sortIndex == patch.targetSortIndex || !patch.complete || patch.targetSortIndex == 4)
			{
				UnityEngine.Debug.Log("Internal inconsistency");
			}
			Mesh sharedMesh = patch.patch.sharedMesh;
			Vector3[] vertices = sharedMesh.vertices;
			int[] triangles = sharedMesh.triangles;
			if (SortFarAwayPatchInternal(vertices, triangles, normalized))
			{
				sharedMesh.triangles = triangles;
			}
		}
		patch.sortIndex = patch.targetSortIndex;
	}

	private bool SortFarAwayPatchInternal(Vector3[] vertices, int[] indices, Vector3 direction)
	{
		int num = vertices.Length / 4;
		int i = 0;
		int num2 = 0;
		for (; i < num - 1; i++)
		{
			float num3 = 0f - Vector3.Dot(direction, vertices[indices[(i + 0) * 6]]);
			float num4 = 0f - Vector3.Dot(direction, vertices[indices[(i + 1) * 6]]);
			if (num3 < num4)
			{
				num2++;
				SwapIndices(indices, i, i + 1);
				if (i > 0)
				{
					i -= 2;
				}
			}
		}
		return num2 != 0;
	}

	private void SortNearPatch(GrassPatchData patch, Vector3 cameraPos, Vector3 cameraForward)
	{
		patch.patch.renderer.material = m_CloseMaterial;
		patch.sortIndex = 4;
		if (patch.targetSortIndex != 4)
		{
			UnityEngine.Debug.Log("Internal inconsistency");
		}
		if (m_RenderMode == RenderMode.SortEverything)
		{
			Mesh sharedMesh = patch.patch.sharedMesh;
			Vector3[] vertices = sharedMesh.vertices;
			int[] triangles = sharedMesh.triangles;
			cameraForward.y = 0f;
			if (SortNearPatchInternal(vertices, triangles, cameraPos, cameraForward))
			{
				sharedMesh.triangles = triangles;
			}
		}
	}

	private bool SortNearPatchInternal(Vector3[] vertices, int[] indices, Vector3 cameraPos, Vector3 cameraForward)
	{
		cameraForward.y = 0f;
		int num = vertices.Length / 4;
		int i = 0;
		int num2 = 0;
		for (; i < num - 1; i++)
		{
			float num3 = Vector3.Dot(cameraForward, vertices[indices[(i + 0) * 6]]);
			float num4 = Vector3.Dot(cameraForward, vertices[indices[(i + 1) * 6]]);
			if (num3 < num4)
			{
				num2++;
				SwapIndices(indices, i, i + 1);
				if (i > 0)
				{
					i -= 2;
				}
			}
		}
		return num2 != 0;
	}

	private void CalculateTargetSortIndex(GrassPatchData patch, Vector3 cameraPos, Vector3 cameraDir)
	{
		Bounds bounds = m_Precomputed[patch.x, patch.y].bounds;
		int num = 0;
		if (cameraPos.x > bounds.max.x)
		{
			num += 2;
		}
		else if (cameraPos.x > bounds.min.x)
		{
			num++;
		}
		if (cameraPos.z > bounds.max.z)
		{
			num += 0;
		}
		else
		{
			num = ((!(cameraPos.z > bounds.min.z)) ? (num + 6) : (num + 3));
		}
		patch.targetSortIndex = num;
	}

	private void CalculatePriority(GrassPatchData patch, Vector3 cameraPos, Vector3 cameraForward, float sqrDistance)
	{
		Vector3 vector = PatchToCenterPosition(patch.x, patch.y);
		Vector3 vector2 = vector - cameraPos;
		cameraForward.y = 0f;
		cameraForward = cameraForward.normalized;
		vector2.y = 0f;
		vector2 = vector2.normalized;
		if (sqrDistance > m_PatchSize * m_PatchSize && Vector3.Dot(vector2, cameraForward) < 0f)
		{
			sqrDistance *= 1000f;
		}
		patch.priority = 0f - sqrDistance;
	}

	private void RequestPatch(int x, int y, Vector3 cameraPos, Vector3 cameraForward)
	{
		float num = CalculateSqrDistance(cameraPos, m_Precomputed[x, y].bounds);
		if (num > m_SqrCullDistance || m_Precomputed[x, y].triangles == null)
		{
			return;
		}
		foreach (GrassPatchData patch in m_Patches)
		{
			if (patch.x == x && patch.y == y)
			{
				patch.used = true;
				CalculateTargetSortIndex(patch, cameraPos, cameraForward);
				if (patch.NeedsUpdate())
				{
					CalculatePriority(patch, cameraPos, cameraForward, num);
				}
				return;
			}
		}
		foreach (GrassPatchData patch2 in m_Patches)
		{
			if (patch2.x == x && patch2.y == y)
			{
				patch2.used = true;
				if (!patch2.complete)
				{
					CalculatePriority(patch2, cameraPos, cameraForward, num);
				}
				return;
			}
		}
		GrassPatchData grassPatchData3 = new GrassPatchData();
		grassPatchData3.x = x;
		grassPatchData3.y = y;
		grassPatchData3.used = true;
		grassPatchData3.complete = false;
		CalculatePriority(grassPatchData3, cameraPos, cameraForward, num);
		m_Patches.Add(grassPatchData3);
	}

	private void CachePatch(GrassPatchData patch)
	{
		Mesh mesh = GeneratePatchMesh(ref m_Precomputed[patch.x, patch.y]);
		GameObject gameObject = new GameObject("Grass Patch " + patch.x + "," + patch.y);
		gameObject.transform.parent = m_GeneratedGrass;
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one;
		gameObject.AddComponent("MeshFilter");
		gameObject.AddComponent("MeshRenderer");
		MeshFilter meshFilter = gameObject.GetComponent(typeof(MeshFilter)) as MeshFilter;
		meshFilter.mesh = mesh;
		mesh.name = gameObject.name;
		patch.patch = meshFilter;
		patch.complete = true;
		patch.sortIndex = -1;
	}

	private Mesh GeneratePatchMesh(ref PrecomputedPatchData patchData)
	{
		int[] triangles = patchData.triangles;
		float totalArea = patchData.totalArea;
		float weightedArea = patchData.weightedArea;
		float num = 400f * totalArea / (m_PatchSize * m_PatchSize);
		int num2 = (int)(num * weightedArea / totalArea);
		Vector3[] array = new Vector3[num2 * 4];
		Vector2[] array2 = new Vector2[num2 * 4];
		Vector2[] array3 = null;
		if ((bool)m_LightMap)
		{
			array3 = new Vector2[num2 * 4];
		}
		Color[] array4 = new Color[num2 * 4];
		int[] array5 = new int[num2 * 6];
		for (int i = 0; i < num2; i++)
		{
			int num3 = i * 6;
			int num4 = i * 4;
			array5[num3 + 0] = num4 + 0;
			array5[num3 + 1] = num4 + 1;
			array5[num3 + 2] = num4 + 2;
			array5[num3 + 3] = num4 + 2;
			array5[num3 + 4] = num4 + 1;
			array5[num3 + 5] = num4 + 3;
		}
		HeightMapGrassParam[] array6 = new HeightMapGrassParam[4] { m_Grass0, m_Grass1, m_Grass2, m_Grass3 };
		int num5 = 0;
		for (int j = 0; j < triangles.Length; j += 3)
		{
			Vector3 vector = m_Vertices[triangles[j + 0]];
			Vector3 vector2 = m_Vertices[triangles[j + 1]];
			Vector3 vector3 = m_Vertices[triangles[j + 2]];
			Vector4 vector4 = m_ControlColor[triangles[j + 0]];
			Vector4 vector5 = m_ControlColor[triangles[j + 1]];
			Vector4 vector6 = m_ControlColor[triangles[j + 2]];
			Vector4 vector7 = (vector4 + vector5 + vector6) * 0.33333f;
			Vector2 vector8 = new Vector2(0f, 0f);
			Vector2 vector9 = new Vector2(0f, 0f);
			Vector2 vector10 = new Vector2(0f, 0f);
			if (array3 != null)
			{
				vector8 = m_LightmapUV[triangles[j + 0]];
				vector9 = m_LightmapUV[triangles[j + 1]];
				vector10 = m_LightmapUV[triangles[j + 2]];
			}
			float num6 = CalculateArea(vector, vector2, vector3);
			float num7 = num * num6 / totalArea;
			for (int k = 0; !((float)k >= m_GrassTypeCount); k++)
			{
				int num8 = (int)(vector7[k] * num7 / m_GrassTypeCount);
				float num9 = (float)k / m_GrassTypeCount;
				float x = 1f / m_GrassTypeCount + num9;
				float num10 = array6[k].width * m_InvMaxWidth;
				float num11 = array6[k].height * m_InvMaxHeight;
				float num12 = array6[k].heightRandom * m_InvMaxHeight;
				float heightRandomSpread = array6[k].heightRandomSpread;
				for (int l = 0; l < num8; l++)
				{
					float num13 = array6[k].waveAmount + UnityEngine.Random.value * array6[k].waveAmountRandom;
					num13 *= m_InvMaxWaveAmount;
					Vector3 vector11 = RandomBarycenter();
					Vector3 vector12 = vector * vector11.x + vector2 * vector11.y + vector3 * vector11.z;
					float num14 = Perlin.NoiseNormalized(vector12.x * heightRandomSpread, vector12.z * heightRandomSpread);
					float g = num11 + num12 * num14;
					array[num5 * 4 + 0] = vector12;
					array[num5 * 4 + 1] = vector12;
					array[num5 * 4 + 2] = vector12;
					array[num5 * 4 + 3] = vector12;
					if ((num5 & 1) == 0)
					{
						ref Vector2 reference = ref array2[num5 * 4 + 0];
						reference = new Vector2(num9, 0f);
						ref Vector2 reference2 = ref array2[num5 * 4 + 1];
						reference2 = new Vector2(x, 0f);
						ref Vector2 reference3 = ref array2[num5 * 4 + 2];
						reference3 = new Vector2(num9, 1f);
						ref Vector2 reference4 = ref array2[num5 * 4 + 3];
						reference4 = new Vector2(x, 1f);
					}
					else
					{
						ref Vector2 reference5 = ref array2[num5 * 4 + 0];
						reference5 = new Vector2(x, 0f);
						ref Vector2 reference6 = ref array2[num5 * 4 + 1];
						reference6 = new Vector2(num9, 0f);
						ref Vector2 reference7 = ref array2[num5 * 4 + 2];
						reference7 = new Vector2(x, 1f);
						ref Vector2 reference8 = ref array2[num5 * 4 + 3];
						reference8 = new Vector2(num9, 1f);
					}
					if (array3 != null)
					{
						Vector2 vector13 = vector8 * vector11.x + vector9 * vector11.y + vector10 * vector11.z;
						array3[num5 * 4 + 0] = vector13;
						array3[num5 * 4 + 1] = vector13;
						array3[num5 * 4 + 2] = vector13;
						array3[num5 * 4 + 3] = vector13;
					}
					ref Color reference9 = ref array4[num5 * 4 + 0];
					reference9 = new Color(0f * num10, 0f, 0f, num14);
					ref Color reference10 = ref array4[num5 * 4 + 1];
					reference10 = new Color(1f * num10, 0f, 0f, num14);
					ref Color reference11 = ref array4[num5 * 4 + 2];
					reference11 = new Color(0f * num10, g, num13, num14);
					ref Color reference12 = ref array4[num5 * 4 + 3];
					reference12 = new Color(1f * num10, g, num13, num14);
					num5++;
				}
			}
		}
		if (num2 != num5)
		{
			for (int m = num5 * 4; m < num2 * 4; m++)
			{
				ref Vector3 reference13 = ref array[m];
				reference13 = array[0];
			}
		}
		Mesh mesh = new Mesh();
		mesh.vertices = array;
		mesh.uv = array2;
		mesh.uv1 = array3;
		mesh.colors = array4;
		mesh.triangles = array5;
		Bounds bounds = mesh.bounds;
		Vector3 max = bounds.max;
		Vector3 vector14 = new Vector3(0f, 1f / m_InvMaxHeight, 0f);
		bounds.max = max + vector14;
		Vector3 size = bounds.size;
		Vector3 vector15 = new Vector3(1f / m_InvMaxWidth, 0f, 1f / m_InvMaxWidth);
		bounds.size = size + vector15;
		mesh.bounds = bounds;
		return mesh;
	}

	private void PreprocessPatches(Mesh srcMesh, Bounds srcBounds, Matrix4x4 srcMeshToWorld)
	{
		if (m_GrassControlMap == null)
		{
			m_GrassControlMap = new Texture2D(1, 1);
			m_GrassControlMap.name = "white";
			m_GrassControlMap.SetPixel(0, 0, Color.white);
		}
		m_Vertices = srcMesh.vertices;
		for (int i = 0; i < m_Vertices.Length; i++)
		{
			ref Vector3 reference = ref m_Vertices[i];
			reference = srcMeshToWorld.MultiplyPoint(m_Vertices[i]);
		}
		Vector2[] array = null;
		if (m_ControlUvSet == InfluenceType.PrimaryUV)
		{
			array = srcMesh.uv;
			m_ControlColor = new Color[m_Vertices.Length];
			if ((bool)m_LightMap)
			{
				m_LightmapUV = srcMesh.uv1;
				if (m_LightmapUV.Length == 0)
				{
					m_LightmapUV = array;
				}
			}
		}
		else if (m_ControlUvSet == InfluenceType.SecondaryUV)
		{
			array = srcMesh.uv1;
			if (array.Length == 0)
			{
				array = srcMesh.uv;
			}
			m_ControlColor = new Color[m_Vertices.Length];
			if ((bool)m_LightMap)
			{
				m_LightmapUV = array;
			}
		}
		else
		{
			m_ControlColor = srcMesh.colors;
			if (m_ControlColor.Length == 0)
			{
				m_ControlColor = new Color[m_Vertices.Length];
				for (int j = 0; j < m_Vertices.Length; j++)
				{
					ref Color reference2 = ref m_ControlColor[j];
					reference2 = Color.white;
				}
			}
			if ((bool)m_LightMap)
			{
				m_LightmapUV = srcMesh.uv1;
				if (m_LightmapUV.Length == 0)
				{
					m_LightmapUV = srcMesh.uv;
				}
			}
		}
		if (array != null)
		{
			m_ControlColor = new Color[m_Vertices.Length];
			float num = m_GrassControlMap.width;
			float num2 = m_GrassControlMap.height;
			for (int k = 0; k < m_Vertices.Length; k++)
			{
				Vector2 vector = array[k];
				vector.x *= num;
				vector.y *= num2;
				Color pixel = m_GrassControlMap.GetPixel((int)vector.x, (int)vector.y);
				m_ControlColor[k] = pixel;
			}
		}
		int[] triangles = srcMesh.triangles;
		int num3 = (int)Mathf.Ceil(srcBounds.size.x / m_PatchSize);
		int num4 = (int)Mathf.Ceil(srcBounds.size.z / m_PatchSize);
		ref Vector3 worldToPatch = ref m_WorldToPatch;
		worldToPatch = new Vector3((float)num3 / srcBounds.size.x, 0f, (float)num4 / srcBounds.size.z);
		m_BasePosition = srcBounds.min;
		m_Precomputed = new PrecomputedPatchData[num3, num4];
		for (int l = 0; l < num4; l++)
		{
			for (int m = 0; m < num3; m++)
			{
				m_Precomputed[m, l].preprocessTriangles = new ArrayList();
				ref Bounds bounds = ref m_Precomputed[m, l].bounds;
				Vector3 min = new Vector3(100000f, 100000f, 100000f);
				Vector3 max = new Vector3(-100000f, -100000f, -100000f);
				bounds.SetMinMax(min, max);
			}
		}
		int num5 = triangles.Length;
		for (int n = 0; n < num5; n += 3)
		{
			Vector3 vector2 = m_Vertices[triangles[n + 0]];
			Vector3 vector3 = m_Vertices[triangles[n + 1]];
			Vector3 vector4 = m_Vertices[triangles[n + 2]];
			Vector3 position = (vector2 + vector3 + vector4) * 0.33333f;
			Vector4 vector5 = m_ControlColor[triangles[n + 0]];
			Vector4 vector6 = m_ControlColor[triangles[n + 1]];
			Vector4 vector7 = m_ControlColor[triangles[n + 2]];
			Vector4 vector8 = (vector5 + vector6 + vector7) * 0.33333f;
			CalculatePatch(position, out var x, out var y);
			float num6 = CalculateArea(vector2, vector3, vector4);
			m_Precomputed[x, y].totalArea += num6;
			float num7 = num6 / m_GrassTypeCount;
			for (int num8 = 0; !((float)num8 >= m_GrassTypeCount); num8++)
			{
				m_Precomputed[x, y].weightedArea += num7 * vector8[num8];
			}
			ArrayList preprocessTriangles = m_Precomputed[x, y].preprocessTriangles;
			preprocessTriangles.Add(triangles[n + 0]);
			preprocessTriangles.Add(triangles[n + 1]);
			preprocessTriangles.Add(triangles[n + 2]);
			Bounds bounds2 = m_Precomputed[x, y].bounds;
			bounds2.Encapsulate(vector2);
			bounds2.Encapsulate(vector3);
			bounds2.Encapsulate(vector4);
			m_Precomputed[x, y].bounds = bounds2;
		}
		for (int num9 = 0; num9 < num4; num9++)
		{
			for (int num10 = 0; num10 < num3; num10++)
			{
				if ((int)(400f * m_Precomputed[num10, num9].weightedArea / m_Precomputed[num10, num9].totalArea) != 0)
				{
					m_Precomputed[num10, num9].triangles = m_Precomputed[num10, num9].preprocessTriangles.ToArray(typeof(int)) as int[];
				}
				else
				{
					m_Precomputed[num10, num9].triangles = null;
				}
				m_Precomputed[num10, num9].preprocessTriangles = null;
			}
		}
	}

	private void CalculatePatch(Vector3 position, out int x, out int y)
	{
		position -= m_BasePosition;
		x = (int)(position.x * m_WorldToPatch.x);
		y = (int)(position.z * m_WorldToPatch.z);
	}

	private Vector3 PatchToCenterPosition(int x, int y)
	{
		Vector3 vector = new Vector3((float)x / m_WorldToPatch.x, 0f, (float)y / m_WorldToPatch.z);
		return vector + m_BasePosition;
	}

	private static Vector3 RandomBarycenter()
	{
		float num = UnityEngine.Random.value;
		float num2 = UnityEngine.Random.value;
		if (num + num2 > 1f)
		{
			num = 1f - num;
			num2 = 1f - num2;
		}
		float z = 1f - num - num2;
		return new Vector3(num, num2, z);
	}

	private static Vector3 RandomOnTriangle(Vector3 a, Vector3 b, Vector3 c)
	{
		Vector3 vector = RandomBarycenter();
		return a * vector.x + b * vector.y + c * vector.z;
	}

	private static float CalculateArea(Vector3 a, Vector3 b, Vector3 c)
	{
		return Vector3.Cross(a - c, b - c).magnitude * 0.5f;
	}

	private static float CalculateSqrDistance(Vector3 rkPoint, Bounds rkBox)
	{
		Vector3 vector = rkPoint - rkBox.center;
		float num = 0f;
		Vector3 extents = rkBox.extents;
		for (int i = 0; i < 3; i++)
		{
			if (vector[i] < 0f - extents[i])
			{
				float num2 = vector[i] + extents[i];
				num += num2 * num2;
				vector[i] = 0f - extents[i];
			}
			else if (vector[i] > extents[i])
			{
				float num2 = vector[i] - extents[i];
				num += num2 * num2;
				vector[i] = extents[i];
			}
		}
		return num;
	}

	private static void SwapIndices(int[] indices, int a, int b)
	{
		for (int i = 0; i < 6; i++)
		{
			int num = indices[a * 6 + i];
			indices[a * 6 + i] = indices[b * 6 + i];
			indices[b * 6 + i] = num;
		}
	}
}
public class PlayCharacterAnimationAtStart : MonoBehaviour
{
	private class <Start>__108 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal PlayCharacterAnimationAtStart <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__108(PlayCharacterAnimationAtStart @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(0.3f);
					$PC = 1;
					return true;
				case 1:
					CharacterManager.instance.PlayNamedAnimationOfNamedType(<>THIS.containerName, <>THIS.animationName);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public string containerName = "Silly";

	public string animationName = "0";

	private IEnumerator Start()
	{
		return new <Start>__108(this, initialized: false);
	}
}
public class ProdHandler : MonoBehaviour
{
	private int prods;

	private float timer;

	private void Update()
	{
		timer += Time.deltaTime;
		if (timer > 3f)
		{
			timer = 0f;
			prods--;
			if (prods < 0)
			{
				prods = 0;
			}
		}
		if (prods > 2)
		{
			prods = 0;
			CharacterManager.instance.PlayRandomProd();
		}
	}

	private void OnMouseDown()
	{
		if (StateManager.instance.State != States.DialogBox && StateManager.instance.State != States.Paused)
		{
			prods++;
			audio.Play();
		}
	}
}
public class AlterColorWhenGlowOn : MonoBehaviour
{
	public enum ColorType
	{
		Emission = 1,
		Diffuse = 0
	}

	public Color newColor;

	public ColorType type;

	private void Start()
	{
		if (QualityManager.instance.IsGlowEffectOn)
		{
			switch (type)
			{
			case ColorType.Diffuse:
				renderer.material.color = newColor;
				break;
			case ColorType.Emission:
				renderer.material.SetColor("_Emission", newColor);
				break;
			}
		}
		UnityEngine.Object.Destroy(this);
	}

	private void Reset()
	{
		newColor = renderer.material.color;
	}
}
[AddComponentMenu("Image Effects/Bloom")]
public class BloomEffect : MonoBehaviour
{
	public float bloomAmount = 1f;

	public int blurLevels = 2;

	private static Material m_BloomMaterial;

	private static Material m_BlurMaterial;

	protected static Material bloomMaterial
	{
		get
		{
			if (m_BloomMaterial == null)
			{
				m_BloomMaterial = new Material("Shader \"Bloom Combine Shader\" {   Properties { _Color (\"Bloom Amount\", Color) = (1,1,1,1) }   SubShader { Pass {       ZTest Always Cull Off ZWrite Off       Blend SrcAlpha One       SetTexture [__RenderTex] {           constantColor [_Color]           combine constant * texture QUAD}}}}");
			}
			return m_BloomMaterial;
		}
	}

	protected static Material blurMaterial
	{
		get
		{
			if (m_BlurMaterial == null)
			{
				m_BlurMaterial = new Material("Shader \"ConeTab\" {\n   SubShader { Pass {\n       ZTest Always Cull Off ZWrite Off\n       SetTexture [__RenderTex] { combine texture * constant alpha            constantColor (0,0,0,0.25) } \n       SetTexture [__RenderTex] { combine texture * constant + previous            constantColor (0,0,0,0.25) }\n       SetTexture [__RenderTex] { combine texture * constant + previous            constantColor (0,0,0,0.25) }\n       SetTexture [__RenderTex] { combine texture * constant + previous            constantColor (0,0,0,0.25) }\n   }}\n}");
			}
			return m_BlurMaterial;
		}
	}

	protected void Start()
	{
		if (!blurMaterial.shader.isSupported)
		{
			enabled = false;
		}
	}

	public static void FourTapCone(RenderTexture source, Rect sourceRect, RenderTexture dest, Rect destRect, int iteration)
	{
		RenderTexture.active = dest;
		source.SetGlobalShaderProperty("__RenderTex");
		float num = (0.5f + (float)iteration) / (float)source.width;
		float num2 = (0.5f + (float)iteration) / (float)source.height;
		GL.PushMatrix();
		GL.LoadOrtho();
		for (int i = 0; i < blurMaterial.passCount; i++)
		{
			blurMaterial.SetPass(i);
			GL.Begin(7);
			GL.MultiTexCoord2(0, sourceRect.xMin - num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(1, sourceRect.xMin + num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(2, sourceRect.xMin + num, sourceRect.yMin + num2);
			GL.MultiTexCoord2(3, sourceRect.xMin - num, sourceRect.yMin + num2);
			GL.Vertex3(destRect.xMin, destRect.yMin, 0.1f);
			GL.MultiTexCoord2(0, sourceRect.xMax - num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(1, sourceRect.xMax + num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(2, sourceRect.xMax + num, sourceRect.yMin + num2);
			GL.MultiTexCoord2(3, sourceRect.xMax - num, sourceRect.yMin + num2);
			GL.Vertex3(destRect.xMax, destRect.yMin, 0.1f);
			GL.MultiTexCoord2(0, sourceRect.xMax - num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(1, sourceRect.xMax + num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(2, sourceRect.xMax + num, sourceRect.yMax + num2);
			GL.MultiTexCoord2(3, sourceRect.xMax - num, sourceRect.yMax + num2);
			GL.Vertex3(destRect.xMax, destRect.yMax, 0.1f);
			GL.MultiTexCoord2(0, sourceRect.xMin - num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(1, sourceRect.xMin + num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(2, sourceRect.xMin + num, sourceRect.yMax + num2);
			GL.MultiTexCoord2(3, sourceRect.xMin - num, sourceRect.yMax + num2);
			GL.Vertex3(destRect.xMin, destRect.yMax, 0.1f);
			GL.End();
		}
		GL.PopMatrix();
	}

	private static void DownSample4x(RenderTexture source, Rect sourceRect, RenderTexture dest, Rect destRect)
	{
		RenderTexture.active = dest;
		source.SetGlobalShaderProperty("__RenderTex");
		float num = 1f / (float)source.width;
		float num2 = 1f / (float)source.height;
		GL.PushMatrix();
		GL.LoadOrtho();
		for (int i = 0; i < blurMaterial.passCount; i++)
		{
			blurMaterial.SetPass(i);
			GL.Begin(7);
			GL.MultiTexCoord2(0, sourceRect.xMin - num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(1, sourceRect.xMin + num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(2, sourceRect.xMin + num, sourceRect.yMin + num2);
			GL.MultiTexCoord2(3, sourceRect.xMin - num, sourceRect.yMin + num2);
			GL.Vertex3(destRect.xMin, destRect.yMin, 0.1f);
			GL.MultiTexCoord2(0, sourceRect.xMax - num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(1, sourceRect.xMax + num, sourceRect.yMin - num2);
			GL.MultiTexCoord2(2, sourceRect.xMax + num, sourceRect.yMin + num2);
			GL.MultiTexCoord2(3, sourceRect.xMax - num, sourceRect.yMin + num2);
			GL.Vertex3(destRect.xMax, destRect.yMin, 0.1f);
			GL.MultiTexCoord2(0, sourceRect.xMax - num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(1, sourceRect.xMax + num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(2, sourceRect.xMax + num, sourceRect.yMax + num2);
			GL.MultiTexCoord2(3, sourceRect.xMax - num, sourceRect.yMax + num2);
			GL.Vertex3(destRect.xMax, destRect.yMax, 0.1f);
			GL.MultiTexCoord2(0, sourceRect.xMin - num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(1, sourceRect.xMin + num, sourceRect.yMax - num2);
			GL.MultiTexCoord2(2, sourceRect.xMin + num, sourceRect.yMax + num2);
			GL.MultiTexCoord2(3, sourceRect.xMin - num, sourceRect.yMax + num2);
			GL.Vertex3(destRect.xMin, destRect.yMax, 0.1f);
			GL.End();
		}
		GL.PopMatrix();
	}

	private void OnRenderImage(RenderTexture source, RenderTexture destination)
	{
		RenderTexture temporary = RenderTexture.GetTemporary(source.width / 4, source.height / 4, 0);
		RenderTexture temporary2 = RenderTexture.GetTemporary(source.width / 4, source.height / 4, 0);
		Rect sourceRect = new Rect(0f, 0f, 1f, 1f);
		Rect destRect = new Rect(0f, 0f, 1f, 1f);
		DownSample4x(source, sourceRect, temporary, destRect);
		bool flag = true;
		for (int i = 0; i < blurLevels; i++)
		{
			if (flag)
			{
				Rect sourceRect2 = new Rect(0f, 0f, 1f, 1f);
				Rect destRect2 = new Rect(0f, 0f, 1f, 1f);
				FourTapCone(temporary, sourceRect2, temporary2, destRect2, i);
				flag = false;
			}
			else
			{
				Rect sourceRect3 = new Rect(0f, 0f, 1f, 1f);
				Rect destRect3 = new Rect(0f, 0f, 1f, 1f);
				FourTapCone(temporary2, sourceRect3, temporary, destRect3, i);
				flag = true;
			}
		}
		ImageEffects.Blit(source, destination);
		Material material = bloomMaterial;
		Color color = new Color(1f, 1f, 1f, bloomAmount);
		material.color = color;
		if (flag)
		{
			BlitBloom(temporary, destination);
		}
		else
		{
			BlitBloom(temporary2, destination);
		}
		RenderTexture.ReleaseTemporary(temporary);
		RenderTexture.ReleaseTemporary(temporary2);
	}

	public void BlitBloom(RenderTexture source, RenderTexture dest)
	{
		RenderTexture.active = dest;
		source.SetGlobalShaderProperty("__RenderTex");
		GL.PushMatrix();
		GL.LoadOrtho();
		bloomMaterial.SetPass(0);
		ImageEffects.DrawGrid(1, 1);
		GL.PopMatrix();
	}
}
[AddComponentMenu("Image Effects/Boost Colors")]
public class BoostColors : MonoBehaviour
{
	private static Material s_BoostMaterial;

	public float blackLevel = 0.15f;

	private void OnRenderImage(RenderTexture source, RenderTexture dest)
	{
		if (!s_BoostMaterial)
		{
			s_BoostMaterial = new Material("Shader \"\" {\tProperties {\t\t_Color (\"Color\", Color) = (.3,.3,.3,.3)\t\t_RTex (\"RenderTex\", RECT) = \"\" {}\t}\tSubShader {\t\tCull Off ZWrite Off ZTest Always\t\tPass {\t\t\tSetTexture [_RTex] { constantColor [_Color] combine texture - constant DOUBLE }\t\t}\t}}");
		}
		RenderTexture.active = dest;
		s_BoostMaterial.SetTexture("_RTex", source);
		Material material = s_BoostMaterial;
		Color color = new Color(blackLevel, blackLevel, blackLevel, blackLevel);
		material.SetColor("_Color", color);
		s_BoostMaterial.SetPass(0);
		GL.PushMatrix();
		GL.LoadOrtho();
		GL.Begin(7);
		GL.TexCoord2(0f, 0f);
		GL.Vertex3(0f, 0f, 1f);
		GL.TexCoord2(1f, 0f);
		GL.Vertex3(1f, 0f, 1f);
		GL.TexCoord2(1f, 1f);
		GL.Vertex3(1f, 1f, 1f);
		GL.TexCoord2(0f, 1f);
		GL.Vertex3(0f, 1f, 1f);
		GL.End();
		GL.PopMatrix();
	}
}
public class EffectToggleActiveAudioReceiver : MonoBehaviour
{
	public bool turnOffOnAudioDeactivate;

	private void Toggle(bool active)
	{
		if (active)
		{
			audio.Play();
		}
		else if (turnOffOnAudioDeactivate)
		{
			audio.Stop();
		}
	}
}
public class EffectToggleActiveParticleReceiver : MonoBehaviour
{
	private void Toggle(bool active)
	{
		particleEmitter.emit = active;
	}
}
[RequireComponent(typeof(Renderer))]
public class FadeAlphaAfterDelay : MonoBehaviour
{
	private class <Start>__109 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FadeAlphaAfterDelay <>THIS;

		internal float <309:length>;

		internal float <310:timer>;

		internal Color <311:startColor>;

		internal Color <312:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__109(FadeAlphaAfterDelay @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.initialDelay.random);
					$PC = 1;
					break;
				case 1:
				{
					<309:length> = <>THIS.fadeLength.random;
					<310:timer> = 0f;
					<311:startColor> = <>THIS.renderer.material.GetColor(<>THIS.colorName);
					ref Color reference = ref <312:goalColor>;
					reference = new Color(<311:startColor>.r, <311:startColor>.g, <311:startColor>.b, <>THIS.alphaToFadeTo);
					goto case 2;
				}
				case 2:
					if (!(<310:timer> >= <309:length>))
					{
						<>THIS.renderer.material.SetColor(<>THIS.colorName, Color.Lerp(<311:startColor>, <312:goalColor>, <310:timer> / <309:length>));
						<310:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.renderer.material.SetColor(<>THIS.colorName, <312:goalColor>);
					if (<>THIS.destroyGameObjectAfterDone)
					{
						UnityEngine.Object.Destroy(<>THIS.gameObject);
					}
					else
					{
						UnityEngine.Object.Destroy(<>THIS);
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public Range initialDelay = new Range(1f, 1f);

	public Range fadeLength = new Range(0.5f, 0.5f);

	public string colorName = "_Color";

	public float alphaToFadeTo;

	public bool destroyGameObjectAfterDone;

	private IEnumerator Start()
	{
		return new <Start>__109(this, initialized: false);
	}
}
[RequireComponent(typeof(Camera))]
[AddComponentMenu("Image Effects/Glow")]
public class GlowEffect : MonoBehaviour
{
	public float glowIntensity = 1.5f;

	public int blurIterations = 3;

	public float blurSpread = 0.7f;

	public Color glowTint;

	public int qualityToEnableAt;

	private static string compositeMatString = "Shader \"GlowCompose\" {\n\tProperties { _Color (\"Glow Amount\", Color) = (1,1,1,1) }\n\tSubShader {\n\t\tPass {\n\t\t\tZTest Always Cull Off ZWrite Off\n\t\t\tBlend One One\n\t\t\tSetTexture [__RenderTex] {constantColor [_Color] combine constant * texture DOUBLE}\n\t\t}\n\t}\n\tFallback off\n}";

	private static Material m_CompositeMaterial;

	private static string blurMatString = "Shader \"GlowConeTap\" {\n\tProperties { _Color (\"Blur Boost\", Color) = (0,0,0,0.25) }\n\tSubShader {\n\t\tPass {\n\t\t\tZTest Always Cull Off ZWrite Off\n\t\t\tSetTexture [__RenderTex] {constantColor [_Color] combine texture * constant alpha}\n\t\t\tSetTexture [__RenderTex] {constantColor [_Color] combine texture * constant + previous}\n\t\t\tSetTexture [__RenderTex] {constantColor [_Color] combine texture * constant + previous}\n\t\t\tSetTexture [__RenderTex] {constantColor [_Color] combine texture * constant + previous}\n\t\t}\n\t}\n\tFallback off\n}";

	private static Material m_BlurMaterial;

	public Shader downsampleShader;

	private Material m_DownsampleMaterial;

	protected static Material compositeMaterial
	{
		get
		{
			if (m_CompositeMaterial == null)
			{
				m_CompositeMaterial = new Material(compositeMatString);
			}
			return m_CompositeMaterial;
		}
	}

	protected static Material blurMaterial
	{
		get
		{
			if (m_BlurMaterial == null)
			{
				m_BlurMaterial = new Material(blurMatString);
			}
			return m_BlurMaterial;
		}
	}

	protected Material downsampleMaterial
	{
		get
		{
			if (m_DownsampleMaterial == null)
			{
				m_DownsampleMaterial = new Material(downsampleShader);
			}
			return m_DownsampleMaterial;
		}
	}

	public GlowEffect()
	{
		ref Color reference = ref glowTint;
		reference = new Color(1f, 1f, 1f, 0f);
		qualityToEnableAt = 2;
		base..ctor();
	}

	protected void Awake()
	{
		if (downsampleShader == null)
		{
			UnityEngine.Debug.Log("No downsample shader assigned! Disabling glow.");
			enabled = false;
			return;
		}
		if (!blurMaterial.shader.isSupported)
		{
			enabled = false;
		}
		if (!compositeMaterial.shader.isSupported)
		{
			enabled = false;
		}
		if (!downsampleMaterial.shader.isSupported)
		{
			enabled = false;
		}
		int num = PlayerPrefs.GetInt("UnityGraphicsQuality", 3);
		if (num < qualityToEnableAt)
		{
			enabled = false;
		}
		QualityManager.instance.IsGlowEffectOn = enabled;
	}

	public void FourTapCone(RenderTexture source, RenderTexture dest, int iteration)
	{
		RenderTexture.active = dest;
		source.SetGlobalShaderProperty("__RenderTex");
		float offsetX = (0.5f + (float)iteration * blurSpread) / (float)source.width;
		float offsetY = (0.5f + (float)iteration * blurSpread) / (float)source.height;
		GL.PushMatrix();
		GL.LoadOrtho();
		for (int i = 0; i < blurMaterial.passCount; i++)
		{
			blurMaterial.SetPass(i);
			Render4TapQuad(offsetX, offsetY);
		}
		GL.PopMatrix();
	}

	private void DownSample4x(RenderTexture source, RenderTexture dest)
	{
		RenderTexture.active = dest;
		source.SetGlobalShaderProperty("__RenderTex");
		Material material = downsampleMaterial;
		Color color = new Color(glowTint.r, glowTint.g, glowTint.b, glowTint.a / 4f);
		material.color = color;
		GL.PushMatrix();
		GL.LoadOrtho();
		for (int i = 0; i < downsampleMaterial.passCount; i++)
		{
			downsampleMaterial.SetPass(i);
			ImageEffects.DrawGrid(1, 1);
		}
		GL.PopMatrix();
	}

	private void OnRenderImage(RenderTexture source, RenderTexture destination)
	{
		glowIntensity = Mathf.Clamp(glowIntensity, 0f, 10f);
		blurIterations = Mathf.Clamp(blurIterations, 0, 30);
		blurSpread = Mathf.Clamp(blurSpread, 0.5f, 1f);
		int width = 120 * Screen.width / Screen.height;
		RenderTexture temporary = RenderTexture.GetTemporary(width, 120, 0);
		RenderTexture temporary2 = RenderTexture.GetTemporary(width, 120, 0);
		DownSample4x(source, temporary);
		float num = Mathf.Clamp01((glowIntensity - 1f) / 4f);
		Material material = blurMaterial;
		Color color = new Color(1f, 1f, 1f, 0.25f + num);
		material.color = color;
		bool flag = true;
		for (int i = 0; i < blurIterations; i++)
		{
			if (flag)
			{
				FourTapCone(temporary, temporary2, i);
			}
			else
			{
				FourTapCone(temporary2, temporary, i);
			}
			flag = !flag;
		}
		ImageEffects.Blit(source, destination);
		if (flag)
		{
			BlitGlow(temporary, destination);
		}
		else
		{
			BlitGlow(temporary2, destination);
		}
		RenderTexture.ReleaseTemporary(temporary);
		RenderTexture.ReleaseTemporary(temporary2);
	}

	public void BlitGlow(RenderTexture source, RenderTexture dest)
	{
		RenderTexture.active = dest;
		source.SetGlobalShaderProperty("__RenderTex");
		Material material = compositeMaterial;
		Color color = new Color(1f, 1f, 1f, Mathf.Clamp01(glowIntensity));
		material.color = color;
		GL.PushMatrix();
		GL.LoadOrtho();
		for (int i = 0; i < compositeMaterial.passCount; i++)
		{
			compositeMaterial.SetPass(i);
			ImageEffects.DrawGrid(1, 1);
		}
		GL.PopMatrix();
	}

	private static void Render4TapQuad(float offsetX, float offsetY)
	{
		GL.Begin(7);
		Set4TexCoords(0f, 0f, offsetX, offsetY);
		GL.Vertex3(0f, 0f, 0.1f);
		Set4TexCoords(1f, 0f, offsetX, offsetY);
		GL.Vertex3(1f, 0f, 0.1f);
		Set4TexCoords(1f, 1f, offsetX, offsetY);
		GL.Vertex3(1f, 1f, 0.1f);
		Set4TexCoords(0f, 1f, offsetX, offsetY);
		GL.Vertex3(0f, 1f, 0.1f);
		GL.End();
	}

	private static void Set4TexCoords(float x, float y, float offsetX, float offsetY)
	{
		GL.MultiTexCoord2(0, x - offsetX, y - offsetY);
		GL.MultiTexCoord2(1, x + offsetX, y - offsetY);
		GL.MultiTexCoord2(2, x + offsetX, y + offsetY);
		GL.MultiTexCoord2(3, x - offsetX, y + offsetY);
	}
}
public class LightToggleSmoothResponder : MonoBehaviour
{
	private class <ToggleOff>__110 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal LightToggleSmoothResponder <>THIS;

		internal Color <110:startColor>;

		internal float <313:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ToggleOff>__110(LightToggleSmoothResponder @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<110:startColor> = <>THIS.light.color;
					<313:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<313:timer> >= <>THIS.smoothnessGoingOff))
					{
						<>THIS.light.color = Color.Lerp(<110:startColor>, Color.black, <313:timer> / <>THIS.smoothnessGoingOff);
						<313:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.light.color = Color.black;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <ToggleOn>__111 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal LightToggleSmoothResponder <>THIS;

		internal Color <111:startColor>;

		internal float <314:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <ToggleOn>__111(LightToggleSmoothResponder @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<111:startColor> = <>THIS.light.color;
					<314:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<314:timer> >= <>THIS.smoothness))
					{
						<>THIS.light.color = Color.Lerp(<111:startColor>, <>THIS.originalColor, <314:timer> / <>THIS.smoothness);
						<314:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.light.color = <>THIS.originalColor;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public bool startOn;

	public float smoothness = 1f;

	public float smoothnessGoingOff = 3f;

	protected Color originalColor;

	protected bool on;

	private void Start()
	{
		originalColor = light.color;
		if (!startOn)
		{
			light.color = Color.black;
		}
		Toggle(startOn);
	}

	private void Toggle(bool isOn)
	{
		if (isOn != on)
		{
			on = isOn;
			if (isOn)
			{
				StopCoroutine("ToggleOff");
				StartCoroutine("ToggleOn");
			}
			else
			{
				StopCoroutine("ToggleOn");
				StartCoroutine("ToggleOff");
			}
		}
	}

	private IEnumerator ToggleOff()
	{
		return new <ToggleOff>__110(this, initialized: false);
	}

	private IEnumerator ToggleOn()
	{
		return new <ToggleOn>__111(this, initialized: false);
	}
}
public class LightningBolt : MonoBehaviour
{
	public Transform target;

	public int zigs = 10;

	public float speed = 1f;

	public float scale = 1f;

	public Light startLight;

	public Light endLight;

	public bool startOn;

	private Perlin noise;

	private float oneOverZigs;

	private bool bolting;

	private void Start()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		noise = new Perlin();
		oneOverZigs = 1f / (float)zigs;
		bolting = startOn;
		particleEmitter.emit = startOn;
		if (QualityManager.instance.Quality >= 2)
		{
			particleEmitter.maxSize = 2f;
		}
		else
		{
			particleEmitter.maxSize = 4f;
		}
	}

	public void Toggle(bool on)
	{
		bolting = on;
		particleEmitter.emit = on;
	}

	public void SetTarget(Transform t)
	{
		target = t;
	}

	private void Update()
	{
		if (particleEmitter.particleCount <= 0)
		{
			return;
		}
		float num = Time.time * speed * 0.1365143f;
		float num2 = Time.time * speed * 1.21688f;
		float num3 = Time.time * speed * 2.5564f;
		Particle[] particles = particleEmitter.particles;
		int num4 = 0;
		for (int i = 0; i < particleEmitter.particleCount; i++)
		{
			if (i < zigs)
			{
				Vector3 vector = Vector3.Lerp(transform.position, target.position, oneOverZigs * (float)i);
				Vector3 vector2 = new Vector3(noise.Noise(num + vector.x, num + vector.y, num + vector.z), noise.Noise(num2 + vector.x, num2 + vector.y, num2 + vector.z), noise.Noise(num3 + vector.x, num3 + vector.y, num3 + vector.z));
				vector += vector2 * scale * ((float)i / (float)zigs);
				if (i > 0)
				{
					particles[i].velocity = vector - particles[i - 1].position;
				}
				particles[i].position = vector;
				if (bolting)
				{
					particles[i].energy = 0.5f;
				}
				num4 = i;
			}
			else
			{
				ref Particle reference = ref particles[i];
				Color color = new Color(0f, 0f, 0f, 0f);
				reference.color = color;
				particles[i].energy = 0f;
			}
		}
		particleEmitter.particles = particles;
		if (particleEmitter.particleCount >= 2)
		{
			startLight.transform.position = particles[0].position;
			endLight.transform.position = particles[num4].position;
		}
	}
}
public class LitParticlesModifier : MonoBehaviour
{
	public Light[] lightsToNotUse;

	private void Start()
	{
		UnityEngine.Debug.Log("LitParticlesModifier script not done.");
	}

	private void LateUpdate()
	{
		ArrayList arrayList = new ArrayList();
		UnityEngine.Object[] array = UnityEngine.Object.FindObjectsOfType(typeof(Light));
		UnityEngine.Object[] array2 = array;
		int num = array2.Length;
		for (int i = 0; i < num; i++)
		{
			Light light = (Light)array2[i];
			bool flag = false;
			Light[] array3 = lightsToNotUse;
			int num2 = array3.Length;
			for (int j = 0; j < num2; j++)
			{
				Light light2 = array3[j];
				if (light2 == light)
				{
					flag = true;
				}
			}
			if (!flag)
			{
				arrayList.Add(light);
			}
		}
		Particle[] particles = particleEmitter.particles;
		int particleCount = particleEmitter.particleCount;
		for (int k = 0; k < particleCount; k++)
		{
			Color black = Color.black;
			particles[k].color = black;
		}
		particleEmitter.particles = particles;
	}
}
public class RandomParticleRotationAxis : MonoBehaviour
{
	public Vector3 perAxisAmount = Vector3.one;

	public float magnitude = 1f;

	public bool worldSpace;

	private void Start()
	{
		ParticleAnimator particleAnimator = GetComponent(typeof(ParticleAnimator)) as ParticleAnimator;
		Vector3 vector = Vector3.Scale(UnityEngine.Random.onUnitSphere, perAxisAmount) * magnitude;
		if (worldSpace)
		{
			particleAnimator.worldRotationAxis = vector;
		}
		else
		{
			particleAnimator.localRotationAxis = vector;
		}
	}
}
public class ScaleUpAndFadeToBlack : MonoBehaviour
{
	private class <Start>__112 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ScaleUpAndFadeToBlack <>THIS;

		internal float <112:timer>;

		internal Color <315:startColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__112(ScaleUpAndFadeToBlack @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<112:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<112:timer> >= <>THIS.lengthUntilFadeStarts))
					{
						<>THIS.transform.localScale += Vector3.one * <>THIS.scaleSpeed * Time.deltaTime;
						<112:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						break;
					}
					<112:timer> = 0f;
					<315:startColor> = <>THIS.renderer.material.color;
					goto case 2;
				case 2:
					if (!(<112:timer> >= <>THIS.lengthOfFade))
					{
						<>THIS.transform.localScale += Vector3.one * <>THIS.scaleSpeed * Time.deltaTime;
						<>THIS.renderer.material.color = Color.Lerp(<315:startColor>, Color.black, <112:timer> / <>THIS.lengthOfFade);
						<112:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					UnityEngine.Object.Destroy(<>THIS.gameObject);
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public float scaleSpeed = 1f;

	public float lengthUntilFadeStarts = 1f;

	public float lengthOfFade = 1f;

	public bool destroyAfterwards = true;

	private IEnumerator Start()
	{
		return new <Start>__112(this, initialized: false);
	}
}
public class SpinningParticleCloud : MonoBehaviour
{
	public class SpinningParticle
	{
		public struct Data(Vector3 position, Vector3 velocity)
		{
			public Vector3 position = position;

			public Vector3 velocity = velocity;
		}

		public Color color;

		public ArrayList data;

		private Quaternion rotation;

		private float theta;

		private float radiansPerSecond;

		private float radius;

		private int trailLength;

		public SpinningParticle(float radius, float radiansPerSecond, int trailLength, Color color)
		{
			rotation = UnityEngine.Random.rotation;
			data = new ArrayList(trailLength);
			theta = UnityEngine.Random.Range(0f, (float)Math.PI * 2f);
			this.color = color;
			this.radiansPerSecond = radiansPerSecond;
			this.trailLength = trailLength;
			this.radius = radius;
		}

		public void Update(float delta)
		{
			theta = Mathf.Repeat(theta + delta * radiansPerSecond, (float)Math.PI * 2f);
			Quaternion quaternion = rotation;
			Vector3 vector = new Vector3(Mathf.Cos(theta) * radius, Mathf.Sin(theta) * radius, 0f);
			Vector3 position = quaternion * vector;
			Data data3;
			if (this.data.Count > 1)
			{
				Data data = (Data)this.data[this.data.Count - 1];
				Vector3 position2 = data.position;
				Data data2 = (Data)this.data[this.data.Count - 2];
				data3 = new Data(position, position2 - data2.position);
			}
			else
			{
				data3 = new Data(position, Vector3.zero);
			}
			this.data.Add(data3);
			if (this.data.Count > trailLength)
			{
				this.data.RemoveAt(0);
			}
		}
	}

	private class <Start>__113 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SpinningParticleCloud <>THIS;

		internal int <316:i>;

		internal int <317:iterations>;

		internal int <318:i>;

		internal Particle[] <319:engineParticles>;

		internal int <320:index>;

		internal int <321:i>;

		internal SpinningParticle <322:p>;

		internal int <323:j>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__113(SpinningParticleCloud @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.particles = new SpinningParticle[<>THIS.amount];
					for (<316:i> = 0; <316:i> < <>THIS.amount; <316:i>++)
					{
						<>THIS.particles[<316:i>] = new SpinningParticle(<>THIS.radius.random, <>THIS.radiansPerSecondOfRotation.random, <>THIS.trailLength, <>THIS.color.random);
					}
					if (<>THIS.fullTrailAtStart)
					{
						for (<317:iterations> = 0; <317:iterations> < <>THIS.trailLength - 1; <317:iterations>++)
						{
							for (<318:i> = 0; <318:i> < <>THIS.particles.Length; <318:i>++)
							{
								<>THIS.particles[<318:i>].Update(<>THIS.updateInterval);
							}
						}
					}
					<>THIS.particleEmitter.Emit(<>THIS.amount * <>THIS.trailLength);
					<319:engineParticles> = <>THIS.particleEmitter.particles;
					goto case 1;
				case 1:
					<320:index> = 0;
					for (<321:i> = 0; <321:i> < <>THIS.particles.Length; <321:i>++)
					{
						<322:p> = <>THIS.particles[<321:i>];
						<322:p>.Update(<>THIS.updateInterval);
						for (<323:j> = 0; <323:j> < <322:p>.data.Count; <323:j>++)
						{
							ref Particle reference = ref <319:engineParticles>[<320:index>];
							SpinningParticle.Data data = (SpinningParticle.Data)<322:p>.data[<323:j>];
							reference.position = data.position;
							ref Particle reference2 = ref <319:engineParticles>[<320:index>];
							SpinningParticle.Data data2 = (SpinningParticle.Data)<322:p>.data[<323:j>];
							reference2.velocity = data2.velocity;
							<319:engineParticles>[<320:index>].energy = 1f;
							ref Particle reference3 = ref <319:engineParticles>[<320:index>];
							Color color = new Color(<322:p>.color.r, <322:p>.color.g, <322:p>.color.b, (float)<323:j> / (float)<322:p>.data.Count);
							reference3.color = color;
							<320:index>++;
						}
					}
					<>THIS.particleEmitter.particles = <319:engineParticles>;
					$current = new WaitForSeconds(<>THIS.updateInterval);
					$PC = 1;
					return true;
				default:
					return false;
				}
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public int amount = 20;

	public Range radius;

	public Range radiansPerSecondOfRotation;

	public int trailLength = 20;

	public float updateInterval = 0.0166f;

	public bool fullTrailAtStart;

	public Gradient color;

	private SpinningParticle[] particles;

	private IEnumerator Start()
	{
		return new <Start>__113(this, initialized: false);
	}
}
public class SpiralParticleCloud : MonoBehaviour
{
	public class SpinningParticle
	{
		public struct Data(Vector3 position, Vector3 velocity)
		{
			public Vector3 position = position;

			public Vector3 velocity = velocity;
		}

		public Color color;

		public ArrayList data;

		private Quaternion rotation;

		private float theta;

		private float radiansPerSecond;

		private float radius;

		private int trailLength;

		private float depth;

		private float depthSpeed;

		private float maxDepth;

		public SpinningParticle(float radius, float radiansPerSecond, int trailLength, Color color, float depth, float depthSpeed, float maxDepth)
		{
			rotation = Quaternion.identity;
			data = new ArrayList(trailLength);
			theta = UnityEngine.Random.Range(0f, (float)Math.PI * 2f);
			this.color = color;
			this.radiansPerSecond = radiansPerSecond;
			this.trailLength = trailLength;
			this.radius = radius;
			this.depth = depth;
			this.depthSpeed = depthSpeed * ((!(UnityEngine.Random.value < 0.5f)) ? (-1f) : 1f);
			this.maxDepth = maxDepth;
		}

		public void Update(float delta)
		{
			theta = Mathf.Repeat(theta + delta * radiansPerSecond, (float)Math.PI * 2f);
			depth += delta * depthSpeed;
			if (depth > maxDepth)
			{
				depthSpeed *= -1f;
				depth = maxDepth;
			}
			if (depth < 0f)
			{
				depthSpeed *= -1f;
				depth = 0f;
			}
			Quaternion quaternion = rotation;
			Vector3 vector = new Vector3(Mathf.Cos(theta) * radius, Mathf.Sin(theta) * radius, depth);
			Vector3 position = quaternion * vector;
			Data data3;
			if (this.data.Count > 1)
			{
				Data data = (Data)this.data[this.data.Count - 1];
				Vector3 position2 = data.position;
				Data data2 = (Data)this.data[this.data.Count - 2];
				data3 = new Data(position, position2 - data2.position);
			}
			else
			{
				data3 = new Data(position, Vector3.zero);
			}
			this.data.Add(data3);
			if (this.data.Count > trailLength)
			{
				this.data.RemoveAt(0);
			}
		}
	}

	private class <Start>__114 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SpiralParticleCloud <>THIS;

		internal int <325:iterations>;

		internal int <326:i>;

		internal Particle[] <327:engineParticles>;

		internal int <328:index>;

		internal int <329:i>;

		internal SpinningParticle <330:p>;

		internal int <331:j>;

		internal int <324:i>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__114(SpiralParticleCloud @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.particles = new SpinningParticle[<>THIS.amount];
					for (<324:i> = 0; <324:i> < <>THIS.amount; <324:i>++)
					{
						<>THIS.particles[<324:i>] = new SpinningParticle(<>THIS.radius.random, <>THIS.radiansPerSecondOfRotation.random, <>THIS.trailLength, <>THIS.color.random, UnityEngine.Random.Range(0.01f, <>THIS.spiralLength), <>THIS.spiralSpeed.random, <>THIS.spiralLength);
					}
					if (<>THIS.fullTrailAtStart)
					{
						for (<325:iterations> = 0; <325:iterations> < <>THIS.trailLength - 1; <325:iterations>++)
						{
							for (<326:i> = 0; <326:i> < <>THIS.particles.Length; <326:i>++)
							{
								<>THIS.particles[<326:i>].Update(<>THIS.updateInterval);
							}
						}
					}
					<>THIS.particleEmitter.Emit(<>THIS.amount * <>THIS.trailLength);
					<327:engineParticles> = <>THIS.particleEmitter.particles;
					goto case 1;
				case 1:
					<328:index> = 0;
					for (<329:i> = 0; <329:i> < <>THIS.particles.Length; <329:i>++)
					{
						<330:p> = <>THIS.particles[<329:i>];
						<330:p>.Update(<>THIS.updateInterval);
						for (<331:j> = 0; <331:j> < <330:p>.data.Count; <331:j>++)
						{
							ref Particle reference = ref <327:engineParticles>[<328:index>];
							SpinningParticle.Data data = (SpinningParticle.Data)<330:p>.data[<331:j>];
							reference.position = data.position;
							ref Particle reference2 = ref <327:engineParticles>[<328:index>];
							SpinningParticle.Data data2 = (SpinningParticle.Data)<330:p>.data[<331:j>];
							reference2.velocity = data2.velocity;
							<327:engineParticles>[<328:index>].energy = 1f;
							ref Particle reference3 = ref <327:engineParticles>[<328:index>];
							Color color = new Color(<330:p>.color.r, <330:p>.color.g, <330:p>.color.b, (float)<331:j> / (float)<330:p>.data.Count);
							reference3.color = color;
							<328:index>++;
						}
					}
					<>THIS.particleEmitter.particles = <327:engineParticles>;
					$current = new WaitForSeconds(<>THIS.updateInterval);
					$PC = 1;
					return true;
				default:
					return false;
				}
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public int amount = 20;

	public Range radius;

	public Range radiansPerSecondOfRotation;

	public int trailLength = 20;

	public float updateInterval = 0.0166f;

	public bool fullTrailAtStart;

	public Gradient color;

	public Range spiralSpeed;

	public float spiralLength = 1f;

	private SpinningParticle[] particles;

	private IEnumerator Start()
	{
		return new <Start>__114(this, initialized: false);
	}
}
public class StopEmittingParticleAfterDelay : MonoBehaviour
{
	private class <Start>__115 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal StopEmittingParticleAfterDelay <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__115(StopEmittingParticleAfterDelay @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.delay);
					$PC = 1;
					return true;
				case 1:
					<>THIS.particleEmitter.emit = false;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float delay = 1f;

	private IEnumerator Start()
	{
		return new <Start>__115(this, initialized: false);
	}
}
public class StopEmittingParticleAfterRandomDelay : MonoBehaviour
{
	private class <Start>__116 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal StopEmittingParticleAfterRandomDelay <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__116(StopEmittingParticleAfterRandomDelay @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.delay.random);
					$PC = 1;
					return true;
				case 1:
					<>THIS.particleEmitter.emit = false;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Range delay;

	private IEnumerator Start()
	{
		return new <Start>__116(this, initialized: false);
	}
}
public class WaverCamera : MonoBehaviour
{
	private class <Waver>__117 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal WaverCamera <>THIS;

		internal Matrix4x4 <117:original>;

		internal float <332:timer>;

		internal float <333:distortion0>;

		internal float <334:distortion1>;

		internal float <335:distortionStrength0>;

		internal float <336:distortionStrength1>;

		internal Matrix4x4 <337:newMatrix>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Waver>__117(WaverCamera @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<117:original> = <>THIS.camera.projectionMatrix;
					<332:timer> = 0f;
					<333:distortion0> = <>THIS.distortion.random;
					<334:distortion1> = <>THIS.distortion.random;
					<335:distortionStrength0> = <>THIS.distortionStrength.random;
					<336:distortionStrength1> = <>THIS.distortionStrength.random;
					while (!(Mathf.Abs(<335:distortionStrength0>) >= <>THIS.distortionStrengthMin))
					{
						<335:distortionStrength0> = <>THIS.distortionStrength.random;
					}
					while (!(Mathf.Abs(<336:distortionStrength1>) >= <>THIS.distortionStrengthMin))
					{
						<336:distortionStrength1> = <>THIS.distortionStrength.random;
					}
					while (!(Mathf.Abs(<333:distortion0>) >= <>THIS.distortionMin))
					{
						<333:distortion0> = <>THIS.distortion.random;
					}
					while (!(Mathf.Abs(<334:distortion1>) >= <>THIS.distortionMin))
					{
						<334:distortion1> = <>THIS.distortion.random;
					}
					goto case 1;
				case 1:
					if (!(<332:timer> >= <>THIS.length))
					{
						<337:newMatrix> = <117:original>;
						<337:newMatrix>.m01 += Mathf.Sin(<332:timer> * <333:distortion0>) * <335:distortionStrength0> * ((<>THIS.length - <332:timer>) / <>THIS.length);
						<337:newMatrix>.m11 += Mathf.Sin(<332:timer> * <334:distortion1>) * <336:distortionStrength1> * ((<>THIS.length - <332:timer>) / <>THIS.length);
						<>THIS.camera.projectionMatrix = <337:newMatrix>;
						<332:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.camera.ResetProjectionMatrix();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float length = 1f;

	public Range distortion = new Range(-20f, 20f);

	public float distortionMin = 10f;

	public Range distortionStrength = new Range(-0.2f, 0.2f);

	public float distortionStrengthMin = 0.08f;

	private IEnumerator Waver()
	{
		return new <Waver>__117(this, initialized: false);
	}
}
public class Cookie : MonoBehaviour
{
	private class <Start>__118 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Cookie <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__118(Cookie @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.delayUntilEffectWorks);
					$PC = 1;
					return true;
				case 1:
					<>THIS.effectOn = true;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <TurnOffForABit>__119 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Cookie <>THIS;

		internal float <p:length>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <TurnOffForABit>__119(Cookie @this, bool initialized, float length)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:length> = length;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.effectOn = false;
					$current = new WaitForSeconds(<p:length>);
					$PC = 1;
					return true;
				case 1:
					<>THIS.effectOn = true;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Transform cookiePrefab;

	public Transform cookieSpawn;

	public Transform cookieGoal;

	public float flyTime = 3f;

	public Transform collidedGoal;

	public float collidedFlightOutLength = 1f;

	public float collidedFlightInLength = 6f;

	public string[] characterActions;

	public AudioCrumb activateCrumb;

	public AudioCrumb deactivateCrumb;

	public float gravityBoost = 10f;

	public float delayUntilEffectWorks = 10f;

	public float delayUntilTurnOffWorks = 3f;

	private bool on;

	private Transform cookieInstantiation;

	private bool effectOn;

	private IEnumerator Start()
	{
		return new <Start>__118(this, initialized: false);
	}

	private void React()
	{
		if (!effectOn)
		{
			return;
		}
		on = !on;
		if (on)
		{
			if ((bool)cookieInstantiation)
			{
				on = false;
				return;
			}
			cookieInstantiation = UnityEngine.Object.Instantiate(cookiePrefab, cookieSpawn.position, cookieSpawn.rotation) as Transform;
			cookieInstantiation.parent = cookieSpawn;
			cookieInstantiation.localScale = Vector3.one;
			cookieInstantiation.parent = null;
			FlyInAndOut flyInAndOut = cookieInstantiation.GetComponent(typeof(FlyInAndOut)) as FlyInAndOut;
			flyInAndOut.m_InPosition = cookieGoal.position;
			flyInAndOut.m_InRotation = cookieGoal.rotation;
			flyInAndOut.m_OutPosition = cookieSpawn.position;
			flyInAndOut.m_OutRotation = cookieSpawn.rotation;
			flyInAndOut.m_TravelTime = flyTime;
			cookieInstantiation.BroadcastMessage("Fly", true);
			CookieHandler cookieHandler = cookieInstantiation.GetComponent(typeof(CookieHandler)) as CookieHandler;
			cookieHandler.collidedGoalPosition = collidedGoal.position;
			cookieHandler.flightOutLength = collidedFlightOutLength;
			cookieHandler.flightInLength = collidedFlightInLength;
			CharacterManager.instance.PlayNamedAnimationOfNamedType("Custom", characterActions[UnityEngine.Random.Range(0, characterActions.Length)]);
			activateCrumb.Play();
			StartCoroutine("TurnOffForABit", delayUntilTurnOffWorks);
		}
		else if (cookieInstantiation != null && !(cookieInstantiation.GetComponent(typeof(CookieHandler)) as CookieHandler).restoring)
		{
			cookieInstantiation.rigidbody.useGravity = true;
			cookieInstantiation.rigidbody.isKinematic = false;
			AddConstantForce addConstantForce = cookieInstantiation.gameObject.AddComponent(typeof(AddConstantForce)) as AddConstantForce;
			addConstantForce.force = Vector3.down * gravityBoost;
			addConstantForce.mode = ForceMode.VelocityChange;
			cookieInstantiation.BroadcastMessage("Restore");
			deactivateCrumb.Play();
		}
	}

	private IEnumerator TurnOffForABit(float length)
	{
		return new <TurnOffForABit>__119(this, initialized: false, length);
	}
}
public class CookieHandler : MonoBehaviour
{
	private class <OnTriggerEnter>__120 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal CookieHandler <>THIS;

		internal Collider <p:other>;

		internal GameObject <338:go>;

		internal Vector3 <339:position>;

		internal float <340:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <OnTriggerEnter>__120(CookieHandler @this, bool initialized, Collider other)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:other> = other;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (!<>THIS.activated)
					{
						$PC = -1;
						break;
					}
					<>THIS.activated = false;
					<338:go> = <p:other>.gameObject;
					<>THIS.collided = <338:go>;
					<339:position> = <p:other>.transform.position;
					<>THIS.savedPosition = <339:position>;
					<>THIS.soundEffect.Play();
					<340:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<340:timer> >= <>THIS.flightOutLength))
					{
						<>THIS.collided.transform.position = Vector3x.Sinerp(<>THIS.savedPosition, <>THIS.collidedGoalPosition, <340:timer> / <>THIS.flightOutLength);
						<340:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.collided.transform.position = <>THIS.collidedGoalPosition;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Restore>__121 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal CookieHandler <>THIS;

		internal float <341:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Restore>__121(CookieHandler @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.restoring = true;
					if ((bool)<>THIS.collided)
					{
						$current = new WaitForSeconds(4f);
						$PC = 1;
						break;
					}
					goto IL_0100;
				case 1:
					<341:timer> = 0f;
					goto case 2;
				case 2:
					if (!(<341:timer> >= <>THIS.flightInLength))
					{
						<>THIS.collided.transform.position = Vector3x.Sinerp(<>THIS.collidedGoalPosition, <>THIS.savedPosition, <341:timer> / <>THIS.flightInLength);
						<341:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.collided.transform.position = <>THIS.savedPosition;
					<>THIS.collided = null;
					goto IL_0100;
				case 3:
					UnityEngine.Object.Destroy(<>THIS.gameObject);
					$PC = -1;
					goto default;
				default:
					{
						return false;
					}
					IL_0100:
					$current = new WaitForSeconds(1f);
					$PC = 3;
					break;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	public Vector3 collidedGoalPosition;

	public float flightOutLength = 1f;

	public float flightInLength = 6f;

	public AudioCrumb soundEffect;

	public bool restoring;

	private bool activated = true;

	private GameObject collided;

	private Vector3 savedPosition;

	private IEnumerator OnTriggerEnter(Collider other)
	{
		return new <OnTriggerEnter>__120(this, initialized: false, other);
	}

	private IEnumerator Restore()
	{
		return new <Restore>__121(this, initialized: false);
	}
}
public class Flower : MonoBehaviour
{
	public Transform flowerPrefab;

	public Transform flowerSpawn;

	public Transform parentToBe;

	public string[] characterActions;

	public AudioCrumb growCrumb;

	public AudioCrumb shrinkCrumb;

	private bool on;

	private Transform flowerInstantiation;

	private void React()
	{
		on = !on;
		if (on)
		{
			flowerInstantiation = UnityEngine.Object.Instantiate(flowerPrefab, flowerSpawn.position, flowerSpawn.rotation) as Transform;
			flowerInstantiation.parent = flowerSpawn;
			flowerInstantiation.localScale = Vector3.one;
			flowerInstantiation.parent = parentToBe;
			flowerInstantiation.BroadcastMessage("Zoom", true);
			CharacterManager.instance.PlayNamedAnimationOfNamedType("Custom", characterActions[UnityEngine.Random.Range(0, characterActions.Length)]);
			growCrumb.Play();
		}
		else if ((bool)flowerInstantiation)
		{
			flowerInstantiation.BroadcastMessage("Zoom", false);
			UnityEngine.Object.Destroy(flowerInstantiation.gameObject, 1f);
			flowerInstantiation = null;
			shrinkCrumb.Play();
		}
	}
}
public class PauseMusicHandler : MonoBehaviour
{
	private class <Activate>__122 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal PauseMusicHandler <>THIS;

		internal Timer <122:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Activate>__122(PauseMusicHandler @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<122:timer> = new Timer();
					<>THIS.audio.volume = 0f;
					<>THIS.audio.Play();
					goto case 1;
				case 1:
					if (!(<122:timer>.ElapsedSeconds() >= <>THIS.fadeLength))
					{
						<>THIS.audio.volume = Mathf.Lerp(0f, <>THIS.musicVolume * AudioManager.instance.MusicVolume, <122:timer>.ElapsedSeconds() / <>THIS.fadeLength);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.audio.volume = AudioManager.instance.MusicVolume * <>THIS.musicVolume;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Deactivate>__123 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal PauseMusicHandler <>THIS;

		internal Timer <123:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Deactivate>__123(PauseMusicHandler @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<123:timer> = new Timer();
					goto case 1;
				case 1:
					if (!(<123:timer>.ElapsedSeconds() >= <>THIS.fadeLength))
					{
						<>THIS.audio.volume = Mathf.Lerp(<>THIS.musicVolume * AudioManager.instance.MusicVolume, 0f, <123:timer>.ElapsedSeconds() / <>THIS.fadeLength);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.audio.volume = 0f;
					<>THIS.audio.Stop();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float fadeLength = 0.3f;

	public float musicVolume = 0.3f;

	private void SetVisible(bool visible)
	{
		if (visible)
		{
			StartCoroutine("Activate");
			StopCoroutine("Deactivate");
		}
		else
		{
			StopCoroutine("Activate");
			StartCoroutine("Deactivate");
		}
	}

	private IEnumerator Activate()
	{
		return new <Activate>__122(this, initialized: false);
	}

	private IEnumerator Deactivate()
	{
		return new <Deactivate>__123(this, initialized: false);
	}
}
public class Petri : MonoBehaviour
{
	private class <Start>__124 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Petri <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__124(Petri @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.guiTexture = <>THIS.GetComponent(typeof(GUITexture)) as GUITexture;
					$current = new WaitForSeconds(<>THIS.initialDelay.random);
					$PC = 1;
					break;
				case 1:
					$current = <>THIS.StartCoroutine("PlayPetri");
					$PC = 2;
					break;
				case 2:
				case 4:
					$current = new WaitForSeconds(<>THIS.frequency.random);
					$PC = 3;
					break;
				case 3:
					$current = <>THIS.StartCoroutine("PlayPetri");
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <PlayPetri>__125 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Petri <>THIS;

		internal int <342:choice>;

		internal int <343:soundChoice>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PlayPetri>__125(Petri @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (CharacterManager.instance.State != CharacterManager.States.idle && CharacterManager.instance.State != CharacterManager.States.invokingSilly)
					{
						$current = new WaitForSeconds(1f);
						$PC = 1;
						break;
					}
					<342:choice> = UnityEngine.Random.Range(0, <>THIS.animations.Length);
					<343:soundChoice> = UnityEngine.Random.Range(0, <>THIS.sounds.Length);
					<>THIS.animation.clip = <>THIS.animations[<342:choice>];
					<>THIS.audio.clip = <>THIS.sounds[<343:soundChoice>];
					<>THIS.animation.Play();
					<>THIS.guiTexture.enabled = true;
					$current = new WaitForSeconds(<>THIS.delaysToPlaySounds[<342:choice>]);
					$PC = 2;
					break;
				case 2:
					<>THIS.audio.Play();
					if (CharacterManager.instance.State == CharacterManager.States.idle || CharacterManager.instance.State == CharacterManager.States.invokingSilly)
					{
						CharacterManager.instance.PlayNamedAnimationOfNamedType("Custom", <>THIS.customAnimations[UnityEngine.Random.Range(0, <>THIS.customAnimations.Length)]);
					}
					goto case 3;
				case 3:
					if (<>THIS.animation.isPlaying)
					{
						$current = 0;
						$PC = 3;
						break;
					}
					<>THIS.guiTexture.enabled = false;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private const int cheatInputMaxLength = 5;

	public Range initialDelay = new Range(100f, 1000f);

	private Range frequency = new Range(600f, 1000f);

	public AnimationClip[] animations;

	public AudioClip[] sounds;

	public float[] delaysToPlaySounds;

	public string[] customAnimations;

	private GUITexture guiTexture;

	private string accumulatedCheatInput;

	private IEnumerator Start()
	{
		return new <Start>__124(this, initialized: false);
	}

	private IEnumerator PlayPetri()
	{
		return new <PlayPetri>__125(this, initialized: false);
	}

	private void Update()
	{
		HandleCheatInput();
	}

	private void HandleCheatInput()
	{
		if (Input.inputString.Length > 0)
		{
			accumulatedCheatInput += Input.inputString;
			if (DidEnterCheat("petri"))
			{
				StartCoroutine("PlayPetri");
			}
			if (accumulatedCheatInput.Length > 5)
			{
				accumulatedCheatInput = accumulatedCheatInput.Substring(accumulatedCheatInput.Length - 5);
			}
		}
	}

	private bool DidEnterCheat(string cheatCode)
	{
		Match match = Regex.Match(accumulatedCheatInput, cheatCode);
		if (match.Success)
		{
			accumulatedCheatInput = "";
			return true;
		}
		return false;
	}
}
public class Shark : MonoBehaviour
{
	private class <Start>__126 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Shark <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__126(Shark @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.initialDelay.random);
					$PC = 1;
					break;
				case 1:
					$current = <>THIS.StartCoroutine("SharkFin");
					$PC = 2;
					break;
				case 2:
				case 4:
					$current = new WaitForSeconds(<>THIS.frequency.random);
					$PC = 3;
					break;
				case 3:
					$current = <>THIS.StartCoroutine("SharkFin");
					$PC = 4;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	private class <SharkFin>__127 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Shark <>THIS;

		internal Transform <344:sharkFin>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <SharkFin>__127(Shark @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<>THIS.fins++;
					<344:sharkFin> = UnityEngine.Object.Instantiate(<>THIS.sharkFinPrefab) as Transform;
					Transform transform = <344:sharkFin>;
					Vector3 position = transform.position;
					Vector3 vector = new Vector3(0f, 0f, UnityEngine.Random.Range(-40f, 40f));
					transform.position = position + vector;
					<344:sharkFin>.localScale += UnityEngine.Random.Range(-0.3f, 0.3f) * Vector3.one;
					goto case 1;
				}
				case 1:
					if (!(<344:sharkFin>.position.x <= -300f))
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					UnityEngine.Object.Destroy(<344:sharkFin>.gameObject);
					<>THIS.fins--;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private const int cheatInputMaxLength = 11;

	public Range initialDelay = new Range(100f, 1000f);

	public Range frequency = new Range(600f, 1000f);

	public Transform sharkFinPrefab;

	public AudioCrumb crumb;

	public AudioCrumb yayCrumb;

	private int fins;

	private string accumulatedCheatInput;

	private IEnumerator Start()
	{
		return new <Start>__126(this, initialized: false);
	}

	private IEnumerator SharkFin()
	{
		return new <SharkFin>__127(this, initialized: false);
	}

	private void Update()
	{
		HandleCheatInput();
	}

	private void HandleCheatInput()
	{
		if (Input.inputString.Length <= 0)
		{
			return;
		}
		accumulatedCheatInput += Input.inputString;
		if (DidEnterCheat("sharkysnark"))
		{
			if (fins < 10)
			{
				crumb.Play();
				StartCoroutine("SharkFin");
			}
			else
			{
				yayCrumb.Play();
			}
		}
		if (accumulatedCheatInput.Length > 11)
		{
			accumulatedCheatInput = accumulatedCheatInput.Substring(accumulatedCheatInput.Length - 11);
		}
	}

	private bool DidEnterCheat(string cheatCode)
	{
		Match match = Regex.Match(accumulatedCheatInput, cheatCode);
		if (match.Success)
		{
			accumulatedCheatInput = "";
			return true;
		}
		return false;
	}
}
public class PeriodicEvent : MonoBehaviour
{
	private class <Start>__128 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal PeriodicEvent <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__128(PeriodicEvent @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (!<>THIS.messagee)
					{
						<>THIS.messagee = <>THIS.gameObject;
					}
					goto IL_0030;
				case 1:
					if (!<>THIS.messagee)
					{
						UnityEngine.Object.Destroy(<>THIS);
						$current = 0;
						$PC = 2;
						break;
					}
					goto case 2;
				case 2:
					<>THIS.messagee.BroadcastMessage("PeriodicEventActivate");
					$current = new WaitForSeconds(UnityEngine.Random.Range(<>THIS.minEventDuration, <>THIS.maxEventDuration));
					$PC = 3;
					break;
				case 3:
					if (!<>THIS.messagee)
					{
						UnityEngine.Object.Destroy(<>THIS);
						$current = 0;
						$PC = 4;
						break;
					}
					goto case 4;
				case 4:
					<>THIS.messagee.BroadcastMessage("PeriodicEventDeactivate");
					goto IL_0030;
				default:
					{
						return false;
					}
					IL_0030:
					$current = new WaitForSeconds(UnityEngine.Random.Range(<>THIS.minPeriod, <>THIS.maxPeriod));
					$PC = 1;
					break;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
				return;
			}
			$PC = -1;
		}
	}

	public float minPeriod = 1f;

	public float maxPeriod = 10f;

	public float minEventDuration = 1f;

	public float maxEventDuration = 2f;

	public string onMessage = "PeriodicEventActivate";

	public string offMessage = "PeriodicEventDeactivate";

	public GameObject messagee;

	private IEnumerator Start()
	{
		return new <Start>__128(this, initialized: false);
	}

	private void Reset()
	{
		messagee = gameObject;
	}
}
public class PeriodicEventDonutResponder : MonoBehaviour
{
	private class <Event>__129 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal PeriodicEventDonutResponder <>THIS;

		internal Color <345:goalColor>;

		internal Color <346:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Event>__129(PeriodicEventDonutResponder @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (<>THIS.visible)
					{
						ref Color reference = ref <345:goalColor>;
						reference = new Color(0.5f, 0.5f, 0.5f, 1f);
						<>THIS.guiTexture.color = Color.Lerp(<>THIS.guiTexture.color, <345:goalColor>, Time.deltaTime * <>THIS.speed);
						$current = 0;
						$PC = 1;
						break;
					}
					goto case 2;
				case 2:
				{
					if (!(<>THIS.guiTexture.color.a <= 0f))
					{
						ref Color reference2 = ref <346:goalColor>;
						reference2 = new Color(0.5f, 0.5f, 0.5f, -0.1f);
						<>THIS.guiTexture.color = Color.Lerp(<>THIS.guiTexture.color, <346:goalColor>, Time.deltaTime * <>THIS.speed);
						$current = 0;
						$PC = 2;
						break;
					}
					GUITexture guiTexture = <>THIS.guiTexture;
					Color color = new Color(0.5f, 0.5f, 0.5f, 0f);
					guiTexture.color = color;
					$PC = -1;
					goto default;
				}
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public bool visible;

	public float speed = 1f;

	public GameObject donutSilly;

	public AudioClip[] donutSounds;

	private GUITexture guiTexture;

	private GameObject donutInstance;

	private void PeriodicEventActivate()
	{
		visible = true;
		StartCoroutine("Event");
	}

	private void PeriodicEventDeactivate()
	{
		visible = false;
	}

	private void Start()
	{
		guiTexture = GetComponent(typeof(GUITexture)) as GUITexture;
	}

	private void OnMouseDown()
	{
		if (visible && donutInstance == null)
		{
			donutInstance = UnityEngine.Object.Instantiate(donutSilly) as GameObject;
			AudioSource.PlayClipAtPoint(donutSounds[UnityEngine.Random.Range(0, donutSounds.Length)], Camera.main.transform.position, 0.5f);
		}
	}

	private IEnumerator Event()
	{
		return new <Event>__129(this, initialized: false);
	}
}
public class PeriodicEventParticleResponder : MonoBehaviour
{
	public AudioSource audioToPlayOnActivate;

	private void PeriodicEventActivate()
	{
		particleEmitter.emit = true;
		if ((bool)audioToPlayOnActivate)
		{
			audioToPlayOnActivate.Play();
		}
	}

	private void PeriodicEventDeactivate()
	{
		particleEmitter.emit = false;
	}

	private void Reset()
	{
		audioToPlayOnActivate = audio;
	}
}
public class Shine : MonoBehaviour
{
	private class <PeriodicEventActivate>__130 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Shine <>THIS;

		internal float <130:timer>;

		internal Vector3 <347:position>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PeriodicEventActivate>__130(Shine @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<130:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<130:timer> >= 1f))
					{
						<347:position> = <>THIS.transform.localPosition;
						<347:position>.x = Mathf.Lerp(-1f, 1f, <130:timer>);
						<>THIS.transform.localPosition = <347:position>;
						<130:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private IEnumerator PeriodicEventActivate()
	{
		return new <PeriodicEventActivate>__130(this, initialized: false);
	}

	private void PeriodicEventDeactivate()
	{
	}
}
public class PeriodicEventSound : MonoBehaviour
{
	private void PeriodicEventActivate()
	{
		audio.Play();
	}

	private void PeriodicEventDeactivate()
	{
	}
}
public class SoundAndInstantiateResponder : MonoBehaviour
{
	public GameObject prefab;

	private GameObject instance;

	private void React()
	{
		if (instance == null)
		{
			instance = UnityEngine.Object.Instantiate(prefab) as GameObject;
			if ((bool)audio)
			{
				audio.Play();
			}
		}
	}
}
public class EmitRingOfExpandingParticles : MonoBehaviour
{
	private class <Start>__131 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal EmitRingOfExpandingParticles <>THIS;

		internal int <348:num>;

		internal float <349:magnitude>;

		internal int <350:i>;

		internal Vector3 <351:direction>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__131(EmitRingOfExpandingParticles @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<>THIS.initialDelay != 0f)
					{
						$current = new WaitForSeconds(<>THIS.initialDelay);
						$PC = 1;
						return true;
					}
					goto case 1;
				case 1:
					<348:num> = (int)<>THIS.amount.random;
					<349:magnitude> = <>THIS.magnitudeOfExpansion.random;
					for (<350:i> = 0; <350:i> < <348:num>; <350:i>++)
					{
						ref Vector3 reference = ref <351:direction>;
						reference = new Vector3(Mathf.Cos((float)<350:i> / (float)<348:num> * 6.283f), Mathf.Sin((float)<350:i> / (float)<348:num> * 6.283f), 0f);
						<>THIS.particleEmitter.Emit(<>THIS.transform.position + <351:direction>, <>THIS.transform.TransformDirection(<351:direction> * <349:magnitude>), <>THIS.size.random, <>THIS.energy.random, <>THIS.color);
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Range amount;

	public Range magnitudeOfExpansion;

	public Range size;

	public Range energy;

	public Color color;

	public float initialDelay;

	private IEnumerator Start()
	{
		return new <Start>__131(this, initialized: false);
	}
}
public class FireworkLight : MonoBehaviour
{
	private class <Flash>__132 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FireworkLight <>THIS;

		internal float <352:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Flash>__132(FireworkLight @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.light.enabled = true;
					<>THIS.light.color = <>THIS.onColor;
					<352:timer> = 0f;
					goto case 1;
				case 1:
					if (!(<352:timer> >= <>THIS.fadeOutSpeed))
					{
						<>THIS.light.color = Color.Lerp(<>THIS.onColor, Color.black, <352:timer> / <>THIS.fadeOutSpeed);
						<352:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.light.color = Color.black;
					<>THIS.light.enabled = false;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Color onColor = Color.grey;

	public float fadeOutSpeed = 0.13f;

	private void Start()
	{
		light.enabled = false;
	}

	public IEnumerator Flash()
	{
		return new <Flash>__132(this, initialized: false);
	}
}
public class FireworksShooter : MonoBehaviour
{
	private class <Shoot>__133 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FireworksShooter <>THIS;

		internal int <353:numberToShoot>;

		internal int <354:i>;

		internal GameObject <355:selection>;

		internal Transform <356:gun>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Shoot>__133(FireworksShooter @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 2:
					<353:numberToShoot> = (int)<>THIS.amountPerBurst.random;
					<354:i> = 0;
					goto IL_00fe;
				case 1:
					<354:i>++;
					goto IL_00fe;
				default:
					{
						return false;
					}
					IL_00fe:
					if (<354:i> < <353:numberToShoot>)
					{
						<355:selection> = <>THIS.prefabs[UnityEngine.Random.Range(0, <>THIS.prefabs.Length)];
						<356:gun> = <>THIS.guns[UnityEngine.Random.Range(0, <>THIS.guns.Length)];
						UnityEngine.Object.Instantiate(<355:selection>, <356:gun>.position, <356:gun>.rotation);
						if (UnityEngine.Random.value < 0.25f)
						{
							AudioSource.PlayClipAtPoint(<>THIS.whistleSound, <356:gun>.position, <>THIS.whistleVolume);
						}
						$current = new WaitForSeconds(<>THIS.delayBetweenFire.random);
						$PC = 1;
					}
					else
					{
						$current = new WaitForSeconds(<>THIS.delayBetweenBurst.random);
						$PC = 2;
					}
					return true;
				}
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private Transform[] guns;

	public GameObject[] prefabs;

	public Range delayBetweenBurst;

	public Range amountPerBurst;

	public Range delayBetweenFire = new Range(0.01f, 0.1f);

	public AudioClip whistleSound;

	public float whistleVolume = 0.33f;

	private void Awake()
	{
		ArrayList arrayList = new ArrayList();
		foreach (Transform item in transform)
		{
			arrayList.Add(item);
		}
		guns = new Transform[arrayList.Count];
		for (int i = 0; i < arrayList.Count; i++)
		{
			guns[i] = arrayList[i] as Transform;
		}
	}

	private void Toggle(bool on)
	{
		if (on)
		{
			StartCoroutine("Shoot");
		}
		else
		{
			StopCoroutine("Shoot");
		}
	}

	private IEnumerator Shoot()
	{
		return new <Shoot>__133(this, initialized: false);
	}
}
[AddComponentMenu("GUI/Aspect Ratio")]
public class AspectRatio : MonoBehaviour
{
	public static float m_NativeRatio = 1.6f;

	private void Start()
	{
		float num = (float)Screen.width / (float)Screen.height;
		Vector3 localScale = transform.localScale;
		localScale.x *= m_NativeRatio / num;
		transform.localScale = localScale;
	}
}
[Serializable]
public class ButtonTextures
{
	public Texture normal;

	public Texture hover;

	public Texture armed;

	public Texture inactive;

	public Texture this[ButtonState state] => state switch
	{
		ButtonState.normal => normal, 
		ButtonState.hover => hover, 
		ButtonState.armed => armed, 
		ButtonState.inactive => inactive, 
		_ => null, 
	};
}
[AddComponentMenu("GUI/Button")]
[RequireComponent(typeof(GUITexture))]
public class Button : MonoBehaviour
{
	public GameObject messagee;

	public string message = "ButtonPressed";

	public ButtonTextures textures;

	public int[] statesActiveIn = new int[1] { 1 };

	protected int state;

	protected GUITexture myGUITexture;

	protected bool buttonEnabled = true;

	protected bool buttonEnabledOverride = true;

	protected virtual void SetButtonTexture(ButtonState state)
	{
		myGUITexture = GetComponent(typeof(GUITexture)) as GUITexture;
		myGUITexture.texture = textures[state];
	}

	public virtual void Reset()
	{
		messagee = gameObject;
		message = "ButtonPressed";
	}

	public virtual void Start()
	{
		myGUITexture = GetComponent(typeof(GUITexture)) as GUITexture;
		UpdatedGameState();
	}

	public virtual void OnMouseEnter()
	{
		state++;
		UpdateAppearance();
	}

	public virtual void OnMouseDown()
	{
		state++;
		UpdateAppearance();
		AudioManager.instance.PlayMouseDownSound();
	}

	public virtual void OnMouseUp()
	{
		if (state == 2)
		{
			state--;
			if (buttonEnabled && buttonEnabledOverride && messagee != null)
			{
				messagee.SendMessage(message, this);
			}
			AudioManager.instance.PlayMouseUpSound();
		}
		else
		{
			state--;
			if (state < 0)
			{
				state = 0;
			}
		}
		UpdateAppearance();
	}

	public virtual void OnMouseExit()
	{
		if (state > 0)
		{
			state--;
		}
		UpdateAppearance();
	}

	public void UpdateAppearance()
	{
		if (buttonEnabled && buttonEnabledOverride)
		{
			switch (state)
			{
			case 0:
				SetButtonTexture(ButtonState.normal);
				break;
			case 1:
				SetButtonTexture(ButtonState.hover);
				break;
			case 2:
				SetButtonTexture(ButtonState.armed);
				break;
			}
		}
		else
		{
			SetButtonTexture(ButtonState.inactive);
		}
	}

	public void SetEnabled(bool enable)
	{
		buttonEnabled = enable;
		UpdateAppearance();
	}

	public void SetEnabledOverride(bool enable)
	{
		buttonEnabledOverride = enable;
		UpdateAppearance();
	}

	public virtual void UpdatedGameState()
	{
		int num = (int)StateManager.instance.State;
		buttonEnabled = false;
		int[] array = statesActiveIn;
		int num2 = array.Length;
		for (int i = 0; i < num2; i++)
		{
			int num3 = array[i];
			if (num3 == num)
			{
				buttonEnabled = true;
			}
		}
		UpdateAppearance();
	}

	private void ResetButton()
	{
		state = 0;
		UpdatedGameState();
	}
}
public class DialogBoxHandler : MonoBehaviour
{
	private class <Activate>__134 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal DialogBoxHandler <>THIS;

		internal Vector3 <357:startScale>;

		internal Timer <358:timer>;

		internal float <359:time>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Activate>__134(DialogBoxHandler @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					AudioManager.instance.PlayDialogActivateSound();
					<>THIS.gameObject.SetActiveRecursively(state: true);
					ref Vector3 reference = ref <357:startScale>;
					reference = new Vector3(0.001f, 0.001f, 1f);
					<358:timer> = new Timer();
					<359:time> = <358:timer>.ElapsedSeconds();
					goto case 1;
				}
				case 1:
					if (!(<359:time> >= <>THIS.activateEffectLength))
					{
						Transform transform = <>THIS.transform;
						Vector3 start = <357:startScale>;
						Vector3 end = new Vector3(1f, 1f, 1f);
						transform.localScale = Vector3x.Berp(start, end, <359:time> / <>THIS.activateEffectLength);
						<359:time> = <358:timer>.ElapsedSeconds();
						$current = 0;
						$PC = 1;
					}
					else
					{
						<>THIS.transform.localScale = Vector3.one;
						$current = 0;
						$PC = 2;
					}
					return true;
				case 2:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <Deactivate>__135 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal DialogBoxHandler <>THIS;

		internal Vector3 <360:startScale>;

		internal float <361:startTime>;

		internal float <362:endTime>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Deactivate>__135(DialogBoxHandler @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					AudioManager.instance.PlayDialogDeactivateSound();
					<360:startScale> = <>THIS.transform.localScale;
					<361:startTime> = Time.realtimeSinceStartup;
					<362:endTime> = <361:startTime> + <>THIS.deactivateEffectLength;
					goto case 1;
				case 1:
					if (!(Time.realtimeSinceStartup >= <362:endTime>))
					{
						Transform transform = <>THIS.transform;
						Vector3 start = <360:startScale>;
						Vector3 end = new Vector3(0.001f, 0.001f, 1f);
						transform.localScale = Vector3x.Sinerp(start, end, (Time.realtimeSinceStartup - <361:startTime>) / <>THIS.deactivateEffectLength);
						$current = 0;
						$PC = 1;
					}
					else
					{
						Transform transform2 = <>THIS.transform;
						Vector3 localScale = new Vector3(0.001f, 0.001f, 1f);
						transform2.localScale = localScale;
						$current = 0;
						$PC = 2;
					}
					break;
				case 2:
					<>THIS.gameObject.SetActiveRecursively(state: false);
					<>THIS.gameObject.active = true;
					$current = 0;
					$PC = 3;
					break;
				case 3:
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private bool boxActive;

	private float activateEffectLength = 0.45f;

	private float deactivateEffectLength = 0.25f;

	public bool Active => boxActive;

	private IEnumerator Activate()
	{
		return new <Activate>__134(this, initialized: false);
	}

	private IEnumerator Deactivate()
	{
		return new <Deactivate>__135(this, initialized: false);
	}

	public void SetActive(bool isActive)
	{
		if (boxActive != isActive)
		{
			if (!boxActive && isActive)
			{
				StopCoroutine("Deactivate");
			}
			if (boxActive && !isActive)
			{
				StopCoroutine("Activate");
			}
			boxActive = isActive;
			if (boxActive)
			{
				StartCoroutine("Activate");
			}
			else
			{
				StartCoroutine("Deactivate");
			}
			gameObject.BroadcastMessage("ResetButton", SendMessageOptions.DontRequireReceiver);
		}
	}
}
public class DraggableGUIElement : MonoBehaviour
{
	[Serializable]
	public class Border
	{
		public float minX;

		public float maxX;

		public float minY;

		public float maxY;
	}

	public Border border;

	private Vector3 lastMousePosition;

	private void OnMouseDown()
	{
		lastMousePosition = GetClampedMousePosition();
	}

	private Vector3 GetClampedMousePosition()
	{
		Vector3 mousePosition = Input.mousePosition;
		mousePosition.x = Mathf.Clamp(mousePosition.x, 0f, Screen.width);
		mousePosition.y = Mathf.Clamp(mousePosition.y, 0f, Screen.height);
		return mousePosition;
	}

	private void OnMouseDrag()
	{
		Vector3 position = GetClampedMousePosition() - lastMousePosition;
		position = Camera.main.ScreenToViewportPoint(position);
		transform.position += position;
		Vector3 position2 = transform.position;
		position2.x = Mathf.Clamp(position2.x, border.minX, border.maxX);
		position2.y = Mathf.Clamp(position2.y, border.minY, border.maxY);
		transform.position = position2;
		lastMousePosition = GetClampedMousePosition();
	}
}
public class FPSCounter : MonoBehaviour
{
	public bool startVisible = true;

	private bool visible = true;

	private void Start()
	{
		visible = startVisible;
	}

	private void Update()
	{
		if (Input.GetKeyDown("f1"))
		{
			visible = !visible;
			if (!visible)
			{
				guiText.text = "";
			}
		}
		if (visible)
		{
			guiText.text = (1f / Time.smoothDeltaTime).ToString("#,##0");
		}
	}
}
public class ForwardAllMouseEvents : MonoBehaviour
{
	public GameObject target;

	private void OnMouseEnter()
	{
		target.SendMessage("OnMouseEnter", SendMessageOptions.DontRequireReceiver);
	}

	private void OnMouseOver()
	{
		target.SendMessage("OnMouseOver", SendMessageOptions.DontRequireReceiver);
	}

	private void OnMouseExit()
	{
		target.SendMessage("OnMouseExit", SendMessageOptions.DontRequireReceiver);
	}

	private void OnMouseDown()
	{
		target.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
	}

	private void OnMouseUp()
	{
		target.SendMessage("OnMouseUp", SendMessageOptions.DontRequireReceiver);
	}

	private void OnMouseDrag()
	{
		target.SendMessage("OnMouseDrag", SendMessageOptions.DontRequireReceiver);
	}
}
public class GUIFly : MonoBehaviour
{
	public enum InterpolationType
	{
		Berp = 3,
		Hermite = 2,
		Sinusoidal = 1,
		Linear = 0
	}

	private class <Fly>__136 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUIFly <>THIS;

		internal bool <p:flyIn>;

		internal Vector3 <363:targetPosition>;

		internal Vector3 <364:targetScale>;

		internal float <365:startTime>;

		internal Vector3 <366:startPosition>;

		internal Vector3 <367:startScale>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Fly>__136(GUIFly @this, bool initialized, bool flyIn)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:flyIn> = flyIn;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.m_DelayToStartTravelingAfterMessageReceived);
					$PC = 1;
					break;
				case 1:
					<363:targetPosition> = ((!<p:flyIn>) ? <>THIS.m_OutPosition : <>THIS.m_InPosition);
					<364:targetScale> = ((!<p:flyIn>) ? <>THIS.m_OutScale : <>THIS.m_InScale);
					<365:startTime> = Time.time;
					<366:startPosition> = <>THIS.transform.position;
					<367:startScale> = <>THIS.transform.localScale;
					goto case 2;
				case 2:
					if (!(Time.time >= <365:startTime> + <>THIS.m_TravelTime))
					{
						switch (<>THIS.m_InterpolationType)
						{
						case InterpolationType.Linear:
							<>THIS.transform.position = Vector3.Lerp(<366:startPosition>, <363:targetPosition>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							<>THIS.transform.localScale = Vector3.Lerp(<367:startScale>, <364:targetScale>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							break;
						case InterpolationType.Sinusoidal:
							<>THIS.transform.position = Sinerp(<366:startPosition>, <363:targetPosition>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							<>THIS.transform.localScale = Sinerp(<367:startScale>, <364:targetScale>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							break;
						case InterpolationType.Hermite:
							<>THIS.transform.position = Hermite(<366:startPosition>, <363:targetPosition>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							<>THIS.transform.localScale = Hermite(<367:startScale>, <364:targetScale>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							break;
						case InterpolationType.Berp:
							<>THIS.transform.position = Vector3x.Berp(<366:startPosition>, <363:targetPosition>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							<>THIS.transform.localScale = Vector3x.Berp(<367:startScale>, <364:targetScale>, (Time.time - <365:startTime>) / <>THIS.m_TravelTime);
							break;
						}
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.transform.position = <363:targetPosition>;
					<>THIS.transform.localScale = <364:targetScale>;
					if (!<p:flyIn> && <>THIS.autoDisableAfterFlyOut)
					{
						<>THIS.gameObject.active = false;
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public Vector3 m_InPosition;

	public Vector3 m_OutPosition;

	public Vector3 m_InScale = Vector3.one;

	public Vector3 m_OutScale = Vector3.one;

	public float m_TravelTime = 0.5f;

	public float m_DelayToStartTravelingAfterMessageReceived = 0.1f;

	public bool m_StartWithInPosition;

	public InterpolationType m_InterpolationType = InterpolationType.Sinusoidal;

	public bool autoDisableAfterFlyOut;

	private void Start()
	{
		transform.position = ((!m_StartWithInPosition) ? m_OutPosition : m_InPosition);
	}

	private IEnumerator Fly(bool flyIn)
	{
		return new <Fly>__136(this, initialized: false, flyIn);
	}

	private void Reset()
	{
		m_InPosition = transform.position;
		m_InScale = transform.localScale;
		m_OutScale = transform.localScale;
	}

	private static Vector3 Sinerp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Sinerp(start.x, end.x, value), Sinerp(start.y, end.y, value), Sinerp(start.z, end.z, value));
	}

	private static Vector3 Hermite(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Hermite(start.x, end.x, value), Hermite(start.y, end.y, value), Hermite(start.z, end.z, value));
	}

	private static float Sinerp(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, Mathf.Sin(value * (float)Math.PI * 0.5f));
	}

	private static float Hermite(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, value * value * (3f - 2f * value));
	}
}
public class GUIFollowCursor : MonoBehaviour
{
	public Vector3 pixelOffset;

	private void Update()
	{
		Vector3 position = transform.position;
		position.x = (Input.mousePosition.x + pixelOffset.x) / (float)Screen.width;
		position.y = (Input.mousePosition.y + pixelOffset.y) / (float)Screen.height;
		transform.position = position;
	}
}
public class GUITextHighlight : MonoBehaviour
{
	private class <Start>__137 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextHighlight <>THIS;

		internal float <368:timer>;

		internal Color <369:startColor>;

		internal Color <370:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__137(GUITextHighlight @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<>THIS.guiText.material = new Material(Shader.Find("GUI/Textured Text Shader"));
					if (<>THIS.prefab.material != null)
					{
						<>THIS.guiText.material.color = <>THIS.prefab.material.color;
						<>THIS.guiText.material.mainTexture = <>THIS.prefab.material.mainTexture;
					}
					else
					{
						<>THIS.guiText.material.color = <>THIS.prefab.font.material.color;
						<>THIS.guiText.material.mainTexture = <>THIS.prefab.font.material.mainTexture;
					}
					<368:timer> = 0f;
					<369:startColor> = <>THIS.guiText.material.color;
					ref Color reference = ref <370:goalColor>;
					reference = new Color(<369:startColor>.r, <369:startColor>.g, <369:startColor>.b, 0f);
					goto case 1;
				}
				case 1:
					if (!(<368:timer> >= <>THIS.fadeOutSpeed))
					{
						<>THIS.guiText.material.color = Color.Lerp(<369:startColor>, <370:goalColor>, <368:timer> / <>THIS.fadeOutSpeed);
						<>THIS.transform.localScale += Vector3.one * <>THIS.scaleSpeed * Time.deltaTime;
						<>THIS.guiText.text = <>THIS.prefab.text;
						<368:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					UnityEngine.Object.Destroy(<>THIS.gameObject);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float scaleSpeed = 0.25f;

	public float fadeOutSpeed = 0.33f;

	public GUIText prefab;

	public static void Highlight(GUIText prefab, float strength)
	{
		GUIText gUIText = UnityEngine.Object.Instantiate(prefab, prefab.transform.position, prefab.transform.rotation) as GUIText;
		gUIText.transform.parent = prefab.transform;
		gUIText.transform.parent = null;
		gUIText.transform.localScale = prefab.transform.lossyScale;
		Vector3 position = gUIText.transform.position;
		position.z = prefab.transform.localPosition.z + 0.0001f;
		gUIText.transform.position = position;
		GUITextHighlight gUITextHighlight = gUIText.gameObject.AddComponent(typeof(GUITextHighlight)) as GUITextHighlight;
		gUITextHighlight.prefab = prefab;
		gUITextHighlight.scaleSpeed *= strength;
		gUITextHighlight.fadeOutSpeed *= strength;
	}

	public static void Highlight(GUIText prefab)
	{
		Highlight(prefab, 1f);
	}

	private IEnumerator Start()
	{
		return new <Start>__137(this, initialized: false);
	}
}
public class GUITextVisibleReceiver : MonoBehaviour
{
	private class <Activate>__138 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextVisibleReceiver <>THIS;

		internal Timer <371:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Activate>__138(GUITextVisibleReceiver @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("Deactivate");
					<>THIS.visible = true;
					<>THIS.guiText.enabled = true;
					<371:timer> = new Timer();
					if (<>THIS.blinkSpeed > 0f)
					{
						goto IL_0052;
					}
					$PC = -1;
					goto default;
				case 1:
					if (!(<371:timer>.ElapsedSeconds() >= <>THIS.blinkSpeed))
					{
						$current = 0;
						$PC = 1;
						break;
					}
					<371:timer> = new Timer();
					goto case 2;
				case 2:
					<>THIS.guiText.enabled = !<>THIS.guiText.enabled;
					goto IL_0052;
				default:
					{
						return false;
					}
					IL_0052:
					if (<>THIS.useAbsoluteTime)
					{
						goto case 1;
					}
					$current = new WaitForSeconds(<>THIS.blinkSpeed);
					$PC = 2;
					break;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <Deactivate>__139 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextVisibleReceiver <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Deactivate>__139(GUITextVisibleReceiver @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("Activate");
					<>THIS.visible = false;
					<>THIS.guiText.enabled = false;
					$current = 0;
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float blinkSpeed;

	public bool startVisible;

	public bool useAbsoluteTime;

	private bool visible;

	public bool Visible
	{
		get
		{
			return visible;
		}
		set
		{
			if (value != visible)
			{
				visible = value;
				if (value)
				{
					StopCoroutine("Deactivate");
					StartCoroutine("Activate");
				}
				else
				{
					StopCoroutine("Activate");
					StartCoroutine("Deactivate");
				}
			}
		}
	}

	private void Start()
	{
		visible = startVisible;
		if (visible)
		{
			guiText.enabled = true;
			StopCoroutine("Deactivate");
			StartCoroutine("Activate");
		}
		else
		{
			guiText.enabled = false;
			StopCoroutine("Activate");
			StartCoroutine("Deactivate");
		}
	}

	public void SetVisible(bool isVisible)
	{
		Visible = isVisible;
	}

	private IEnumerator Activate()
	{
		return new <Activate>__138(this, initialized: false);
	}

	private IEnumerator Deactivate()
	{
		return new <Deactivate>__139(this, initialized: false);
	}
}
public class GUITextureFader : MonoBehaviour
{
	private class <Activate>__140 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextureFader <>THIS;

		internal float <372:time>;

		internal Timer <373:timer>;

		internal Color <374:startColor>;

		internal Color <375:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Activate>__140(GUITextureFader @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("Deactivate");
					<>THIS.visible = true;
					<>THIS.guiTexture.enabled = true;
					<372:time> = 0f;
					<373:timer> = new Timer();
					<374:startColor> = <>THIS.guiTexture.color;
					<375:goalColor> = <>THIS.opaqueColor;
					goto case 1;
				case 1:
					if (!(<372:time> >= <>THIS.speed))
					{
						<>THIS.guiTexture.color = Color.Lerp(<374:startColor>, <375:goalColor>, <372:time> / <>THIS.speed);
						if (<>THIS.useAbsoluteTime)
						{
							<372:time> = <373:timer>.ElapsedSeconds();
						}
						else
						{
							<372:time> += Time.deltaTime;
						}
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.guiTexture.color = <375:goalColor>;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Deactivate>__141 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextureFader <>THIS;

		internal float <376:time>;

		internal Timer <377:timer>;

		internal Color <378:startColor>;

		internal Color <379:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Deactivate>__141(GUITextureFader @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("Activate");
					<>THIS.visible = false;
					<376:time> = 0f;
					<377:timer> = new Timer();
					<378:startColor> = <>THIS.guiTexture.color;
					<379:goalColor> = <>THIS.translucentColor;
					goto case 1;
				case 1:
					if (!(<376:time> >= <>THIS.speed))
					{
						<>THIS.guiTexture.color = Color.Lerp(<378:startColor>, <379:goalColor>, <376:time> / <>THIS.speed);
						if (<>THIS.useAbsoluteTime)
						{
							<376:time> = <377:timer>.ElapsedSeconds();
						}
						else
						{
							<376:time> += Time.deltaTime;
						}
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.guiTexture.color = <379:goalColor>;
					if (<379:goalColor>.a == 0f)
					{
						<>THIS.guiTexture.enabled = false;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float speed = 0.3f;

	public bool startVisible;

	public Color opaqueColor;

	public Color translucentColor;

	public bool useAbsoluteTime;

	private bool visible;

	private GUITexture guiTexture;

	public bool Visible
	{
		get
		{
			return visible;
		}
		set
		{
			if (value != visible)
			{
				visible = value;
				if (value)
				{
					StopCoroutine("Deactivate");
					StartCoroutine("Activate");
				}
				else
				{
					StopCoroutine("Activate");
					StartCoroutine("Deactivate");
				}
			}
		}
	}

	public GUITextureFader()
	{
		ref Color reference = ref opaqueColor;
		reference = new Color(0.5f, 0.5f, 0.5f, 0.5f);
		ref Color reference2 = ref translucentColor;
		reference2 = new Color(0.5f, 0.5f, 0.5f, 0f);
		base..ctor();
	}

	private void Start()
	{
		guiTexture = GetComponent(typeof(GUITexture)) as GUITexture;
		visible = startVisible;
		if (visible)
		{
			guiTexture.color = opaqueColor;
			if (!Mathf.Approximately(guiTexture.color.a, 0f))
			{
				guiTexture.enabled = true;
			}
		}
		else
		{
			guiTexture.color = translucentColor;
			if (Mathf.Approximately(guiTexture.color.a, 0f))
			{
				guiTexture.enabled = false;
			}
		}
	}

	public void SetVisible(bool isVisible)
	{
		Visible = isVisible;
	}

	private IEnumerator Activate()
	{
		return new <Activate>__140(this, initialized: false);
	}

	private IEnumerator Deactivate()
	{
		return new <Deactivate>__141(this, initialized: false);
	}

	[ContextMenu("Set Opaque Color to Current GUITexture Color")]
	private void SetOpaqueColor()
	{
		opaqueColor = (GetComponent(typeof(GUITexture)) as GUITexture).color;
	}

	[ContextMenu("Set Translucent Color to Current GUITexture Color")]
	private void SetTranslucentColor()
	{
		translucentColor = (GetComponent(typeof(GUITexture)) as GUITexture).color;
	}
}
public class GUITextureHighlight : MonoBehaviour
{
	private class <Start>__142 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextureHighlight <>THIS;

		internal float <380:timer>;

		internal Color <381:startColor>;

		internal Color <382:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__142(GUITextureHighlight @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<>THIS.guiTexture = <>THIS.GetComponent(typeof(GUITexture)) as GUITexture;
					<380:timer> = 0f;
					<381:startColor> = <>THIS.prefab.color;
					ref Color reference = ref <382:goalColor>;
					reference = new Color(<381:startColor>.r, <381:startColor>.g, <381:startColor>.b, 0f);
					goto case 1;
				}
				case 1:
					if (!(<380:timer> >= <>THIS.fadeOutSpeed))
					{
						<>THIS.guiTexture.color = Color.Lerp(<381:startColor>, <382:goalColor>, <380:timer> / <>THIS.fadeOutSpeed);
						<>THIS.transform.localScale += Vector3.one * <>THIS.scaleSpeed * Time.deltaTime;
						<380:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					UnityEngine.Object.Destroy(<>THIS.gameObject);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float scaleSpeed = 0.25f;

	public float fadeOutSpeed = 0.33f;

	public GUITexture prefab;

	private GUITexture guiTexture;

	public static void Highlight(GUITexture prefab, float strength, float offset)
	{
		GameObject gameObject = new GameObject(prefab.name + " Highlight");
		GUITexture gUITexture = gameObject.AddComponent(typeof(GUITexture)) as GUITexture;
		gUITexture.color = prefab.color;
		gUITexture.texture = prefab.texture;
		gUITexture.transform.position = prefab.transform.position;
		gUITexture.transform.localScale = prefab.transform.lossyScale;
		Vector3 position = gUITexture.transform.position;
		position.z = prefab.transform.localPosition.z + offset;
		gUITexture.transform.position = position;
		GUITextureHighlight gUITextureHighlight = gUITexture.gameObject.AddComponent(typeof(GUITextureHighlight)) as GUITextureHighlight;
		gUITextureHighlight.prefab = prefab;
		gUITextureHighlight.scaleSpeed *= strength;
		gUITextureHighlight.fadeOutSpeed *= strength;
	}

	public static void Highlight(GUITexture prefab, float strength)
	{
		Highlight(prefab, strength, 0.0001f);
	}

	public static void Highlight(GUITexture prefab)
	{
		Highlight(prefab, 1f);
	}

	private IEnumerator Start()
	{
		return new <Start>__142(this, initialized: false);
	}
}
public class GUITextureWaveyMover : MonoBehaviour
{
	[Serializable]
	public class Loop
	{
		[Serializable]
		public enum LoopType
		{
			LessThan = 2,
			GreaterThan = 1,
			Ignored = 0
		}

		public Vector3 loopCoordinates;

		public LoopType xLoopType;

		public Axis xLoopResetsAxis;

		public LoopType yLoopType;

		public Axis yLoopResetsAxis = Axis.Y;

		public LoopType zLoopType;

		public Axis zLoopResetsAxis = Axis.Z;
	}

	[Serializable]
	public enum Axis
	{
		X = 0,
		Y = 1,
		Z = 2,
		XYZ = 5,
		XZ = 4,
		XY = 3
	}

	private class <Activate>__143 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextureWaveyMover <>THIS;

		internal float <383:time>;

		internal float <384:deltaTime>;

		internal Timer <385:timer>;

		internal float <386:bobTime>;

		internal Vector3 <387:position>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Activate>__143(GUITextureWaveyMover @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("Deactivate");
					<>THIS.visible = true;
					<383:time> = 0f;
					<384:deltaTime> = 0f;
					<385:timer> = new Timer();
					<386:bobTime> = 0f;
					<>THIS.transform.position = <>THIS.initialPosition + <>THIS.RandomInitialPositionModifier();
					goto case 1;
				case 1:
				{
					if (<>THIS.useAbsoluteTime)
					{
						<384:deltaTime> = <385:timer>.ElapsedSeconds() - <383:time>;
						<383:time> = <385:timer>.ElapsedSeconds();
						<386:bobTime> = <383:time>;
					}
					else
					{
						<384:deltaTime> = Time.deltaTime;
						<386:bobTime> += Time.deltaTime;
					}
					<>THIS.transform.position += <>THIS.speed * <384:deltaTime>;
					Transform transform = <>THIS.transform;
					Vector3 position = transform.position;
					Vector3 vector = new Vector3(<>THIS.bobIntensity.x * Mathf.Sin(<>THIS.bobSpeed.x * <386:bobTime>), <>THIS.bobIntensity.y * Mathf.Sin(<>THIS.bobSpeed.y * <386:bobTime>), <>THIS.bobIntensity.z * Mathf.Sin(<>THIS.bobSpeed.z * <386:bobTime>));
					transform.position = position + vector;
					Loop.LoopType xLoopType = <>THIS.loop.xLoopType;
					if (xLoopType == Loop.LoopType.GreaterThan && <>THIS.transform.position.x > <>THIS.loop.loopCoordinates.x)
					{
						Axis xLoopResetsAxis = <>THIS.loop.xLoopResetsAxis;
						if (xLoopResetsAxis == Axis.XYZ)
						{
							<383:time> = 0f;
							<384:deltaTime> = 0f;
							<385:timer> = new Timer();
							<386:bobTime> = 0f;
							<>THIS.transform.position = <>THIS.initialPosition + <>THIS.RandomInitialPositionModifier();
						}
					}
					Loop.LoopType yLoopType = <>THIS.loop.yLoopType;
					if (yLoopType == Loop.LoopType.GreaterThan && <>THIS.transform.position.y > <>THIS.loop.loopCoordinates.y)
					{
						Axis yLoopResetsAxis = <>THIS.loop.yLoopResetsAxis;
						if (yLoopResetsAxis == Axis.Y)
						{
							<387:position> = <>THIS.transform.position;
							<387:position>.y = <>THIS.initialPosition.y;
							<387:position>.x = <>THIS.initialPosition.x + <>THIS.RandomInitialPositionModifier().x;
							<>THIS.transform.position = <387:position>;
						}
					}
					$current = 0;
					$PC = 1;
					return true;
				}
				default:
					return false;
				}
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Deactivate>__144 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUITextureWaveyMover <>THIS;

		internal float <388:time>;

		internal float <389:deltaTime>;

		internal Timer <390:timer>;

		internal float <391:bobTime>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Deactivate>__144(GUITextureWaveyMover @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.StopCoroutine("Activate");
					<>THIS.visible = false;
					<388:time> = 0f;
					<389:deltaTime> = 0f;
					<390:timer> = new Timer();
					<391:bobTime> = 0f;
					goto case 1;
				case 1:
					if (!(<388:time> >= <>THIS.fadeOutLength))
					{
						if (<>THIS.useAbsoluteTime)
						{
							<389:deltaTime> = <390:timer>.ElapsedSeconds() - <388:time>;
							<388:time> = <390:timer>.ElapsedSeconds();
							<391:bobTime> = <388:time>;
						}
						else
						{
							<389:deltaTime> = Time.deltaTime;
							<391:bobTime> += Time.deltaTime;
							<388:time> += Time.deltaTime;
						}
						<>THIS.transform.position += <>THIS.speed * <389:deltaTime>;
						Transform transform = <>THIS.transform;
						Vector3 position = transform.position;
						Vector3 vector = new Vector3(<>THIS.bobIntensity.x * Mathf.Sin(<>THIS.bobSpeed.x * <391:bobTime>), <>THIS.bobIntensity.y * Mathf.Sin(<>THIS.bobSpeed.y * <391:bobTime>), <>THIS.bobIntensity.y * Mathf.Sin(<>THIS.bobSpeed.y * <391:bobTime>));
						transform.position = position + vector;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Vector3 speed;

	public Vector3 bobIntensity;

	public Vector3 bobSpeed;

	public Loop loop;

	public Vector3 initialPosition;

	public Vector3 initialPositionRandom;

	public bool startVisible;

	public bool useAbsoluteTime;

	public float fadeOutLength = 1f;

	private bool visible;

	private GUITexture guiTexture;

	public bool Visible
	{
		get
		{
			return visible;
		}
		set
		{
			if (value != visible)
			{
				visible = value;
				if (value)
				{
					StopCoroutine("Deactivate");
					StartCoroutine("Activate");
				}
				else
				{
					StopCoroutine("Activate");
					StartCoroutine("Deactivate");
				}
			}
		}
	}

	private void Start()
	{
		guiTexture = GetComponent(typeof(GUITexture)) as GUITexture;
		visible = startVisible;
		if (visible)
		{
			StopCoroutine("Deactivate");
			StartCoroutine("Activate");
		}
	}

	public void SetVisible(bool isVisible)
	{
		Visible = isVisible;
	}

	private IEnumerator Activate()
	{
		return new <Activate>__143(this, initialized: false);
	}

	private IEnumerator Deactivate()
	{
		return new <Deactivate>__144(this, initialized: false);
	}

	private Vector3 RandomInitialPositionModifier()
	{
		return new Vector3(UnityEngine.Random.Range(0f - initialPositionRandom.x, initialPositionRandom.x), UnityEngine.Random.Range(0f - initialPositionRandom.y, initialPositionRandom.y), UnityEngine.Random.Range(0f - initialPositionRandom.z, initialPositionRandom.z));
	}

	[ContextMenu("Set Initial Position to Current Position")]
	private void SetInitialPosition()
	{
		initialPosition = transform.position;
	}
}
public class HoverOverButton : MonoBehaviour
{
	private class <Activate>__145 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal HoverOverButton <>THIS;

		internal float <145:speed>;

		internal float <392:time>;

		internal Color <393:startColor>;

		internal Color <394:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Activate>__145(HoverOverButton @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<145:speed> = 0.3f;
					<>THIS.StopCoroutine("Deactivate");
					<>THIS.activated = true;
					<392:time> = 0f;
					<393:startColor> = <>THIS.guiTexture.color;
					ref Color reference = ref <394:goalColor>;
					reference = new Color(0.5f, 0.5f, 0.5f, 1f);
					goto case 1;
				}
				case 1:
					if (!(<392:time> >= <145:speed>))
					{
						<>THIS.guiTexture.color = Color.Lerp(<393:startColor>, <394:goalColor>, <392:time> / <145:speed>);
						<392:time> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.guiTexture.color = <394:goalColor>;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Deactivate>__146 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal HoverOverButton <>THIS;

		internal float <146:speed>;

		internal float <395:time>;

		internal Color <396:startColor>;

		internal Color <397:goalColor>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Deactivate>__146(HoverOverButton @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<146:speed> = 0.3f;
					<>THIS.StopCoroutine("Activate");
					<>THIS.activated = false;
					<395:time> = 0f;
					<396:startColor> = <>THIS.guiTexture.color;
					ref Color reference = ref <397:goalColor>;
					reference = new Color(0.5f, 0.5f, 0.5f, 0f);
					goto case 1;
				}
				case 1:
					if (!(<395:time> >= <146:speed>))
					{
						<>THIS.guiTexture.color = Color.Lerp(<396:startColor>, <397:goalColor>, <395:time> / <146:speed>);
						<395:time> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.guiTexture.color = <397:goalColor>;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float hoverDelayUntilActivate = 1f;

	public GameObject messagee;

	public string message = "ButtonPressed";

	public float circularButtonRadius = -1f;

	public Vector3 circularButtonOrigin;

	private float timer;

	private bool activated;

	private GUITexture guiTexture;

	private void Start()
	{
		guiTexture = GetComponent(typeof(GUITexture)) as GUITexture;
	}

	private void Reset()
	{
		messagee = gameObject;
	}

	private void OnMouseOver()
	{
		if (circularButtonRadius != -1f)
		{
			Vector3 vector = Camera.main.ScreenToViewportPoint(Input.mousePosition);
			vector.z = circularButtonOrigin.z;
			if ((vector - circularButtonOrigin).magnitude >= circularButtonRadius)
			{
				timer = 0f;
				return;
			}
		}
		timer += Time.deltaTime;
		if (timer > hoverDelayUntilActivate && !activated)
		{
			StartCoroutine("Activate");
		}
	}

	private void OnMouseExit()
	{
		timer = 0f;
		if (activated)
		{
			StartCoroutine("Deactivate");
		}
	}

	private void OnMouseDown()
	{
		if (activated && messagee != null && message != null)
		{
			messagee.SendMessage(message);
		}
	}

	private IEnumerator Activate()
	{
		return new <Activate>__145(this, initialized: false);
	}

	private IEnumerator Deactivate()
	{
		return new <Deactivate>__146(this, initialized: false);
	}
}
public class RandomTextAtStart : MonoBehaviour
{
	public string[] texts = new string[1] { " " };

	private void Start()
	{
		guiText.text = texts[UnityEngine.Random.Range(0, texts.Length)];
	}
}
public class ReportMouseEventsToObject : MonoBehaviour
{
	public GameObject messagee;

	public string mouseDownMessage = "OnMouseDown";

	public void OnMouseDown()
	{
		messagee.SendMessage(mouseDownMessage);
	}
}
public class ScaleIfBelowAspectRatio : MonoBehaviour
{
	public float ifBelowRatio = 1.333f;

	public float scaleAmount = 0.66f;

	private void Start()
	{
		float num = (float)Screen.width / (float)Screen.height;
		if (num < ifBelowRatio)
		{
			transform.localScale *= scaleAmount;
		}
	}
}
public class SetLayerReceiver : MonoBehaviour
{
	public float offset;

	private void SetLayer(float layer)
	{
		Vector3 localPosition = transform.localPosition;
		localPosition.z = layer + Mathf.Sign(layer) * (0f - offset);
		transform.localPosition = localPosition;
	}
}
public class SetOpacityGUIReceiver : MonoBehaviour
{
	private GUITexture guiTexture;

	private void Start()
	{
		guiTexture = GetComponent(typeof(GUITexture)) as GUITexture;
	}

	private void SetOpacity(float opacity)
	{
		if ((bool)guiTexture)
		{
			Color color = guiTexture.color;
			color.a = opacity;
			guiTexture.color = color;
		}
		if ((bool)guiText)
		{
			Color color2 = guiText.material.color;
			color2.a = opacity;
			guiText.material.color = color2;
		}
	}
}
[AddComponentMenu("GUI/Button")]
public class TextButton : MonoBehaviour
{
	public Material normalMaterial;

	public Material hoverMaterial;

	public Material pressedMaterial;

	public Material disabledMaterial;

	public GameObject messagee;

	public string message = "ButtonPress";

	public int[] statesActiveIn = new int[1] { 3 };

	private int state;

	private bool buttonEnabled = true;

	private void OnMouseEnter()
	{
		state++;
		UpdateAppearance();
	}

	private void OnMouseDown()
	{
		state++;
		UpdateAppearance();
		AudioManager.instance.PlayMouseDownSound();
	}

	private void OnMouseUp()
	{
		if (state == 2)
		{
			state--;
			if (buttonEnabled && messagee != null)
			{
				messagee.SendMessage(message, gameObject);
			}
			AudioManager.instance.PlayMouseUpSound();
		}
		else
		{
			state--;
			if (state < 0)
			{
				state = 0;
			}
		}
		UpdateAppearance();
	}

	private void OnMouseExit()
	{
		if (state > 0)
		{
			state--;
		}
		UpdateAppearance();
	}

	private void SetEnabled(bool enable)
	{
		buttonEnabled = enable;
		UpdateAppearance();
	}

	private void UpdateAppearance()
	{
		if (buttonEnabled)
		{
			switch (state)
			{
			case 0:
				guiText.material = normalMaterial;
				break;
			case 1:
				guiText.material = hoverMaterial;
				break;
			case 2:
				guiText.material = pressedMaterial;
				break;
			}
		}
		else
		{
			guiText.material = disabledMaterial;
		}
	}

	public virtual void UpdatedGameState()
	{
		int num = (int)StateManager.instance.State;
		buttonEnabled = false;
		int[] array = statesActiveIn;
		int num2 = array.Length;
		for (int i = 0; i < num2; i++)
		{
			int num3 = array[i];
			if (num3 == num)
			{
				buttonEnabled = true;
			}
		}
		UpdateAppearance();
	}

	private void ResetButton()
	{
		state = 0;
		UpdatedGameState();
	}
}
[AddComponentMenu("GUI/Toggle Button")]
public class ToggleButton : Button
{
	public ButtonTextures selectedTextures;

	public bool selected;

	protected override void SetButtonTexture(ButtonState state)
	{
		myGUITexture = GetComponent(typeof(GUITexture)) as GUITexture;
		if (selected)
		{
			myGUITexture.texture = selectedTextures[state];
		}
		else
		{
			myGUITexture.texture = textures[state];
		}
	}

	public override void Reset()
	{
		selected = false;
		base.Reset();
	}

	public override void OnMouseUp()
	{
		if (state == 2)
		{
			selected = !selected;
		}
		base.OnMouseUp();
	}
}
[Serializable]
public class AudioCrumb
{
	public float volume = 1f;

	public AudioClip clip;

	public void Play()
	{
		AudioSourcex.PlayCrumbAtTransform(this, Camera.main.transform);
	}
}
public class AudioSourcex
{
	public static AudioSource PlayClipAtTransform(AudioClip clip, Transform transform, float volume)
	{
		GameObject gameObject = new GameObject(clip.name + " Instantiation");
		gameObject.AddComponent(typeof(AudioSource));
		gameObject.audio.clip = clip;
		gameObject.transform.position = transform.position;
		gameObject.transform.parent = transform;
		gameObject.audio.volume = volume;
		gameObject.audio.Play();
		UnityEngine.Object.Destroy(gameObject, clip.length + 0.2f);
		return gameObject.audio;
	}

	public static AudioSource PlayCrumbAtTransform(AudioCrumb crumb, Transform transform)
	{
		return PlayClipAtTransform(crumb.clip, transform, crumb.volume);
	}
}
public class Colorx
{
	public static Color Slerp(Color a, Color b, float t)
	{
		return HSBColor.Lerp(HSBColor.FromColor(a), HSBColor.FromColor(b), t).ToColor();
	}
}
public class DestroyAfterDelay : MonoBehaviour
{
	public float delay;

	public bool detachChildren;

	private void Start()
	{
		if (detachChildren)
		{
			Invoke("Destroy", delay);
		}
		else
		{
			UnityEngine.Object.Destroy(gameObject, delay);
		}
	}

	private void Destroy()
	{
		transform.DetachChildren();
		UnityEngine.Object.Destroy(gameObject);
	}
}
public class DestroyOnBecameInvisible : MonoBehaviour
{
	public bool destroyWholeHierarchy;

	private void OnBecameInvisible()
	{
		if (destroyWholeHierarchy)
		{
			UnityEngine.Object.Destroy(transform.root.gameObject);
		}
		else
		{
			UnityEngine.Object.Destroy(gameObject);
		}
	}
}
public class Directoryx
{
	public static void Copy(string sourceDirectory, string targetDirectory)
	{
		DirectoryInfo source = new DirectoryInfo(sourceDirectory);
		DirectoryInfo target = new DirectoryInfo(targetDirectory);
		CopyAll(source, target);
	}

	public static void Delete(string directory)
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(directory);
		directoryInfo.Delete(recursive: true);
	}

	private static void CopyAll(DirectoryInfo source, DirectoryInfo target)
	{
		if (!Directory.Exists(target.FullName))
		{
			Directory.CreateDirectory(target.FullName);
		}
		FileInfo[] files = source.GetFiles();
		int num = files.Length;
		for (int i = 0; i < num; i++)
		{
			FileInfo fileInfo = files[i];
			Console.WriteLine("Copying {0}\\{1}", target.FullName, fileInfo.Name);
			fileInfo.CopyTo(Path.Combine(target.ToString(), fileInfo.Name), overwrite: true);
		}
		DirectoryInfo[] directories = source.GetDirectories();
		int num2 = directories.Length;
		for (int j = 0; j < num2; j++)
		{
			DirectoryInfo directoryInfo = directories[j];
			DirectoryInfo target2 = target.CreateSubdirectory(directoryInfo.Name);
			CopyAll(directoryInfo, target2);
		}
	}
}
public class DrawGizmoWhenSelected : MonoBehaviour
{
	public string fullGizmoFileName = "Camera Guide Point.psd";

	private void OnDrawGizmosSelected()
	{
		Gizmos.DrawIcon(transform.position, "Camera Guide Point.psd");
	}
}
public class EmitWaveOfParticlesOnStart : MonoBehaviour
{
	public int iterations = 1;

	private void Start()
	{
		for (int i = 0; i < iterations; i++)
		{
			particleEmitter.Emit();
		}
	}
}
[Serializable]
public class CubicEquation : Equation
{
	public float a;

	public float b;

	public float c;

	public float d;

	public override float Evaluate(float x)
	{
		return a * x * x * x + b * x * x + c * x + d;
	}
}
[Serializable]
public abstract class Equation
{
	public abstract float Evaluate(float x);
}
[Serializable]
public class LinearEquation : Equation
{
	public float a;

	public float b;

	public override float Evaluate(float x)
	{
		return a * x + b;
	}
}
[Serializable]
public class PolynomialEquation : Equation
{
	public float[] coefficients;

	public override float Evaluate(float x)
	{
		float num = 0f;
		float num2 = 1f;
		for (int num3 = coefficients.Length - 1; num3 >= 0; num3--)
		{
			num += num2 * coefficients[num3];
			num2 *= x;
		}
		return num;
	}
}
[Serializable]
public class QuadraticEquation : Equation
{
	public float a;

	public float b;

	public float c;

	public override float Evaluate(float x)
	{
		return a * x * x + b * x + c;
	}
}
public class FollowWithOffset : MonoBehaviour
{
	public Vector3 offset;

	public Transform target;

	private void LateUpdate()
	{
		if ((bool)target)
		{
			transform.position = target.position + offset;
		}
	}
}
public class GDebug : MonoBehaviour
{
	private static GDebug s_Instance;

	public bool m_Debug = true;

	public static GDebug instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(GDebug)) as GDebug;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one GDebug in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void Start()
	{
	}

	private void Update()
	{
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
[Serializable]
public class Gradient
{
	public Color min;

	public Color max;

	public Color random => Colorx.Slerp(min, max, UnityEngine.Random.value);

	public Gradient()
	{
		min = Color.black;
		max = Color.white;
	}

	public Gradient(Color min, Color max)
	{
		this.min = min;
		this.max = max;
	}
}
public struct HSBColor
{
	public float h;

	public float s;

	public float b;

	public float a;

	public HSBColor(float h, float s, float b, float a)
	{
		this.h = h;
		this.s = s;
		this.b = b;
		this.a = a;
	}

	public HSBColor(float h, float s, float b)
	{
		this.h = h;
		this.s = s;
		this.b = b;
		a = 1f;
	}

	public HSBColor(Color col)
	{
		HSBColor hSBColor = FromColor(col);
		h = hSBColor.h;
		s = hSBColor.s;
		b = hSBColor.b;
		a = hSBColor.a;
	}

	public static HSBColor FromColor(Color color)
	{
		HSBColor result = new HSBColor(0f, 0f, 0f, color.a);
		float r = color.r;
		float g = color.g;
		float num = color.b;
		float num2 = Mathf.Max(r, Mathf.Max(g, num));
		if (num2 <= 0f)
		{
			return result;
		}
		float num3 = Mathf.Min(r, Mathf.Min(g, num));
		float num4 = num2 - num3;
		if (num2 > num3)
		{
			if (g == num2)
			{
				result.h = (num - r) / num4 * 60f + 120f;
			}
			else if (num == num2)
			{
				result.h = (r - g) / num4 * 60f + 240f;
			}
			else if (num > g)
			{
				result.h = (g - num) / num4 * 60f + 360f;
			}
			else
			{
				result.h = (g - num) / num4 * 60f;
			}
			if (result.h < 0f)
			{
				result.h += 360f;
			}
		}
		else
		{
			result.h = 0f;
		}
		result.h *= 0.0027777778f;
		result.s = num4 / num2 * 1f;
		result.b = num2;
		return result;
	}

	public static Color ToColor(HSBColor hsbColor)
	{
		float value = hsbColor.b;
		float value2 = hsbColor.b;
		float value3 = hsbColor.b;
		if (hsbColor.s != 0f)
		{
			float num = hsbColor.b;
			float num2 = hsbColor.b * hsbColor.s;
			float num3 = hsbColor.b - num2;
			float num4 = hsbColor.h * 360f;
			if (num4 < 60f)
			{
				value = num;
				value2 = num4 * num2 / 60f + num3;
				value3 = num3;
			}
			else if (num4 < 120f)
			{
				value = (0f - (num4 - 120f)) * num2 / 60f + num3;
				value2 = num;
				value3 = num3;
			}
			else if (num4 < 180f)
			{
				value = num3;
				value2 = num;
				value3 = (num4 - 120f) * num2 / 60f + num3;
			}
			else if (num4 < 240f)
			{
				value = num3;
				value2 = (0f - (num4 - 240f)) * num2 / 60f + num3;
				value3 = num;
			}
			else if (num4 < 300f)
			{
				value = (num4 - 240f) * num2 / 60f + num3;
				value2 = num3;
				value3 = num;
			}
			else if (num4 <= 360f)
			{
				value = num;
				value2 = num3;
				value3 = (0f - (num4 - 360f)) * num2 / 60f + num3;
			}
			else
			{
				value = 0f;
				value2 = 0f;
				value3 = 0f;
			}
		}
		return new Color(Mathf.Clamp01(value), Mathf.Clamp01(value2), Mathf.Clamp01(value3), hsbColor.a);
	}

	public Color ToColor()
	{
		return ToColor(this);
	}

	public override string ToString()
	{
		return "H:" + h + " S:" + s + " B:" + b;
	}

	public static HSBColor Lerp(HSBColor a, HSBColor b, float t)
	{
		float num;
		for (num = Mathf.LerpAngle(a.h * 360f, b.h * 360f, t); !(num >= 0f); num += 360f)
		{
		}
		while (!(num <= 360f))
		{
			num -= 360f;
		}
		return new HSBColor(num / 360f, Mathf.Lerp(a.s, b.s, t), Mathf.Lerp(a.b, b.b, t), Mathf.Lerp(a.a, b.a, t));
	}

	public static void Test()
	{
		HSBColor hSBColor = new HSBColor(Color.red);
		UnityEngine.Debug.Log("red: " + hSBColor);
		hSBColor = new HSBColor(Color.green);
		UnityEngine.Debug.Log("green: " + hSBColor);
		hSBColor = new HSBColor(Color.blue);
		UnityEngine.Debug.Log("blue: " + hSBColor);
		hSBColor = new HSBColor(Color.grey);
		UnityEngine.Debug.Log("grey: " + hSBColor);
		hSBColor = new HSBColor(Color.white);
		UnityEngine.Debug.Log("white: " + hSBColor);
		Color col = new Color(0.4f, 1f, 0.84f, 1f);
		hSBColor = new HSBColor(col);
		UnityEngine.Debug.Log("0.4, 1f, 0.84: " + hSBColor);
		Color col2 = new Color(0.643137f, 0.321568f, 0.329411f);
		HSBColor hsbColor = new HSBColor(col2);
		UnityEngine.Debug.Log("164,82,84   .... 0.643137f, 0.321568f, 0.329411f  :" + ToColor(hsbColor));
	}
}
public class HoldViewportPosition : MonoBehaviour
{
	private float nativeRatio = 1.6f;

	private void Start()
	{
		float num = (float)Screen.width / (float)Screen.height;
		Vector3 localPosition = transform.localPosition;
		localPosition.x -= nativeRatio - num;
		transform.localPosition = localPosition;
	}
}
public class InstantiateSetOfRandomAfterDelay : MonoBehaviour
{
	private class <Start>__147 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal InstantiateSetOfRandomAfterDelay <>THIS;

		internal int <147:amountPicked>;

		internal float <398:chosedelay>;

		internal int <399:i>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__147(InstantiateSetOfRandomAfterDelay @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<147:amountPicked> = (int)<>THIS.amount.random;
					<>THIS.prefabPicked = <>THIS.prefabs[UnityEngine.Random.Range(0, <>THIS.prefabs.Length)];
					<398:chosedelay> = <>THIS.delay.random;
					<>THIS.theLight = GameObject.FindWithTag("FireworkLight");
					for (<399:i> = 0; <399:i> < <147:amountPicked>; <399:i>++)
					{
						if (<>THIS.allAtOnce)
						{
							<>THIS.Invoke("MakeInstantiation", <398:chosedelay>);
						}
						else
						{
							<>THIS.Invoke("MakeInstantiation", <>THIS.delay.random);
						}
					}
					$current = new WaitForSeconds(<>THIS.delay.random);
					$PC = 1;
					return true;
				case 1:
					if (<>THIS.broadcastToggleOffEffect)
					{
						<>THIS.gameObject.BroadcastMessage("Toggle", false);
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Range delay;

	public Range amount;

	public GameObject[] prefabs;

	public bool broadcastToggleOffEffect;

	public bool allAtOnce;

	public bool triggerLight;

	private GameObject prefabPicked;

	private GameObject theLight;

	private IEnumerator Start()
	{
		return new <Start>__147(this, initialized: false);
	}

	private void MakeInstantiation()
	{
		UnityEngine.Object.Instantiate(prefabPicked, transform.position, transform.rotation);
		if (triggerLight && theLight != null)
		{
			theLight.SendMessage("Flash");
		}
	}
}
public class JawsCamera : MonoBehaviour
{
	private enum State
	{
		reverting = 3,
		original = 0,
		jawed = 2,
		jawing = 1
	}

	private class <StartJaws>__148 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal JawsCamera <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <StartJaws>__148(JawsCamera @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.startPosition = <>THIS.transform.position;
					<>THIS.endPosition = <>THIS.transform.position + (<>THIS.target.position - <>THIS.transform.position).normalized * <>THIS.effectAmount;
					<>THIS.timer = <>THIS.effectLength;
					<>THIS.startFOV = <>THIS.camera.fieldOfView;
					<>THIS.endFOV = <>THIS.startFOV * ((<>THIS.startPosition - <>THIS.target.position).magnitude / (<>THIS.endPosition - <>THIS.target.position).magnitude);
					<>THIS.state = 1;
					goto case 1;
				case 1:
					if (!(<>THIS.timer <= 0f))
					{
						<>THIS.timer -= Time.deltaTime;
						<>THIS.transform.position = Vector3.Lerp(<>THIS.startPosition, <>THIS.endPosition, 1f - <>THIS.timer / <>THIS.effectLength);
						<>THIS.camera.fieldOfView = Mathf.Lerp(<>THIS.startFOV, <>THIS.endFOV, 1f - <>THIS.timer / <>THIS.effectLength);
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.state = 2;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <RevertJaws>__149 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal JawsCamera <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <RevertJaws>__149(JawsCamera @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = 0;
					$PC = 1;
					return true;
				case 1:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Transform target;

	public float effectLength = 5f;

	public float effectAmount = 20f;

	private Vector3 startPosition;

	private Vector3 endPosition;

	private float timer;

	private float startFOV;

	private float endFOV;

	private int state;

	private IEnumerator StartJaws()
	{
		return new <StartJaws>__148(this, initialized: false);
	}

	private IEnumerator RevertJaws()
	{
		return new <RevertJaws>__149(this, initialized: false);
	}

	private void Start()
	{
		StartCoroutine("StartJaws");
	}
}
public class LoadSceneAfterPauseOrClick : MonoBehaviour
{
	public float timeToWait = 2f;

	public string levelToLoad;

	public bool overridePauseWithClick = true;

	private float counter;

	private void Start()
	{
		counter = timeToWait;
	}

	private void Update()
	{
		counter -= Time.deltaTime;
		if (Input.GetMouseButtonDown(0) || counter <= 0f)
		{
			UnityEngine.Debug.Log("Loading scene:" + levelToLoad);
			Application.LoadLevel(levelToLoad);
		}
	}
}
public class Mathfx
{
	public static float Hermite(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, value * value * (3f - 2f * value));
	}

	public static float Sinerp(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, Mathf.Sin(value * (float)Math.PI * 0.5f));
	}

	public static float Berp(float start, float end, float value)
	{
		value = Mathf.Clamp01(value);
		value = (Mathf.Sin(value * (float)Math.PI * (0.2f + 2.5f * value * value * value)) * Mathf.Pow(1f - value, 2.2f) + value) * (1f + 1.2f * (1f - value));
		return start + (end - start) * value;
	}

	public static float Lerp(float start, float end, float value)
	{
		return (1f - value) * start + value * end;
	}
}
[RequireComponent(typeof(Camera))]
public class OverrideMaterialsWithRenderTexture : MonoBehaviour
{
	private RenderTexture renderTexture;

	public Material[] materialsToAlter;

	public string textureNameToOverride = "_MainTex";

	public bool constrainToPowerOfTwo = true;

	private void Start()
	{
		renderTexture = new RenderTexture(Screen.width / 4, Screen.height / 4, 32);
		renderTexture.isPowerOfTwo = constrainToPowerOfTwo;
		camera.targetTexture = renderTexture;
		camera.depth = -10f;
		Material[] array = materialsToAlter;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			Material material = array[i];
			material.SetTexture(textureNameToOverride, renderTexture);
		}
	}
}
public class PersistantTransform : MonoBehaviour
{
	public enum PropertiesEnumeration
	{
		rotationAndScale = 5,
		scale = 2,
		positionAndRotation = 3,
		rotation = 1,
		positionAndScale = 4,
		positionAndRotationAndScale = 6,
		position = 0
	}

	public PropertiesEnumeration propertiesToMakePersistant;

	public int uniqueID;

	public string preferencePrefix;

	private void Reset()
	{
		uniqueID = GetInstanceID();
		preferencePrefix = GameNameManager.instance.gameName;
	}

	private void Start()
	{
		switch (propertiesToMakePersistant)
		{
		case PropertiesEnumeration.position:
			LoadPosition();
			break;
		case PropertiesEnumeration.rotation:
			LoadRotation();
			break;
		case PropertiesEnumeration.scale:
			LoadScale();
			break;
		case PropertiesEnumeration.positionAndRotation:
			LoadPosition();
			LoadRotation();
			break;
		case PropertiesEnumeration.positionAndScale:
			LoadPosition();
			LoadScale();
			break;
		case PropertiesEnumeration.rotationAndScale:
			LoadRotation();
			LoadScale();
			break;
		case PropertiesEnumeration.positionAndRotationAndScale:
			LoadPosition();
			LoadRotation();
			LoadScale();
			break;
		}
	}

	private void OnDisable()
	{
		switch (propertiesToMakePersistant)
		{
		case PropertiesEnumeration.position:
			SavePosition();
			break;
		case PropertiesEnumeration.rotation:
			SaveRotation();
			break;
		case PropertiesEnumeration.scale:
			SaveScale();
			break;
		case PropertiesEnumeration.positionAndRotation:
			SavePosition();
			SaveRotation();
			break;
		case PropertiesEnumeration.positionAndScale:
			SavePosition();
			SaveScale();
			break;
		case PropertiesEnumeration.rotationAndScale:
			SaveRotation();
			SaveScale();
			break;
		case PropertiesEnumeration.positionAndRotationAndScale:
			SavePosition();
			SaveRotation();
			SaveScale();
			break;
		}
	}

	private void LoadPosition()
	{
		Vector3 position = transform.position;
		position.x = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedPositionX", transform.position.x);
		position.y = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedPositionY", transform.position.y);
		position.z = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedPositionZ", transform.position.z);
		transform.position = position;
	}

	private void LoadRotation()
	{
		Quaternion rotation = transform.rotation;
		rotation.x = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedRotationX", transform.rotation.x);
		rotation.y = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedRotationY", transform.rotation.y);
		rotation.z = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedRotationZ", transform.rotation.z);
		rotation.w = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedRotationW", transform.rotation.w);
		transform.rotation = rotation;
	}

	private void LoadScale()
	{
		Vector3 localScale = transform.localScale;
		localScale.x = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedLocalScaleX", transform.localScale.x);
		localScale.y = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedLocalScaleY", transform.localScale.y);
		localScale.z = PlayerPrefs.GetFloat(preferencePrefix + uniqueID + "SerializedLocalScaleZ", transform.localScale.z);
		transform.localScale = localScale;
	}

	private void SavePosition()
	{
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedPositionX", transform.position.x);
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedPositionY", transform.position.y);
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedPositionZ", transform.position.z);
	}

	private void SaveRotation()
	{
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedRotationX", transform.rotation.x);
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedRotationY", transform.rotation.y);
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedRotationZ", transform.rotation.z);
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedRotationW", transform.rotation.w);
	}

	private void SaveScale()
	{
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedLocalScaleX", transform.localScale.x);
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedLocalScaleY", transform.localScale.y);
		PlayerPrefs.SetFloat(preferencePrefix + uniqueID + "SerializedLocalScaleZ", transform.localScale.z);
	}
}
public class Quaternionx
{
	public static Quaternion Sinerp(Quaternion start, Quaternion end, float value)
	{
		return Quaternion.Slerp(start, end, Mathfx.Sinerp(0f, 1f, value));
	}

	public static Quaternion Hermite(Quaternion start, Quaternion end, float value)
	{
		return Quaternion.Slerp(start, end, Mathfx.Hermite(0f, 1f, value));
	}
}
[Serializable]
public class Range
{
	public float min;

	public float max;

	public float random => UnityEngine.Random.Range(min, max);

	public Range()
	{
		min = 0f;
		max = 1f;
	}

	public Range(float min, float max)
	{
		this.min = min;
		this.max = max;
	}
}
public class ReplaceGUITextUnderWindows : MonoBehaviour
{
	public string newText = "";

	private void Start()
	{
		if (Application.platform == RuntimePlatform.WindowsPlayer)
		{
			guiText.text = newText;
		}
	}
}
public class Stringx
{
	public static string FormatString(string s, int lineLength)
	{
		char[] separator = new char[1] { ' ' };
		string[] array = s.Split(separator);
		string text = "";
		int num = 0;
		string[] array2 = array;
		int num2 = array2.Length;
		for (int i = 0; i < num2; i++)
		{
			string text2 = array2[i];
			if (num + text2.Length + 1 <= lineLength)
			{
				text = string.Concat(text, " " + text2);
				num += text2.Length + 1;
			}
			else
			{
				text = string.Concat(text, "\n" + text2);
				num = text2.Length;
			}
		}
		return text.Remove(0, 1);
	}
}
public class Timer
{
	private DateTime startTime;

	public Timer()
	{
		Reset();
	}

	public void Reset()
	{
		startTime = DateTime.Now;
	}

	public float ElapsedSeconds()
	{
		return (float)DateTime.Now.Subtract(startTime).Ticks / 10000000f;
	}

	public long ElapsedTicks()
	{
		return DateTime.Now.Subtract(startTime).Ticks;
	}
}
public class Timex
{
	public static string FormatTime(float time)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		while (!(time <= 3600f))
		{
			num++;
			time -= 3600f;
		}
		while (!(time <= 60f))
		{
			num2++;
			time -= 60f;
		}
		num3 = (int)time;
		string text = "" + num;
		while (text.Length < 2)
		{
			text = "0" + text;
		}
		string text2 = "" + num2;
		while (text2.Length < 2)
		{
			text2 = "0" + text2;
		}
		string text3 = "" + num3;
		while (text3.Length < 2)
		{
			text3 = "0" + text3;
		}
		return text + ":" + text2 + ":" + text3;
	}
}
public class Transformx
{
	public static Vector3 GetWorldScale(Transform transform)
	{
		Vector3 vector = transform.localScale;
		Transform parent = transform.parent;
		while (parent != null)
		{
			vector = Vector3.Scale(vector, parent.localScale);
			parent = parent.parent;
		}
		return vector;
	}
}
public class UnparentAtStart : MonoBehaviour
{
	private void Start()
	{
		transform.parent = null;
		UnityEngine.Object.Destroy(this);
	}
}
public class Vector3x
{
	public static Vector3 Sinerp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Mathfx.Sinerp(start.x, end.x, value), Mathfx.Sinerp(start.y, end.y, value), Mathfx.Sinerp(start.z, end.z, value));
	}

	public static Vector3 Hermite(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Mathfx.Hermite(start.x, end.x, value), Mathfx.Hermite(start.y, end.y, value), Mathfx.Hermite(start.z, end.z, value));
	}

	public static Vector3 Berp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Mathfx.Berp(start.x, end.x, value), Mathfx.Berp(start.y, end.y, value), Mathfx.Berp(start.z, end.z, value));
	}

	public static Vector3 Inverse(Vector3 a)
	{
		return new Vector3(1f / a.x, 1f / a.y, 1f / a.z);
	}
}
public class AddConstantForce : MonoBehaviour
{
	public enum Space
	{
		LocalSpace,
		WorldSpace
	}

	public Space space = Space.WorldSpace;

	public Vector3 force;

	public ForceMode mode;

	private void FixedUpdate()
	{
		switch (space)
		{
		case Space.LocalSpace:
			rigidbody.AddRelativeForce(force, mode);
			break;
		case Space.WorldSpace:
			rigidbody.AddForce(force, mode);
			break;
		}
	}
}
public class ConstantRotation : MonoBehaviour
{
	public Vector3 rotVector;

	public float magnitude;

	public float directionRandomizationAmount;

	public ConstantRotation()
	{
		ref Vector3 reference = ref rotVector;
		reference = new Vector3(1f, 0f, 0f);
		magnitude = 0.01f;
		base..ctor();
	}

	private void Start()
	{
		if (directionRandomizationAmount != 0f)
		{
			Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
			rotVector = Vector3.Lerp(rotVector, onUnitSphere, directionRandomizationAmount);
		}
	}

	private void Update()
	{
		transform.Rotate(rotVector * (magnitude * Time.deltaTime));
	}
}
public class ConstantRotationIncreaseOnClick : MonoBehaviour
{
	private class <Start>__150 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ConstantRotationIncreaseOnClick <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__150(ConstantRotationIncreaseOnClick @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.delayUntilEnabled);
					$PC = 1;
					return true;
				case 1:
					<>THIS.canClick = true;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <OnMouseDown>__151 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ConstantRotationIncreaseOnClick <>THIS;

		internal ConstantRotation <400:cr>;

		internal float <401:timer>;

		internal float <402:amountIncreased>;

		internal float <403:amount>;

		internal float <404:amount>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <OnMouseDown>__151(ConstantRotationIncreaseOnClick @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (!<>THIS.canClick)
					{
						$PC = -1;
						goto default;
					}
					if (<>THIS.soundsPlaying < 3)
					{
						AudioSourcex.PlayCrumbAtTransform(<>THIS.sound, Camera.main.transform);
						<>THIS.soundsPlaying++;
					}
					<400:cr> = <>THIS.GetComponent(typeof(ConstantRotation)) as ConstantRotation;
					<401:timer> = 0f;
					<402:amountIncreased> = 0f;
					goto case 1;
				case 1:
					if (!(<401:timer> >= <>THIS.increaseLength))
					{
						<403:amount> = Time.deltaTime * <>THIS.increaseAmount / <>THIS.increaseLength;
						<402:amountIncreased> += <403:amount>;
						<400:cr>.magnitude += <403:amount>;
						<401:timer> += Time.deltaTime;
						if (<400:cr>.magnitude > <>THIS.wheeThreshold && !<>THIS.audio.isPlaying)
						{
							<>THIS.audio.Play();
						}
						$current = 0;
						$PC = 1;
						break;
					}
					goto case 2;
				case 2:
					if (!(<402:amountIncreased> <= 0f))
					{
						<404:amount> = Time.deltaTime * <>THIS.increaseAmount / <>THIS.increaseLength;
						<402:amountIncreased> -= <404:amount>;
						<400:cr>.magnitude -= <404:amount>;
						if (<402:amountIncreased> < 0f)
						{
							<400:cr>.magnitude -= <402:amountIncreased>;
						}
						<401:timer> += Time.deltaTime;
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.soundsPlaying--;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public float increaseAmount = 20f;

	public float increaseLength = 2f;

	public AudioCrumb sound;

	public float wheeThreshold = 200f;

	public float delayUntilEnabled = 10f;

	private bool canClick;

	private int soundsPlaying;

	private IEnumerator Start()
	{
		return new <Start>__150(this, initialized: false);
	}

	private IEnumerator OnMouseDown()
	{
		return new <OnMouseDown>__151(this, initialized: false);
	}
}
public class FlyAudioTrigger : MonoBehaviour
{
	public enum Triggers
	{
		OnFlyInAndOut = 2,
		OnFlyIn = 0,
		OnFlyOut = 1
	}

	private class <Fly>__152 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FlyAudioTrigger <>THIS;

		internal bool <p:flyIn>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Fly>__152(FlyAudioTrigger @this, bool initialized, bool flyIn)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:flyIn> = flyIn;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					Triggers trigger = <>THIS.trigger;
					if (trigger != Triggers.OnFlyIn)
					{
						if (trigger == Triggers.OnFlyOut && <p:flyIn>)
						{
							$PC = -1;
							break;
						}
					}
					else if (!<p:flyIn>)
					{
						$PC = -1;
						break;
					}
					if (<>THIS.delayUntilPlay > 0f)
					{
						$current = new WaitForSeconds(<>THIS.delayUntilPlay);
						$PC = 1;
						return true;
					}
					goto case 1;
				}
				case 1:
					AudioSourcex.PlayClipAtTransform(<>THIS.clip, Camera.main.transform, <>THIS.volume + UnityEngine.Random.Range((0f - <>THIS.volumeRandomness) / 2f, <>THIS.volumeRandomness / 2f));
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Triggers trigger;

	public float delayUntilPlay;

	public AudioClip clip;

	public float volume = 0.5f;

	public float volumeRandomness = 0.05f;

	private IEnumerator Fly(bool flyIn)
	{
		return new <Fly>__152(this, initialized: false, flyIn);
	}
}
[Serializable]
public class Location
{
	public Vector3 position;

	public Quaternion rotation;

	public Location()
	{
	}

	public Location(Vector3 position, Quaternion rotation)
	{
		this.position = position;
		this.rotation = rotation;
	}
}
[Serializable]
public class Trip
{
	private int start;

	private int destination;

	public Trip(int startLocationIndex, int destinationLocationIndex)
	{
		start = startLocationIndex;
		destination = destinationLocationIndex;
	}
}
public class FlyInAndOut : MonoBehaviour
{
	public enum InterpolationType
	{
		Berp = 3,
		Hermite = 2,
		Sinusoidal = 1,
		Linear = 0
	}

	private class <Fly>__153 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal FlyInAndOut <>THIS;

		internal bool <p:flyIn>;

		internal Vector3 <405:targetPosition>;

		internal float <406:startTime>;

		internal Vector3 <407:startPosition>;

		internal Quaternion <407:startRotation>;

		internal Quaternion <408:targetRotation>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Fly>__153(FlyInAndOut @this, bool initialized, bool flyIn)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:flyIn> = flyIn;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.m_IsFlying = true;
					$current = new WaitForSeconds(<>THIS.m_DelayToStartTravelingAfterMessageReceived);
					$PC = 1;
					break;
				case 1:
					<405:targetPosition> = ((!<p:flyIn>) ? <>THIS.m_OutPosition : <>THIS.m_InPosition);
					<406:startTime> = Time.time;
					<407:startPosition> = ((!<p:flyIn>) ? <>THIS.m_InPosition : <>THIS.m_OutPosition);
					<407:startRotation> = ((!<p:flyIn>) ? <>THIS.m_InRotation : <>THIS.m_OutRotation);
					<408:targetRotation> = ((!<p:flyIn>) ? <>THIS.m_OutRotation : <>THIS.m_InRotation);
					<>THIS.realTravelTime = <>THIS.m_TravelTime;
					goto case 2;
				case 2:
					if (!(Time.time >= <406:startTime> + <>THIS.realTravelTime))
					{
						switch (<>THIS.m_InterpolationType)
						{
						case InterpolationType.Linear:
							if (<>THIS.worldSpace)
							{
								<>THIS.transform.position = Vector3.Lerp(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.rotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
							}
							else
							{
								<>THIS.transform.localPosition = Vector3.Lerp(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.localRotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
							}
							break;
						case InterpolationType.Sinusoidal:
							if (<>THIS.worldSpace)
							{
								<>THIS.transform.position = Sinerp(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.rotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, Sinerp(0f, 1f, (Time.time - <406:startTime>) / <>THIS.realTravelTime));
							}
							else
							{
								<>THIS.transform.localPosition = Sinerp(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.localRotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, Sinerp(0f, 1f, (Time.time - <406:startTime>) / <>THIS.realTravelTime));
							}
							break;
						case InterpolationType.Hermite:
							if (<>THIS.worldSpace)
							{
								<>THIS.transform.position = Hermite(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.rotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, Hermite(0f, 1f, (Time.time - <406:startTime>) / <>THIS.realTravelTime));
							}
							else
							{
								<>THIS.transform.localPosition = Hermite(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.localRotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, Hermite(0f, 1f, (Time.time - <406:startTime>) / <>THIS.realTravelTime));
							}
							break;
						case InterpolationType.Berp:
							if (<>THIS.worldSpace)
							{
								<>THIS.transform.position = Berp(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.rotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, Berp(0f, 1f, (Time.time - <406:startTime>) / <>THIS.realTravelTime));
							}
							else
							{
								<>THIS.transform.localPosition = Berp(<407:startPosition>, <405:targetPosition>, (Time.time - <406:startTime>) / <>THIS.realTravelTime);
								<>THIS.transform.localRotation = Quaternion.Slerp(<407:startRotation>, <408:targetRotation>, Berp(0f, 1f, (Time.time - <406:startTime>) / <>THIS.realTravelTime));
							}
							break;
						}
						if (<>THIS.messageToBroadcastWhileUpdating != "")
						{
							<>THIS.gameObject.BroadcastMessage(<>THIS.messageToBroadcastWhileUpdating);
						}
						$current = 0;
						$PC = 2;
						break;
					}
					if (<>THIS.worldSpace)
					{
						<>THIS.transform.position = <405:targetPosition>;
						<>THIS.transform.rotation = <408:targetRotation>;
					}
					else
					{
						<>THIS.transform.localPosition = <405:targetPosition>;
						<>THIS.transform.localRotation = <408:targetRotation>;
					}
					if (<>THIS.messageToBroadcastWhileUpdating != "")
					{
						<>THIS.gameObject.BroadcastMessage(<>THIS.messageToBroadcastWhileUpdating);
					}
					if (<>THIS.playAudio && <>THIS.audio != null)
					{
						<>THIS.audio.Play();
					}
					<>THIS.m_IsFlying = false;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public Vector3 m_InPosition;

	public Vector3 m_OutPosition;

	public Quaternion m_InRotation;

	public Quaternion m_OutRotation;

	public bool worldSpace = true;

	public float m_TravelTime = 0.5f;

	public float m_DelayToStartTravelingAfterMessageReceived = 0.1f;

	public bool m_StartWithInPosition;

	public InterpolationType m_InterpolationType = InterpolationType.Sinusoidal;

	public string messageToBroadcastWhileUpdating;

	public bool m_IsFlying;

	public Vector3 Ratio16To10Offset;

	public bool playAudio = true;

	public bool canSkip = true;

	private float realTravelTime;

	private void Start()
	{
		float num = (float)Screen.width / (float)Screen.height;
		m_InPosition += Ratio16To10Offset * 3.7453184f * (num - 1.333f);
		if (worldSpace)
		{
			transform.position = ((!m_StartWithInPosition) ? m_OutPosition : m_InPosition);
			transform.rotation = ((!m_StartWithInPosition) ? m_OutRotation : m_InRotation);
		}
		else
		{
			transform.localPosition = ((!m_StartWithInPosition) ? m_OutPosition : m_InPosition);
			transform.localRotation = ((!m_StartWithInPosition) ? m_OutRotation : m_InRotation);
		}
		realTravelTime = m_TravelTime;
		if (messageToBroadcastWhileUpdating != "")
		{
			gameObject.BroadcastMessage(messageToBroadcastWhileUpdating);
		}
	}

	private IEnumerator Fly(bool flyIn)
	{
		return new <Fly>__153(this, initialized: false, flyIn);
	}

	private void Update()
	{
		if (m_IsFlying && canSkip && (Input.anyKeyDown || Input.GetMouseButtonDown(0)))
		{
			realTravelTime = 0.5f;
		}
	}

	private void Reset()
	{
		if (worldSpace)
		{
			m_InPosition = transform.position;
			m_InRotation = transform.rotation;
		}
		else
		{
			m_InPosition = transform.localPosition;
			m_InRotation = transform.localRotation;
		}
	}

	[ContextMenu("Set In Position and Rotation to Current")]
	private void SetIn()
	{
		if (worldSpace)
		{
			m_InPosition = transform.position;
			m_InRotation = transform.rotation;
		}
		else
		{
			m_InPosition = transform.localPosition;
			m_InRotation = transform.localRotation;
		}
	}

	[ContextMenu("Set Out Position and Rotation to Current")]
	private void SetOut()
	{
		if (worldSpace)
		{
			m_OutPosition = transform.position;
			m_OutRotation = transform.rotation;
		}
		else
		{
			m_OutPosition = transform.localPosition;
			m_OutRotation = transform.localRotation;
		}
	}

	private static Vector3 Sinerp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Sinerp(start.x, end.x, value), Sinerp(start.y, end.y, value), Sinerp(start.z, end.z, value));
	}

	private static Vector3 Hermite(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Hermite(start.x, end.x, value), Hermite(start.y, end.y, value), Hermite(start.z, end.z, value));
	}

	private static Vector3 Berp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Berp(start.x, end.x, value), Berp(start.y, end.y, value), Berp(start.z, end.z, value));
	}

	private static float Sinerp(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, Mathf.Sin(value * (float)Math.PI * 0.5f));
	}

	private static float Hermite(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, value * value * (3f - 2f * value));
	}

	private static float Berp(float start, float end, float value)
	{
		value = Mathf.Clamp01(value);
		value = (Mathf.Sin(value * (float)Math.PI * (0.2f + 2.5f * value * value * value)) * Mathf.Pow(1f - value, 2.2f) + value) * (1f + 1.2f * (1f - value));
		return start + (end - start) * value;
	}
}
[RequireComponent(typeof(Rigidbody))]
public class InitialVelocity : MonoBehaviour
{
	public Vector3 initialVelocity;

	public Vector3 initialAngularVelocity;

	public bool worldSpace;

	public float translationalMagnitudeRandomizationPercentage;

	public float angularMagnitudeRandomizationPercentage;

	private void Start()
	{
		if (worldSpace)
		{
			rigidbody.velocity = initialVelocity;
			rigidbody.angularVelocity = initialAngularVelocity;
		}
		else
		{
			rigidbody.velocity = transform.TransformDirection(initialVelocity);
			rigidbody.angularVelocity = transform.TransformDirection(initialAngularVelocity);
		}
		if (translationalMagnitudeRandomizationPercentage != 0f)
		{
			float magnitude = rigidbody.velocity.magnitude;
			float num = magnitude * (translationalMagnitudeRandomizationPercentage / 100f);
			num = UnityEngine.Random.Range(0f - num, num);
			rigidbody.velocity = rigidbody.velocity.normalized * (magnitude + num);
		}
		if (angularMagnitudeRandomizationPercentage != 0f)
		{
			float magnitude2 = rigidbody.angularVelocity.magnitude;
			float num2 = magnitude2 * (translationalMagnitudeRandomizationPercentage / 100f);
			num2 = UnityEngine.Random.Range(0f - num2, num2);
			rigidbody.angularVelocity = rigidbody.angularVelocity.normalized * (magnitude2 + num2);
		}
		UnityEngine.Object.Destroy(this);
	}
}
public struct MovementData(string startMarkerName, string goalMarkerName, float travelTime, InterpolationType style, float delayToStart, bool worldSpace, bool skippable)
{
	public string startMarkerName = startMarkerName;

	public string goalMarkerName = goalMarkerName;

	public float travelTime = travelTime;

	public InterpolationType style = style;

	public float delayToStart = delayToStart;

	public bool worldSpace = worldSpace;

	public bool skippable = skippable;
}
public class InterpolatedMovement : MonoBehaviour
{
	private class <MoveTo>__154 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal InterpolatedMovement <>THIS;

		internal string <154:startMarkerName>;

		internal MovementData <p:data>;

		internal string <409:goalMarkerName>;

		internal float <410:travelTime>;

		internal InterpolationType <411:style>;

		internal float <412:delayToStart>;

		internal bool <413:worldSpace>;

		internal bool <414:skippable>;

		internal bool <415:skipped>;

		internal Transform <416:goalTransform>;

		internal Transform <417:startTransform>;

		internal Vector3 <418:startPosition>;

		internal Vector3 <419:startScale>;

		internal Quaternion <420:startRotation>;

		internal Vector3 <421:goalPosition>;

		internal Vector3 <422:goalScale>;

		internal Quaternion <423:goalRotation>;

		internal float <424:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MoveTo>__154(InterpolatedMovement @this, bool initialized, MovementData data)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:data> = data;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<154:startMarkerName> = <p:data>.startMarkerName;
					<409:goalMarkerName> = <p:data>.goalMarkerName;
					<410:travelTime> = <p:data>.travelTime;
					<411:style> = <p:data>.style;
					<412:delayToStart> = <p:data>.delayToStart;
					<413:worldSpace> = <p:data>.worldSpace;
					<414:skippable> = <p:data>.skippable;
					<415:skipped> = false;
					<>THIS.moving = true;
					<416:goalTransform> = <>THIS.sourceTransform.Find(<409:goalMarkerName>);
					if (!<416:goalTransform>)
					{
						UnityEngine.Debug.Log(<>THIS.gameObject.name + " can't move to " + <409:goalMarkerName> + " with container " + <>THIS.sourceTransform.name);
						$PC = -1;
						goto default;
					}
					<417:startTransform> = <>THIS.sourceTransform.Find(<154:startMarkerName>);
					if (<412:delayToStart> > 0f)
					{
						$current = new WaitForSeconds(<412:delayToStart>);
						$PC = 1;
						break;
					}
					goto case 1;
				case 1:
					<418:startPosition> = <>THIS.transform.localPosition;
					<419:startScale> = <>THIS.transform.localScale;
					<420:startRotation> = <>THIS.transform.localRotation;
					if (<417:startTransform> != null)
					{
						<418:startPosition> = <417:startTransform>.localPosition;
						<419:startScale> = <417:startTransform>.localScale;
						<420:startRotation> = <417:startTransform>.localRotation;
					}
					<421:goalPosition> = <416:goalTransform>.localPosition;
					<422:goalScale> = <416:goalTransform>.localScale;
					<423:goalRotation> = <416:goalTransform>.localRotation;
					<424:timer> = 0f;
					goto case 2;
				case 2:
					if (<424:timer> < <410:travelTime> && !<415:skipped>)
					{
						switch (<411:style>)
						{
						case InterpolationType.Linear:
							if (<413:worldSpace>)
							{
								<>THIS.transform.position = Vector3.Lerp(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.rotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, <424:timer> / <410:travelTime>);
								<>THIS.transform.localScale = Vector3.Lerp(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							else
							{
								<>THIS.transform.localPosition = Vector3.Lerp(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.localRotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, <424:timer> / <410:travelTime>);
								<>THIS.transform.localScale = Vector3.Lerp(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							break;
						case InterpolationType.Sinusoidal:
							if (<413:worldSpace>)
							{
								<>THIS.transform.position = Sinerp(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.rotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, Sinerp(0f, 1f, <424:timer> / <410:travelTime>));
								<>THIS.transform.localScale = Sinerp(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							else
							{
								<>THIS.transform.localPosition = Sinerp(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.localRotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, Sinerp(0f, 1f, <424:timer> / <410:travelTime>));
								<>THIS.transform.localScale = Sinerp(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							break;
						case InterpolationType.Hermite:
							if (<413:worldSpace>)
							{
								<>THIS.transform.position = Hermite(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.rotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, Hermite(0f, 1f, <424:timer> / <410:travelTime>));
								<>THIS.transform.localScale = Hermite(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							else
							{
								<>THIS.transform.localPosition = Hermite(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.localRotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, Hermite(0f, 1f, <424:timer> / <410:travelTime>));
								<>THIS.transform.localScale = Hermite(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							break;
						case InterpolationType.Berp:
							if (<413:worldSpace>)
							{
								<>THIS.transform.position = Berp(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.rotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, Berp(0f, 1f, <424:timer> / <410:travelTime>));
								<>THIS.transform.localScale = Berp(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							else
							{
								<>THIS.transform.localPosition = Berp(<418:startPosition>, <421:goalPosition>, <424:timer> / <410:travelTime>);
								<>THIS.transform.localRotation = Quaternion.Slerp(<420:startRotation>, <423:goalRotation>, Berp(0f, 1f, <424:timer> / <410:travelTime>));
								<>THIS.transform.localScale = Berp(<419:startScale>, <422:goalScale>, <424:timer> / <410:travelTime>);
							}
							break;
						}
						<424:timer> += Time.deltaTime;
						if (<414:skippable> && (Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)))
						{
							<415:skipped> = true;
						}
						$current = 0;
						$PC = 2;
						break;
					}
					if (<413:worldSpace>)
					{
						<>THIS.transform.position = <421:goalPosition>;
						<>THIS.transform.rotation = <423:goalRotation>;
						<>THIS.transform.localScale = <422:goalScale>;
					}
					else
					{
						<>THIS.transform.localPosition = <421:goalPosition>;
						<>THIS.transform.localRotation = <423:goalRotation>;
						<>THIS.transform.localScale = <422:goalScale>;
					}
					<>THIS.moving = false;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public Transform sourceTransform;

	private bool moving;

	public bool Moving => moving;

	private IEnumerator MoveTo(MovementData data)
	{
		return new <MoveTo>__154(this, initialized: false, data);
	}

	private static Vector3 Sinerp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Sinerp(start.x, end.x, value), Sinerp(start.y, end.y, value), Sinerp(start.z, end.z, value));
	}

	private static Vector3 Hermite(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Hermite(start.x, end.x, value), Hermite(start.y, end.y, value), Hermite(start.z, end.z, value));
	}

	private static Vector3 Berp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Berp(start.x, end.x, value), Berp(start.y, end.y, value), Berp(start.z, end.z, value));
	}

	private static float Sinerp(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, Mathf.Sin(value * (float)Math.PI * 0.5f));
	}

	private static float Hermite(float start, float end, float value)
	{
		return Mathf.Lerp(start, end, value * value * (3f - 2f * value));
	}

	private static float Berp(float start, float end, float value)
	{
		value = Mathf.Clamp01(value);
		value = (Mathf.Sin(value * (float)Math.PI * (0.2f + 2.5f * value * value * value)) * Mathf.Pow(1f - value, 2.2f) + value) * (1f + 1.2f * (1f - value));
		return start + (end - start) * value;
	}
}
public class InterpolatedMovementMessager : MonoBehaviour
{
	public enum EventType
	{
		AtMiddle = 1,
		AtEnd = 2,
		AtBeginning = 0
	}

	private class <MoveTo>__155 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal InterpolatedMovementMessager <>THIS;

		internal string <155:goalMarkerName>;

		internal MovementData <p:data>;

		internal float <425:travelTime>;

		internal float <426:delayToStart>;

		internal bool <427:skippable>;

		internal bool <428:skipped>;

		internal float <429:timer>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <MoveTo>__155(InterpolatedMovementMessager @this, bool initialized, MovementData data)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:data> = data;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<155:goalMarkerName> = <p:data>.goalMarkerName;
					<425:travelTime> = <p:data>.travelTime;
					<426:delayToStart> = <p:data>.delayToStart;
					<427:skippable> = <p:data>.skippable;
					<428:skipped> = false;
					if (<155:goalMarkerName> != <>THIS.whenMovingToMarker)
					{
						goto IL_0209;
					}
					if (<155:goalMarkerName> != <>THIS.whenMovingToMarker)
					{
						UnityEngine.Debug.Log("Error!");
					}
					if (<426:delayToStart> > 0f)
					{
						$current = new WaitForSeconds(<426:delayToStart>);
						$PC = 1;
						break;
					}
					goto case 1;
				case 1:
					if (<>THIS.when == EventType.AtBeginning)
					{
						<>THIS.messageThisObject.SendMessage(<>THIS.withMessage, <>THIS.gameObject);
						goto IL_0209;
					}
					<429:timer> = 0f;
					goto case 2;
				case 2:
					if (<429:timer> < <425:travelTime> && !<428:skipped>)
					{
						if (<>THIS.when != EventType.AtMiddle || !(<429:timer> > <425:travelTime> / 2f))
						{
							<429:timer> += Time.deltaTime;
							if (<427:skippable> && (Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)))
							{
								<428:skipped> = true;
							}
							$current = 0;
							$PC = 2;
							break;
						}
						<>THIS.messageThisObject.SendMessage(<>THIS.withMessage, <>THIS.gameObject);
					}
					else
					{
						<>THIS.messageThisObject.SendMessage(<>THIS.withMessage, <>THIS.gameObject);
					}
					goto IL_0209;
				default:
					{
						return false;
					}
					IL_0209:
					$PC = -1;
					goto default;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public string whenMovingToMarker = "";

	public GameObject messageThisObject;

	public bool messageManagersObject;

	public EventType when;

	public string withMessage = "";

	private void Awake()
	{
		if (messageManagersObject)
		{
			messageThisObject = GameObject.Find("*Managers");
		}
	}

	private IEnumerator MoveTo(MovementData data)
	{
		return new <MoveTo>__155(this, initialized: false, data);
	}

	private void Reset()
	{
		messageThisObject = gameObject;
	}
}
public class Jitter : MonoBehaviour
{
	private class <AutoUpdate>__156 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Jitter <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <AutoUpdate>__156(Jitter @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					<>THIS.UpdateBasePosition();
					$current = 0;
					$PC = 1;
					return true;
				default:
					return false;
				}
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public float speed = 1f;

	public Vector3 range;

	public bool autoUpdate;

	public Vector3 position;

	public Jitter()
	{
		ref Vector3 reference = ref range;
		reference = new Vector3(1f, 1f, 1f);
		base..ctor();
	}

	private void Start()
	{
		UpdateBasePosition();
		if (autoUpdate)
		{
			StartCoroutine("AutoUpdate");
		}
	}

	public void UpdateBasePosition()
	{
		position = transform.position;
	}

	private IEnumerator AutoUpdate()
	{
		return new <AutoUpdate>__156(this, initialized: false);
	}

	public void UpdateBasePosition(Vector3 pos)
	{
		position = pos;
	}

	private void LateUpdate()
	{
		transform.position = Vector3.Lerp(transform.position, position + Vector3.Scale(SmoothRandom.GetVector3(speed), range) - Vector3.Scale(range, Vector3.one * 0.5f), Time.deltaTime);
	}
}
public class LookAtCameraYonly : MonoBehaviour
{
	private Camera cameraToLookAt;

	private void Start()
	{
		if (cameraToLookAt == null)
		{
			cameraToLookAt = Camera.main;
		}
	}

	private void Update()
	{
		Vector3 vector = cameraToLookAt.transform.position - transform.position;
		vector.z = 0f;
		vector.x = 0f;
		transform.LookAt(cameraToLookAt.transform.position - vector);
	}
}
public class MovementMarker : MonoBehaviour
{
	private InterpolationType type;
}
public class RandomAngularVelocityAtStart : MonoBehaviour
{
	public Vector3 direction = Vector3.forward;

	public Vector3 perAxisRandomization = Vector3.one;

	public bool normalizeBeforeAddingMagnitude = true;

	public Range magnitude = new Range(0f, 1f);

	private void Start()
	{
		Vector3 normalized = direction;
		normalized.x += UnityEngine.Random.Range(0f - perAxisRandomization.x, perAxisRandomization.x);
		normalized.y += UnityEngine.Random.Range(0f - perAxisRandomization.y, perAxisRandomization.y);
		normalized.z += UnityEngine.Random.Range(0f - perAxisRandomization.z, perAxisRandomization.z);
		if (normalizeBeforeAddingMagnitude)
		{
			normalized = normalized.normalized;
		}
		normalized *= magnitude.random;
		rigidbody.angularVelocity = normalized;
	}
}
public class RandomRotationAtStart : MonoBehaviour
{
	public enum Axises
	{
		X = 0,
		Y = 1,
		Z = 2,
		YZ = 5,
		XYZ = 6,
		XZ = 4,
		XY = 3
	}

	public Axises axisToRandomize = Axises.XYZ;

	public float randomizationAmount = 1f;

	private void Awake()
	{
		Vector3 eulerAngles = transform.eulerAngles;
		Quaternion rotation = transform.rotation;
		switch (axisToRandomize)
		{
		case Axises.X:
			eulerAngles.x = UnityEngine.Random.Range(0f, 360f);
			break;
		case Axises.Y:
			eulerAngles.y = UnityEngine.Random.Range(0f, 360f);
			break;
		case Axises.Z:
			eulerAngles.z = UnityEngine.Random.Range(0f, 360f);
			break;
		case Axises.XY:
			eulerAngles.x = UnityEngine.Random.Range(0f, 360f);
			eulerAngles.y = UnityEngine.Random.Range(0f, 360f);
			break;
		case Axises.XZ:
			eulerAngles.x = UnityEngine.Random.Range(0f, 360f);
			eulerAngles.z = UnityEngine.Random.Range(0f, 360f);
			break;
		case Axises.YZ:
			eulerAngles.y = UnityEngine.Random.Range(0f, 360f);
			eulerAngles.z = UnityEngine.Random.Range(0f, 360f);
			break;
		case Axises.XYZ:
			eulerAngles.x = UnityEngine.Random.Range(0f, 360f);
			eulerAngles.y = UnityEngine.Random.Range(0f, 360f);
			eulerAngles.z = UnityEngine.Random.Range(0f, 360f);
			break;
		}
		transform.eulerAngles = eulerAngles;
		if (randomizationAmount != 1f)
		{
			transform.rotation = Quaternion.Lerp(rotation, transform.rotation, randomizationAmount);
		}
	}
}
public class RandomVelocityAtStart : MonoBehaviour
{
	public Vector3 direction = Vector3.forward;

	public Vector3 perAxisRandomization = Vector3.one;

	public bool normalizeBeforeAddingMagnitude = true;

	public Range magnitude = new Range(0f, 1f);

	private void Start()
	{
		Vector3 normalized = direction;
		normalized.x += UnityEngine.Random.Range(0f - perAxisRandomization.x, perAxisRandomization.x);
		normalized.y += UnityEngine.Random.Range(0f - perAxisRandomization.y, perAxisRandomization.y);
		normalized.z += UnityEngine.Random.Range(0f - perAxisRandomization.z, perAxisRandomization.z);
		if (normalizeBeforeAddingMagnitude)
		{
			normalized = normalized.normalized;
		}
		normalized *= magnitude.random;
		rigidbody.velocity = normalized;
	}
}
public class Wiggle : MonoBehaviour
{
	public float scaleInterval = 0.5f;

	public float scaleAmount = 0.1f;

	private float scaleTime;

	private Vector3 scaleSave;

	public float rotateInterval = 0.4f;

	public float rotateAmount = 4f;

	private Quaternion rotateSave;

	private float rotateTime;

	private void Start()
	{
		scaleTime = UnityEngine.Random.Range(-10f, 10f);
		scaleSave = transform.localScale;
		rotateSave = transform.rotation;
		rotateTime = UnityEngine.Random.Range(-10f, 10f);
	}

	private void Update()
	{
		scaleTime += Time.deltaTime;
		rotateTime += Time.deltaTime;
		transform.localScale = scaleSave + Vector3.one * scaleAmount * Mathf.Sin(scaleTime / scaleInterval);
		Vector3 eulerAngles = transform.eulerAngles;
		eulerAngles.z = rotateAmount * Mathf.Sin(rotateTime / rotateInterval);
		transform.eulerAngles = eulerAngles;
	}
}
public class tripZoom
{
	private int start;

	private int destination;

	public tripZoom(int startScaleIndex, int destinationScaleIndex)
	{
		start = startScaleIndex;
		destination = destinationScaleIndex;
	}
}
public class ZoomInOut : MonoBehaviour
{
	public enum InterpolationType
	{
		Berp = 1,
		Linear = 0
	}

	private class <Zoom>__157 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal ZoomInOut <>THIS;

		internal bool <p:zoomIn>;

		internal Vector3 <430:targetScale>;

		internal float <431:startTime>;

		internal Vector3 <432:startScale>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Zoom>__157(ZoomInOut @this, bool initialized, bool zoomIn)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:zoomIn> = zoomIn;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.m_DelayToStartTravelingAfterMessageReceived);
					$PC = 1;
					break;
				case 1:
					<430:targetScale> = ((!<p:zoomIn>) ? <>THIS.m_vecOutScale : <>THIS.m_vecInScale);
					<431:startTime> = Time.time;
					<432:startScale> = <>THIS.transform.localScale;
					<>THIS.m_IsZooming = true;
					<>THIS.realTravelTime = <>THIS.m_TravelTime;
					goto case 2;
				case 2:
					if (!(Time.time >= <431:startTime> + <>THIS.realTravelTime))
					{
						<>THIS.transform.localScale = Vector3.Lerp(<432:startScale>, <430:targetScale>, (Time.time - <431:startTime>) / <>THIS.realTravelTime);
						if (<>THIS.messageToBroadcastWhileUpdating != "")
						{
							<>THIS.gameObject.BroadcastMessage(<>THIS.messageToBroadcastWhileUpdating);
						}
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.transform.localScale = <430:targetScale>;
					if (<>THIS.messageToBroadcastWhileUpdating != "")
					{
						<>THIS.gameObject.BroadcastMessage(<>THIS.messageToBroadcastWhileUpdating);
					}
					<>THIS.m_IsZooming = false;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	public Vector3 m_vecInScale;

	public Vector3 m_vecOutScale;

	public InterpolationType m_InterpolationType = InterpolationType.Berp;

	public float m_TravelTime = 0.5f;

	public float m_DelayToStartTravelingAfterMessageReceived = 0.1f;

	public bool m_StartWithInPosition;

	public string messageToBroadcastWhileUpdating;

	public bool m_IsZooming;

	private float realTravelTime;

	private void Start()
	{
		transform.localScale = ((!m_StartWithInPosition) ? m_vecOutScale : m_vecInScale);
		realTravelTime = m_TravelTime;
	}

	private IEnumerator Zoom(bool zoomIn)
	{
		return new <Zoom>__157(this, initialized: false, zoomIn);
	}

	private void Update()
	{
		if (m_IsZooming && (Input.anyKeyDown || Input.GetMouseButtonDown(0)))
		{
			realTravelTime = 0.5f;
		}
	}

	private void Reset()
	{
		m_vecInScale = transform.localScale;
	}

	private static Vector3 Sinerp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Mathfx.Sinerp(start.x, end.x, value), Mathfx.Sinerp(start.y, end.y, value), Mathfx.Sinerp(start.z, end.z, value));
	}

	private static Vector3 Hermite(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Mathfx.Hermite(start.x, end.x, value), Mathfx.Hermite(start.y, end.y, value), Mathfx.Hermite(start.z, end.z, value));
	}

	private static Vector3 Berp(Vector3 start, Vector3 end, float value)
	{
		return new Vector3(Mathfx.Berp(start.x, end.x, value), Mathfx.Berp(start.y, end.y, value), Mathfx.Berp(start.z, end.z, value));
	}

	private static float Berp(float start, float end, float value)
	{
		value = Mathf.Clamp01(value);
		value = (2f * Mathf.Sin(value * (float)Math.PI * (0.2f + 2.5f * value * value * value)) * Mathf.Pow(1f - value, 2.2f) + value) * (1f + 1.2f * (1f - value));
		return start + (end - start) * value;
	}
}
public class LiteManager : MonoBehaviour
{
	private class <QuitHandler>__158 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal LiteManager <>THIS;

		internal string <433:command1>;

		internal string <434:command2>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <QuitHandler>__158(LiteManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (!<>THIS.lite)
					{
						$PC = -1;
						break;
					}
					<433:command1> = "left cmd";
					<434:command2> = "right cmd";
					if (Application.platform == RuntimePlatform.WindowsPlayer)
					{
						<433:command1> = "left ctrl";
						<434:command2> = "right ctrl";
					}
					if ((Input.GetKey(<433:command1>) || Input.GetKey(<434:command2>)) && Input.GetKeyDown("q"))
					{
						Application.LoadLevel("Nag");
					}
					$current = 0;
					$PC = 1;
					return true;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <OnApplicationPause>__159 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal LiteManager <>THIS;

		internal bool <p:pause>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <OnApplicationPause>__159(LiteManager @this, bool initialized, bool pause)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:pause> = pause;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (<p:pause>)
					{
						<>THIS.StopCoroutine("QuitHandler");
						goto IL_0052;
					}
					$current = new WaitForSeconds(0.1f);
					$PC = 1;
					return true;
				case 1:
					{
						<>THIS.StartCoroutine("QuitHandler");
						goto IL_0052;
					}
					IL_0052:
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static LiteManager s_Instance;

	public bool lite = true;

	public static LiteManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(LiteManager)) as LiteManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one LiteManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	private void Start()
	{
		StartCoroutine("QuitHandler");
	}

	private IEnumerator QuitHandler()
	{
		return new <QuitHandler>__158(this, initialized: false);
	}

	private IEnumerator OnApplicationPause(bool pause)
	{
		return new <OnApplicationPause>__159(this, initialized: false, pause);
	}
}
[AddComponentMenu("GUI/NagButton")]
[RequireComponent(typeof(GUITexture))]
public class NagButton : MonoBehaviour
{
	public GameObject messagee;

	public string message = "ButtonPressed";

	public ButtonTextures textures;

	protected int state;

	protected GUITexture myGUITexture;

	protected virtual void SetButtonTexture(ButtonState state)
	{
		myGUITexture.texture = textures[state];
	}

	public virtual void Reset()
	{
		messagee = gameObject;
		message = "ButtonPressed";
	}

	public virtual void Start()
	{
		myGUITexture = GetComponent(typeof(GUITexture)) as GUITexture;
		SetButtonTexture(ButtonState.normal);
	}

	public virtual void OnMouseEnter()
	{
		state++;
		if (state == 1)
		{
			SetButtonTexture(ButtonState.hover);
		}
	}

	public virtual void OnMouseDown()
	{
		state++;
		if (state == 2)
		{
			SetButtonTexture(ButtonState.armed);
		}
	}

	public virtual void OnMouseUp()
	{
		if (state == 2)
		{
			state--;
			if (messagee != null)
			{
				messagee.SendMessage(message, this);
			}
		}
		else
		{
			state--;
			if (state < 0)
			{
				state = 0;
			}
		}
		SetButtonTexture(ButtonState.normal);
	}

	public virtual void OnMouseExit()
	{
		if (state > 0)
		{
			state--;
		}
		if (state == 0)
		{
			SetButtonTexture(ButtonState.normal);
		}
	}
}
public class NagManager : MonoBehaviour
{
	private class <Start>__160 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NagManager <>THIS;

		internal string <435:command1>;

		internal string <436:command2>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__160(NagManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.delayToAllowQuit);
					$PC = 1;
					break;
				case 1:
					<>THIS.StartCoroutine("AutoQuit");
					goto case 2;
				case 2:
					<435:command1> = "left cmd";
					<436:command2> = "right cmd";
					if (Application.platform == RuntimePlatform.WindowsPlayer)
					{
						<435:command1> = "left ctrl";
						<436:command2> = "right ctrl";
					}
					if ((Input.GetKey(<435:command1>) || Input.GetKey(<436:command2>)) && Input.GetKeyDown("q"))
					{
						Application.Quit();
					}
					$current = 0;
					$PC = 2;
					break;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <AutoQuit>__161 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal NagManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <AutoQuit>__161(NagManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(<>THIS.delayUntilAutoQuit);
					$PC = 1;
					return true;
				case 1:
					<>THIS.LearnMore();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static NagManager s_Instance;

	public float delayToAllowQuit = 2f;

	public float delayUntilAutoQuit = 15f;

	public string urlToLoad = "http://www.freeverse.com";

	public static NagManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(NagManager)) as NagManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one NagManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	private IEnumerator Start()
	{
		return new <Start>__160(this, initialized: false);
	}

	private IEnumerator AutoQuit()
	{
		return new <AutoQuit>__161(this, initialized: false);
	}

	private void LearnMore()
	{
		LoadURL(urlToLoad);
		Application.Quit();
	}

	private void LoadURL(string url)
	{
		RuntimePlatform platform = Application.platform;
		if (platform == RuntimePlatform.WindowsPlayer)
		{
			Process.Start(url);
		}
		else
		{
			Process.Start($"open \"{url}\"");
		}
	}
}
public class AudioManager : MonoBehaviour
{
	private class CrossfadeData
	{
		public AudioSource from;

		public AudioSource to;

		public float volume;

		public float length;

		public CrossfadeData(AudioSource from, AudioSource to, float volume, float length)
		{
			this.from = from;
			this.to = to;
			this.volume = volume;
			this.length = length;
		}
	}

	private class <Crossfade>__162 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal AudioManager <>THIS;

		internal AudioSource <162:from>;

		internal CrossfadeData <p:data>;

		internal AudioSource <437:to>;

		internal float <438:volume>;

		internal float <439:length>;

		internal float <440:timer>;

		internal float <441:fromStart>;

		internal float <442:toStart>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Crossfade>__162(AudioManager @this, bool initialized, CrossfadeData data)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:data> = data;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<162:from> = <p:data>.from;
					<437:to> = <p:data>.to;
					<438:volume> = <p:data>.volume;
					<439:length> = <p:data>.length;
					<440:timer> = 0f;
					<441:fromStart> = <162:from>.volume;
					<442:toStart> = <437:to>.volume;
					goto case 1;
				case 1:
					if (!(<440:timer> >= <439:length>))
					{
						<162:from>.volume = Mathf.Lerp(<441:fromStart>, 0f, <440:timer> / <439:length>);
						<437:to>.volume = Mathf.Lerp(<442:toStart>, <438:volume>, <440:timer> / <439:length>);
						<440:timer> += Time.deltaTime;
						$current = new WaitForFixedUpdate();
						$PC = 1;
						return true;
					}
					<162:from>.volume = 0f;
					<437:to>.volume = <438:volume>;
					<162:from>.Stop();
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static AudioManager s_Instance;

	private int soundVolumeInt = 10;

	private int musicVolumeInt = 10;

	public AudioSource[] speakers;

	public AudioClip mouseDownSound;

	public float mouseDownVolume = 0.33f;

	public AudioClip mouseUpSound;

	public float mouseUpVolume = 0.33f;

	public AudioCrumb dialogActivateCrumb;

	public AudioCrumb dialogDeactivateCrumb;

	public AudioCrumb titleMusicCrumb;

	public AudioCrumb gameMusicCrumb;

	public static AudioManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(AudioManager)) as AudioManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one AudioManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public float SoundVolume
	{
		get
		{
			return (float)soundVolumeInt / 10f;
		}
		set
		{
			SoundVolumeInt = (int)(value * 10f);
		}
	}

	public int SoundVolumeInt
	{
		get
		{
			return soundVolumeInt;
		}
		set
		{
			soundVolumeInt = Mathf.Clamp(value, 0, 10);
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "SoundVolume", soundVolumeInt);
			AudioListener.volume = SoundVolume;
		}
	}

	public float MusicVolume
	{
		get
		{
			return (float)musicVolumeInt / 10f;
		}
		set
		{
			MusicVolumeInt = (int)(value * 10f);
		}
	}

	public int MusicVolumeInt
	{
		get
		{
			return musicVolumeInt;
		}
		set
		{
			musicVolumeInt = Mathf.Clamp(value, 0, 10);
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "MusicVolume", musicVolumeInt);
			AudioSource[] array = speakers;
			int num = array.Length;
			for (int i = 0; i < num; i++)
			{
				AudioSource audioSource = array[i];
				audioSource.ignoreListenerVolume = true;
				audioSource.volume = (float)musicVolumeInt / 10f * 0.4f;
			}
		}
	}

	private void Awake()
	{
		soundVolumeInt = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "SoundVolume", 10);
		musicVolumeInt = PlayerPrefs.GetInt(GameNameManager.instance.gameName + "MusicVolume", 5);
		MusicVolumeInt = MusicVolumeInt;
		SoundVolumeInt = SoundVolumeInt;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}

	public void PlayMusic(AudioClip clip, float crossfadeLength)
	{
		PlayMusic(clip, crossfadeLength, 1f);
	}

	public void PlayMusic(AudioClip clip, float crossfadeLength, float volumeMod)
	{
		if (!(clip == null))
		{
			AudioSource audioSource = ((!speakers[0].isPlaying) ? speakers[1] : speakers[0]);
			AudioSource audioSource2 = ((!speakers[0].isPlaying) ? speakers[0] : speakers[1]);
			audioSource2.clip = clip;
			audioSource2.volume = 0f;
			StopCoroutine("Crossfade");
			audioSource2.ignoreListenerVolume = true;
			audioSource2.Play();
			StartCoroutine("Crossfade", new CrossfadeData(audioSource, audioSource2, MusicVolume * volumeMod, crossfadeLength));
		}
	}

	private IEnumerator Crossfade(CrossfadeData data)
	{
		return new <Crossfade>__162(this, initialized: false, data);
	}

	public void PlayMouseDownSound()
	{
		AudioSource.PlayClipAtPoint(mouseDownSound, Camera.main.transform.position, mouseDownVolume);
	}

	public void PlayMouseUpSound()
	{
		AudioSource.PlayClipAtPoint(mouseUpSound, Camera.main.transform.position, mouseUpVolume);
	}

	public void PlayDialogDeactivateSound()
	{
		AudioSourcex.PlayCrumbAtTransform(dialogDeactivateCrumb, Camera.main.transform);
	}

	public void PlayDialogActivateSound()
	{
		AudioSourcex.PlayCrumbAtTransform(dialogActivateCrumb, Camera.main.transform);
	}

	public void PlayTitleMusic(float fadeInLength)
	{
		instance.PlayMusic(titleMusicCrumb.clip, fadeInLength, 0.4f);
	}

	public void PlayGameMusic(float fadeInLength)
	{
		instance.PlayMusic(gameMusicCrumb.clip, fadeInLength, 0.4f);
	}
}
public class BrainManager : MonoBehaviour
{
	private static BrainManager s_Instance;

	public GUIText brainDisplay;

	public AudioClip increaseBrainUsageSound;

	public AudioClip decreaseBrainUsageSound;

	private float brainUsage;

	private bool gottenBrainUsage;

	public static BrainManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(BrainManager)) as BrainManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one BrainManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public float BrainUsage
	{
		get
		{
			if (!gottenBrainUsage)
			{
				gottenBrainUsage = true;
				brainUsage = PlayerPrefs.GetFloat("BrainUsage", 1f);
			}
			return brainUsage;
		}
		set
		{
			int num = (int)brainUsage;
			PlayerPrefs.SetFloat("BrainUsage", value);
			brainUsage = value;
			if (num < (int)value && decreaseBrainUsageSound != null)
			{
				AudioSource.PlayClipAtPoint(decreaseBrainUsageSound, Camera.main.transform.position);
			}
			if (num > (int)value && increaseBrainUsageSound != null)
			{
				AudioSource.PlayClipAtPoint(increaseBrainUsageSound, Camera.main.transform.position);
			}
			UpdateBrainUsage();
		}
	}

	private void Start()
	{
		BrainUsage = BrainUsage;
	}

	public void UpdateBrainUsage()
	{
		brainDisplay.text = "Brain Usage: " + (int)brainUsage + "%";
	}

	public void HighlightBrainUsage()
	{
		GUITextHighlight.Highlight(brainDisplay, 2.5f);
	}

	public bool SetInitialBrainUsageIfNeccesary(float usage)
	{
		if (PlayerPrefs.GetInt("ComputedBrainUsage", 0) == 0)
		{
			BrainUsage = usage;
			PlayerPrefs.SetInt("ComputedBrainUsage", 1);
			return true;
		}
		return false;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class CharacterManager : MonoBehaviour
{
	public enum States
	{
		indifferentMove = 5,
		excellentMove = 12,
		goodMove = 3,
		hint = 7,
		custom = 14,
		newGame = 10,
		horribleMove = 13,
		over = 9,
		idle = 0,
		invokingSilly = 1,
		badMove = 4,
		welcome = 8,
		prod = 6,
		win = 11,
		silly = 2
	}

	private static CharacterManager s_Instance;

	protected States state = States.welcome;

	public Transform characterBubbleOrigin;

	public Renderer characterMesh;

	public AudioSource characterSpeaker;

	public Transform sillyContainer;

	protected int lastSilly = -1;

	public Range sillyInterval = new Range(10f, 30f);

	public Transform hintContainer;

	protected int lastHint = -1;

	public Transform welcomeLateContainer;

	protected int lastLateWelcome = -1;

	public Transform welcomeMorningContainer;

	protected int lastMorningWelcome = -1;

	public Transform welcomeAfternoonContainer;

	protected int lastAfternoonWelcome = -1;

	public Transform welcomeEveningContainer;

	protected int lastEveningWelcome = -1;

	public Transform idleContainer;

	protected int lastIdle = -1;

	public Transform newGameContainer;

	protected int lastNewGame = -1;

	public Transform prodContainer;

	protected int lastProd = -1;

	public Range goodMovesBetweenCharacterAction = new Range(1f, 10f);

	private int goodMovesUntilAction;

	public Transform goodMoveContainer;

	protected int lastGoodMove = -1;

	public Range badMovesBetweenCharacterAction = new Range(4f, 6f);

	private int badMovesUntilAction;

	public Transform badMoveContainer;

	protected int lastBadMove = -1;

	public Range indifferentMovesBetweenCharacterAction = new Range(4f, 10f);

	private int indifferentMovesUntilAction;

	public Transform indifferentMoveContainer;

	protected int lastIndifferentMove = -1;

	public Range excellentMovesBetweenCharacterAction = new Range(1f, 3f);

	private int excellentMovesUntilAction;

	public Transform excellentMoveContainer;

	protected int lastExcellentMove = -1;

	public Transform horribleMoveContainer;

	protected int lastHorribleMove = -1;

	public Transform winContainer;

	protected int lastWin = -1;

	protected SpriteAnimation currentAnimation;

	protected float currentAnimationTime;

	protected int currentAnimationFrame;

	public Transform animationsContainer;

	public Transform textBubblesContainer;

	public bool silliesOn = true;

	private bool eyeFollow;

	public Texture2D eyeFollowUR;

	public Texture2D eyeFollowMR;

	public Texture2D eyeFollowLR;

	public Texture2D eyeFollowLM;

	public Texture2D eyeFollowLL;

	public Texture2D eyeFollowML;

	public Texture2D eyeFollowUL;

	public Texture2D eyeFollowUM;

	public Texture2D eyeFollowMM;

	public Texture2D eyeFollowCrossed;

	public float faceRadius = 0.5f;

	public Transform centerOfFace;

	private Hashtable lastUsedTable = new Hashtable();

	public static CharacterManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(CharacterManager)) as CharacterManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one CharacterManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public States State => state;

	private void Start()
	{
		PlayRandomIdle();
		indifferentMovesUntilAction = (int)indifferentMovesBetweenCharacterAction.random;
		badMovesUntilAction = (int)badMovesBetweenCharacterAction.random;
		goodMovesUntilAction = (int)goodMovesBetweenCharacterAction.random;
	}

	private void Update()
	{
		if (state == States.idle && !IsInvoking("PlayRandomSilly"))
		{
			Invoke("PlayRandomSilly", sillyInterval.random);
		}
		if ((bool)(UnityEngine.Object)(object)currentAnimation)
		{
			int value = currentAnimation.FrameAtTime(currentAnimationTime);
			value = Mathf.Clamp(value, currentAnimationFrame, currentAnimationFrame + 1);
			if (eyeFollow)
			{
				characterMesh.material.mainTexture = EyeFollowTexture();
			}
			else
			{
				characterMesh.material.mainTexture = currentAnimation.GetTextureAtTime(currentAnimationTime);
			}
			if (value != currentAnimationFrame)
			{
				SpriteAnimation val = currentAnimation;
				if (currentAnimation.messagee != null && currentAnimation.messagesToMessagee[value] != "")
				{
					currentAnimation.messagee.BroadcastMessage(currentAnimation.messagesToMessagee[value], gameObject);
				}
				if ((UnityEngine.Object)(object)val != (UnityEngine.Object)(object)currentAnimation)
				{
					return;
				}
				if (currentAnimation.sounds[value] != null)
				{
					characterSpeaker.Stop();
					characterSpeaker.clip = currentAnimation.sounds[value];
					characterSpeaker.Play();
				}
				if (currentAnimation.textToDisplay[value] != currentAnimation.textToDisplay[currentAnimationFrame] && currentAnimation.textToDisplay[value] != "")
				{
					foreach (Transform item in textBubblesContainer)
					{
						item.SendMessage("Skip");
					}
					UnityEngine.Object obj = UnityEngine.Object.Instantiate((UnityEngine.Object)(object)currentAnimation.bubblePrefab);
					TextBubble val2 = (TextBubble)(object)((obj is TextBubble) ? obj : null);
					((Component)(object)val2).transform.parent = textBubblesContainer;
					val2.Set(characterBubbleOrigin, currentAnimation.textToDisplay[value], currentAnimation.TotalDurationOfTextAtIndex(value));
				}
				currentAnimationFrame = value;
			}
			if (currentAnimationTime > currentAnimation.Length)
			{
				if ((UnityEngine.Object)(object)currentAnimation.animationToStartAfterThisOneIsFinished != null)
				{
					StartAnimation(currentAnimation.animationToStartAfterThisOneIsFinished);
				}
				else
				{
					currentAnimation = null;
				}
				currentAnimationFrame = 0;
				currentAnimationTime = 0f;
			}
			else
			{
				currentAnimationTime += Time.deltaTime;
			}
		}
		else
		{
			state = States.idle;
			PlayRandomIdle();
		}
	}

	public void PlayRandomAnimationUsingContainer(Transform container, ref int lastUsed)
	{
		int num = lastUsed;
		if (container.childCount > 1)
		{
			while (num == lastUsed)
			{
				num = UnityEngine.Random.Range(0, container.childCount);
			}
		}
		else
		{
			num = 0;
		}
		lastUsed = num;
		Transform transform = container.Find("" + num);
		if ((bool)transform)
		{
			Component component = transform.GetComponent(typeof(SpriteAnimation));
			StartAnimation((SpriteAnimation)(object)((component is SpriteAnimation) ? component : null));
			return;
		}
		UnityEngine.Debug.Log("Could not find " + container.name + " sprite animation " + num);
	}

	public void PlayRandomAnimationUsingContainer(string containerName)
	{
		Transform transform = animationsContainer.Find(containerName);
		if ((bool)transform)
		{
			int num = -1;
			if (lastUsedTable.Contains(containerName))
			{
				num = (int)lastUsedTable[containerName];
			}
			int num2 = num;
			if (transform.childCount > 1)
			{
				while (num2 == num)
				{
					num2 = UnityEngine.Random.Range(0, transform.childCount);
				}
			}
			else
			{
				num2 = 0;
			}
			lastUsedTable[containerName] = num2;
			Transform transform2 = transform.Find("" + num2);
			if ((bool)transform2)
			{
				StopAnimation();
				Component component = transform2.GetComponent(typeof(SpriteAnimation));
				StartAnimation((SpriteAnimation)(object)((component is SpriteAnimation) ? component : null));
				state = States.custom;
			}
			else
			{
				UnityEngine.Debug.Log("Could not find " + transform.name + " sprite animation " + num2);
			}
		}
		else
		{
			UnityEngine.Debug.Log("Could not find animation container \"" + containerName + "\"");
		}
	}

	public void PlayNamedAnimationOfNamedType(string containerName, string animationName)
	{
		Transform transform = animationsContainer.Find(containerName + "/" + animationName);
		if ((bool)transform)
		{
			state = States.custom;
			Component component = transform.GetComponent(typeof(SpriteAnimation));
			StartAnimation((SpriteAnimation)(object)((component is SpriteAnimation) ? component : null));
			return;
		}
		UnityEngine.Debug.Log("Could not find sprite animation \"" + animationName + "\" in container \"" + containerName + "\"");
	}

	public void PlayRandomSilly()
	{
		if ((state == States.invokingSilly || state == States.idle) && silliesOn)
		{
			state = States.silly;
			PlayRandomAnimationUsingContainer(sillyContainer, ref lastSilly);
		}
		else
		{
			state = States.idle;
		}
	}

	public void CancelSilly()
	{
		CancelInvoke("PlayRandomSilly");
	}

	public void PlayRandomHint()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(hintContainer, ref lastHint);
		state = States.hint;
	}

	public void PlayRandomWelcomeLate()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(welcomeLateContainer, ref lastLateWelcome);
		state = States.welcome;
	}

	public void PlayRandomWelcomeMorning()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(welcomeMorningContainer, ref lastMorningWelcome);
		state = States.welcome;
	}

	public void PlayRandomWelcomeAfternoon()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(welcomeAfternoonContainer, ref lastAfternoonWelcome);
		state = States.welcome;
	}

	public void PlayRandomWelcomeEvening()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(welcomeEveningContainer, ref lastEveningWelcome);
		state = States.welcome;
	}

	public void PlayRandomIdle()
	{
		StopAnimation();
		PlayRandomAnimationUsingContainer(idleContainer, ref lastIdle);
	}

	public void PlayRandomNewGame()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(newGameContainer, ref lastNewGame);
		state = States.newGame;
	}

	public void PlayRandomProd()
	{
		if (State == States.idle || State == States.invokingSilly)
		{
			StopAnimation();
			CancelSilly();
			PlayRandomAnimationUsingContainer(prodContainer, ref lastProd);
			state = States.prod;
		}
	}

	public void PlayRandomGoodMove()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(goodMoveContainer, ref lastGoodMove);
		state = States.goodMove;
	}

	public void DoneGoodMove()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void PlayRandomBadMove()
	{
		if (State == States.idle || State == States.invokingSilly)
		{
			StopAnimation();
			CancelSilly();
			PlayRandomAnimationUsingContainer(badMoveContainer, ref lastBadMove);
			state = States.badMove;
		}
	}

	public void PlayRandomBadMoveOverride()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(badMoveContainer, ref lastBadMove);
		state = States.badMove;
	}

	public void DoneBadMove()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void PlayRandomIndifferentMove()
	{
		if (State == States.idle || State == States.invokingSilly)
		{
			StopAnimation();
			CancelSilly();
			PlayRandomAnimationUsingContainer(indifferentMoveContainer, ref lastIndifferentMove);
			state = States.indifferentMove;
		}
	}

	public void DoneIndifferentMove()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void PlayRandomExcellentMove()
	{
		if (State == States.idle || State == States.invokingSilly)
		{
			StopAnimation();
			CancelSilly();
			PlayRandomAnimationUsingContainer(excellentMoveContainer, ref lastExcellentMove);
			state = States.excellentMove;
		}
	}

	public void DoneHorribleMove()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void PlayRandomHorribleMove()
	{
		if (State == States.idle || State == States.invokingSilly)
		{
			StopAnimation();
			CancelSilly();
			PlayRandomAnimationUsingContainer(horribleMoveContainer, ref lastHorribleMove);
			state = States.horribleMove;
		}
	}

	public void DoneExcellentMove()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void DoneHint()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	private void DoneSilly()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	private void DoneWelcome()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	private void DoneNewGame()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	private void DoneProd()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	private void DoneIdle()
	{
		PlayRandomIdle();
	}

	public void DoneLevelIntro()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void DoneGeneric()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void DoneCustom()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	public void PlayRandomWin()
	{
		StopAnimation();
		CancelSilly();
		PlayRandomAnimationUsingContainer(winContainer, ref lastWin);
		state = States.win;
	}

	private void DoneWin()
	{
		state = States.idle;
		PlayRandomIdle();
	}

	private void StopAnimation()
	{
		currentAnimation = null;
		currentAnimationTime = 0f;
		currentAnimationFrame = 0;
	}

	private void StartAnimation(SpriteAnimation animation)
	{
		if ((UnityEngine.Object)(object)animation == null)
		{
			UnityEngine.Debug.Log("Attempting to start null animation!");
			return;
		}
		currentAnimation = animation;
		currentAnimationTime = 0f;
		currentAnimationFrame = 0;
		eyeFollow = false;
		foreach (Transform item in textBubblesContainer)
		{
			item.SendMessage("Skip");
		}
		if (animation.textToDisplay.Length > 0 && animation.textToDisplay[0] != "")
		{
			UnityEngine.Object obj = UnityEngine.Object.Instantiate((UnityEngine.Object)(object)animation.bubblePrefab);
			TextBubble val = (TextBubble)(object)((obj is TextBubble) ? obj : null);
			((Component)(object)val).transform.parent = textBubblesContainer;
			val.Set(characterBubbleOrigin, animation.textToDisplay[0], animation.TotalDurationOfTextAtIndex(0));
		}
		if (animation.messagee != null && animation.messagesToMessagee.Length > 0 && animation.messagesToMessagee[0] != "")
		{
			animation.messagee.BroadcastMessage(animation.messagesToMessagee[0], gameObject);
		}
		characterSpeaker.Stop();
		if (animation.sounds.Length > 0 && animation.sounds[0] != null)
		{
			characterSpeaker.clip = animation.sounds[0];
			characterSpeaker.Play();
		}
	}

	private void CloseAllCharacterTextBubbles()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		UnityEngine.Object[] array = UnityEngine.Object.FindObjectsOfType(typeof(TextBubble));
		UnityEngine.Object[] array2 = array;
		int num = array2.Length;
		for (int i = 0; i < num; i++)
		{
			TextBubble val = (TextBubble)array2[i];
			if (val.thingToTrack == characterBubbleOrigin)
			{
				UnityEngine.Object.Destroy(((Component)(object)val).gameObject);
			}
		}
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}

	public void MadeGoodMove()
	{
		goodMovesUntilAction--;
		if (goodMovesUntilAction < 1)
		{
			goodMovesUntilAction = (int)goodMovesBetweenCharacterAction.random;
			if (State == States.idle || State == States.invokingSilly)
			{
				PlayRandomGoodMove();
			}
		}
	}

	public void MadeBadMove()
	{
		badMovesUntilAction--;
		if (badMovesUntilAction < 1)
		{
			badMovesUntilAction = (int)badMovesBetweenCharacterAction.random;
			if (State == States.idle || State == States.invokingSilly)
			{
				PlayRandomBadMove();
			}
		}
	}

	public void MadeIndifferentMove()
	{
		indifferentMovesUntilAction--;
		if (indifferentMovesUntilAction < 1)
		{
			indifferentMovesUntilAction = (int)indifferentMovesBetweenCharacterAction.random;
			if (State == States.idle || State == States.invokingSilly)
			{
				PlayRandomIndifferentMove();
			}
		}
	}

	public void MadeExcellentMove()
	{
		excellentMovesUntilAction--;
		if (excellentMovesUntilAction < 1)
		{
			excellentMovesUntilAction = (int)excellentMovesBetweenCharacterAction.random;
			if (State == States.idle || State == States.invokingSilly)
			{
				PlayRandomExcellentMove();
			}
		}
	}

	public void StartEyeFollow()
	{
		eyeFollow = true;
	}

	public void StopEyeFollow()
	{
		eyeFollow = false;
	}

	private Texture2D EyeFollowTexture()
	{
		Vector3 position = Camera.main.WorldToScreenPoint(centerOfFace.position);
		position.x = Input.mousePosition.x;
		position.y = Input.mousePosition.y;
		Vector3 vector = Camera.main.ScreenToWorldPoint(position);
		float magnitude = (centerOfFace.position - vector).magnitude;
		if (magnitude < faceRadius / 2f)
		{
			return eyeFollowCrossed;
		}
		if (magnitude < faceRadius)
		{
			return eyeFollowMM;
		}
		Vector3 vector2 = centerOfFace.position - vector;
		float num;
		for (num = Mathf.Atan2(vector2.x, vector2.y) * 57.29578f + 180f + 22.5f; !(num >= 0f); num += 360f)
		{
		}
		while (!(num < 360f))
		{
			num -= 360f;
		}
		return ((int)(num / 45f) % 8) switch
		{
			0 => eyeFollowUM, 
			1 => eyeFollowUR, 
			2 => eyeFollowMR, 
			3 => eyeFollowLR, 
			4 => eyeFollowLM, 
			5 => eyeFollowLL, 
			6 => eyeFollowML, 
			7 => eyeFollowUL, 
			_ => eyeFollowMM, 
		};
	}
}
public class DotMacManager : MonoBehaviour
{
	private class <EndBragPressed>__163 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal DotMacManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <EndBragPressed>__163(DotMacManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.wasFullScreen = Screen.fullScreen;
					Screen.fullScreen = false;
					Directoryx.Copy(Application.dataPath + "/bbbrg/", "/tmp/bbbrg/");
					<>THIS.CustomizeHTML();
					<>THIS.switchBack = true;
					Publish();
					Directoryx.Delete("/tmp/bbbrg/");
					$current = new WaitForSeconds(0.25f);
					$PC = 1;
					return true;
				case 1:
					if (<>THIS.switchBack)
					{
						<>THIS.StartCoroutine("OnApplicationPause", false);
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <OnApplicationPause>__164 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal DotMacManager <>THIS;

		internal bool <p:pause>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <OnApplicationPause>__164(DotMacManager @this, bool initialized, bool pause)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:pause> = pause;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(0.05f);
					$PC = 1;
					return true;
				case 1:
					if (!<p:pause> && <>THIS.switchBack)
					{
						Screen.fullScreen = <>THIS.wasFullScreen;
						<>THIS.switchBack = false;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private const int maximumNumberOfScoresToDisplay = 4;

	private string fullName = "Unknown";

	private string firstName = "Unknown";

	private string scoreEntry = "<!-- Begin Score Entry -->\n\t\t\t<div class=\"divider\"><p></p></div>\n\t\t\t<div class=\"scorelist\">\n\t\t\t\t<table class=\"scoretable\" border=\"0\" cellspacing=\"0\" cellpadding=\"0\">\n\t\t\t\t\t<tr>\n\t\t\t\t\t\t<td><p class=\"date\">__DATE__</p></td>\n\t\t\t\t\t\t<td><p class=\"stat\">__SCORE__</p></td>\n\t\t\t\t\t</tr>\n\t\t\t\t</table>\n\t\t\t</div>\n\t<!-- End Score Entry -->\n\t\n";

	private bool wasFullScreen;

	private bool switchBack;

	[DllImport("BBBGP", CharSet = CharSet.Ansi)]
	private static extern void BGInitializeDotMac();

	[DllImport("BBBGP", CharSet = CharSet.Ansi)]
	private static extern void BGPublish();

	[DllImport("BBBGP", CharSet = CharSet.Ansi)]
	private static extern string BGFullUserName();

	private void Awake()
	{
		fullName = BGFullUserName();
		char[] separator = new char[1] { ' ' };
		string[] array = fullName.Split(separator);
		if (array.Length > 0)
		{
			firstName = array[0];
		}
	}

	public static void Publish()
	{
		BGInitializeDotMac();
		BGPublish();
	}

	public void CustomizeHTML()
	{
		string input;
		using (StreamReader streamReader = new StreamReader("/tmp/bbbrg/index.html"))
		{
			input = streamReader.ReadToEnd();
		}
		input = Regex.Replace(input, "__USERNAME__", firstName);
		input = Regex.Replace(input, "__BRAINUSAGE__", "Brain Usage: " + ((int)BrainManager.instance.BrainUsage).ToString("N0") + "%");
		string[] gameNames = GameNameManager.instance.GameNames;
		string[] array = gameNames;
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			string text = array[i];
			input = Regex.Replace(input, "__" + text.ToUpper() + "HIGHSCOREDATE__", PlayerPrefs.GetString(text + "BestDate", "Never Played!"));
			input = Regex.Replace(input, "__" + text.ToUpper() + "HIGHSCORE__", PlayerPrefs.GetInt(text + "BestScore", 0).ToString("N0"));
			int num2 = HighscoreManager.instance.NumberOfScores(text);
			int num3 = num2;
			int num4 = 0;
			string text2 = "";
			while (num3 > 0 && num4 < 4)
			{
				num3--;
				int num5 = PlayerPrefs.GetInt(text + "Score" + num3);
				string replacement = PlayerPrefs.GetString(text + "Date" + num3);
				string input2 = Regex.Replace(scoreEntry, "__DATE__", replacement);
				input2 = Regex.Replace(input2, "__SCORE__", "" + num5.ToString("N0"));
				text2 += input2;
				num4++;
			}
			input = Regex.Replace(input, "__" + text.ToUpper() + "SCOREENTRIES__", text2);
		}
		using StreamWriter streamWriter = new StreamWriter("/tmp/bbbrg/index.html");
		streamWriter.Write(input);
	}

	public IEnumerator EndBragPressed()
	{
		return new <EndBragPressed>__163(this, initialized: false);
	}

	private IEnumerator OnApplicationPause(bool pause)
	{
		return new <OnApplicationPause>__164(this, initialized: false, pause);
	}
}
public class GUIBase : MonoBehaviour
{
	private class <TextEntry>__165 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUIBase <>THIS;

		internal int <165:on>;

		internal CharEnumerator <445:$s_32>;

		internal char <445:c>;

		internal float <446:time>;

		internal string <443:total>;

		internal int <444:i>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <TextEntry>__165(GUIBase @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<165:on> = 0;
					goto case 3;
				case 3:
					if (<>THIS.Test())
					{
						<443:total> = "";
						for (<444:i> = 0; <444:i> < 5; <444:i>++)
						{
							<443:total> += <>THIS.text[<444:i>] + ((<444:i> != 4) ? "-" : "");
						}
						PlayerPrefs.SetString(<>THIS.token5, <443:total>);
						<>THIS.yayCrumb.Play();
						<>THIS.fireworks.SendMessage("Toggle", true);
						<>THIS.StopCoroutine(<>THIS.token2);
						<>THIS.StopCoroutine("Highlight");
						<>THIS.title.text = <>THIS.token6;
						<>THIS.timeLeftText.text = <>THIS.token7;
						$current = new WaitForSeconds(0.35f);
						$PC = 1;
						break;
					}
					<445:$s_32> = Input.inputString.GetEnumerator();
					while (<445:$s_32>.MoveNext())
					{
						<445:c> = <445:$s_32>.Current;
						if (<445:c> == "\b"[0])
						{
							if (<>THIS.text[<165:on>].Length == 0 && <165:on> > 0)
							{
								<165:on>--;
							}
							if (<>THIS.text[<165:on>].Length > 0)
							{
								<>THIS.text[<165:on>] = <>THIS.text[<165:on>].Substring(0, <>THIS.text[<165:on>].Length - 1);
							}
						}
						if (<>THIS.IsDigit(<445:c>))
						{
							if (<>THIS.text[<165:on>].Length < 4)
							{
								<>THIS.text[<165:on>] += <445:c>;
							}
							if (<>THIS.text[<165:on>].Length >= 4 && <165:on> < 4)
							{
								<165:on>++;
							}
						}
					}
					<>THIS.segments[0].text = <>THIS.text[0];
					<>THIS.segments[1].text = <>THIS.text[1];
					<>THIS.segments[2].text = <>THIS.text[2];
					<>THIS.segments[3].text = <>THIS.text[3];
					<>THIS.segments[4].text = <>THIS.text[4];
					<446:time> = Mathf.Repeat(Time.time, 0.66f);
					if (<446:time> > 0.33f && <>THIS.text[<165:on>].Length < 4)
					{
						<>THIS.segments[<165:on>].text += "_";
					}
					$current = 0;
					$PC = 3;
					break;
				case 1:
					GUITextHighlight.Highlight(<>THIS.timeLeftText, 2f);
					<>THIS.codeEnterButton.statesActiveIn[0] = 12;
					<>THIS.codeEnterButton.UpdatedGameState();
					<>THIS.cancelButton.statesActiveIn[0] = -1;
					<>THIS.cancelButton.UpdatedGameState();
					$current = new WaitForSeconds(5f);
					$PC = 2;
					break;
				case 2:
					<>THIS.fireworks.SendMessage("Toggle", false);
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private class <Highlight>__166 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUIBase <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Highlight>__166(GUIBase @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.timeLeftText.text = FormatTime(<>THIS.timeLeft) + <>THIS.token4;
					goto IL_0035;
				case 1:
					GUITextHighlight.Highlight(<>THIS.timeLeftText, 0.5f);
					<>THIS.timeLeftText.text = FormatTime(<>THIS.timeLeft) + <>THIS.token4;
					goto IL_0035;
				default:
					{
						return false;
					}
					IL_0035:
					$current = new WaitForSeconds(1f);
					$PC = 1;
					return true;
				}
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Countdown>__167 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUIBase <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Countdown>__167(GUIBase @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					<>THIS.timeLeft -= Time.deltaTime;
					if (<>THIS.timeLeft < 0f)
					{
						<>THIS.timeLeft = 0f;
						PlayerPrefs.SetInt(<>THIS.token9, <>THIS.token11);
						<>THIS.laterText.text = <>THIS.token13;
						$PC = -1;
						break;
					}
					$current = 0;
					$PC = 1;
					return true;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Save>__168 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUIBase <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Save>__168(GUIBase @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(20f);
					$PC = 1;
					return true;
				case 1:
					PlayerPrefs.SetInt(<>THIS.token1, (int)<>THIS.timeLeft);
					goto case 0;
				default:
					return false;
				}
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <OnApplicationPause>__169 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GUIBase <>THIS;

		internal bool <p:pause>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <OnApplicationPause>__169(GUIBase @this, bool initialized, bool pause)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:pause> = pause;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(0.05f);
					$PC = 1;
					return true;
				case 1:
					if (!<p:pause> && <>THIS.switchBack)
					{
						Screen.fullScreen = <>THIS.wasFullScreen;
						<>THIS.switchBack = false;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static GUIBase s_Instance;

	public string data;

	public GUIText[] segments;

	public string[] text;

	public AudioCrumb yayCrumb;

	public AudioCrumb nayCrumb;

	public GameObject fireworks;

	private States savedStateBeforeDialog;

	public DialogBoxHandler codeDialog;

	public GUIText timeLeftText;

	private float timeLeft;

	public GUIText title;

	public string token1;

	public string token2;

	public int token3;

	public string token4;

	public string token5;

	public string token6;

	public string token7;

	public string token8;

	public string token9;

	public int token10;

	public int token11;

	public string token12;

	public string token13;

	public GUIText laterText;

	public bool reset;

	private bool wasFullScreen;

	private bool switchBack;

	public Button codeEnterButton;

	public Button cancelButton;

	public static GUIBase instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(GUIBase)) as GUIBase;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one GUIBase in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	public bool Valid(string code)
	{
		code = code.ToUpper(new CultureInfo("en-US", useUserOverride: false));
		if (code.Length != 24)
		{
			return false;
		}
		if (code[4] != "-"[0] || code[9] != "-"[0] || code[14] != "-"[0] || code[19] != "-"[0])
		{
			return false;
		}
		if (code.Substring(5, 2) != "FV")
		{
			return false;
		}
		if (code.Substring(12, 2) != "GN")
		{
			return false;
		}
		if (code.Substring(20, 2) != "NZ")
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < 24; i++)
		{
			num = ((IsAlpha(code[i]) && code[i] != '-') ? (num + 1) : 0);
			if (num > 2)
			{
				return false;
			}
		}
		int num2 = 0;
		for (int j = 0; j < 24; j++)
		{
			num2 += j * code[j];
		}
		int num3 = num2;
		for (int k = 0; k < 24; k++)
		{
			num3 += num2 * data[code[k]] % data.Length + data[data.Length - k * 5 - 13];
		}
		if (num3 % 277 != 0)
		{
			return false;
		}
		return true;
	}

	private bool IsAlpha(char c)
	{
		if (c >= 'A' && c <= 'Z')
		{
			return true;
		}
		return false;
	}

	private bool IsDigit(char c)
	{
		if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
		{
			return true;
		}
		return false;
	}

	private IEnumerator TextEntry()
	{
		return new <TextEntry>__165(this, initialized: false);
	}

	private bool Test()
	{
		string text = "";
		for (int i = 0; i < 5; i++)
		{
			text = string.Concat(text, this.text[i] + ((i != 4) ? "-" : ""));
		}
		return Valid(text);
	}

	private IEnumerator Highlight()
	{
		return new <Highlight>__166(this, initialized: false);
	}

	public static string FormatTime(float time)
	{
		int num = 0;
		int num2 = 0;
		while (!(time <= 60f))
		{
			num++;
			time -= 60f;
		}
		num2 = (int)time;
		string text = "" + num;
		while (text.Length < 2)
		{
			text = "0" + text;
		}
		string text2 = "" + num2;
		while (text2.Length < 2)
		{
			text2 = "0" + text2;
		}
		return text + ":" + text2;
	}

	public void StartCodeDialog()
	{
		if (!Valid(PlayerPrefs.GetString(token5)) && StateManager.instance.State != States.CodeBox)
		{
			gameObject.SendMessage("CloseDialogsForEndGame");
			savedStateBeforeDialog = StateManager.instance.State;
			StateManager.instance.State = States.CodeBox;
			codeDialog.SetActive(isActive: true);
			codeEnterButton.statesActiveIn[0] = -1;
			codeEnterButton.UpdatedGameState();
			StartCoroutine("TextEntry");
			StartCoroutine("Highlight");
			StopCoroutine(token2);
			StartCoroutine(token2);
		}
	}

	private IEnumerator Countdown()
	{
		return new <Countdown>__167(this, initialized: false);
	}

	private void Start()
	{
		timeLeft = PlayerPrefs.GetInt(token1, token3);
		if (PlayerPrefs.GetInt(token9, token10) == token10 && timeLeft <= (float)token3)
		{
			PlayerPrefs.SetInt(token9, token10);
		}
		else
		{
			timeLeft = 0f;
		}
		StartCoroutine(token8);
	}

	private IEnumerator Save()
	{
		return new <Save>__168(this, initialized: false);
	}

	private void OnApplicationQuit()
	{
		PlayerPrefs.SetInt(token1, (int)timeLeft);
	}

	private IEnumerator OnApplicationPause(bool pause)
	{
		return new <OnApplicationPause>__169(this, initialized: false, pause);
	}

	private void VisitFreeversePressed()
	{
		wasFullScreen = Screen.fullScreen;
		Screen.fullScreen = false;
		RuntimePlatform platform = Application.platform;
		if (platform == RuntimePlatform.OSXEditor || platform == RuntimePlatform.OSXPlayer)
		{
			Process.Start("open", "http://freeverse.com/braingames/");
		}
		else
		{
			Process.Start("http://freeverse.com/braingames/");
		}
		switchBack = true;
	}

	private void GUIBaseCancelPressed()
	{
		if (laterText.text == token12)
		{
			StateManager.instance.State = savedStateBeforeDialog;
			codeDialog.SetActive(isActive: false);
			StopCoroutine("TextEntry");
			StopCoroutine("Highlight");
			nayCrumb.Play();
		}
		else
		{
			Application.Quit();
		}
	}

	private void GUIBaseCodePressed()
	{
		StateManager.instance.State = savedStateBeforeDialog;
		codeDialog.SetActive(isActive: false);
		StopCoroutine("TextEntry");
		StopCoroutine("Highlight");
	}
}
public class GameNameManager : MonoBehaviour
{
	private static GameNameManager s_Instance;

	public string gameName = "Sudoku";

	private string[] gameNames = new string[6] { "Sudoku", "Reaction", "Remembrance", "Echo", "Fallacy", "NovaSweeper" };

	public static GameNameManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(GameNameManager)) as GameNameManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one GameNameManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public string fullGameName => "Big Bang " + gameName;

	public string[] GameNames => gameNames;

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}

	public static string GetString(string key, string defaultUsed)
	{
		return PlayerPrefs.GetString(instance.gameName + key, defaultUsed);
	}

	public static void SetString(string key, string value)
	{
		PlayerPrefs.SetString(instance.gameName + key, value);
	}

	public static int GetInt(string key, int defaultUsed)
	{
		return PlayerPrefs.GetInt(instance.gameName + key, defaultUsed);
	}

	public static void SetInt(string key, int value)
	{
		PlayerPrefs.SetInt(instance.gameName + key, value);
	}

	public static float GetFloat(string key, float defaultUsed)
	{
		return PlayerPrefs.GetFloat(instance.gameName + key, defaultUsed);
	}

	public static void SetFloat(string key, float value)
	{
		PlayerPrefs.SetFloat(instance.gameName + key, value);
	}
}
public class HelpManager : MonoBehaviour
{
	private class <OnApplicationPause>__170 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal HelpManager <>THIS;

		internal bool <p:pause>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <OnApplicationPause>__170(HelpManager @this, bool initialized, bool pause)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:pause> = pause;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(0.05f);
					$PC = 1;
					return true;
				case 1:
					if (!<p:pause> && <>THIS.switchBack)
					{
						Screen.fullScreen = <>THIS.wasFullScreen;
						<>THIS.switchBack = false;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static HelpManager s_Instance;

	private bool wasFullScreen;

	private bool switchBack;

	public static HelpManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(HelpManager)) as HelpManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one HelpManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	[DllImport("BBBGP", CharSet = CharSet.Ansi)]
	private static extern int BGInitializeHelp();

	[DllImport("BBBGP", CharSet = CharSet.Ansi)]
	private static extern int LoadHelpPage(string gameName);

	private void Awake()
	{
		RuntimePlatform platform = Application.platform;
		if (platform == RuntimePlatform.OSXEditor || platform == RuntimePlatform.OSXPlayer)
		{
			BGInitializeHelp();
		}
	}

	private void OpenHelp()
	{
		wasFullScreen = Screen.fullScreen;
		Screen.fullScreen = false;
		RuntimePlatform platform = Application.platform;
		if (platform == RuntimePlatform.OSXEditor || platform == RuntimePlatform.OSXPlayer)
		{
			LoadHelpPage(GameNameManager.instance.fullGameName);
		}
		else
		{
			Process.Start("file:///" + Application.dataPath + "/help/index.html");
		}
		switchBack = true;
	}

	private IEnumerator OnApplicationPause(bool pause)
	{
		return new <OnApplicationPause>__170(this, initialized: false, pause);
	}

	private void HelpButtonPressed()
	{
		OpenHelp();
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class HighscoreManager : MonoBehaviour
{
	private static HighscoreManager s_Instance;

	private int _numberOfSavedScores = 20;

	public static HighscoreManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(HighscoreManager)) as HighscoreManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one HighscoreManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int numberOfSavedScores => _numberOfSavedScores;

	public void AddScore(int score)
	{
		int num = 0;
		string value = DateTime.Now.ToShortDateString();
		if (score > PlayerPrefs.GetInt(GameNameManager.instance.gameName + "BestScore", -1))
		{
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "BestScore", score);
			PlayerPrefs.SetString(GameNameManager.instance.gameName + "BestDate", value);
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "WasBestScore", 1);
		}
		else
		{
			PlayerPrefs.SetInt(GameNameManager.instance.gameName + "WasBestScore", 0);
		}
		PlayerPrefs.SetInt(GameNameManager.instance.gameName + "LastScore", score);
		bool flag = false;
		while (!flag && num <= numberOfSavedScores)
		{
			if (PlayerPrefs.GetInt(GameNameManager.instance.gameName + "Score" + num, -1) == -1)
			{
				flag = true;
			}
			else
			{
				num++;
			}
		}
		if (num >= numberOfSavedScores)
		{
			for (int i = 0; i < numberOfSavedScores; i++)
			{
				PlayerPrefs.SetInt(GameNameManager.instance.gameName + "Score" + i, PlayerPrefs.GetInt(GameNameManager.instance.gameName + "Score" + (i + 1)));
				PlayerPrefs.SetString(GameNameManager.instance.gameName + "Date" + i, PlayerPrefs.GetString(GameNameManager.instance.gameName + "Date" + (i + 1)));
			}
			num--;
		}
		num++;
		PlayerPrefs.SetInt(GameNameManager.instance.gameName + "Score" + (num - 1), score);
		PlayerPrefs.SetString(GameNameManager.instance.gameName + "Date" + (num - 1), value);
	}

	public void AddScore()
	{
		AddScore(ScoreManager.instance.Score);
	}

	public int NumberOfScores(string gameName)
	{
		bool flag = false;
		int num = 0;
		while (!flag)
		{
			if (PlayerPrefs.GetInt(gameName + "Score" + num, -1) == -1)
			{
				flag = true;
			}
			else
			{
				num++;
			}
		}
		return num;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class LevelManager : MonoBehaviour
{
	private static LevelManager s_Instance;

	private int level = 1;

	public GUIText levelTextObject;

	public bool displayPrefix;

	public AudioClip increaseSound;

	public AudioClip decreaseSound;

	public string postfix = "";

	public static LevelManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(LevelManager)) as LevelManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one LevelManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int Level
	{
		get
		{
			return level;
		}
		set
		{
			int num = level;
			level = value;
			if (num < value && decreaseSound != null)
			{
				AudioSource.PlayClipAtPoint(decreaseSound, Camera.main.transform.position);
			}
			if (num > value && increaseSound != null)
			{
				AudioSource.PlayClipAtPoint(increaseSound, Camera.main.transform.position);
			}
			levelTextObject.text = ((!displayPrefix) ? "" : (GameNameManager.instance.gameName + " ")) + "Level: " + level.ToString("N0") + postfix;
		}
	}

	private void Start()
	{
		Level = Level;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class OptionsManager : MonoBehaviour
{
	private void StartupOptionsPressed()
	{
	}

	private void UseFullScreenPressed()
	{
	}
}
public class PauseManager : MonoBehaviour
{
	private static PauseManager s_Instance;

	private ArrayList pausedList = new ArrayList();

	private bool paused;

	public static PauseManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(PauseManager)) as PauseManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one PauseManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public bool Paused
	{
		get
		{
			return paused;
		}
		set
		{
			SetPaused(value, pauseMusicToo: true);
		}
	}

	public void SetPaused(bool on, bool pauseMusicToo)
	{
		if (on)
		{
			Time.timeScale = 0f;
			StateManager.instance.State = States.Paused;
			AudioSource[] array = UnityEngine.Object.FindObjectsOfType(typeof(AudioSource)) as AudioSource[];
			AudioSource[] array2 = array;
			int num = array2.Length;
			for (int i = 0; i < num; i++)
			{
				AudioSource audioSource = array2[i];
				if (audioSource.isPlaying && (!audioSource.gameObject.CompareTag("UnpausableAudio") || (pauseMusicToo && audioSource.gameObject.CompareTag("Music"))))
				{
					audioSource.Pause();
					pausedList.Add(audioSource);
				}
			}
		}
		else
		{
			Time.timeScale = 1f;
			StateManager.instance.State = StateManager.instance.PreviousState;
			foreach (AudioSource paused in pausedList)
			{
				if ((bool)paused)
				{
					paused.Play();
				}
			}
			pausedList.Clear();
		}
		this.paused = on;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class QualityManager : MonoBehaviour
{
	private class <Start>__171 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal QualityManager <>THIS;

		internal float <447:fps>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__171(QualityManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					if (Application.isEditor)
					{
						$PC = -1;
						break;
					}
					<>THIS.timeLeft = <>THIS.updateInterval;
					goto case 1;
				case 1:
					<>THIS.timeLeft -= Time.deltaTime;
					<>THIS.accum += 1f / Time.deltaTime;
					<>THIS.frames++;
					if (<>THIS.timeLeft <= 0f)
					{
						<447:fps> = <>THIS.accum / (float)<>THIS.frames;
						<>THIS.timeLeft = <>THIS.updateInterval;
						<>THIS.accum = 0f;
						<>THIS.frames = 0;
						if (<447:fps> < <>THIS.fpsToDisablePixelLights)
						{
							Light.pixelLightCount = 0;
							UnityEngine.Debug.Log("Disabling Pixel Lights due to Poor Performance.");
							$PC = -1;
							break;
						}
					}
					$current = 0;
					$PC = 1;
					return true;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static QualityManager s_Instance;

	private int quality;

	public bool IsGlowEffectOn;

	public float fpsToDisablePixelLights = 15f;

	public float updateInterval = 5f;

	private float accum;

	private int frames;

	private float timeLeft;

	public static QualityManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(QualityManager)) as QualityManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one QualityManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int Quality => quality;

	private void Awake()
	{
		quality = PlayerPrefs.GetInt("UnityGraphicsQuality", 3);
	}

	private IEnumerator Start()
	{
		return new <Start>__171(this, initialized: false);
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class ScoreManager : MonoBehaviour
{
	private static ScoreManager s_Instance;

	private int score;

	public GUIText scoreTextObject;

	public bool displayPrefix = true;

	public static ScoreManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(ScoreManager)) as ScoreManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one ScoreManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public int Score
	{
		get
		{
			return score;
		}
		set
		{
			score = value;
			scoreTextObject.text = ((!displayPrefix) ? "" : (GameNameManager.instance.gameName + " ")) + "Score: " + score.ToString("N0");
		}
	}

	private void Start()
	{
		Score = Score;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
		score = 0;
	}
}
public class SplashManager : MonoBehaviour
{
	private class <DelayIntervalOrClick>__172 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SplashManager <>THIS;

		internal float <172:timer>;

		internal float <p:delay>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayIntervalOrClick>__172(SplashManager @this, bool initialized, float delay)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:delay> = delay;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<172:timer> = 0f;
					goto case 1;
				case 1:
					if (<172:timer> < <p:delay> && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						<172:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <DelayClickOrFinishedPlaying>__173 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SplashManager <>THIS;

		internal Animation <p:anim>;

		internal IEnumerator <448:$s_33>;

		internal AnimationState <448:animationState>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <DelayClickOrFinishedPlaying>__173(SplashManager @this, bool initialized, Animation anim)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
			<p:anim> = anim;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				case 1:
					if (<p:anim>.isPlaying && !Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2))
					{
						$current = 0;
						$PC = 1;
						break;
					}
					if (<p:anim>.isPlaying)
					{
						<448:$s_33> = <p:anim>.GetEnumerator();
						try
						{
							while (<448:$s_33>.MoveNext())
							{
								<448:animationState> = (AnimationState)<448:$s_33>.Current;
								<448:animationState>.speed *= 10f;
							}
						}
						finally
						{
							(<448:$s_33> as IDisposable)?.Dispose();
						}
					}
					goto case 2;
				case 2:
					if (<p:anim>.isPlaying)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <BigBangFlare>__174 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SplashManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <BigBangFlare>__174(SplashManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<>THIS.bigBangFlare.gameObject.active = true;
					GameObject gameObject = <>THIS.bigBangFlare.gameObject;
					MovementData movementData = new MovementData("0", "1", 0.1f, InterpolationType.Berp, 1.6f, worldSpace: true, skippable: false);
					gameObject.SendMessage("MoveTo", movementData);
					goto case 1;
				}
				case 1:
				{
					if (<>THIS.bigBangFlare.Moving)
					{
						$current = 0;
						$PC = 1;
						break;
					}
					GameObject gameObject2 = <>THIS.bigBangFlare.gameObject;
					MovementData movementData2 = new MovementData("1", "0", 0.1f, InterpolationType.Sinusoidal, 0f, worldSpace: true, skippable: false);
					gameObject2.SendMessage("MoveTo", movementData2);
					goto case 2;
				}
				case 2:
					if (<>THIS.bigBangFlare.Moving)
					{
						$current = 0;
						$PC = 2;
						break;
					}
					<>THIS.bigBangFlare.gameObject.active = false;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
				return;
			}
			$PC = -1;
		}
	}

	private class <PerformSplash>__175 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SplashManager <>THIS;

		internal int <449:animationChoice>;

		internal Transform[] <450:$s_34>;

		internal int <450:$s_35>;

		internal int <450:$s_36>;

		internal Transform <450:zoom>;

		internal bool <451:done>;

		internal FlyInAndOut <455:cameraFly>;

		internal Transform[] <452:$s_37>;

		internal int <452:$s_38>;

		internal int <452:$s_39>;

		internal Transform <452:tran>;

		internal FlyInAndOut <453:fly>;

		internal ZoomInOut <454:zoom>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <PerformSplash>__175(SplashManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.performing = true;
					<449:animationChoice> = 0;
					if (<>THIS.usesAnimationInsteadOfFly)
					{
						Camera.main.gameObject.SampleAnimation(Camera.main.animation.clip, 0f);
					}
					<>THIS.titles.gameObject.SetActiveRecursively(state: true);
					StateManager.instance.State = States.BlockingAnimation;
					$current = new WaitForSeconds(0.5f);
					$PC = 1;
					break;
				case 1:
				{
					<>THIS.freeverseLogo.gameObject.active = true;
					GameObject gameObject2 = <>THIS.freeverseLogo.gameObject;
					MovementData movementData2 = new MovementData("0", "1", 0.33f, InterpolationType.Berp, 0f, worldSpace: true, skippable: true);
					gameObject2.SendMessage("MoveTo", movementData2);
					goto case 2;
				}
				case 2:
					if (<>THIS.freeverseLogo.Moving)
					{
						$current = 0;
						$PC = 2;
					}
					else
					{
						$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 1f);
						$PC = 3;
					}
					break;
				case 3:
				{
					GameObject gameObject3 = <>THIS.freeverseLogo.gameObject;
					MovementData movementData3 = new MovementData("1", "0", 0.33f, InterpolationType.Linear, 0f, worldSpace: true, skippable: true);
					gameObject3.SendMessage("MoveTo", movementData3);
					<>THIS.graveckLogo.gameObject.active = true;
					GameObject gameObject4 = <>THIS.graveckLogo.gameObject;
					MovementData movementData4 = new MovementData("0", "1", 0.33f, InterpolationType.Berp, 0f, worldSpace: true, skippable: true);
					gameObject4.SendMessage("MoveTo", movementData4);
					goto case 4;
				}
				case 4:
					if (<>THIS.graveckLogo.Moving)
					{
						$current = 0;
						$PC = 4;
					}
					else
					{
						<>THIS.freeverseLogo.gameObject.active = false;
						$current = <>THIS.StartCoroutine("DelayIntervalOrClick", 1f);
						$PC = 5;
					}
					break;
				case 5:
				{
					GameObject gameObject = <>THIS.graveckLogo.gameObject;
					MovementData movementData = new MovementData("1", "0", 0.33f, InterpolationType.Linear, 0f, worldSpace: true, skippable: true);
					gameObject.SendMessage("MoveTo", movementData);
					goto case 6;
				}
				case 6:
					if (<>THIS.graveckLogo.Moving)
					{
						$current = 0;
						$PC = 6;
						break;
					}
					<>THIS.graveckLogo.gameObject.active = false;
					if (<>THIS.usesAnimationInsteadOfFly)
					{
						<449:animationChoice> = UnityEngine.Random.Range(0, <>THIS.numberOfCameraAnimations);
						Camera.main.animation.Play(<449:animationChoice>.ToString(), PlayMode.StopAll);
					}
					else
					{
						Camera.main.gameObject.SendMessage("Fly", true);
					}
					<>THIS.bigBang.SendMessage("Fly", true);
					<>THIS.bigBang.SendMessage("Zoom", true);
					<>THIS.brainGames.SendMessage("Fly", true);
					<>THIS.titleBack.SendMessage("Zoom", true);
					<450:$s_34> = <>THIS.titleCharacters;
					<450:$s_36> = <450:$s_34>.Length;
					for (<450:$s_35> = 0; <450:$s_35> < <450:$s_36>; <450:$s_35>++)
					{
						<450:zoom> = <450:$s_34>[<450:$s_35>];
						<450:zoom>.SendMessage("Zoom", true);
						<450:zoom>.SendMessage("Fly", true);
					}
					<>THIS.StartCoroutine("Highlight");
					<451:done> = false;
					goto case 7;
				case 7:
					if (!<451:done>)
					{
						<451:done> = true;
						<452:$s_37> = <>THIS.titleCharacters;
						<452:$s_39> = <452:$s_37>.Length;
						for (<452:$s_38> = 0; <452:$s_38> < <452:$s_39>; <452:$s_38>++)
						{
							<452:tran> = <452:$s_37>[<452:$s_38>];
							<453:fly> = <452:tran>.GetComponent(typeof(FlyInAndOut)) as FlyInAndOut;
							if (<453:fly> != null && <453:fly>.m_IsFlying)
							{
								<451:done> = false;
							}
							<454:zoom> = <452:tran>.GetComponent(typeof(ZoomInOut)) as ZoomInOut;
							if (<454:zoom> != null && <454:zoom>.m_IsZooming)
							{
								<451:done> = false;
							}
						}
						if (<>THIS.titleBack.m_IsZooming)
						{
							<451:done> = false;
						}
						$current = 0;
						$PC = 7;
						break;
					}
					if (<>THIS.usesAnimationInsteadOfFly)
					{
						$current = <>THIS.StartCoroutine("DelayClickOrFinishedPlaying", Camera.main.animation);
						$PC = 8;
						break;
					}
					<455:cameraFly> = Camera.main.GetComponent(typeof(FlyInAndOut)) as FlyInAndOut;
					goto case 9;
				case 9:
					if (<455:cameraFly>.m_IsFlying)
					{
						$current = 0;
						$PC = 9;
						break;
					}
					goto case 8;
				case 8:
					<>THIS.titles.SendMessage("Fly", false);
					goto case 10;
				case 10:
					if (<>THIS.titles.m_IsFlying)
					{
						$current = 0;
						$PC = 10;
						break;
					}
					<>THIS.titles.gameObject.SetActiveRecursively(state: false);
					<>THIS.performing = false;
					$PC = -1;
					goto default;
				default:
					return false;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
			case 9:
			case 10:
				return;
			}
			$PC = -1;
		}
	}

	private class <Highlight>__176 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal SplashManager <>THIS;

		internal bool <456:done>;

		internal Transform[] <457:$s_40>;

		internal int <457:$s_41>;

		internal int <457:$s_42>;

		internal Transform <457:tran>;

		internal FlyInAndOut <458:fly>;

		internal ZoomInOut <459:zoom>;

		internal Transform[] <460:$s_43>;

		internal int <460:$s_44>;

		internal int <460:$s_45>;

		internal Transform <460:zoom>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Highlight>__176(SplashManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(1.5f);
					$PC = 1;
					break;
				case 1:
					GUITextureHighlight.Highlight(<>THIS.bigBang.GetComponent(typeof(GUITexture)) as GUITexture, 2f);
					<456:done> = false;
					goto case 2;
				case 2:
					if (!<456:done>)
					{
						<456:done> = true;
						<457:$s_40> = <>THIS.titleCharacters;
						<457:$s_42> = <457:$s_40>.Length;
						for (<457:$s_41> = 0; <457:$s_41> < <457:$s_42>; <457:$s_41>++)
						{
							<457:tran> = <457:$s_40>[<457:$s_41>];
							<458:fly> = <457:tran>.GetComponent(typeof(FlyInAndOut)) as FlyInAndOut;
							if (<458:fly> != null && <458:fly>.m_IsFlying)
							{
								<456:done> = false;
							}
							<459:zoom> = <457:tran>.GetComponent(typeof(ZoomInOut)) as ZoomInOut;
							if (<459:zoom> != null && <459:zoom>.m_IsZooming)
							{
								<456:done> = false;
							}
						}
						if (<>THIS.titleBack.m_IsZooming)
						{
							<456:done> = false;
						}
						$current = 0;
						$PC = 2;
						break;
					}
					<460:$s_43> = <>THIS.titleCharacters;
					<460:$s_45> = <460:$s_43>.Length;
					<460:$s_44> = 0;
					goto IL_0215;
				case 3:
					<460:$s_44>++;
					goto IL_0215;
				default:
					{
						return false;
					}
					IL_0215:
					if (<460:$s_44> < <460:$s_45>)
					{
						<460:zoom> = <460:$s_43>[<460:$s_44>];
						GUITextureHighlight.Highlight(<460:zoom>.GetComponent(typeof(GUITexture)) as GUITexture, 1.5f);
						$current = new WaitForSeconds(0.1f);
						$PC = 3;
						break;
					}
					$PC = -1;
					goto default;
				}
				return true;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				return;
			}
			$PC = -1;
		}
	}

	private static SplashManager s_Instance;

	public ZoomInOut bigBang;

	public FlyInAndOut brainGames;

	public InterpolatedMovement bigBangFlare;

	public ZoomInOut titleBack;

	public Transform[] titleCharacters;

	public FlyInAndOut titles;

	public bool usesAnimationInsteadOfFly;

	public int numberOfCameraAnimations = 1;

	public InterpolatedMovement freeverseLogo;

	public InterpolatedMovement graveckLogo;

	public bool performing;

	public static SplashManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(SplashManager)) as SplashManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one SplashManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void Awake()
	{
		performing = true;
	}

	private void Start()
	{
		StartCoroutine("PerformSplash");
	}

	private IEnumerator DelayIntervalOrClick(float delay)
	{
		return new <DelayIntervalOrClick>__172(this, initialized: false, delay);
	}

	private IEnumerator DelayClickOrFinishedPlaying(Animation anim)
	{
		return new <DelayClickOrFinishedPlaying>__173(this, initialized: false, anim);
	}

	private IEnumerator BigBangFlare()
	{
		return new <BigBangFlare>__174(this, initialized: false);
	}

	private IEnumerator PerformSplash()
	{
		return new <PerformSplash>__175(this, initialized: false);
	}

	private IEnumerator Highlight()
	{
		return new <Highlight>__176(this, initialized: false);
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class StartupManager : MonoBehaviour
{
	private class <Start>__177 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal StartupManager <>THIS;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__177(StartupManager @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					$current = new WaitForSeconds(0.05f);
					$PC = 1;
					return true;
				case 1:
					Application.LoadLevel(<>THIS.m_SceneToLoad);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private static StartupManager s_Instance;

	public string m_SceneToLoad = "Simon";

	public GUIText expiredObject;

	public static StartupManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(StartupManager)) as StartupManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one StartupManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	[DllImport("BBBGP", CharSet = CharSet.Ansi)]
	private static extern string BGInitializeMenu();

	private void Awake()
	{
	}

	private IEnumerator Start()
	{
		return new <Start>__177(this, initialized: false);
	}

	private void Update()
	{
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class StateManager : MonoBehaviour
{
	private static StateManager s_Instance;

	private States previousState = States.BlockingAnimation;

	private States state = States.BlockingAnimation;

	public static StateManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(StateManager)) as StateManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one StateManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	public States PreviousState => previousState;

	public States State
	{
		get
		{
			return state;
		}
		set
		{
			if (previousState != state)
			{
				previousState = state;
			}
			state = value;
			Button[] array = UnityEngine.Object.FindObjectsOfType(typeof(Button)) as Button[];
			Button[] array2 = array;
			int num = array2.Length;
			for (int i = 0; i < num; i++)
			{
				Button button = array2[i];
				button.SendMessage("UpdatedGameState");
			}
			TextButton[] array3 = UnityEngine.Object.FindObjectsOfType(typeof(TextButton)) as TextButton[];
			TextButton[] array4 = array3;
			int num2 = array4.Length;
			for (int j = 0; j < num2; j++)
			{
				TextButton textButton = array4[j];
				textButton.SendMessage("UpdatedGameState");
			}
		}
	}

	private void Awake()
	{
		s_Instance = null;
	}

	private void OnApplicationQuit()
	{
		s_Instance = null;
	}
}
public class UniquenessManager : MonoBehaviour
{
	private static UniquenessManager s_Instance;

	public static UniquenessManager instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = UnityEngine.Object.FindObjectOfType(typeof(UniquenessManager)) as UniquenessManager;
				if (s_Instance == null)
				{
					UnityEngine.Debug.Log("Error: There needs to be exactly one UniquenessManager in the scene.");
				}
			}
			return s_Instance;
		}
	}

	private void OnDisable()
	{
		s_Instance = null;
	}

	private void OnEnable()
	{
		s_Instance = this;
	}

	public int GetNewUniqueID()
	{
		UnityEngine.Debug.Log("Not implemented");
		return 0;
	}

	[ContextMenu("Compress")]
	public void Compress()
	{
	}
}
public class ParticleCountQuality : MonoBehaviour
{
	public int halfAtLevel = 1;

	public int quarterAtLevel = -1;

	private void Awake()
	{
		int quality = QualityManager.instance.Quality;
		if (quality <= halfAtLevel)
		{
			particleEmitter.minEmission /= 2f;
			particleEmitter.maxEmission /= 2f;
		}
		if (quality <= quarterAtLevel)
		{
			particleEmitter.minEmission /= 2f;
			particleEmitter.maxEmission /= 2f;
		}
	}
}
public class Graph : MonoBehaviour
{
	private class <Start>__178 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal Graph <>THIS;

		internal ArrayList <461:scores>;

		internal ArrayList <462:dates>;

		internal int <463:bestScore>;

		internal int <464:minScore>;

		internal int <465:maxScore>;

		internal int <466:numberOfScores>;

		internal int <467:i>;

		internal int <468:score>;

		internal int <469:yMin>;

		internal int <470:yMax>;

		internal int <471:yRange>;

		internal Vector3 <473:worldScale>;

		internal Vector3 <474:lowerLeft>;

		internal Vector3 <475:interval>;

		internal int <476:i>;

		internal GraphPopup <477:graphPopup>;

		internal Vector3 <478:position>;

		internal Vector3 <479:personalBestLinePosition>;

		internal int <472:i>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Start>__178(Graph @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
				{
					<>THIS.maxDisplayed = HighscoreManager.instance.numberOfSavedScores;
					<>THIS.gameNamePrefix = GameNameManager.instance.gameName;
					<461:scores> = new ArrayList();
					<462:dates> = new ArrayList();
					<463:bestScore> = PlayerPrefs.GetInt(<>THIS.gameNamePrefix + "BestScore", -1);
					<464:minScore> = int.MaxValue;
					<465:maxScore> = <463:bestScore>;
					<466:numberOfScores> = 0;
					for (<467:i> = 0; <467:i> < <>THIS.maxDisplayed; <467:i>++)
					{
						<468:score> = PlayerPrefs.GetInt(<>THIS.gameNamePrefix + "Score" + <467:i>, -1);
						if (<468:score> == -1)
						{
							break;
						}
						<466:numberOfScores>++;
						<464:minScore> = Math.Min(<464:minScore>, <468:score>);
						<465:maxScore> = Math.Max(<465:maxScore>, <468:score>);
						<461:scores>.Add(<468:score>);
						<462:dates>.Add(PlayerPrefs.GetString(<>THIS.gameNamePrefix + "Date" + <467:i>, "Not Applicable"));
					}
					if (<466:numberOfScores> == 1)
					{
						<466:numberOfScores>++;
						<461:scores>.Insert(0, 0);
						<462:dates>.Insert(0, "The Beginning of Time!");
						<464:minScore> = Math.Min(<464:minScore>, 0);
						<465:maxScore> = Math.Max(<465:maxScore>, 0);
					}
					<469:yMin> = (int)((float)(<465:maxScore> - <464:minScore>) * -0.1f - 10f + (float)<464:minScore>);
					<470:yMax> = (int)((float)(<465:maxScore> - <464:minScore>) * 0.1f + 1f + (float)<465:maxScore>);
					<471:yRange> = <470:yMax> - <469:yMin>;
					<>THIS.percentages = new float[<466:numberOfScores>];
					for (<472:i> = 0; <472:i> < <466:numberOfScores>; <472:i>++)
					{
						<>THIS.percentages[<472:i>] = ((float)(int)<461:scores>[<472:i>] - (float)<469:yMin>) / (float)<471:yRange>;
					}
					<473:worldScale> = Transformx.GetWorldScale(<>THIS.transform);
					<474:lowerLeft> = <>THIS.transform.position - <473:worldScale> * 0.5f;
					ref Vector3 reference = ref <475:interval>;
					reference = new Vector3(<473:worldScale>.x * (1f / Mathf.Max(1f, Mathf.Min(<>THIS.maxDisplayed - 1, (float)<466:numberOfScores> - 1f))), 0f, 0f);
					for (<476:i> = 0; <476:i> < <466:numberOfScores>; <476:i>++)
					{
						if ((string)<462:dates>[<476:i>] != "The Beginning of Time!")
						{
							GraphPopup graphPopupPrefab = <>THIS.graphPopupPrefab;
							Vector3 position = new Vector3(<475:interval>.x * (float)<476:i> + <474:lowerLeft>.x, <474:lowerLeft>.y + <>THIS.percentages[<476:i>] * <473:worldScale>.y, 0f);
							<477:graphPopup> = UnityEngine.Object.Instantiate(graphPopupPrefab, position, Quaternion.identity) as GraphPopup;
							Transform transform = <477:graphPopup>.transform;
							Vector3 position2 = new Vector3(<477:graphPopup>.transform.position.x, <477:graphPopup>.transform.position.y, <>THIS.graphDisplay.transform.localPosition.z + 0.1f);
							transform.position = position2;
							<477:graphPopup>.transform.parent = <>THIS.graphDisplay.transform;
							<478:position> = <477:graphPopup>.transform.localPosition;
							<478:position>.z = <>THIS.graphDisplay.transform.localPosition.z + 0.1f;
							<477:graphPopup>.transform.localPosition = <478:position>;
							<477:graphPopup>.transform.localScale = <>THIS.vertexScale;
							<477:graphPopup>.date = (string)<462:dates>[<476:i>];
							<477:graphPopup>.score = (int)<461:scores>[<476:i>];
							<477:graphPopup>.text.text = <477:graphPopup>.score.ToString("N0") + " Points\nOn " + <477:graphPopup>.date;
						}
					}
					<479:personalBestLinePosition> = <>THIS.personalBestLine.position;
					<479:personalBestLinePosition>.y = <474:lowerLeft>.y + ((float)<463:bestScore> - (float)<469:yMin>) / (float)<471:yRange> * <473:worldScale>.y;
					<>THIS.personalBestLine.position = <479:personalBestLinePosition>;
					<>THIS.smoothing = Mathf.Clamp(150 / ((<466:numberOfScores> <= 0) ? 1 : <466:numberOfScores>), 2, 40);
					<>THIS.blankGraphAlert.SetActiveRecursively(<466:numberOfScores> < 2);
					<>THIS.personalBestLine.gameObject.SetActiveRecursively(<466:numberOfScores> > 1);
					<>THIS.setup = true;
					goto case 1;
				}
				case 1:
					if (!<>THIS.rendered)
					{
						$current = 0;
						$PC = 1;
						return true;
					}
					UnityEngine.Object.Destroy(<>THIS.gameObject);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public Material material;

	private string gameNamePrefix = "Sudoku";

	public GraphPopup graphPopupPrefab;

	public GUITexture graphDisplay;

	public Transform personalBestLine;

	public Vector3 vertexScale;

	public GameObject blankGraphAlert;

	private int smoothing;

	private int maxDisplayed;

	private float[] percentages;

	private float timer;

	private bool setup;

	private bool rendered;

	public Graph()
	{
		ref Vector3 reference = ref vertexScale;
		reference = new Vector3(0.02430418f, 0.0359061f, 0.02690406f);
		smoothing = 10;
		maxDisplayed = 40;
		base..ctor();
	}

	private IEnumerator Start()
	{
		return new <Start>__178(this, initialized: false);
	}

	private void OnPostRender()
	{
		if (!setup)
		{
			return;
		}
		float num = 1f / Mathf.Max(1f, Mathf.Min(maxDisplayed - 1, (float)percentages.Length - 1f));
		material.SetPass(0);
		GL.PushMatrix();
		GL.LoadOrtho();
		GL.Begin(7);
		for (int i = 0; i < percentages.Length - 1 && i < maxDisplayed; i++)
		{
			Vector3 start = new Vector3((float)i * num, percentages[i], 1f);
			Vector3 end = new Vector3((float)(i + 1) * num, percentages[i + 1], 1f);
			Vector3 start2 = new Vector3((float)i * num, -0.1f, 1f);
			Vector3 end2 = new Vector3((float)(i + 1) * num, -0.1f, 1f);
			for (int j = 0; j < smoothing; j++)
			{
				GL.TexCoord2(0f, 1f);
				GL.Vertex(TopInterpolation(start, end, (float)j / (float)smoothing));
				GL.TexCoord2(1f, 1f);
				GL.Vertex(TopInterpolation(start, end, (float)(j + 1) / (float)smoothing));
				GL.TexCoord2(1f, 0f);
				GL.Vertex(BottomInterpolation(start2, end2, (float)(j + 1) / (float)smoothing));
				GL.TexCoord2(0f, 0f);
				GL.Vertex(BottomInterpolation(start2, end2, (float)j / (float)smoothing));
			}
		}
		GL.End();
		GL.PopMatrix();
		rendered = true;
	}

	private Vector3 TopInterpolation(Vector3 start, Vector3 end, float t)
	{
		return new Vector3(Mathf.Lerp(start.x, end.x, t), Mathfx.Hermite(start.y, end.y, t), Mathf.Lerp(start.z, end.z, t));
	}

	private Vector3 BottomInterpolation(Vector3 start, Vector3 end, float t)
	{
		return new Vector3(Mathf.Lerp(start.x, end.x, t), Mathf.Lerp(start.y, end.y, t), Mathf.Lerp(start.z, end.z, t));
	}
}
public class GraphPopup : MonoBehaviour
{
	private class <Activate>__179 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GraphPopup <>THIS;

		internal float <480:timer>;

		internal Vector3 <481:startScale>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Activate>__179(GraphPopup @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<>THIS.background.gameObject.SetActiveRecursively(state: true);
					<480:timer> = 0f;
					<481:startScale> = <>THIS.background.transform.localScale;
					goto case 1;
				case 1:
					if (!(<480:timer> >= <>THIS.activateLength))
					{
						<>THIS.background.transform.localScale = Vector3x.Berp(<481:startScale>, <>THIS.activatedSize, <480:timer> / <>THIS.activateLength);
						<480:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.background.transform.localScale = <>THIS.activatedSize;
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	private class <Deactivate>__180 : IEnumerator, IDisposable
	{
		private int $PC;

		private object $current;

		internal GraphPopup <>THIS;

		internal float <180:timer>;

		internal Vector3 <482:startScale>;

		internal Vector3 <483:endScale>;

		object IEnumerator.Current
		{
			get
			{
				if ($PC <= 0)
				{
					throw new InvalidOperationException();
				}
				return $current;
			}
		}

		public <Deactivate>__180(GraphPopup @this, bool initialized)
		{
			$PC = 0;
			if (initialized)
			{
				$PC = 0;
			}
			<>THIS = @this;
		}

		public bool MoveNext()
		{
			try
			{
				switch ($PC)
				{
				case 0:
					<180:timer> = 0f;
					<482:startScale> = <>THIS.background.transform.localScale;
					<483:endScale> = <>THIS.activatedSize * <>THIS.deactivatedSize;
					goto case 1;
				case 1:
					if (!(<180:timer> >= <>THIS.activateLength))
					{
						<>THIS.background.transform.localScale = Vector3.Lerp(<482:startScale>, <483:endScale>, <180:timer> / <>THIS.activateLength);
						<180:timer> += Time.deltaTime;
						$current = 0;
						$PC = 1;
						return true;
					}
					<>THIS.background.transform.localScale = <483:endScale>;
					<>THIS.background.gameObject.SetActiveRecursively(state: false);
					$PC = -1;
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				Dispose();
				throw;
			}
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
			switch ($PC)
			{
			case 0:
			case 1:
				return;
			}
			$PC = -1;
		}
	}

	public string date = "00/00/0000";

	public int score;

	public GUIText text;

	public GUITexture background;

	public float activateLength = 0.4f;

	public float deactivateLength = 0.3f;

	public float deactivatedSize = 0.01f;

	public Vector3 activatedSize;

	public AudioClip activateAudioClip;

	public float activateAudioVolume;

	public AudioClip deactivateAudioClip;

	public float deactivateAudioVolume;

	public GraphPopup()
	{
		ref Vector3 reference = ref activatedSize;
		reference = new Vector3(6.789186f, 2.107224f, 5.008798f);
		activateAudioVolume = 0.5f;
		deactivateAudioVolume = 0.5f;
		base..ctor();
	}

	private void Start()
	{
		Transform transform = background.transform;
		Vector3 localScale = new Vector3(deactivatedSize, deactivatedSize, 1f);
		transform.localScale = localScale;
		background.gameObject.SetActiveRecursively(state: false);
	}

	private void OnMouseEnter()
	{
		StopCoroutine("Deactivate");
		StartCoroutine("Activate");
		AudioSource.PlayClipAtPoint(activateAudioClip, Camera.main.transform.position, activateAudioVolume);
	}

	private void OnMouseExit()
	{
		StopCoroutine("Activate");
		StartCoroutine("Deactivate");
		AudioSource.PlayClipAtPoint(deactivateAudioClip, Camera.main.transform.position, deactivateAudioVolume);
	}

	private IEnumerator Activate()
	{
		return new <Activate>__179(this, initialized: false);
	}

	private IEnumerator Deactivate()
	{
		return new <Deactivate>__180(this, initialized: false);
	}
}
public class ReflectionCameraSetup : MonoBehaviour
{
	public float m_ClipPlaneOffset = 0.05f;

	public bool m_ReflectUpperSide = true;

	public bool m_DisablePixelLights = true;

	private int m_RestorePixelLightCount;

	private Camera m_SourceCamera;

	private void LateUpdate()
	{
		m_SourceCamera = Camera.main;
		if (!RenderTexture.enabled)
		{
			camera.enabled = false;
		}
		else if (!Graphics.supportsVertexProgram)
		{
			camera.enabled = false;
		}
		else if (camera.targetTexture == null)
		{
			UnityEngine.Debug.Log("No Render Texture assigned! Disabling reflection.");
			camera.enabled = false;
		}
		else if (!m_SourceCamera)
		{
			UnityEngine.Debug.Log("Reflection rendering requires that a Camera that is tagged \"MainCamera\"! Disabling reflection.");
			camera.enabled = false;
		}
		else
		{
			camera.enabled = true;
		}
	}

	private void OnPreCull()
	{
		if ((bool)m_SourceCamera)
		{
			camera.backgroundColor = m_SourceCamera.backgroundColor;
			Vector3 position = transform.position;
			Vector3 vector = transform.TransformDirection(Vector3.up);
			if (m_ReflectUpperSide)
			{
				float d = 0f - Vector3.Dot(vector, position) - m_ClipPlaneOffset;
				Vector4 plane = new Vector4(vector.x, vector.y, vector.z, d);
				Matrix4x4 reflectionMat = Matrix4x4.zero;
				CalculateReflectionMatrix(ref reflectionMat, plane);
				camera.worldToCameraMatrix = m_SourceCamera.worldToCameraMatrix * reflectionMat;
			}
			else
			{
				camera.worldToCameraMatrix = m_SourceCamera.worldToCameraMatrix;
			}
			Vector4 clipPlane = CameraSpacePlane(position, vector);
			Matrix4x4 projection = m_SourceCamera.projectionMatrix;
			CalculateObliqueMatrix(ref projection, clipPlane);
			camera.projectionMatrix = projection;
		}
		else
		{
			camera.ResetWorldToCameraMatrix();
		}
	}

	private void OnPreRender()
	{
		if (m_ReflectUpperSide)
		{
			GL.SetRevertBackfacing(revertBackFaces: true);
		}
		if (m_DisablePixelLights)
		{
			m_RestorePixelLightCount = Light.pixelLightCount;
			Light.pixelLightCount = 0;
		}
	}

	private void OnPostRender()
	{
		if (m_ReflectUpperSide)
		{
			GL.SetRevertBackfacing(revertBackFaces: false);
		}
		if (m_DisablePixelLights)
		{
			Light.pixelLightCount = m_RestorePixelLightCount;
		}
	}

	private static float sgn(float a)
	{
		if (a > 0f)
		{
			return 1f;
		}
		if (a < 0f)
		{
			return -1f;
		}
		return 0f;
	}

	private Vector4 CameraSpacePlane(Vector3 pos, Vector3 normal)
	{
		float num = ((!m_ReflectUpperSide) ? (-1f) : 1f);
		Vector3 v = pos + normal * (m_ClipPlaneOffset * num);
		Matrix4x4 worldToCameraMatrix = camera.worldToCameraMatrix;
		Vector3 lhs = worldToCameraMatrix.MultiplyPoint(v);
		Vector3 rhs = worldToCameraMatrix.MultiplyVector(normal).normalized * num;
		return new Vector4(rhs.x, rhs.y, rhs.z, 0f - Vector3.Dot(lhs, rhs));
	}

	private static void CalculateObliqueMatrix(ref Matrix4x4 projection, Vector4 clipPlane)
	{
		Vector4 b = default;
		b.x = (sgn(clipPlane.x) + projection[8]) / projection[0];
		b.y = (sgn(clipPlane.y) + projection[9]) / projection[5];
		b.z = -1f;
		b.w = (1f + projection[10]) / projection[14];
		Vector4 vector = clipPlane * (2f / Vector4.Dot(clipPlane, b));
		projection[2] = vector.x;
		projection[6] = vector.y;
		projection[10] = vector.z + 1f;
		projection[14] = vector.w;
	}

	private static void CalculateReflectionMatrix(ref Matrix4x4 reflectionMat, Vector4 plane)
	{
		reflectionMat.m00 = 1f - 2f * plane[0] * plane[0];
		reflectionMat.m01 = -2f * plane[0] * plane[1];
		reflectionMat.m02 = -2f * plane[0] * plane[2];
		reflectionMat.m03 = -2f * plane[3] * plane[0];
		reflectionMat.m10 = -2f * plane[1] * plane[0];
		reflectionMat.m11 = 1f - 2f * plane[1] * plane[1];
		reflectionMat.m12 = -2f * plane[1] * plane[2];
		reflectionMat.m13 = -2f * plane[3] * plane[1];
		reflectionMat.m20 = -2f * plane[2] * plane[0];
		reflectionMat.m21 = -2f * plane[2] * plane[1];
		reflectionMat.m22 = 1f - 2f * plane[2] * plane[2];
		reflectionMat.m23 = -2f * plane[3] * plane[2];
		reflectionMat.m30 = 0f;
		reflectionMat.m31 = 0f;
		reflectionMat.m32 = 0f;
		reflectionMat.m33 = 1f;
	}
}
public enum ButtonState
{
	normal = 0,
	inactive = 3,
	hover = 1,
	armed = 2
}
public enum InterpolationType
{
	Berp = 3,
	Hermite = 2,
	Sinusoidal = 1,
	Linear = 0
}
[Serializable]
public enum States
{
	EndGameDialog = 8,
	Paused = 2,
	IdleAfterGame = 10,
	Playing = 3,
	CodeBox = 12,
	DialogBox = 4,
	Won = 6,
	NewGameDialog = 7,
	BetweenGames = 11,
	GameOver = 5,
	ScoresDialog = 9,
	BlockingAnimation = 1
}
