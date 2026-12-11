using System;
using System.Collections.Generic;
using System.IO;
using Queens.Online;
using UnityEngine;

namespace Queens.Data
{
	[Serializable]
	public class DailyPuzzleResult
	{
		public string dateKey;     // "yyyy-MM-dd"
		public string modeKey;     // "queens_6", "queens_7", "wordle_tr", "wordle_en", "middle_tr", "middle_en"
		public bool completed;
		public bool won;
		public bool usedHint;
		public bool usedCheck;
		public bool synced;
		public string targetWord;
		public string scoreSummary;
		public List<string> detailLines = new List<string>();
		public int boardSize;
		public int[] boardRegions;
		public int[] boardStates;
	}

	[Serializable]
	public class DailySaveData
	{
		public List<DailyPuzzleResult> results = new List<DailyPuzzleResult>();
	}

	/// <summary>
	/// Günlük bulmacaların deterministik tarih seed'lerini ve tamamlanma sonuçlarını diske kaydeder.
	/// İleride takvim görünümü için geçmiş gün kayıtlarını da saklar.
	/// </summary>
	public static class DailySaveService
	{
		private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "daily_puzzles.json");
		private static DailySaveData _data;

		public static DailySaveData Data
		{
			get
			{
				if (_data == null) Load();
				return _data;
			}
		}

		public static string GetTodayKey()
		{
			return DateTime.Now.ToString("yyyy-MM-dd");
		}

		/// <summary>
		/// .NET string.GetHashCode() süreçler arası rastgele olduğu için kararlı FNV-1a 32-bit hash üretir.
		/// </summary>
		public static int GetDeterministicSeed(string dateKey, string modeKey)
		{
			string combined = $"{dateKey}_{modeKey}";
			unchecked
			{
				uint hash = 2166136261u;
				for (int i = 0; i < combined.Length; i++)
				{
					hash ^= combined[i];
					hash *= 16777619u;
				}
				return (int)(hash & 0x7FFFFFFFu);
			}
		}

