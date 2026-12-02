using System;
using System.Collections.Generic;
using UnityEngine;

namespace Queens.Patches.Model
{
	public enum PatchesDifficulty
	{
		Easy = 0,
		Medium = 1,
		Hard = 2
	}

	public enum PatchesShapeType
	{
		Free = 0,
		Square = 1,
		Horizontal = 2,
		Vertical = 3
	}

	[Serializable]
	public struct PatchesClue
	{
		public int Id;
		public int X;
		public int Y;
		public int Area;
		public int ColorIndex;
		public PatchesShapeType Shape;

		public bool MatchesShape(int width, int height)
		{
			switch (Shape)
			{
				case PatchesShapeType.Square: return width == height;
				case PatchesShapeType.Horizontal: return width > height;
				case PatchesShapeType.Vertical: return height > width;
				default: return true;
			}
		}
	}

	[Serializable]
	public struct PatchesRect
	{
		public int ClueId;
		public int X;
		public int Y;
		public int Width;
		public int Height;

		public int Area => Width * Height;

		public bool Contains(int cx, int cy)
		{
			return cx >= X && cx < X + Width && cy >= Y && cy < Y + Height;
		}

		public bool Overlaps(PatchesRect other)
		{
			return X < other.X + other.Width &&
				   X + Width > other.X &&
				   Y < other.Y + other.Height &&
				   Y + Height > other.Y;
		}
	}

	public sealed class PatchesLevel
	{
		public int Size;
		public List<PatchesClue> Clues = new List<PatchesClue>();
		public List<PatchesRect> Solution = new List<PatchesRect>();
	}

	public struct PatchesHint
	{
		public bool Found;
		public PatchesRect Rect;
		public string ReasonTR;
		public string ReasonEN;
	}

	/// <summary>
	/// Patches (Shikaku) bulmacalarını üretir, tek çözümlü ve tahminsiz çözülebilir olduğunu doğrular
	/// ve açıklayıcı insan mantığı ipuçları sunar.
	/// </summary>
	public static class PatchesGenerator
	{
		public static PatchesLevel GenerateValidLevel(int size, int? deterministicSeed = null, PatchesDifficulty difficulty = PatchesDifficulty.Medium)
		{
			System.Random rng = deterministicSeed.HasValue
				? new System.Random(deterministicSeed.Value)
				: new System.Random(Guid.NewGuid().GetHashCode());

			int shapeHintPct = difficulty == PatchesDifficulty.Easy ? 75 : (difficulty == PatchesDifficulty.Hard ? 20 : 45);
			int maxArea = difficulty == PatchesDifficulty.Easy ? 6 : (difficulty == PatchesDifficulty.Hard ? 12 : 9);
			int targetCandidates = difficulty == PatchesDifficulty.Hard ? 4 : 1;

			PatchesLevel best = null;
			int bestScore = int.MinValue;
			int foundCount = 0;

			for (int attempt = 0; attempt < 220; attempt++)
			{
				PatchesLevel candidate = GenerateCandidate(size, rng, shapeHintPct, maxArea);
				if (candidate != null &&
					HasUniqueSolution(candidate) &&
					IsSolvableWithoutGuessing(candidate))
				{
					int score = ScoreDifficulty(candidate);
					if (best == null || score > bestScore)
					{
						best = candidate;
						bestScore = score;
					}
					foundCount++;
					if (foundCount >= targetCandidates)
						return best;
				}
			}

			return best ?? GenerateCandidate(size, new System.Random(deterministicSeed ?? 42), shapeHintPct, maxArea);
		}

		private static int ScoreDifficulty(PatchesLevel level)
		{
			int score = 0;
			for (int i = 0; i < level.Clues.Count; i++)
			{
				var c = level.Clues[i];
				if (c.Shape == PatchesShapeType.Free) score += 12;
				score += c.Area * 2;
			}
			return score;
		}

		private static PatchesLevel GenerateCandidate(int size, System.Random rng, int shapeHintPct, int maxArea)
		{
			int[,] grid = new int[size, size];
			for (int y = 0; y < size; y++)
				for (int x = 0; x < size; x++)
					grid[x, y] = -1;

			List<PatchesRect> rects = new List<PatchesRect>();
			if (!FillPartitionBacktrack(grid, size, rects, rng, maxArea))
				return null;

			PatchesLevel level = new PatchesLevel { Size = size };
			for (int i = 0; i < rects.Count; i++)
			{
				PatchesRect r = rects[i];
				r.ClueId = i;
				level.Solution.Add(r);

				int cx = r.X + rng.Next(0, r.Width);
				int cy = r.Y + rng.Next(0, r.Height);
				PatchesShapeType shape;
				if (r.Width == r.Height)
					shape = rng.Next(0, 100) < shapeHintPct ? PatchesShapeType.Square : PatchesShapeType.Free;
				else if (r.Width > r.Height)
					shape = rng.Next(0, 100) < shapeHintPct ? PatchesShapeType.Horizontal : PatchesShapeType.Free;
				else
					shape = rng.Next(0, 100) < shapeHintPct ? PatchesShapeType.Vertical : PatchesShapeType.Free;
				level.Clues.Add(new PatchesClue
				{
					Id = i,
					X = cx,
					Y = cy,
					Area = r.Area,
					ColorIndex = i,
					Shape = shape
				});
			}

			return level;
		}

