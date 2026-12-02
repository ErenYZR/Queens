using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Queens.Wordle.Model;
using UnityEngine;

namespace Queens.WordLadder.Model
{
	public struct WordLadderPuzzle
	{
		public string StartWord;
		public string TargetWord;
		public List<string> ShortestPath;
	}

	/// <summary>
	/// 4 harfli yaygın kelimelerden oluşan grafik ve BFS ile garantili çözülebilir Kelime Merdiveni bulmacaları üretir.
	/// </summary>
	public class WordLadderBank
	{
		private const int WordLength = 4;

		private static readonly Dictionary<WordleLanguage, Task<WordLadderBank>> PreloadTasks =
			new Dictionary<WordleLanguage, Task<WordLadderBank>>();

		private readonly HashSet<string> _validWords = new HashSet<string>();
		private readonly List<string> _commonWords = new List<string>();
		private readonly HashSet<string> _commonSet = new HashSet<string>();
		private readonly Dictionary<string, List<string>> _patternBuckets = new Dictionary<string, List<string>>();
		private readonly WordleLanguage _language;
		private readonly System.Random _rng = new System.Random();

		public static Task<WordLadderBank> PreloadAsync(WordleLanguage language)
		{
			if (PreloadTasks.TryGetValue(language, out var existing) && existing != null)
				return existing;

			string freqText = Resources.Load<TextAsset>(language == WordleLanguage.TR ? "WordLists/middle_tr" : "WordLists/middle_en")?.text;
			string dictText = Resources.Load<TextAsset>(language == WordleLanguage.TR ? "WordLists/middle_dict_tr" : "WordLists/middle_dict_en")?.text;

			Task<WordLadderBank> task = Task.Run(() => new WordLadderBank(language, freqText, dictText));
			PreloadTasks[language] = task;
			return task;
		}

		public static WordLadderBank GetOrCreateSync(WordleLanguage language)
		{
			return PreloadAsync(language).GetAwaiter().GetResult();
		}

		private WordLadderBank(WordleLanguage language, string freqText, string dictText)
		{
			_language = language;

			if (!string.IsNullOrEmpty(dictText))
			{
				string[] dictLines = dictText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
				for (int i = 0; i < dictLines.Length; i++)
				{
					string w = WordleCulture.ToUpper(dictLines[i], _language);
					if (w.Length == WordLength && !w.Contains(" "))
						_validWords.Add(w);
				}
			}

			if (!string.IsNullOrEmpty(freqText))
			{
				string[] freqLines = freqText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
				int limit = Math.Min(freqLines.Length, 10000);
				for (int i = 0; i < limit; i++)
				{
					string w = WordleCulture.ToUpper(freqLines[i], _language);
					if (w.Length == WordLength && _validWords.Contains(w) &&
						WordContentFilter.IsAppropriateForPuzzle(w, _language) && _commonSet.Add(w))
					{
						_commonWords.Add(w);
					}
				}
			}

			if (_commonWords.Count < 50)
			{
				foreach (string w in _validWords)
				{
					if (WordContentFilter.IsAppropriateForPuzzle(w, _language) && _commonSet.Add(w)) _commonWords.Add(w);
					if (_commonWords.Count >= 500) break;
				}
			}

			// 1 harf komşuluğu için wildcard kovaları (*API, K*PI, KA*I, KAP*)
			foreach (string w in _validWords)
			{
				if (!WordContentFilter.IsAppropriateForPuzzle(w, _language)) continue;
				char[] chars = w.ToCharArray();
				for (int pos = 0; pos < WordLength; pos++)
				{
					char orig = chars[pos];
					chars[pos] = '*';
					string pat = new string(chars);
					if (!_patternBuckets.TryGetValue(pat, out var list))
					{
						list = new List<string>();
						_patternBuckets[pat] = list;
					}
					list.Add(w);
					chars[pos] = orig;
				}
			}
		}

		public bool IsValidWord(string word)
		{
			string norm = WordleCulture.ToUpper(word, _language);
			return norm.Length == WordLength && _validWords.Contains(norm);
		}

		public static bool DifferByOneLetter(string a, string b)
		{
			if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a.Length != b.Length)
				return false;

			int diff = 0;
			for (int i = 0; i < a.Length; i++)
			{
				if (a[i] != b[i])
				{
					diff++;
					if (diff > 1) return false;
				}
			}
			return diff == 1;
		}

