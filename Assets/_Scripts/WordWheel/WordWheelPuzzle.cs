using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using Queens.Wordle.Model;

namespace Queens.WordWheel
{
	[Serializable]
	public class WordWheelSlot
	{
		public string word;
		public int row;
		public int col;
		public bool horizontal;
	}

	public class WordWheelPuzzle
	{
		public WordleLanguage Language { get; }
		public string RootWord { get; }
		public int Width { get; }
		public int Height { get; }
		public List<WordWheelSlot> Slots { get; }
		public HashSet<string> BonusWords { get; }
		public char[,] Grid { get; }

		public WordWheelPuzzle(
			WordleLanguage language,
			string rootWord,
			int width,
			int height,
			List<WordWheelSlot> slots,
			HashSet<string> bonusWords)
		{
			Language = language;
			RootWord = rootWord;
			Width = width;
			Height = height;
			Slots = slots;
			BonusWords = bonusWords;
			Grid = new char[height, width];

			for (int i = 0; i < slots.Count; i++)
			{
				WordWheelSlot s = slots[i];
				for (int k = 0; k < s.word.Length; k++)
				{
					int r = s.horizontal ? s.row : s.row + k;
					int c = s.horizontal ? s.col + k : s.col;
					Grid[r, c] = s.word[k];
				}
			}
		}

		public bool HasCell(int r, int c)
		{
			return r >= 0 && r < Height && c >= 0 && c < Width && Grid[r, c] != '\0';
		}
	}

	public class WordWheelBank
	{
		private static WordWheelBank _trInstance;
		private static WordWheelBank _enInstance;
		private static readonly object _lock = new object();

		private readonly WordleLanguage _language;
		private readonly List<string> _rootCandidates = new List<string>();
		private readonly List<string> _commonSubWords = new List<string>();
		private readonly HashSet<string> _commonSubWordSet = new HashSet<string>();
		private readonly List<string> _bonusAllWords = new List<string>();
		private readonly HashSet<string> _bonusAllSet = new HashSet<string>();
		private readonly Dictionary<string, int> _freqRank = new Dictionary<string, int>();

		public bool IsLoaded { get; private set; }
		public int RootCount => _rootCandidates.Count;
		public int SubWordCount => _commonSubWords.Count;

		private WordWheelBank(WordleLanguage language)
		{
			_language = language;
		}

		public static WordWheelBank GetOrCreate(WordleLanguage language)
		{
			lock (_lock)
			{
				if (language == WordleLanguage.TR)
					return _trInstance ?? (_trInstance = new WordWheelBank(WordleLanguage.TR));
				return _enInstance ?? (_enInstance = new WordWheelBank(WordleLanguage.EN));
			}
		}

		public static void PreloadAsync(WordleLanguage language, Action onComplete = null)
		{
			WordWheelBank bank = GetOrCreate(language);
			if (bank.IsLoaded)
			{
				onComplete?.Invoke();
				return;
			}

			string primaryAsset = language == WordleLanguage.TR ? "WordLists/words_tr" : "WordLists/words_en";
			string sixAsset = language == WordleLanguage.TR ? "WordLists/words_tr_6" : "WordLists/words_en_6";
			string sevenAsset = language == WordleLanguage.TR ? "WordLists/words_tr_7" : "WordLists/words_en_7";
			string midAsset = language == WordleLanguage.TR ? "WordLists/middle_tr" : "WordLists/middle_en";
			string dictAsset = language == WordleLanguage.TR ? "WordLists/middle_dict_tr" : "WordLists/middle_dict_en";

			string primaryRaw = Resources.Load<TextAsset>(primaryAsset)?.text ?? string.Empty;
			string sixRaw = Resources.Load<TextAsset>(sixAsset)?.text ?? string.Empty;
			string sevenRaw = Resources.Load<TextAsset>(sevenAsset)?.text ?? string.Empty;
			string midRaw = Resources.Load<TextAsset>(midAsset)?.text ?? string.Empty;
			string dictRaw = Resources.Load<TextAsset>(dictAsset)?.text ?? string.Empty;

			Task.Run(() =>
			{
				bank.BuildFromRaw(primaryRaw, sixRaw, sevenRaw, midRaw, dictRaw);
			}).ContinueWith(_ =>
			{
				onComplete?.Invoke();
			}, TaskScheduler.FromCurrentSynchronizationContext());
		}