		public static void Load()
		{
			try
			{
				if (File.Exists(SavePath))
				{
					string json = File.ReadAllText(SavePath);
					_data = JsonUtility.FromJson<DailySaveData>(json);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[DailySaveService] Okuma hatası: {ex.Message}");
			}

			if (_data == null) _data = new DailySaveData();
			if (_data.results == null) _data.results = new List<DailyPuzzleResult>();
		}

		public static void Save()
		{
			try
			{
				string json = JsonUtility.ToJson(Data, true);
				File.WriteAllText(SavePath, json);
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[DailySaveService] Yazma hatası: {ex.Message}");
			}
		}

		public static DailyPuzzleResult GetResult(string dateKey, string modeKey)
		{
			var list = Data.results;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].dateKey == dateKey && list[i].modeKey == modeKey)
					return list[i];
			}
			return null;
		}

		public static void SaveResult(
			string dateKey,
			string modeKey,
			bool won,
			string targetWord,
			string scoreSummary,
			List<string> details = null,
			bool usedHint = false,
			bool usedCheck = false,
			int boardSize = 0,
			int[] boardRegions = null,
			int[] boardStates = null)
		{
			DailyPuzzleResult existing = GetResult(dateKey, modeKey);
			if (existing == null)
			{
				existing = new DailyPuzzleResult { dateKey = dateKey, modeKey = modeKey };
				Data.results.Add(existing);
			}

			existing.completed = true;
			existing.won = won;
			existing.usedHint = usedHint;
			existing.usedCheck = usedCheck;
			existing.synced = false;
			existing.targetWord = targetWord ?? string.Empty;
			existing.scoreSummary = scoreSummary ?? string.Empty;
			existing.detailLines = details != null ? new List<string>(details) : new List<string>();
			existing.boardSize = boardSize;
			existing.boardRegions = boardRegions != null ? (int[])boardRegions.Clone() : null;
			existing.boardStates = boardStates != null ? (int[])boardStates.Clone() : null;
			Save();

			if (OnlineConfig.IsConfigured && Application.isPlaying)
			{
				int scoreVal = ComputeLeaderboardScore(modeKey, won, existing.scoreSummary, existing.detailLines);
				UploadResultAsync(existing, dateKey, modeKey, won, scoreVal, existing.scoreSummary, usedHint);
			}
		}

		private static async void UploadResultAsync(DailyPuzzleResult res, string dateKey, string modeKey, bool won, int scoreVal, string scoreSummary, bool usedHint)
		{
			bool ok = await SupabaseOnlineService.SubmitDailyScoreAsync(dateKey, modeKey, won, scoreVal, scoreSummary, usedHint);
			if (ok && res != null)
			{
				res.synced = true;
				Save();
			}
		}

		public static void MarkCompletedFromCloud(string dateKey, string modeKey, bool won, string scoreSummary, bool usedHint)
		{
			DailyPuzzleResult existing = GetResult(dateKey, modeKey);
			if (existing == null)
			{
				existing = new DailyPuzzleResult { dateKey = dateKey, modeKey = modeKey };
				Data.results.Add(existing);
			}
			existing.completed = true;
			existing.won = won;
			existing.usedHint = usedHint;
			existing.synced = true;
			if (!string.IsNullOrEmpty(scoreSummary))
				existing.scoreSummary = scoreSummary;
			Save();
		}

		public static int ComputeLeaderboardScore(string modeKey, bool won, string scoreSummary, List<string> details)
		{
			string mk = modeKey ?? string.Empty;
			if (!won)
			{
				// Middle Word DNF: hedef kelimeye en yakın alt/üst sınır farkına göre sırala (küçük fark = daha üst sıra)
				if (mk.StartsWith("middle_") && !string.IsNullOrEmpty(scoreSummary))
				{
					int dist = ParseTrailingNumber(scoreSummary);
					if (dist >= 0) return 900000 + dist;
				}
				return 999999;
			}

			// Tahmin tabanlı modlar (Wordle: N/6, MiddleWord: N/12)
			if ((mk.StartsWith("wordle_") || mk.StartsWith("middle_")) && !string.IsNullOrEmpty(scoreSummary))
			{
				int slashIdx = scoreSummary.IndexOf('/');
				if (slashIdx > 0 && int.TryParse(scoreSummary.Substring(0, slashIdx).Trim(), out int guesses) && guesses > 0)
					return guesses;
			}

			// Süre bazlı modlar: 1 saatten uzun süreler ("1sa 05dk 12sn" / "1h 05m 12s")
			if (!string.IsNullOrEmpty(scoreSummary))
			{
				int hIdx = scoreSummary.IndexOf("sa ");
				if (hIdx < 0) hIdx = scoreSummary.IndexOf("h ");
				if (hIdx > 0 && int.TryParse(scoreSummary.Substring(0, hIdx).Trim(), out int hours))
				{
					int restMins = 0, restSecs = 0;
					string rest = scoreSummary.Substring(hIdx + 2).Trim();
					string[] parts = rest.Split(' ');
					foreach (string pt in parts)
					{
						if (pt.EndsWith("dk") && int.TryParse(pt.Substring(0, pt.Length - 2), out int m)) restMins = m;
						else if (pt.EndsWith("m") && int.TryParse(pt.Substring(0, pt.Length - 1), out int m2)) restMins = m2;
						else if (pt.EndsWith("sn") && int.TryParse(pt.Substring(0, pt.Length - 2), out int s)) restSecs = s;
						else if (pt.EndsWith("s") && int.TryParse(pt.Substring(0, pt.Length - 1), out int s2)) restSecs = s2;
					}
					return hours * 3600 + restMins * 60 + restSecs;
				}

				int colonIdx = scoreSummary.IndexOf(':');
				if (colonIdx >= 2 && colonIdx + 2 < scoreSummary.Length)
				{
					string mmStr = scoreSummary.Substring(colonIdx - 2, 2);
					string ssStr = scoreSummary.Substring(colonIdx + 1, 2);
					if (int.TryParse(mmStr, out int mm) && int.TryParse(ssStr, out int ss))
						return mm * 60 + ss;
				}
			}

			if (details != null && details.Count > 0)
				return details.Count;

			return 1;
		}

		private static int ParseTrailingNumber(string text)
		{
			if (string.IsNullOrEmpty(text)) return -1;
			int end = text.Length - 1;
			while (end >= 0 && !char.IsDigit(text[end])) end--;
			if (end < 0) return -1;
			int start = end;
			while (start > 0 && char.IsDigit(text[start - 1])) start--;
			return int.TryParse(text.Substring(start, end - start + 1), out int val) ? val : -1;
		}

		public static string BuildShareText(string dateKey, string modeTitle, bool won, string scoreSummary, bool usedHint, bool isTurkish, bool usedCheck = false)
		{
			string displayDate = dateKey;
			if (DateTime.TryParseExact(dateKey, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt))
				displayDate = dt.ToString("dd.MM.yyyy");
			else if (string.IsNullOrEmpty(displayDate))
				displayDate = DateTime.Now.ToString("dd.MM.yyyy");

			string status = won
				? (isTurkish ? "Çözüldü!" : "Solved!")
				: (isTurkish ? "Tamamlanamadı" : "Not Solved");
			string hintText = usedHint
				? (isTurkish ? "İpucu kullanıldı" : "Hint used")
				: (isTurkish ? "İpucusuz" : "No hints");
			string checkText = usedCheck
				? (isTurkish ? " | Kontrol kullanıldı" : " | Check used")
				: string.Empty;
			string summaryPart = !string.IsNullOrEmpty(scoreSummary) ? $" | {scoreSummary}" : string.Empty;

			return $"Puzzle Hub — {displayDate}\n{modeTitle}\n{status}{summaryPart} | {hintText}{checkText}";
		}

		public static bool HasAnyDailyWinToday()
		{
			string today = GetTodayKey();
			for (int i = 0; i < Data.results.Count; i++)
			{
				var r = Data.results[i];
				if (r != null && r.completed && r.won && r.dateKey == today)
					return true;
			}
			return false;
		}

		public static int GetTodayCompletedCount()
		{
			string today = GetTodayKey();
			int count = 0;
			for (int i = 0; i < Data.results.Count; i++)
			{
				var r = Data.results[i];
				if (r != null && r.completed && r.dateKey == today)
					count++;
			}
			return count;
		}

		public static int GetGeneralDailyStreak() => ComputeStreakForFilter(_ => true).current;
		public static int GetBestGeneralDailyStreak() => ComputeStreakForFilter(_ => true).best;

		public static int GetGameDailyStreak(string modeKeyPrefix) =>
			ComputeStreakForFilter(r => r.modeKey != null && r.modeKey.StartsWith(modeKeyPrefix)).current;

		private static (int current, int best) ComputeStreakForFilter(Func<DailyPuzzleResult, bool> predicate)
		{
			var wonDates = new HashSet<DateTime>();
			for (int i = 0; i < Data.results.Count; i++)
			{
				var r = Data.results[i];
				if (r == null || !r.completed || !r.won || !predicate(r)) continue;
				if (DateTime.TryParseExact(r.dateKey, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt))
					wonDates.Add(dt.Date);
			}

			if (wonDates.Count == 0) return (0, 0);

			DateTime today = DateTime.Now.Date;
			DateTime cursor = wonDates.Contains(today) ? today : today.AddDays(-1);
			int current = 0;
			while (wonDates.Contains(cursor))
			{
				current++;
				cursor = cursor.AddDays(-1);
			}

			var sorted = new List<DateTime>(wonDates);
			sorted.Sort();
			int best = 1;
			int run = 1;
			for (int i = 1; i < sorted.Count; i++)
			{
				if ((sorted[i] - sorted[i - 1]).Days == 1)
				{
					run++;
					if (run > best) best = run;
				}
				else
				{
					run = 1;
				}
			}

			return (current, Mathf.Max(best, current));
		}
	}
}
