using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Queens.Wordle.Model;
using UnityEngine;

namespace Queens.MiddleWord.Model
{
	/// <summary>
	/// Alfabetik olarak sıralı tam sözlüğü (O(1) indeks arama) ve yaygın hedef/sınır kelime havuzunu yönetir.
	/// Ağır sıralama işlemini arka plan thread'inde önceden hazırlayabilir.
	/// </summary>
	public class MiddleWordBank
	{
		private static readonly Dictionary<WordleLanguage, Task<MiddleWordBank>> PreloadTasks =
			new Dictionary<WordleLanguage, Task<MiddleWordBank>>();

		private readonly List<string> _sortedAllWords = new List<string>();
		private readonly Dictionary<string, int> _wordToIndex = new Dictionary<string, int>();
		private readonly HashSet<string> _commonWordSet = new HashSet<string>();
		private readonly List<string> _commonTargets = new List<string>();
		private readonly WordleLanguage _language;
		private readonly System.Random _rng = new System.Random();

		public int TotalWords => _sortedAllWords.Count;

		public static Task<MiddleWordBank> PreloadAsync(WordleLanguage language)
		{
			if (PreloadTasks.TryGetValue(language, out var existing) && existing != null)
				return existing;

			RawBankData raw = ReadRawDataOnMainThread(language);
			Task<MiddleWordBank> task = Task.Run(() => new MiddleWordBank(language, raw));
			PreloadTasks[language] = task;
			return task;
		}

		public static MiddleWordBank GetOrCreateSync(WordleLanguage language)
		{
			return PreloadAsync(language).GetAwaiter().GetResult();
		}

		private struct RawBankData
		{
			public string GeneralText;
			public string DictText;
			public List<string> CommonTexts;
			public List<string> AllowedTexts;
		}

		private static RawBankData ReadRawDataOnMainThread(WordleLanguage language)
		{
			string[] commonPaths = language == WordleLanguage.TR
				? new[] { "WordLists/words_tr", "WordLists/words_tr_6", "WordLists/words_tr_7" }
				: new[] { "WordLists/words_en", "WordLists/words_en_6", "WordLists/words_en_7" };

			string[] allowedPaths = language == WordleLanguage.TR
				? new[] { "WordLists/allowed_tr_5", "WordLists/allowed_tr_6", "WordLists/allowed_tr_7" }
				: new[] { "WordLists/allowed_en_5", "WordLists/allowed_en_6", "WordLists/allowed_en_7" };

			string middleGeneralPath = language == WordleLanguage.TR ? "WordLists/middle_tr" : "WordLists/middle_en";
			string middleDictPath = language == WordleLanguage.TR ? "WordLists/middle_dict_tr" : "WordLists/middle_dict_en";

			var raw = new RawBankData
			{
				GeneralText = Resources.Load<TextAsset>(middleGeneralPath)?.text,
				DictText = Resources.Load<TextAsset>(middleDictPath)?.text,
				CommonTexts = new List<string>(commonPaths.Length),
				AllowedTexts = new List<string>(allowedPaths.Length)
			};

			foreach (string path in commonPaths)
				raw.CommonTexts.Add(Resources.Load<TextAsset>(path)?.text);

			foreach (string path in allowedPaths)
				raw.AllowedTexts.Add(Resources.Load<TextAsset>(path)?.text);

			return raw;
		}

		public MiddleWordBank(WordleLanguage language) : this(language, ReadRawDataOnMainThread(language))
		{
		}

		private MiddleWordBank(WordleLanguage language, RawBankData raw)
		{
			_language = language;
			HashSet<string> allSet = new HashSet<string>();
			HashSet<string> officialDictSet = new HashSet<string>();

			// Resmî sözlüğü yükle (TDK / enable1) -> yabancı isimleri (jimmy) ve bozuk Wordle kırpmalarını (losyonl, milliyc) filtrelemek için
			LoadTextInto(raw.DictText, officialDictSet, null);
			foreach (string w in officialDictSet)
				allSet.Add(w);

			LoadGeneralWords(raw.GeneralText, allSet, _commonWordSet, officialDictSet);

			foreach (string txt in raw.CommonTexts)
				LoadVerifiedInto(txt, allSet, null, officialDictSet);

			foreach (string txt in raw.AllowedTexts)
				LoadVerifiedInto(txt, allSet, null, officialDictSet);

			_sortedAllWords.AddRange(allSet);
			_sortedAllWords.Sort(StringComparer.Create(WordleCulture.GetCulture(_language), false));

			for (int i = 0; i < _sortedAllWords.Count; i++)
			{
				_wordToIndex[_sortedAllWords[i]] = i;
			}

			// Hedef kelime olarak sadece uçlarda kalmayan yaygın kelimeleri seç
			int minMargin = Math.Min(1500, _sortedAllWords.Count / 6);
			foreach (string w in _commonWordSet)
			{
				if (_wordToIndex.TryGetValue(w, out int idx) &&
					idx >= minMargin &&
					idx < _sortedAllWords.Count - minMargin)
				{
					_commonTargets.Add(w);
				}
			}
		}