		public void LoadSync()
		{
			if (IsLoaded) return;
			string primaryAsset = _language == WordleLanguage.TR ? "WordLists/words_tr" : "WordLists/words_en";
			string sixAsset = _language == WordleLanguage.TR ? "WordLists/words_tr_6" : "WordLists/words_en_6";
			string sevenAsset = _language == WordleLanguage.TR ? "WordLists/words_tr_7" : "WordLists/words_en_7";
			string midAsset = _language == WordleLanguage.TR ? "WordLists/middle_tr" : "WordLists/middle_en";
			string dictAsset = _language == WordleLanguage.TR ? "WordLists/middle_dict_tr" : "WordLists/middle_dict_en";

			string primaryRaw = Resources.Load<TextAsset>(primaryAsset)?.text ?? string.Empty;
			string sixRaw = Resources.Load<TextAsset>(sixAsset)?.text ?? string.Empty;
			string sevenRaw = Resources.Load<TextAsset>(sevenAsset)?.text ?? string.Empty;
			string midRaw = Resources.Load<TextAsset>(midAsset)?.text ?? string.Empty;
			string dictRaw = Resources.Load<TextAsset>(dictAsset)?.text ?? string.Empty;
			BuildFromRaw(primaryRaw, sixRaw, sevenRaw, midRaw, dictRaw);
		}

		private static readonly HashSet<string> ExcludedWordsTR = new HashSet<string>
		{
			"NAKIS", "MOSTAR", "SAM", "KORAL", "KAHROL", "YILKI", "RANZAL", "TAKKEL", "MANAS",
			"PARKA", "SANMA", "SORMA", "YAPMA", "GİTME", "GELME", "BAKMA", "ALMA", "VERME", "KALMA", "DURMA",
			"ETME", "OLMA", "DEME", "YEME",
			"BUNU", "BANA", "SANA", "ONA", "SENİ", "BENİ", "ONUN", "OLDU", "DEDİ", "ŞEYİ"
		};

		// Bulmaca ızgarasına ve kök havuzuna konmayacak bağlaç, edat, zamir/çekimli ek kelimeleri (bonus olarak yine sayılabilir)
		private static readonly HashSet<string> GridExcludedWordsTR = new HashSet<string>
		{
			"AKSİNE", "VEYA", "NESİ", "AMA", "FAKAT", "LAKİN", "ANCAK", "ÇÜNKÜ", "ZİRA", "YOKSA",
			"HATTA", "ÜSTELİK", "OYSA", "OYSAKİ", "HALBUKİ", "MEĞER", "ŞAYET", "EĞER", "İLE", "İÇİN",
			"GİBİ", "GÖRE", "KADAR", "RAĞMEN", "DEĞİN", "BERİ", "ÖTÜRÜ", "DOLAYI", "ÜZERE", "BİLE",
			"HEM", "YAHUT", "VEYAHUT", "YANİ", "ACABA", "KEŞKE", "BARİ", "SANKİ", "GÜYA", "HER",
			"HİÇ", "KİMİ", "BÖYLE", "ŞÖYLE", "ÖYLE", "NASIL", "NEDEN", "NİÇİN", "KİME", "KİMİN",
			"NELER", "NEYİ", "NİYE", "HENÜZ", "ZATEN", "ŞİMDİ", "BUNDAN", "ONDAN", "ŞUNDAN", "ONLAR",
			"BUNLAR", "ŞUNLAR", "BİZİM", "SİZİN", "ONLARA", "KENDİ", "AYRICA", "ÜSTELİK", "ASLINDA"
		};