		private static bool FillPartitionBacktrack(int[,] grid, int size, List<PatchesRect> rects, System.Random rng, int maxArea)
		{
			int startX = -1, startY = -1;
			for (int y = 0; y < size && startX == -1; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (grid[x, y] == -1)
					{
						startX = x;
						startY = y;
						break;
					}
				}
			}

			if (startX == -1)
				return true;

			List<PatchesRect> options = new List<PatchesRect>();
			for (int h = 1; h <= size - startY; h++)
			{
				for (int w = 1; w <= size - startX; w++)
				{
					int area = w * h;
					if (area < 2 || area > maxArea) continue;
					if (!CanPlaceRect(grid, startX, startY, w, h)) continue;

					options.Add(new PatchesRect
					{
						ClueId = rects.Count,
						X = startX,
						Y = startY,
						Width = w,
						Height = h
					});
				}
			}

			if (options.Count == 0)
				return false;

			// Karıştır
			for (int i = options.Count - 1; i > 0; i--)
			{
				int j = rng.Next(0, i + 1);
				var tmp = options[i];
				options[i] = options[j];
				options[j] = tmp;
			}

			for (int i = 0; i < options.Count; i++)
			{
				PatchesRect r = options[i];
				MarkRect(grid, r, r.ClueId);
				rects.Add(r);

				if (FillPartitionBacktrack(grid, size, rects, rng, maxArea))
					return true;

				rects.RemoveAt(rects.Count - 1);
				MarkRect(grid, r, -1);
			}

			return false;
		}

		private static bool CanPlaceRect(int[,] grid, int x, int y, int w, int h)
		{
			for (int dy = 0; dy < h; dy++)
				for (int dx = 0; dx < w; dx++)
					if (grid[x + dx, y + dy] != -1)
						return false;
			return true;
		}

		private static void MarkRect(int[,] grid, PatchesRect r, int value)
		{
			for (int dy = 0; dy < r.Height; dy++)
				for (int dx = 0; dx < r.Width; dx++)
					grid[r.X + dx, r.Y + dy] = value;
		}

		public static List<PatchesRect> GetCandidateRectsForClue(PatchesLevel level, int clueIndex, int[,] occupiedGrid = null)
		{
			PatchesClue clue = level.Clues[clueIndex];
			int size = level.Size;
			List<PatchesRect> result = new List<PatchesRect>();

			for (int h = 1; h <= clue.Area; h++)
			{
				if (clue.Area % h != 0) continue;
				int w = clue.Area / h;
				if (w > size || h > size) continue;
				if (!clue.MatchesShape(w, h)) continue;

				int minX = Mathf.Max(0, clue.X - w + 1);
				int maxX = Mathf.Min(clue.X, size - w);
				int minY = Mathf.Max(0, clue.Y - h + 1);
				int maxY = Mathf.Min(clue.Y, size - h);

				for (int ry = minY; ry <= maxY; ry++)
				{
					for (int rx = minX; rx <= maxX; rx++)
					{
						bool blocked = false;
						if (occupiedGrid != null)
						{
							for (int dy = 0; dy < h && !blocked; dy++)
								for (int dx = 0; dx < w; dx++)
									if (occupiedGrid[rx + dx, ry + dy] != -1)
									{ blocked = true; break; }
						}
						if (blocked) continue;

						// Başka bir ipucu içeriyor mu?
						bool hasOtherClue = false;
						for (int c = 0; c < level.Clues.Count; c++)
						{
							if (c == clueIndex) continue;
							var other = level.Clues[c];
							if (other.X >= rx && other.X < rx + w && other.Y >= ry && other.Y < ry + h)
							{
								hasOtherClue = true;
								break;
							}
						}
						if (hasOtherClue) continue;

						result.Add(new PatchesRect
						{
							ClueId = clue.Id,
							X = rx,
							Y = ry,
							Width = w,
							Height = h
						});
					}
				}
			}

			return result;
		}

		public static bool HasUniqueSolution(PatchesLevel level)
		{
			if (level == null || level.Clues == null || level.Clues.Count == 0)
				return false;

			int size = level.Size;
			int clueCount = level.Clues.Count;
			List<PatchesRect>[] allCandidates = new List<PatchesRect>[clueCount];
			for (int i = 0; i < clueCount; i++)
			{
				allCandidates[i] = GetCandidateRectsForClue(level, i);
				if (allCandidates[i].Count == 0) return false;
			}

			int[,] grid = new int[size, size];
			for (int y = 0; y < size; y++)
				for (int x = 0; x < size; x++)
					grid[x, y] = -1;

			bool[] clueUsed = new bool[clueCount];
			int solutions = 0;
			CountSolutionsMRV(grid, size, clueCount, allCandidates, clueUsed, 0, ref solutions);
			return solutions == 1;
		}