		private void LoadGeneralWords(string text, HashSet<string> allSet, HashSet<string> commonSet, HashSet<string> officialDict)
		{
			if (string.IsNullOrEmpty(text)) return;

			string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			int commonLimit = Math.Min(lines.Length, 2500);
			bool hasOfficial = officialDict != null && officialDict.Count > 0;
			for (int i = 0; i < lines.Length; i++)
			{
				string w = WordleCulture.ToUpper(lines[i], _language);
				bool allowShortCommon = _language == WordleLanguage.TR && i < 1000 && w.Length == 3 && !HasAllSameChars(w);
				if (w.Length >= 2 && !HasAllSameChars(w) && (allowShortCommon || !hasOfficial || officialDict.Contains(w)))
				{
					allSet.Add(w);
					if (commonSet != null && i < commonLimit && w.Length >= 3 &&
						WordContentFilter.IsAppropriateForPuzzle(w, _language) &&
						!(_language == WordleLanguage.TR && IsLikelyInflectedTurkish(w)))
						commonSet.Add(w);
				}
			}
		}

		private static bool IsLikelyInflectedTurkish(string w)
		{
			if (w.Length < 5) return false;
			string[] suffixes =
			{
				"İYOR", "IYOR", "UYOR", "ÜYOR",
				"DİĞİM", "DIĞIM", "DUĞUM", "DÜĞÜM",
				"TİĞİM", "TIĞIM", "TUĞUM", "TÜĞÜM",
				"DİĞİN", "DIĞIN", "TİĞİN", "TIĞIN",
				"ECEĞİM", "ACAĞIM", "MİŞTİ", "MIŞTI", "MUŞTU", "MÜŞTÜ",
				"LARIM", "LERİM", "LARIN", "LERİN",
				"YAPAR", "EDİP", "OLUP"
			};
			for (int i = 0; i < suffixes.Length; i++)
			{
				if (w.EndsWith(suffixes[i], StringComparison.Ordinal))
					return true;
			}
			return false;
		}

		private static bool HasAllSameChars(string w)
		{
			if (string.IsNullOrEmpty(w) || w.Length <= 1) return true;
			char first = w[0];
			for (int i = 1; i < w.Length; i++)
				if (w[i] != first) return false;
			return true;
		}

		private void LoadVerifiedInto(string text, HashSet<string> allSet, HashSet<string> commonSet, HashSet<string> officialDict)
		{
			if (string.IsNullOrEmpty(text)) return;

			bool hasOfficial = officialDict != null && officialDict.Count > 0;
			string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length; i++)
			{
				string w = WordleCulture.ToUpper(lines[i], _language);
				if (w.Length >= 2 && (!hasOfficial || officialDict.Contains(w)))
				{
					allSet.Add(w);
					commonSet?.Add(w);
				}
			}
		}

		private void LoadTextInto(string text, HashSet<string> allSet, HashSet<string> commonSet)
		{
			if (string.IsNullOrEmpty(text)) return;

			string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length; i++)
			{
				string w = WordleCulture.ToUpper(lines[i], _language);
				if (w.Length >= 2)
				{
					allSet.Add(w);
					if (commonSet != null && WordContentFilter.IsAppropriateForPuzzle(w, _language))
						commonSet.Add(w);
				}
			}
		}

		public bool TryGetIndex(string word, out int index)
		{
			string normalized = WordleCulture.ToUpper(word, _language);
			return _wordToIndex.TryGetValue(normalized, out index);
		}

		public string GetWordAt(int index)
		{
			if (index < 0 || index >= _sortedAllWords.Count) return string.Empty;
			return _sortedAllWords[index];
		}

		public (int targetIndex, int lowerIndex, int upperIndex) CreatePuzzle()
		{
			return CreatePuzzleWithRng(_rng);
		}

		public (int targetIndex, int lowerIndex, int upperIndex) CreateDeterministicPuzzle(int seed)
		{
			return CreatePuzzleWithRng(new System.Random(seed));
		}

		private (int targetIndex, int lowerIndex, int upperIndex) CreatePuzzleWithRng(System.Random rng)
		{
			if (_commonTargets.Count == 0 || _sortedAllWords.Count < 10)
				return (0, 0, 0);

			string target = _commonTargets[rng.Next(0, _commonTargets.Count)];
			int targetIdx = _wordToIndex[target];

			int desiredOffset = _language == WordleLanguage.TR ? 4000 : 10000;
			int maxPossible = Mathf.Min(targetIdx, _sortedAllWords.Count - 1 - targetIdx);
			int offset = Mathf.Min(desiredOffset, maxPossible);

			int lower = FindNearestCommonIndex(targetIdx - offset, 0, targetIdx - 1);
			int upper = FindNearestCommonIndex(targetIdx + offset, targetIdx + 1, _sortedAllWords.Count - 1);

			return (targetIdx, lower, upper);
		}

		private int FindNearestCommonIndex(int startIdx, int minIdx, int maxIdx)
		{
			startIdx = Math.Clamp(startIdx, minIdx, maxIdx);
			if (_commonWordSet.Contains(_sortedAllWords[startIdx]))
				return startIdx;

			for (int step = 1; step <= 600; step++)
			{
				int right = startIdx + step;
				if (right <= maxIdx && _commonWordSet.Contains(_sortedAllWords[right]))
					return right;

				int left = startIdx - step;
				if (left >= minIdx && _commonWordSet.Contains(_sortedAllWords[left]))
					return left;
			}

			return startIdx;
		}
	}
}