		private static readonly HashSet<string> CommonVerbStemsTR = new HashSet<string>
		{
			"ÇIK", "GİT", "GEL", "BAK", "YAP", "VER", "KAL", "DUR", "KOŞ", "SEV",
			"SOR", "BUL", "TUT", "YAZ", "OKU", "ÇİZ", "KES", "GÜL", "UYU", "KAÇ",
			"GEÇ", "DÖN", "BİN", "GİY", "SOY", "YIK", "SİL", "SAR", "BAS", "ÇEK",
			"SAN", "AL", "AT", "AÇ", "ÖR", "ÖP", "YAT", "KALK", "BİL", "GÖR", "DUY",
			"ET", "OL", "DE", "YE", "KIL", "SAT", "AŞ", "KAZ", "ÇAL", "SÜR", "BÜK", "DİK",
			"EK", "İN", "UÇ", "ÖL", "DOĞ", "BOĞ", "KOV", "YUT", "GÜT", "ÖV", "SÖV", "DÖV"
		};

		private void BuildFromRaw(string primaryRaw, string sixRaw, string sevenRaw, string midRaw, string dictRaw)
		{
			lock (_lock)
			{
				if (IsLoaded) return;

				CultureInfo culture = WordleCulture.GetCulture(_language);
				HashSet<string> rootSet = new HashSet<string>();
				HashSet<string> dictSet = new HashSet<string>();
				HashSet<string> topCommonSet = new HashSet<string>();

				ParseLines(dictRaw, line =>
				{
					string w = NormalizeTurkishCircumflex(WordleCulture.ToUpper(line, _language));
					if (w.Length >= 3 && w.Length <= 7 && IsCleanLettersOnly(w, _language))
						dictSet.Add(w);
				});

				// 1. En yaygın kelimeleri sırayla yükle (3-4 harfli alt kelimeler + 5-7 harfli doğrulama için)
				int freqIndex = 0;
				int commonCutoff = _language == WordleLanguage.TR ? 12000 : 15000;
				ParseLines(midRaw, line =>
				{
					freqIndex++;
					string w = NormalizeTurkishCircumflex(WordleCulture.ToUpper(line, _language));
					if (w.Length < 3 || w.Length > 7) return;
					if (_language == WordleLanguage.TR && IsExcludedTurkishWord(w)) return;
					if (!IsCleanLettersOnly(w, _language) || !HasVowel(w, _language)) return;
					if (!WordContentFilter.IsAppropriateForPuzzle(w, _language)) return;

					if (!_freqRank.ContainsKey(w))
						_freqRank[w] = freqIndex;

					if (freqIndex <= commonCutoff)
						topCommonSet.Add(w);

					bool inDict = dictSet.Count == 0 || dictSet.Contains(w);
					bool isGridExcluded = _language == WordleLanguage.TR && GridExcludedWordsTR.Contains(w);
					bool isCleanVerbStem = _language == WordleLanguage.TR && CommonVerbStemsTR.Contains(w);
					if (!isGridExcluded && (w.Length == 3 || w.Length == 4) && (isCleanVerbStem || (freqIndex <= 3500 && inDict)))
					{
						if (_commonSubWordSet.Add(w))
							_commonSubWords.Add(w);
					}

					if (freqIndex <= 15000 && _bonusAllSet.Add(w))
						_bonusAllWords.Add(w);
				});

				// 2. 5, 6 ve 7 harfli bulmaca kelimeleri: Wordle listesi ∩ Sözlük ∩ Yaygın Kelime Havuzu
				//    Çark kökleri olarak özellikle 6 ve 7 harfli kelimeler tercih edilir
				void AddCurated567(string line)
				{
					string w = NormalizeTurkishCircumflex(WordleCulture.ToUpper(line, _language));
					if (w.Length < 5 || w.Length > 7) return;
					if (_language == WordleLanguage.TR && IsExcludedTurkishWord(w)) return;
					if (!IsCleanLettersOnly(w, _language) || !HasVowel(w, _language)) return;
					if (!WordContentFilter.IsAppropriateForPuzzle(w, _language)) return;

					bool inDict = dictSet.Count == 0 || dictSet.Contains(w);
					if (inDict && _bonusAllSet.Add(w))
						_bonusAllWords.Add(w);

					bool isCommon = topCommonSet.Count == 0 || topCommonSet.Contains(w);
					bool isGridExcluded = _language == WordleLanguage.TR && GridExcludedWordsTR.Contains(w);
					if (inDict && isCommon && !isGridExcluded)
					{
						if (_commonSubWordSet.Add(w))
							_commonSubWords.Add(w);
						if ((w.Length == 6 || w.Length == 7) && rootSet.Add(w))
							_rootCandidates.Add(w);
					}
				}

				ParseLines(primaryRaw, AddCurated567);
				ParseLines(sixRaw, AddCurated567);
				ParseLines(sevenRaw, AddCurated567);

				// Sözlükteki yaygın (ilk 8000) 6-7 harfli isimleri de kök havuzuna ekle (daha fazla çeşitlilik)
				foreach (string cw in topCommonSet)
				{
					if ((cw.Length == 6 || cw.Length == 7) && dictSet.Contains(cw))
					{
						if (!IsCleanLettersOnly(cw, _language) || !HasVowel(cw, _language)) continue;
						if (_language == WordleLanguage.TR && (IsExcludedTurkishWord(cw) || GridExcludedWordsTR.Contains(cw))) continue;
						if (!WordContentFilter.IsAppropriateForPuzzle(cw, _language)) continue;
						if (_freqRank.TryGetValue(cw, out int rk) && rk <= 8000)
						{
							if (_commonSubWordSet.Add(cw))
								_commonSubWords.Add(cw);
							if (rootSet.Add(cw))
								_rootCandidates.Add(cw);
						}
					}
				}

				if (_language == WordleLanguage.TR)
				{
					foreach (string stem in CommonVerbStemsTR)
					{
						if (stem.Length >= 3)
						{
							if (_commonSubWordSet.Add(stem)) _commonSubWords.Add(stem);
							if (_bonusAllSet.Add(stem)) _bonusAllWords.Add(stem);
						}
					}
				}

				// Sözlükteki diğer temiz 3-7 harfli kelimeleri de bonus havuzuna ekle
				foreach (string dw in dictSet)
				{
					if (_language == WordleLanguage.TR && IsExcludedTurkishWord(dw)) continue;
					if (!HasVowel(dw, _language)) continue;
					if (!WordContentFilter.IsAppropriateForPuzzle(dw, _language)) continue;
					if (_bonusAllSet.Add(dw))
						_bonusAllWords.Add(dw);
				}

				_rootCandidates.Sort((a, b) => string.Compare(a, b, false, culture));
				IsLoaded = true;
			}
		}

