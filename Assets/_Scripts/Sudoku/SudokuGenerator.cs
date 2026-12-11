using System;
using System.Collections.Generic;

namespace Queens.Sudoku
{
	public enum SudokuDifficulty
	{
		Easy = 0,
		Medium = 1,
		Hard = 2
	}

	public sealed class SudokuPuzzle
	{
		public int[] Givens;   // 81 ints (0 = empty, 1..9 = fixed clue)
		public int[] Solution; // 81 ints (1..9)
		public SudokuDifficulty Difficulty;
	}

	/// <summary>
	/// Tek çözümlü 9x9 klasik Sudoku bulmacaları üretir (deterministik seed destekli).
	/// </summary>
	public static class SudokuGenerator
	{
		public static SudokuPuzzle Generate(SudokuDifficulty difficulty, int? seed = null)
		{
			System.Random rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();

			int[] solution = new int[81];
			FillBoard(solution, 0, rng);

			int[] puzzle = (int[])solution.Clone();
			int targetClues = difficulty == SudokuDifficulty.Easy ? 40 : (difficulty == SudokuDifficulty.Medium ? 32 : 25);

			List<int> indices = new List<int>(81);
			for (int i = 0; i < 81; i++) indices.Add(i);
			Shuffle(indices, rng);

			int remaining = 81;
			for (int i = 0; i < indices.Count && remaining > targetClues; i++)
			{
				int idx = indices[i];
				int backup = puzzle[idx];
				puzzle[idx] = 0;

				int[] copy = (int[])puzzle.Clone();
				if (CountSolutions(copy, 2) == 1 && IsHumanSolvable(puzzle, difficulty))
					remaining--;
				else
					puzzle[idx] = backup;
			}

			return new SudokuPuzzle
			{
				Givens = puzzle,
				Solution = solution,
				Difficulty = difficulty
			};
		}

		/// <summary>
		/// Bulmacanın tahmin gerektirmeden insan mantığıyla (Singles, Locked Candidates, Naked Pairs)
		/// tamamen çözülebilir olup olmadığını doğrular.
		/// </summary>
		public static bool IsHumanSolvable(int[] givens, SudokuDifficulty difficulty)
		{
			if (givens == null || givens.Length != 81) return false;
			int[] b = (int[])givens.Clone();
			int[] cand = new int[81];
			const int allMask = 0x3FE; // bits 1..9

			for (int i = 0; i < 81; i++)
				cand[i] = b[i] == 0 ? allMask : 0;

			for (int i = 0; i < 81; i++)
			{
				if (b[i] != 0)
					EliminatePeers(cand, i / 9, i % 9, b[i]);
			}

			bool allowLocked = difficulty >= SudokuDifficulty.Medium;
			bool allowPairs = difficulty >= SudokuDifficulty.Hard;

			while (true)
			{
				bool progress = false;

				// 1. Naked Singles
				for (int i = 0; i < 81; i++)
				{
					if (b[i] != 0) continue;
					int m = cand[i];
					if (m == 0) return false;
					if ((m & (m - 1)) == 0)
					{
						int d = BitToDigit(m);
						PlaceDigit(b, cand, i, d);
						progress = true;
					}
				}
				if (progress) continue;

				// 2. Hidden Singles (rows, cols, boxes)
				if (ApplyHiddenSingles(b, cand))
					continue;

				// 3. Locked Candidates (Pointing & Claiming)
				if (allowLocked && ApplyLockedCandidates(cand))
					continue;

				// 4. Naked Pairs
				if (allowPairs && ApplyNakedPairs(cand))
					continue;

				break;
			}

			for (int i = 0; i < 81; i++)
				if (b[i] == 0) return false;
			return true;
		}

		private static void PlaceDigit(int[] b, int[] cand, int idx, int d)
		{
			b[idx] = d;
			cand[idx] = 0;
			EliminatePeers(cand, idx / 9, idx % 9, d);
		}

		private static void EliminatePeers(int[] cand, int r, int c, int d)
		{
			int bit = ~(1 << d);
			int rowStart = r * 9;
			for (int i = 0; i < 9; i++)
			{
				cand[rowStart + i] &= bit;
				cand[i * 9 + c] &= bit;
			}
			int br = (r / 3) * 3;
			int bc = (c / 3) * 3;
			for (int dr = 0; dr < 3; dr++)
				for (int dc = 0; dc < 3; dc++)
					cand[(br + dr) * 9 + (bc + dc)] &= bit;
		}