		public WordLadderPuzzle CreatePuzzle()
		{
			return CreatePuzzleWithRng(_rng);
		}

		public WordLadderPuzzle CreateDeterministicPuzzle(int seed)
		{
			return CreatePuzzleWithRng(new System.Random(seed));
		}

		private WordLadderPuzzle CreatePuzzleWithRng(System.Random rng)
		{
			if (_commonWords.Count < 2)
			{
				return new WordLadderPuzzle
				{
					StartWord = "KAPI",
					TargetWord = "SALI",
					ShortestPath = new List<string> { "KAPI", "YAPI", "YALI", "SALI" }
				};
			}

			for (int attempt = 0; attempt < 40; attempt++)
			{
				string start = _commonWords[rng.Next(0, _commonWords.Count)];
				if (TryFindBfsTarget(start, minSteps: 3, maxSteps: 7, rng, out string target, out List<string> path))
				{
					return new WordLadderPuzzle
					{
						StartWord = start,
						TargetWord = target,
						ShortestPath = path
					};
				}
			}

			return new WordLadderPuzzle
			{
				StartWord = _language == WordleLanguage.TR ? "KAPI" : "COLD",
				TargetWord = _language == WordleLanguage.TR ? "SALI" : "WARM",
				ShortestPath = _language == WordleLanguage.TR
					? new List<string> { "KAPI", "YAPI", "YALI", "SALI" }
					: new List<string> { "COLD", "CORD", "WORD", "WORM", "WARM" }
			};
		}

		private bool TryFindBfsTarget(string start, int minSteps, int maxSteps, System.Random rng, out string target, out List<string> path)
		{
			var visited = new Dictionary<string, string> { [start] = null };
			var depth = new Dictionary<string, int> { [start] = 0 };
			var queue = new Queue<string>();
			queue.Enqueue(start);

			List<string> candidates = new List<string>();

			while (queue.Count > 0)
			{
				string cur = queue.Dequeue();
				int d = depth[cur];
				if (d >= maxSteps) continue;

				char[] chars = cur.ToCharArray();
				for (int pos = 0; pos < WordLength; pos++)
				{
					char orig = chars[pos];
					chars[pos] = '*';
					string pat = new string(chars);
					chars[pos] = orig;

					if (!_patternBuckets.TryGetValue(pat, out var neighbors)) continue;
					for (int i = 0; i < neighbors.Count; i++)
					{
						string next = neighbors[i];
						if (visited.ContainsKey(next)) continue;

						visited[next] = cur;
						depth[next] = d + 1;
						queue.Enqueue(next);

						if (d + 1 >= minSteps && d + 1 <= maxSteps && _commonSet.Contains(next))
							candidates.Add(next);
					}
				}
			}

			if (candidates.Count == 0)
			{
				target = null;
				path = null;
				return false;
			}

			target = candidates[rng.Next(0, candidates.Count)];
			path = TracePath(visited, target);
			return true;
		}

		public List<string> FindShortestPath(string fromWord, string toWord)
		{
			string start = WordleCulture.ToUpper(fromWord, _language);
			string goal = WordleCulture.ToUpper(toWord, _language);
			if (start == goal) return new List<string> { start };
			if (!_validWords.Contains(start) || !_validWords.Contains(goal)) return null;

			var visited = new Dictionary<string, string> { [start] = null };
			var queue = new Queue<string>();
			queue.Enqueue(start);

			while (queue.Count > 0)
			{
				string cur = queue.Dequeue();
				char[] chars = cur.ToCharArray();
				for (int pos = 0; pos < WordLength; pos++)
				{
					char orig = chars[pos];
					chars[pos] = '*';
					string pat = new string(chars);
					chars[pos] = orig;

					if (!_patternBuckets.TryGetValue(pat, out var neighbors)) continue;
					for (int i = 0; i < neighbors.Count; i++)
					{
						string next = neighbors[i];
						if (visited.ContainsKey(next)) continue;

						visited[next] = cur;
						if (next == goal)
							return TracePath(visited, goal);

						queue.Enqueue(next);
					}
				}
			}

			return null;
		}

		private static List<string> TracePath(Dictionary<string, string> visited, string target)
		{
			List<string> path = new List<string>();
			string trace = target;
			while (trace != null)
			{
				path.Add(trace);
				trace = visited[trace];
			}
			path.Reverse();
			return path;
		}
	}
}