		private static string NormalizeTurkishCircumflex(string w)
		{
			if (string.IsNullOrEmpty(w)) return w;
			if (w.IndexOf('Â') < 0 && w.IndexOf('Î') < 0 && w.IndexOf('Û') < 0)
				return w;
			return w.Replace('Â', 'A').Replace('Î', 'I').Replace('Û', 'U');
		}

		private static bool IsExcludedTurkishWord(string w)
		{
			if (ExcludedWordsTR.Contains(w)) return true;
			if (w.Length >= 4 && (w.EndsWith("MA") || w.EndsWith("ME")))
			{
				string stem = w.Substring(0, w.Length - 2);
				if (CommonVerbStemsTR.Contains(stem))
					return true;
			}
			return false;
		}

		private static void ParseLines(string raw, Action<string> onLine)
		{
			if (string.IsNullOrEmpty(raw)) return;
			string[] lines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length; i++)
			{
				string line = lines[i].Trim();
				if (line.Length > 0 && !line.Contains(" "))
					onLine(line);
			}
		}

		private static bool IsCleanLettersOnly(string word, WordleLanguage lang)
		{
			for (int i = 0; i < word.Length; i++)
			{
				char ch = word[i];
				if (lang == WordleLanguage.EN)
				{
					if (ch < 'A' || ch > 'Z') return false;
				}
				else
				{
					bool isTr = (ch >= 'A' && ch <= 'Z') ||
					            ch == 'Ç' || ch == 'Ğ' || ch == 'İ' ||
					            ch == 'Ö' || ch == 'Ş' || ch == 'Ü';
					if (!isTr) return false;
				}
			}
			return true;
		}

		private static bool HasVowel(string word, WordleLanguage lang)
		{
			for (int i = 0; i < word.Length; i++)
			{
				char ch = word[i];
				if (ch == 'A' || ch == 'E' || ch == 'I' || ch == 'O' || ch == 'U')
					return true;
				if (lang == WordleLanguage.TR && (ch == 'İ' || ch == 'Ö' || ch == 'Ü'))
					return true;
			}
			return false;
		}