		private static bool ApplyHiddenSingles(int[] b, int[] cand)
		{
			bool changed = false;
			for (int u = 0; u < 27; u++)
			{
				for (int d = 1; d <= 9; d++)
				{
					int bit = 1 << d;
					int hitIdx = -1;
					int count = 0;
					bool already = false;
					for (int k = 0; k < 9; k++)
					{
						int idx = GetUnitCell(u, k);
						if (b[idx] == d) { already = true; break; }
						if (b[idx] == 0 && (cand[idx] & bit) != 0)
						{
							hitIdx = idx;
							count++;
							if (count > 1) break;
						}
					}
					if (!already && count == 1 && hitIdx >= 0)
					{
						PlaceDigit(b, cand, hitIdx, d);
						changed = true;
					}
				}
			}
			return changed;
		}

		private static bool ApplyLockedCandidates(int[] cand)
		{
			bool changed = false;

			// Pointing: box -> row / col
			for (int box = 0; box < 9; box++)
			{
				int br = (box / 3) * 3;
				int bc = (box % 3) * 3;
				for (int d = 1; d <= 9; d++)
				{
					int bit = 1 << d;
					int rowMask = 0, colMask = 0;
					for (int dr = 0; dr < 3; dr++)
					{
						for (int dc = 0; dc < 3; dc++)
						{
							int idx = (br + dr) * 9 + (bc + dc);
							if ((cand[idx] & bit) != 0)
							{
								rowMask |= 1 << (br + dr);
								colMask |= 1 << (bc + dc);
							}
						}
					}
					if (rowMask != 0 && (rowMask & (rowMask - 1)) == 0)
					{
						int targetR = 0;
						while ((rowMask & (1 << targetR)) == 0) targetR++;
						for (int c = 0; c < 9; c++)
						{
							if (c >= bc && c < bc + 3) continue;
							int idx = targetR * 9 + c;
							if ((cand[idx] & bit) != 0) { cand[idx] &= ~bit; changed = true; }
						}
					}
					if (colMask != 0 && (colMask & (colMask - 1)) == 0)
					{
						int targetC = 0;
						while ((colMask & (1 << targetC)) == 0) targetC++;
						for (int r = 0; r < 9; r++)
						{
							if (r >= br && r < br + 3) continue;
							int idx = r * 9 + targetC;
							if ((cand[idx] & bit) != 0) { cand[idx] &= ~bit; changed = true; }
						}
					}
				}
			}

			// Claiming: row / col -> box
			for (int r = 0; r < 9; r++)
			{
				for (int d = 1; d <= 9; d++)
				{
					int bit = 1 << d;
					int boxColMask = 0;
					for (int c = 0; c < 9; c++)
						if ((cand[r * 9 + c] & bit) != 0) boxColMask |= 1 << (c / 3);
					if (boxColMask != 0 && (boxColMask & (boxColMask - 1)) == 0)
					{
						int bcGroup = 0;
						while ((boxColMask & (1 << bcGroup)) == 0) bcGroup++;
						int br = (r / 3) * 3;
						int bc = bcGroup * 3;
						for (int dr = 0; dr < 3; dr++)
						{
							if (br + dr == r) continue;
							for (int dc = 0; dc < 3; dc++)
							{
								int idx = (br + dr) * 9 + (bc + dc);
								if ((cand[idx] & bit) != 0) { cand[idx] &= ~bit; changed = true; }
							}
						}
					}
				}
			}

			for (int c = 0; c < 9; c++)
			{
				for (int d = 1; d <= 9; d++)
				{
					int bit = 1 << d;
					int boxRowMask = 0;
					for (int r = 0; r < 9; r++)
						if ((cand[r * 9 + c] & bit) != 0) boxRowMask |= 1 << (r / 3);
					if (boxRowMask != 0 && (boxRowMask & (boxRowMask - 1)) == 0)
					{
						int brGroup = 0;
						while ((boxRowMask & (1 << brGroup)) == 0) brGroup++;
						int br = brGroup * 3;
						int bc = (c / 3) * 3;
						for (int dr = 0; dr < 3; dr++)
						{
							for (int dc = 0; dc < 3; dc++)
							{
								if (bc + dc == c) continue;
								int idx = (br + dr) * 9 + (bc + dc);
								if ((cand[idx] & bit) != 0) { cand[idx] &= ~bit; changed = true; }
							}
						}
					}
				}
			}

			return changed;
		}