		private static void CountSolutionsMRV(
			int[,] grid,
			int size,
			int clueCount,
			List<PatchesRect>[] allCandidates,
			bool[] clueUsed,
			int placedCount,
			ref int solutions)
		{
			if (solutions >= 2) return;
			if (placedCount == clueCount)
			{
				solutions++;
				return;
			}

			// En az geçerli adayı olan ipucunu seç (MRV)
			int bestClue = -1;
			List<PatchesRect> bestOptions = null;
			for (int i = 0; i < clueCount; i++)
			{
				if (clueUsed[i]) continue;
				List<PatchesRect> valid = new List<PatchesRect>();
				var cands = allCandidates[i];
				for (int k = 0; k < cands.Count; k++)
				{
					if (CanPlaceRect(grid, cands[k].X, cands[k].Y, cands[k].Width, cands[k].Height))
						valid.Add(cands[k]);
				}
				if (valid.Count == 0) return;
				if (bestClue == -1 || valid.Count < bestOptions.Count)
				{
					bestClue = i;
					bestOptions = valid;
					if (bestOptions.Count == 1) break;
				}
			}

			if (bestClue == -1) return;

			clueUsed[bestClue] = true;
			for (int k = 0; k < bestOptions.Count; k++)
			{
				PatchesRect r = bestOptions[k];
				MarkRect(grid, r, bestClue);
				CountSolutionsMRV(grid, size, clueCount, allCandidates, clueUsed, placedCount + 1, ref solutions);
				MarkRect(grid, r, -1);
				if (solutions >= 2) break;
			}
			clueUsed[bestClue] = false;
		}

		public static bool IsSolvableWithoutGuessing(PatchesLevel level)
		{
			if (level == null || level.Clues.Count == 0) return false;
			int size = level.Size;
			List<PatchesRect> placed = new List<PatchesRect>();

			int guard = level.Clues.Count + 4;
			while (placed.Count < level.Clues.Count && guard-- > 0)
			{
				PatchesHint hint = GetNextLogicalHint(level, placed);
				if (!hint.Found) break;
				placed.Add(hint.Rect);
			}

			return placed.Count == level.Clues.Count;
		}

		public static PatchesHint GetNextLogicalHint(PatchesLevel level, List<PatchesRect> currentPatches)
		{
			int size = level.Size;
			int[,] occupied = new int[size, size];
			for (int y = 0; y < size; y++)
				for (int x = 0; x < size; x++)
					occupied[x, y] = -1;

			bool[] clueCovered = new bool[level.Clues.Count];
			if (currentPatches != null)
			{
				for (int p = 0; p < currentPatches.Count; p++)
				{
					PatchesRect r = currentPatches[p];
					MarkRect(occupied, r, p);
					for (int c = 0; c < level.Clues.Count; c++)
					{
						if (r.Contains(level.Clues[c].X, level.Clues[c].Y))
							clueCovered[c] = true;
					}
				}
			}

			List<PatchesRect>[] candsByClue = new List<PatchesRect>[level.Clues.Count];
			for (int i = 0; i < level.Clues.Count; i++)
			{
				if (clueCovered[i]) continue;
				candsByClue[i] = GetCandidateRectsForClue(level, i, occupied);

				// KURAL 1: Bu sayının sığabileceği tek bir geçerli dikdörtgen kaldıysa
				if (candsByClue[i].Count == 1)
				{
					PatchesClue clue = level.Clues[i];
					return new PatchesHint
					{
						Found = true,
						Rect = candsByClue[i][0],
						ReasonTR = $"{clue.Area} sayısının sığabileceği tek geçerli dikdörtgen burası olduğu için parsel yerleştirildi.",
						ReasonEN = $"Only one valid rectangle remains for clue {clue.Area}, so this patch belongs here."
					};
				}
			}

			// KURAL 2: Boş bir kareye ulaşabilen tek bir aday dikdörtgen varsa
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (occupied[x, y] != -1) continue;

					int coverCount = 0;
					PatchesRect onlyRect = default;
					int onlyClueArea = 0;

					for (int i = 0; i < level.Clues.Count; i++)
					{
						if (clueCovered[i] || candsByClue[i] == null) continue;
						for (int k = 0; k < candsByClue[i].Count; k++)
						{
							if (candsByClue[i][k].Contains(x, y))
							{
								coverCount++;
								onlyRect = candsByClue[i][k];
								onlyClueArea = level.Clues[i].Area;
								if (coverCount > 1) break;
							}
						}
						if (coverCount > 1) break;
					}

					if (coverCount == 1)
					{
						return new PatchesHint
						{
							Found = true,
							Rect = onlyRect,
							ReasonTR = $"({x + 1}, {y + 1}) karesini kapsayabilen tek geçerli dikdörtgen {onlyClueArea} sayısına ait olduğu için yerleştirildi.",
							ReasonEN = $"Only one valid rectangle (from clue {onlyClueArea}) can cover square ({x + 1}, {y + 1})."
						};
					}
				}
			}

			return new PatchesHint { Found = false };
		}
	}
}