		public bool IsValidWord(string word)
		{
			if (string.IsNullOrEmpty(word)) return false;
			return _bonusAllSet.Contains(WordleCulture.ToUpper(word, _language));
		}

		public List<string> FindSubWords(string rootWord)
		{
			return FindWordsFromPool(rootWord, _commonSubWords);
		}

		public List<string> FindBonusWords(string rootWord)
		{
			return FindWordsFromPool(rootWord, _bonusAllWords);
		}

		private List<string> FindWordsFromPool(string rootWord, List<string> pool)
		{
			string root = WordleCulture.ToUpper(rootWord, _language);
			int[] rootCounts = BuildCharHistogram(root);
			var results = new List<string>();

			for (int i = 0; i < pool.Count; i++)
			{
				string cand = pool[i];
				if (cand.Length > root.Length) continue;
				if (CanFormFrom(cand, rootCounts))
					results.Add(cand);
			}

			return results;
		}

		public WordWheelPuzzle GeneratePuzzle(int? deterministicSeed = null, ICollection<string> recentRootsToAvoid = null)
		{
			if (!IsLoaded) LoadSync();
			if (_rootCandidates.Count == 0) return null;

			System.Random rng = deterministicSeed.HasValue
				? new System.Random(deterministicSeed.Value)
				: new System.Random(Environment.TickCount ^ Guid.NewGuid().GetHashCode());

			HashSet<string> avoidSet = recentRootsToAvoid != null && recentRootsToAvoid.Count > 0
				? new HashSet<string>(recentRootsToAvoid)
				: null;

			// Kök adaylarını karıştır (aynı kelimelerin tekrar gelmesini önle)
			List<int> order = new List<int>(_rootCandidates.Count);
			for (int i = 0; i < _rootCandidates.Count; i++) order.Add(i);
			for (int i = order.Count - 1; i > 0; i--)
			{
				int j = rng.Next(i + 1);
				int tmp = order[i];
				order[i] = order[j];
				order[j] = tmp;
			}

			var goodCandidates = new List<(WordWheelPuzzle puzzle, int score)>();
			WordWheelPuzzle bestFallback = null;
			int bestFallbackScore = int.MinValue;
			int maxTries = Math.Min(180, order.Count);

			bool skipThreeLetters = !deterministicSeed.HasValue && rng.Next(100) < 35;

			for (int attempt = 0; attempt < maxTries; attempt++)
			{
				string root = _rootCandidates[order[attempt]];
				if (avoidSet != null && avoidSet.Contains(root) && attempt < maxTries - 30)
					continue;

				List<string> subWords = FindSubWords(root);
				if (subWords.Count < 5) continue;

				WordWheelPuzzle puzzle = TryBuildCrossword(root, subWords, rng, out int intersections, skipThreeLetters);
				if (puzzle == null && skipThreeLetters)
					puzzle = TryBuildCrossword(root, subWords, rng, out intersections, false);
				if (puzzle == null) continue;

				int commonBonusLeft = 0;
				foreach (string bw in puzzle.BonusWords)
				{
					if (_commonSubWordSet.Contains(bw))
						commonBonusLeft++;
				}

				int score = puzzle.Slots.Count * 8 + intersections * 4 - commonBonusLeft * 10;
				if (score > bestFallbackScore)
				{
					bestFallbackScore = score;
					bestFallback = puzzle;
				}

				if (puzzle.Slots.Count >= 6)
				{
					goodCandidates.Add((puzzle, score));
					if (goodCandidates.Count >= 14) break;
				}
			}

			if (goodCandidates.Count == 0) return bestFallback;
			goodCandidates.Sort((a, b) => b.score.CompareTo(a.score));
			int pickRange = deterministicSeed.HasValue ? 1 : Math.Min(10, goodCandidates.Count);
			return goodCandidates[rng.Next(pickRange)].puzzle;
		}