		private static bool ApplyNakedPairs(int[] cand)
		{
			bool changed = false;
			for (int u = 0; u < 27; u++)
			{
				for (int a = 0; a < 9; a++)
				{
					int idxA = GetUnitCell(u, a);
					int mA = cand[idxA];
					if (CountBits(mA) != 2) continue;
					for (int b = a + 1; b < 9; b++)
					{
						int idxB = GetUnitCell(u, b);
						if (cand[idxB] != mA) continue;
						for (int k = 0; k < 9; k++)
						{
							if (k == a || k == b) continue;
							int idxK = GetUnitCell(u, k);
							if ((cand[idxK] & mA) != 0)
							{
								cand[idxK] &= ~mA;
								changed = true;
							}
						}
					}
				}
			}
			return changed;
		}

		private static int GetUnitCell(int unit, int k)
		{
			if (unit < 9) return unit * 9 + k;
			if (unit < 18) return k * 9 + (unit - 9);
			int box = unit - 18;
			int br = (box / 3) * 3;
			int bc = (box % 3) * 3;
			return (br + k / 3) * 9 + (bc + k % 3);
		}

		private static int BitToDigit(int singleBitMask)
		{
			for (int d = 1; d <= 9; d++)
				if ((singleBitMask & (1 << d)) != 0) return d;
			return 0;
		}

		private static int CountBits(int mask)
		{
			int c = 0;
			while (mask != 0)
			{
				mask &= mask - 1;
				c++;
			}
			return c;
		}

		private static bool FillBoard(int[] board, int idx, System.Random rng)
		{
			if (idx >= 81) return true;
			if (board[idx] != 0) return FillBoard(board, idx + 1, rng);

			int r = idx / 9;
			int c = idx % 9;
			int[] nums = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
			Shuffle(nums, rng);

			for (int i = 0; i < 9; i++)
			{
				int n = nums[i];
				if (IsValid(board, r, c, n))
				{
					board[idx] = n;
					if (FillBoard(board, idx + 1, rng)) return true;
					board[idx] = 0;
				}
			}
			return false;
		}

		private static int CountSolutions(int[] board, int limit)
		{
			int bestIdx = -1;
			int bestCount = 10;
			int bestMask = 0;

			for (int i = 0; i < 81; i++)
			{
				if (board[i] != 0) continue;
				int r = i / 9;
				int c = i % 9;
				int mask = 0;
				int count = 0;
				for (int n = 1; n <= 9; n++)
				{
					if (IsValid(board, r, c, n))
					{
						mask |= 1 << n;
						count++;
					}
				}
				if (count == 0) return 0;
				if (count < bestCount)
				{
					bestCount = count;
					bestIdx = i;
					bestMask = mask;
					if (count == 1) break;
				}
			}

			if (bestIdx < 0) return 1;

			int total = 0;
			for (int n = 1; n <= 9; n++)
			{
				if ((bestMask & (1 << n)) == 0) continue;
				board[bestIdx] = n;
				total += CountSolutions(board, limit - total);
				board[bestIdx] = 0;
				if (total >= limit) return total;
			}
			return total;
		}

		private static bool IsValid(int[] board, int r, int c, int val)
		{
			int rowStart = r * 9;
			for (int i = 0; i < 9; i++)
			{
				if (board[rowStart + i] == val) return false;
				if (board[i * 9 + c] == val) return false;
			}

			int br = (r / 3) * 3;
			int bc = (c / 3) * 3;
			for (int dr = 0; dr < 3; dr++)
				for (int dc = 0; dc < 3; dc++)
					if (board[(br + dr) * 9 + (bc + dc)] == val) return false;

			return true;
		}

		private static void Shuffle(IList<int> list, System.Random rng)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int j = rng.Next(i + 1);
				int tmp = list[i];
				list[i] = list[j];
				list[j] = tmp;
			}
		}
	}
}
