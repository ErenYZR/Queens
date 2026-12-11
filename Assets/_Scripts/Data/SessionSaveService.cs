using System;
using System.Collections.Generic;
using System.IO;
using Queens.Patches.Model;
using Queens.Wordle.Model;
using UnityEngine;

namespace Queens.Data
{
	[Serializable]
	public class ActiveQueensSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public int boardSize;
		public int[] regionGrid;
		public List<Vector2Int> solutionQueens = new List<Vector2Int>();
		public int[] cellStates;
		public float elapsedSeconds;
	}

	[Serializable]
	public class ActiveWordleSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public WordleLanguage language;
		public int wordLength;
		public string targetWord;
		public List<string> submittedGuesses = new List<string>();
		public float elapsedSeconds;
	}

	[Serializable]
	public class ActiveMiddleWordSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public WordleLanguage language;
		public string targetWord;
		public int initialDistance;
		public int lowerBoundIndex;
		public int upperBoundIndex;
		public int guessCount;
		public List<string> beforeWords = new List<string>();
		public List<string> afterWords = new List<string>();
		public float elapsedSeconds;
	}

	[Serializable]
	public class ActiveWordLadderSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public WordleLanguage language;
		public string startWord;
		public string targetWord;
		public List<string> steps = new List<string>();
		public float elapsedSeconds;
		public bool usedHint;
	}

	[Serializable]
	public class ActiveWordWheelSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public WordleLanguage language;
		public string rootWord;
		public int wordListVersion;
		public int width;
		public int height;
		public List<string> slotEntries = new List<string>();
		public List<string> foundWords = new List<string>();
		public List<string> bonusWords = new List<string>();
		public List<string> revealedCells = new List<string>();
		public float elapsedSeconds;
		public bool usedHint;
	}

	[Serializable]
	public class ActivePatchesSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public int boardSize;
		public int difficulty;
		public List<PatchesRect> placedPatches = new List<PatchesRect>();
		public float elapsedSeconds;
		public bool usedHint;
		public bool usedCheck;
	}

	[Serializable]
	public class ActiveSudokuSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public int difficulty;
		public int[] givens;
		public int[] solution;
		public int[] board;
		public int[] notesMask;
		public float elapsedSeconds;
		public bool usedHint;
		public bool usedCheck;
	}

	[Serializable]
	public class FlowPathEntry
	{
		public List<int> cells = new List<int>();
	}

	[Serializable]
	public class ActiveFlowSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public int difficulty;
		public int size;
		public int colorCount;
		public int[] endpoints;
		public List<FlowPathEntry> solutionPaths = new List<FlowPathEntry>();
		public List<FlowPathEntry> playerPaths = new List<FlowPathEntry>();
		public float elapsedSeconds;
		public bool usedHint;
	}

	[Serializable]
	public class CachedQueensLevel
	{
		public int boardSize;
		public int[] regionGrid;
		public List<Vector2Int> solutionQueens = new List<Vector2Int>();
	}

	[Serializable]
	public class ActiveSessionsData
	{
		public ActiveQueensSession queens6 = new ActiveQueensSession();
		public ActiveQueensSession queens7 = new ActiveQueensSession();
		public ActiveQueensSession dailyQueens6 = new ActiveQueensSession();
		public ActiveQueensSession dailyQueens7 = new ActiveQueensSession();
		public List<CachedQueensLevel> cachedLevels6 = new List<CachedQueensLevel>();
		public List<CachedQueensLevel> cachedLevels7 = new List<CachedQueensLevel>();
		public ActiveWordleSession wordleTR = new ActiveWordleSession();
		public ActiveWordleSession wordleEN = new ActiveWordleSession();
		public ActiveWordleSession dailyWordleTR = new ActiveWordleSession();
		public ActiveWordleSession dailyWordleEN = new ActiveWordleSession();
		public ActiveMiddleWordSession middleTR = new ActiveMiddleWordSession();
		public ActiveMiddleWordSession middleEN = new ActiveMiddleWordSession();
		public ActiveMiddleWordSession dailyMiddleTR = new ActiveMiddleWordSession();
		public ActiveMiddleWordSession dailyMiddleEN = new ActiveMiddleWordSession();
		public ActiveWordLadderSession ladderTR = new ActiveWordLadderSession();
		public ActiveWordLadderSession ladderEN = new ActiveWordLadderSession();
		public ActiveWordLadderSession dailyLadderTR = new ActiveWordLadderSession();
		public ActiveWordLadderSession dailyLadderEN = new ActiveWordLadderSession();
		public ActiveWordWheelSession wheelTR = new ActiveWordWheelSession();
		public ActiveWordWheelSession wheelEN = new ActiveWordWheelSession();
		public ActiveWordWheelSession dailyWheelTR = new ActiveWordWheelSession();
		public ActiveWordWheelSession dailyWheelEN = new ActiveWordWheelSession();
		public ActivePatchesSession dailyPatches = new ActivePatchesSession();
		public ActiveSudokuSession freeSudoku = new ActiveSudokuSession();
		public ActiveSudokuSession dailySudoku = new ActiveSudokuSession();
		public ActiveFlowSession freeFlow = new ActiveFlowSession();
		public ActiveFlowSession dailyFlow = new ActiveFlowSession();
	}

	/// <summary>
	/// Yarım kalan Queens ve Wordle oyunlarını diske kaydeder; ana menüye dönünce
	/// veya oyun kapatılıp açılınca kalınan yerden devam edilmesini sağlar.
	/// </summary>
	public static class SessionSaveService
	{
		private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "active_sessions.json");
		private static ActiveSessionsData _data;

		public static ActiveSessionsData Data
		{
			get
			{
				if (_data == null) Load();
				return _data;
			}
		}

		public static void Load()
		{
			try
			{
				if (File.Exists(SavePath))
				{
					string json = File.ReadAllText(SavePath);
					_data = JsonUtility.FromJson<ActiveSessionsData>(json);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[SessionSaveService] Oturum okunamadı: {ex.Message}");
			}

			if (_data == null) _data = new ActiveSessionsData();
			if (_data.queens6 == null) _data.queens6 = new ActiveQueensSession();
			if (_data.queens7 == null) _data.queens7 = new ActiveQueensSession();
			if (_data.dailyQueens6 == null) _data.dailyQueens6 = new ActiveQueensSession();
			if (_data.dailyQueens7 == null) _data.dailyQueens7 = new ActiveQueensSession();
			if (_data.cachedLevels6 == null) _data.cachedLevels6 = new List<CachedQueensLevel>();
			if (_data.cachedLevels7 == null) _data.cachedLevels7 = new List<CachedQueensLevel>();
			if (_data.wordleTR == null) _data.wordleTR = new ActiveWordleSession();
			if (_data.wordleEN == null) _data.wordleEN = new ActiveWordleSession();
			if (_data.dailyWordleTR == null) _data.dailyWordleTR = new ActiveWordleSession();
			if (_data.dailyWordleEN == null) _data.dailyWordleEN = new ActiveWordleSession();
			if (_data.middleTR == null) _data.middleTR = new ActiveMiddleWordSession();
			if (_data.middleEN == null) _data.middleEN = new ActiveMiddleWordSession();
			if (_data.dailyMiddleTR == null) _data.dailyMiddleTR = new ActiveMiddleWordSession();
			if (_data.dailyMiddleEN == null) _data.dailyMiddleEN = new ActiveMiddleWordSession();
			if (_data.ladderTR == null) _data.ladderTR = new ActiveWordLadderSession();
			if (_data.ladderEN == null) _data.ladderEN = new ActiveWordLadderSession();
			if (_data.dailyLadderTR == null) _data.dailyLadderTR = new ActiveWordLadderSession();
			if (_data.dailyLadderEN == null) _data.dailyLadderEN = new ActiveWordLadderSession();
			if (_data.wheelTR == null) _data.wheelTR = new ActiveWordWheelSession();
			if (_data.wheelEN == null) _data.wheelEN = new ActiveWordWheelSession();
			if (_data.dailyWheelTR == null) _data.dailyWheelTR = new ActiveWordWheelSession();
			if (_data.dailyWheelEN == null) _data.dailyWheelEN = new ActiveWordWheelSession();
			if (_data.dailyPatches == null) _data.dailyPatches = new ActivePatchesSession();
			if (_data.freeSudoku == null) _data.freeSudoku = new ActiveSudokuSession();
			if (_data.dailySudoku == null) _data.dailySudoku = new ActiveSudokuSession();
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
				Debug.LogWarning($"[SessionSaveService] Oturum yazılamadı: {ex.Message}");
			}
		}

		public static ActiveQueensSession GetQueensSession(int boardSize, bool isDaily = false)
		{
			if (isDaily)
				return boardSize == 6 ? Data.dailyQueens6 : Data.dailyQueens7;
			return boardSize == 6 ? Data.queens6 : Data.queens7;
		}

		public static List<CachedQueensLevel> GetCachedQueensList(int boardSize)
		{
			return boardSize == 6 ? Data.cachedLevels6 : Data.cachedLevels7;
		}

		public static void ClearQueensSession(int boardSize, bool isDaily = false)
		{
			var s = GetQueensSession(boardSize, isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.regionGrid = null;
			s.cellStates = null;
			s.solutionQueens?.Clear();
			s.elapsedSeconds = 0f;
			Save();
		}

		public static ActiveWordleSession GetWordleSession(WordleLanguage language, bool isDaily = false)
		{
			if (isDaily)
				return language == WordleLanguage.TR ? Data.dailyWordleTR : Data.dailyWordleEN;
			return language == WordleLanguage.TR ? Data.wordleTR : Data.wordleEN;
		}

		public static void ClearWordleSession(WordleLanguage language, bool isDaily = false)
		{
			var s = GetWordleSession(language, isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.targetWord = string.Empty;
			s.submittedGuesses?.Clear();
			s.elapsedSeconds = 0f;
			Save();
		}

		public static ActiveMiddleWordSession GetMiddleWordSession(WordleLanguage language, bool isDaily = false)
		{
			if (isDaily)
				return language == WordleLanguage.TR ? Data.dailyMiddleTR : Data.dailyMiddleEN;
			return language == WordleLanguage.TR ? Data.middleTR : Data.middleEN;
		}

		public static void ClearMiddleWordSession(WordleLanguage language, bool isDaily = false)
		{
			var s = GetMiddleWordSession(language, isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.targetWord = string.Empty;
			s.beforeWords?.Clear();
			s.afterWords?.Clear();
			s.guessCount = 0;
			s.elapsedSeconds = 0f;
			Save();
		}

		public static ActiveWordLadderSession GetWordLadderSession(WordleLanguage language, bool isDaily = false)
		{
			if (isDaily)
				return language == WordleLanguage.TR ? Data.dailyLadderTR : Data.dailyLadderEN;
			return language == WordleLanguage.TR ? Data.ladderTR : Data.ladderEN;
		}

		public static void ClearWordLadderSession(WordleLanguage language, bool isDaily = false)
		{
			var s = GetWordLadderSession(language, isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.startWord = string.Empty;
			s.targetWord = string.Empty;
			s.steps?.Clear();
			s.elapsedSeconds = 0f;
			s.usedHint = false;
			Save();
		}

		public static ActiveWordWheelSession GetWordWheelSession(WordleLanguage language, bool isDaily = false)
		{
			if (isDaily)
				return language == WordleLanguage.TR ? Data.dailyWheelTR : Data.dailyWheelEN;
			return language == WordleLanguage.TR ? Data.wheelTR : Data.wheelEN;
		}

		public static void SaveWordWheelSession(WordleLanguage language, bool isDaily, ActiveWordWheelSession session)
		{
			if (session == null) return;
			if (isDaily)
			{
				if (language == WordleLanguage.TR) Data.dailyWheelTR = session;
				else Data.dailyWheelEN = session;
			}
			else
			{
				if (language == WordleLanguage.TR) Data.wheelTR = session;
				else Data.wheelEN = session;
			}
			Save();
		}

		public static void ClearWordWheelSession(WordleLanguage language, bool isDaily = false)
		{
			var s = GetWordWheelSession(language, isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.rootWord = string.Empty;
			s.wordListVersion = 0;
			s.width = 0;
			s.height = 0;
			s.slotEntries?.Clear();
			s.foundWords?.Clear();
			s.bonusWords?.Clear();
			s.revealedCells?.Clear();
			s.elapsedSeconds = 0f;
			s.usedHint = false;
			Save();
		}

		public static ActivePatchesSession GetDailyPatchesSession()
		{
			if (Data.dailyPatches == null)
				Data.dailyPatches = new ActivePatchesSession();
			return Data.dailyPatches;
		}

		public static void ClearDailyPatchesSession()
		{
			var s = GetDailyPatchesSession();
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.placedPatches?.Clear();
			s.elapsedSeconds = 0f;
			s.usedHint = false;
			s.usedCheck = false;
			Save();
		}

		public static ActiveSudokuSession GetSudokuSession(bool isDaily)
		{
			if (isDaily)
			{
				if (Data.dailySudoku == null) Data.dailySudoku = new ActiveSudokuSession();
				return Data.dailySudoku;
			}
			if (Data.freeSudoku == null) Data.freeSudoku = new ActiveSudokuSession();
			return Data.freeSudoku;
		}

		public static void ClearSudokuSession(bool isDaily)
		{
			var s = GetSudokuSession(isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.givens = null;
			s.solution = null;
			s.board = null;
			s.notesMask = null;
			s.elapsedSeconds = 0f;
			s.usedHint = false;
			s.usedCheck = false;
			Save();
		}

		public static ActiveFlowSession GetFlowSession(bool isDaily)
		{
			if (isDaily)
			{
				if (Data.dailyFlow == null) Data.dailyFlow = new ActiveFlowSession();
				return Data.dailyFlow;
			}
			if (Data.freeFlow == null) Data.freeFlow = new ActiveFlowSession();
			return Data.freeFlow;
		}

		public static void ClearFlowSession(bool isDaily)
		{
			var s = GetFlowSession(isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.size = 0;
			s.colorCount = 0;
			s.endpoints = null;
			s.solutionPaths?.Clear();
			s.playerPaths?.Clear();
			s.elapsedSeconds = 0f;
			s.usedHint = false;
			Save();
		}
	}
}