		private WordWheelPuzzle TryBuildCrossword(string rootWord, List<string> allSubWords, System.Random rng, out int totalIntersections, bool excludeThreeLetterWords = false)
		{
			totalIntersections = 0;
			var candidates = new List<string>(allSubWords.Count);
			for (int i = 0; i < allSubWords.Count; i++)
			{
				string w = allSubWords[i];
				if (excludeThreeLetterWords && w.Length == 3 && w != rootWord) continue;
				candidates.Add(w);
			}
			if (candidates.Count < 4) return null;
			candidates.Sort((a, b) =>
			{
				if (a == rootWord && b != rootWord) return -1;
				if (b == rootWord && a != rootWord) return 1;
				int rankA = _freqRank.TryGetValue(a, out int ra) ? ra : 99999;
				int rankB = _freqRank.TryGetValue(b, out int rb) ? rb : 99999;
				int lenCmp = b.Length.CompareTo(a.Length);
				if (b.Length >= 5 || a.Length >= 5)
				{
					if (lenCmp != 0) return lenCmp;
				}
				int rankCmp = rankA.CompareTo(rankB);
				if (rankCmp != 0) return rankCmp;
				if (lenCmp != 0) return lenCmp;
				return string.CompareOrdinal(a, b);
			});

			int startBucket = (candidates.Count > 0 && candidates[0] == rootWord) ? 1 : 0;
			int cur = startBucket;
			while (cur < candidates.Count)
			{
				int end = cur + 1;
				while (end < candidates.Count && candidates[end].Length == candidates[cur].Length)
					end++;
				for (int i = end - 1; i > cur; i--)
				{
					int j = rng.Next(cur, i + 1);
					string tmp = candidates[i];
					candidates[i] = candidates[j];
					candidates[j] = tmp;
				}
				cur = end;
			}

			var grid = new Dictionary<(int r, int c), char>();
			var placed = new List<WordWheelSlot>();
			var usedWords = new HashSet<string>();

			string first = candidates[0];
			PlaceWord(grid, placed, usedWords, first, 0, 0, true);

			int maxWords = rootWord.Length >= 7 ? 16 : (rootWord.Length == 6 ? 13 : 10);
			int scanLimit = Math.Min(candidates.Count, 85);

			for (int pass = 0; pass < 3 && placed.Count < maxWords; pass++)
			{
				for (int i = 1; i < scanLimit && placed.Count < maxWords; i++)
				{
					string word = candidates[i];
					if (usedWords.Contains(word)) continue;

					if (TryFindPlacement(grid, word, rng, out int bestR, out int bestC, out bool bestHoriz, out int inter))
					{
						totalIntersections += inter;
						PlaceWord(grid, placed, usedWords, word, bestR, bestC, bestHoriz);
					}
				}
			}

			if (placed.Count < 4) return null;

			int minR = int.MaxValue, maxR = int.MinValue;
			int minC = int.MaxValue, maxC = int.MinValue;
			foreach (var kv in grid)
			{
				if (kv.Key.r < minR) minR = kv.Key.r;
				if (kv.Key.r > maxR) maxR = kv.Key.r;
				if (kv.Key.c < minC) minC = kv.Key.c;
				if (kv.Key.c > maxC) maxC = kv.Key.c;
			}

			int height = maxR - minR + 1;
			int width = maxC - minC + 1;
			if (width > 13 || height > 12) return null;

			for (int i = 0; i < placed.Count; i++)
			{
				placed[i].row -= minR;
				placed[i].col -= minC;
			}

			List<string> allBonusPool = FindBonusWords(rootWord);
			var bonus = new HashSet<string>();
			for (int i = 0; i < allBonusPool.Count; i++)
			{
				if (!usedWords.Contains(allBonusPool[i]))
					bonus.Add(allBonusPool[i]);
			}

			return new WordWheelPuzzle(_language, rootWord, width, height, placed, bonus);
		}

