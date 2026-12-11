using System;
using System.Collections.Generic;

namespace Queens.Flow
{
	public enum FlowDifficulty
	{
		Easy = 0,   // 5x5
		Medium = 1, // 6x6
		Hard = 2    // 7x7
	}

	public sealed class FlowPuzzle
	{
		public int Size;
		public int ColorCount;
		public int[] Endpoints; // Size * Size: 0 = empty, 1..ColorCount = color dot
		public List<int>[] SolutionPaths; // 0..ColorCount-1 -> ordered cell indices
		public FlowDifficulty Difficulty;
	}

	/// <summary>
	/// Izgaranın tamamını çakışmasız kaplayan garantili çözümlü Flow (Numberlink) bulmacaları üretir.
	/// </summary>
	public static class FlowGenerator
	{
		private static readonly int[] Dr = { -1, 1, 0, 0 };
		private static readonly int[] Dc = { 0, 0, -1, 1 };

		public static FlowPuzzle Generate(FlowDifficulty difficulty, int? seed = null)
		{
			int size = difficulty == FlowDifficulty.Easy ? 5 : (difficulty == FlowDifficulty.Medium ? 6 : 7);
			Random rng = seed.HasValue ? new Random(seed.Value) : new Random();

			int total = size * size;
			List<int> ham = null;
			for (int attempt = 0; attempt < 12; attempt++)
			{
				ham = BuildHamiltonianPath(size, rng);
				if (ham != null && ham.Count == total) break;
			}

			if (ham == null || ham.Count != total)
				ham = BuildSnakePath(size, rng);

			int minLen = 4;
			int maxLen = difficulty == FlowDifficulty.Easy ? 7 : (difficulty == FlowDifficulty.Medium ? 8 : 9);

			List<List<int>> segments = PartitionPath(ham, size, minLen, maxLen, rng);
			int colorCount = segments.Count;
			int[] endpoints = new int[total];
			for (int c = 0; c < colorCount; c++)
			{
				List<int> seg = segments[c];
				endpoints[seg[0]] = c + 1;
				endpoints[seg[seg.Count - 1]] = c + 1;
			}

			return new FlowPuzzle
			{
				Size = size,
				ColorCount = colorCount,
				Endpoints = endpoints,
				SolutionPaths = segments.ToArray(),
				Difficulty = difficulty
			};
		}

		private static List<int> BuildHamiltonianPath(int size, Random rng)
		{
			int total = size * size;
			bool[] visited = new bool[total];
			List<int> path = new List<int>(total);
			int start = rng.Next(total);
			// Tek boyutlu ızgarada (5x5, 7x7) Hamiltonian yol yalnızca (r+c) % 2 == 0 olan çoğunluk karesinden başlayabilir
			if ((size % 2 == 1) && (((start / size) + (start % size)) % 2 != 0))
			{
				for (int tries = 0; tries < 10; tries++)
				{
					int cand = rng.Next(total);
					if (((cand / size) + (cand % size)) % 2 == 0)
					{
						start = cand;
						break;
					}
				}
				if (((start / size) + (start % size)) % 2 != 0)
					start = 0;
			}

			int stepsLeft = 450;
			if (DfsHamiltonian(start, size, total, visited, path, rng, ref stepsLeft))
				return path;
			return null;
		}

		private static bool DfsHamiltonian(int curr, int size, int total, bool[] visited, List<int> path, Random rng, ref int stepsLeft)
		{
			if (stepsLeft-- <= 0) return false;
			visited[curr] = true;
			path.Add(curr);
			if (path.Count == total) return true;

			int r = curr / size;
			int c = curr % size;
			List<(int idx, int deg, int tie)> neighbors = new List<(int, int, int)>(4);

			for (int d = 0; d < 4; d++)
			{
				int nr = r + Dr[d];
				int nc = c + Dc[d];
				if (nr < 0 || nr >= size || nc < 0 || nc >= size) continue;
				int nIdx = nr * size + nc;
				if (visited[nIdx]) continue;

				int deg = 0;
				for (int k = 0; k < 4; k++)
				{
					int kr = nr + Dr[k];
					int kc = nc + Dc[k];
					if (kr >= 0 && kr < size && kc >= 0 && kc < size && !visited[kr * size + kc])
						deg++;
				}
				neighbors.Add((nIdx, deg, rng.Next()));
			}

			neighbors.Sort((a, b) =>
			{
				int cmp = a.deg.CompareTo(b.deg);
				return cmp != 0 ? cmp : a.tie.CompareTo(b.tie);
			});

			for (int i = 0; i < neighbors.Count; i++)
			{
				if (DfsHamiltonian(neighbors[i].idx, size, total, visited, path, rng, ref stepsLeft))
					return true;
				if (stepsLeft <= 0) break;
			}

			visited[curr] = false;
			path.RemoveAt(path.Count - 1);
			return false;
		}

		private static List<int> BuildSnakePath(int size, Random rng)
		{
			bool transpose = rng.Next(2) == 0;
			bool flipR = rng.Next(2) == 0;
			bool flipC = rng.Next(2) == 0;
			List<int> path = new List<int>(size * size);
			for (int r = 0; r < size; r++)
			{
				for (int step = 0; step < size; step++)
				{
					int c = (r % 2 == 0) ? step : (size - 1 - step);
					int rr = flipR ? (size - 1 - r) : r;
					int cc = flipC ? (size - 1 - c) : c;
					int idx = transpose ? (cc * size + rr) : (rr * size + cc);
					path.Add(idx);
				}
			}
			return path;
		}

		private static List<List<int>> PartitionPath(List<int> ham, int size, int minLen, int maxLen, Random rng)
		{
			List<List<int>> segments = new List<List<int>>();
			int idx = 0;
			int total = ham.Count;

			while (idx < total)
			{
				int rem = total - idx;
				int take;
				if (rem <= maxLen)
				{
					take = rem;
				}
				else
				{
					int upper = Math.Min(maxLen, rem - minLen);
					if (upper < minLen) take = rem;
					else
					{
						// Uç noktaların birbirine bitişik olmadığı uzunluğu tercih et
						List<int> good = new List<int>();
						for (int len = minLen; len <= upper; len++)
						{
							int a = ham[idx];
							int b = ham[idx + len - 1];
							int dist = Math.Abs(a / size - b / size) + Math.Abs(a % size - b % size);
							if (dist > 1) good.Add(len);
						}
						take = good.Count > 0 ? good[rng.Next(good.Count)] : rng.Next(minLen, upper + 1);
					}
				}

				List<int> seg = new List<int>(take);
				for (int k = 0; k < take; k++)
					seg.Add(ham[idx + k]);
				segments.Add(seg);
				idx += take;
			}

			return segments;
		}
	}
}
