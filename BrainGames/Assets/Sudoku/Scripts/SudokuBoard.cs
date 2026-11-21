using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace BigBangBrain
{
	public class SudokuBoard
	{
		public struct Point
		{
			public int row;

			public int col;

			public Point(int row, int col)
			{
				this.row = row;
				this.col = col;
			}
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
			string text = Application.streamingAssetsPath + "/puzzles/";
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

		public bool IsGiven(int row, int col)
		{
			return row >= 0 && row < 9 && col >= 0 && col < 9 && m_Givens[row, col] != 0;
		}

		// 1..9 if that pencil mark is set on the cell, else 0
		public int GetMarker(int row, int col, int mark)
		{
			Point p = CellToMarkerMatrix(row, col, mark);
			return p.row < 0 ? 0 : m_Markers[p.row, p.col];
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
}