		private static bool TryFindPlacement(
			Dictionary<(int r, int c), char> grid,
			string word,
			System.Random rng,
			out int outRow,
			out int outCol,
			out bool outHoriz,
			out int outIntersections)
		{
			var validPlacements = new List<(int r, int c, bool h, int intersections)>();

			foreach (var kv in grid)
			{
				char gridChar = kv.Value;
				int gr = kv.Key.r;
				int gc = kv.Key.c;

				for (int k = 0; k < word.Length; k++)
				{
					if (word[k] != gridChar) continue;

					int hr = gr;
					int hc = gc - k;
					if (CanPlaceWord(grid, word, hr, hc, true, out int hInter))
						validPlacements.Add((hr, hc, true, hInter));

					int vr = gr - k;
					int vc = gc;
					if (CanPlaceWord(grid, word, vr, vc, false, out int vInter))
						validPlacements.Add((vr, vc, false, vInter));
				}
			}

			if (validPlacements.Count == 0)
			{
				outRow = 0;
				outCol = 0;
				outHoriz = true;
				outIntersections = 0;
				return false;
			}

			int bestInter = 0;
			for (int i = 0; i < validPlacements.Count; i++)
			{
				if (validPlacements[i].intersections > bestInter)
					bestInter = validPlacements[i].intersections;
			}

			var top = new List<(int r, int c, bool h, int inter)>();
			for (int i = 0; i < validPlacements.Count; i++)
			{
				if (validPlacements[i].intersections == bestInter)
					top.Add((validPlacements[i].r, validPlacements[i].c, validPlacements[i].h, validPlacements[i].intersections));
			}

			var chosen = top[rng.Next(top.Count)];
			outRow = chosen.r;
			outCol = chosen.c;
			outHoriz = chosen.h;
			outIntersections = chosen.inter;
			return true;
		}

		private static bool CanPlaceWord(
			Dictionary<(int r, int c), char> grid,
			string word,
			int startR,
			int startC,
			bool horiz,
			out int intersections)
		{
			intersections = 0;
			int dr = horiz ? 0 : 1;
			int dc = horiz ? 1 : 0;

			if (grid.ContainsKey((startR - dr, startC - dc))) return false;
			if (grid.ContainsKey((startR + dr * word.Length, startC + dc * word.Length))) return false;

			for (int k = 0; k < word.Length; k++)
			{
				int r = startR + dr * k;
				int c = startC + dc * k;

				if (grid.TryGetValue((r, c), out char existing))
				{
					if (existing != word[k]) return false;
					// Aynı yönde art arda iki dolu hücrenin üstüne başka kelime bindirilemez (örn. KAN üstüne KANI)
					if (k > 0 && grid.ContainsKey((r - dr, c - dc))) return false;
					intersections++;
				}
				else
				{
					int pr = horiz ? 1 : 0;
					int pc = horiz ? 0 : 1;
					if (grid.ContainsKey((r + pr, c + pc))) return false;
					if (grid.ContainsKey((r - pr, c - pc))) return false;
				}
			}

			if (intersections == 0 || intersections >= word.Length) return false;
			return true;
		}

		private static void PlaceWord(
			Dictionary<(int r, int c), char> grid,
			List<WordWheelSlot> placed,
			HashSet<string> usedWords,
			string word,
			int startR,
			int startC,
			bool horiz)
		{
			int dr = horiz ? 0 : 1;
			int dc = horiz ? 1 : 0;
			for (int k = 0; k < word.Length; k++)
			{
				grid[(startR + dr * k, startC + dc * k)] = word[k];
			}
			placed.Add(new WordWheelSlot
			{
				word = word,
				row = startR,
				col = startC,
				horizontal = horiz
			});
			usedWords.Add(word);
		}

		private static int[] BuildCharHistogram(string word)
		{
			int[] counts = new int[256];
			for (int i = 0; i < word.Length; i++)
			{
				int idx = MapCharToBucket(word[i]);
				if (idx >= 0) counts[idx]++;
			}
			return counts;
		}

		private static bool CanFormFrom(string candidate, int[] rootCounts)
		{
			int[] needed = new int[256];
			for (int i = 0; i < candidate.Length; i++)
			{
				int idx = MapCharToBucket(candidate[i]);
				if (idx < 0) return false;
				needed[idx]++;
				if (needed[idx] > rootCounts[idx]) return false;
			}
			return true;
		}

		private static int MapCharToBucket(char ch)
		{
			if (ch < 256) return ch;
			switch (ch)
			{
				case 'Ğ': return 200;
				case 'İ': return 201;
				case 'Ş': return 202;
				default: return -1;
			}
		}
	}
}
