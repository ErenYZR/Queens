using NUnit.Framework;
using Queens.Data;
using Queens.Generation;
using Queens.Model;
using Queens.Patches.Model;
using Queens.WordLadder.Model;
using Queens.WordWheel;
using Queens.Wordle.Model;
using UnityEngine;

namespace Queens.Tests.Editor
{
	public class PuzzleHubEditModeTests
	{
		[Test]
		public void WordleEvaluator_TurkishIAndDoubleLetters_WorkCorrectly()
		{
			LetterStatus[] exact = WordleEvaluator.EvaluateGuess("incir", "İNCİR", WordleLanguage.TR);
			for (int i = 0; i < exact.Length; i++)
				Assert.AreEqual(LetterStatus.Correct, exact[i]);

			// Hedef: KAZAK, Tahmin: KAKAO -> K(Correct), A(Correct), K(Present - 2. K var), A(Correct - aynı yerde), O(Absent)
			LetterStatus[] doubleLetters = WordleEvaluator.EvaluateGuess("KAKAO", "KAZAK", WordleLanguage.TR);
			Assert.AreEqual(LetterStatus.Correct, doubleLetters[0]);
			Assert.AreEqual(LetterStatus.Correct, doubleLetters[1]);
			Assert.AreEqual(LetterStatus.Present, doubleLetters[2]);
			Assert.AreEqual(LetterStatus.Correct, doubleLetters[3]);
			Assert.AreEqual(LetterStatus.Absent, doubleLetters[4]);

			// Hedef: ELMA, Tahmin: EEEE -> sadece ilk E Correct, diğer E'ler Absent
			LetterStatus[] excess = WordleEvaluator.EvaluateGuess("EEEE", "ELMA", WordleLanguage.TR);
			Assert.AreEqual(LetterStatus.Correct, excess[0]);
			Assert.AreEqual(LetterStatus.Absent, excess[1]);
			Assert.AreEqual(LetterStatus.Absent, excess[2]);
			Assert.AreEqual(LetterStatus.Absent, excess[3]);
		}

		[Test]
		public void RuleValidator_DetectsValidWinAndConflicts()
		{
			// 4x4 basit geçerli düzen: (1,0), (3,1), (0,2), (2,3) -> hiçbiri aynı satır/sütun/çaprazda değil
			LevelData ld = ScriptableObject.CreateInstance<LevelData>();
			ld.gridSize = 4;
			ld.regionGrid = new[]
			{
				0, 0, 1, 1,
				0, 2, 1, 1,
				2, 2, 3, 3,
				2, 3, 3, 3
			};
			// Her bölgeden 1 vezir: (1,0)->reg0, (3,1)->reg1, (0,2)->reg2, (2,3)->reg3
			GameBoard board = new GameBoard(ld);
			board.SetCellState(1, 0, CellState.Queen);
			board.SetCellState(3, 1, CellState.Queen);
			board.SetCellState(0, 2, CellState.Queen);
			board.SetCellState(2, 3, CellState.Queen);

			Assert.IsTrue(RuleValidator.IsBoardValid(board));
			Assert.IsTrue(RuleValidator.IsGameWon(board));

			// Çapraz temas testi: (2,3) yerine (1,3) -> (0,2) ile çapraz temas!
			board.SetCellState(2, 3, CellState.Empty);
			board.SetCellState(1, 3, CellState.Queen);
			Assert.IsFalse(RuleValidator.IsBoardValid(board));

			Object.DestroyImmediate(ld);
		}

		[Test]
		public void HumanLogicSolver_UniqueAndPureLogic_Validation()
		{
			LevelBlueprint bp = new LevelBlueprint(4);
			bp.RegionGrid = new[]
			{
				0, 0, 1, 1,
				0, 2, 1, 1,
				2, 2, 3, 3,
				2, 3, 3, 3
			};

			Assert.IsTrue(HumanLogicSolver.HasUniqueSolution(bp));
			Assert.IsTrue(HumanLogicSolver.IsSolvableWithoutGuessing(bp));
		}

		[Test]
		public void WordLadderBank_DifferByOneLetter_AndMax7Steps()
		{
			Assert.IsTrue(WordLadderBank.DifferByOneLetter("KAPI", "YAPI"));
			Assert.IsFalse(WordLadderBank.DifferByOneLetter("KAPI", "KAPI"));
			Assert.IsFalse(WordLadderBank.DifferByOneLetter("KAPI", "SALI"));

			WordLadderBank bank = WordLadderBank.GetOrCreateSync(WordleLanguage.TR);
			WordLadderPuzzle puzzle = bank.CreateDeterministicPuzzle(20261130);
			Assert.IsNotNull(puzzle.ShortestPath);
			int steps = puzzle.ShortestPath.Count - 1;
			Assert.GreaterOrEqual(steps, 3);
			Assert.LessOrEqual(steps, 7);
		}

		[Test]
		public void PatchesGenerator_CreatesUniquePureLogicLevels()
		{
			PatchesLevel lvl6 = PatchesGenerator.GenerateValidLevel(6, 20261201);
			Assert.IsNotNull(lvl6);
			Assert.IsTrue(PatchesGenerator.HasUniqueSolution(lvl6));
			Assert.IsTrue(PatchesGenerator.IsSolvableWithoutGuessing(lvl6));

			int totalArea = 0;
			foreach (var r in lvl6.Solution) totalArea += r.Area;
			Assert.AreEqual(36, totalArea);
		}

		[Test]
		public void QueensGenerator_UniqueRepairAndHintConsistency_6x6And7x7()
		{
			System.Random rng = new System.Random(20261202);
			int[] sizes = { 6, 7 };
			foreach (int sz in sizes)
			{
				var req = new GenerationRequest { BoardSize = sz };
				int validated = 0;
				for (int attempt = 0; attempt < 400 && validated < 6; attempt++)
				{
					LevelBlueprint bp = LevelGenerator.GenerateBlueprintWithShapes(req, rng);
					if (!(HumanLogicSolver.HasUniqueSolution(bp) || LevelGenerator.TryRepairToUnique(bp, rng)))
						continue;
					if (!HumanLogicSolver.IsSolvableWithoutGuessing(bp) || !LevelGenerator.AreRegionsContiguous(bp))
						continue;

					Assert.AreEqual(1, HumanLogicSolver.FindUpToTwoSolutions(bp, out var sol, out _));
					Assert.IsNotNull(sol);

					LevelData ld = LevelGenerator.ToLevelData(bp);
					GameBoard board = new GameBoard(ld);
					for (int step = 0; step < sz * sz * 2; step++)
					{
						LogicalHint hint = HumanLogicSolver.GetNextLogicalHint(board);
						if (!hint.Found) break;
						if (hint.SuggestedState == CellState.Queen)
							Assert.IsTrue(sol.Contains(hint.Position), $"Hint placed Queen outside unique solution at {hint.Position}");
						else if (hint.SuggestedState == CellState.Cross)
							Assert.IsFalse(sol.Contains(hint.Position), $"Hint crossed out unique solution Queen at {hint.Position}");
						board.SetCellState(hint.Position.x, hint.Position.y, hint.SuggestedState);
					}
					Object.DestroyImmediate(ld);
					validated++;
				}
				Assert.AreEqual(6, validated, $"Failed to generate 6 valid unique {sz}x{sz} boards.");
			}
		}

		[Test]
		public void WordContentFilter_BlocksInappropriateWords_AllowsCleanWords()
		{
			Assert.IsFalse(WordContentFilter.IsAppropriateForPuzzle("SALAK", WordleLanguage.TR));
			Assert.IsFalse(WordContentFilter.IsAppropriateForPuzzle("salak", WordleLanguage.TR));
			Assert.IsFalse(WordContentFilter.IsAppropriateForPuzzle("FUCK", WordleLanguage.EN));
			Assert.IsFalse(WordContentFilter.IsAppropriateForPuzzle("PORNO", WordleLanguage.TR));
			Assert.IsTrue(WordContentFilter.IsAppropriateForPuzzle("KALEM", WordleLanguage.TR));
			Assert.IsTrue(WordContentFilter.IsAppropriateForPuzzle("PLANT", WordleLanguage.EN));
		}

		[Test]
		public void WordWheelGenerator_BuildsConnectedCleanCrosswords()
		{
			foreach (WordleLanguage lang in new[] { WordleLanguage.TR, WordleLanguage.EN })
			{
				WordWheelBank bank = WordWheelBank.GetOrCreate(lang);
				bank.LoadSync();
				Assert.Greater(bank.RootCount, 20, $"RootCount too small for {lang}");

				WordWheelPuzzle puzzle = bank.GeneratePuzzle(deterministicSeed: 20261203);
				Assert.IsNotNull(puzzle, $"Failed to generate WordWheel puzzle for {lang}");
				Assert.GreaterOrEqual(puzzle.Slots.Count, 4, $"Too few crossword slots for {lang}");
				Assert.IsTrue(WordContentFilter.IsAppropriateForPuzzle(puzzle.RootWord, lang));

				foreach (WordWheelSlot slot in puzzle.Slots)
				{
					Assert.IsTrue(WordContentFilter.IsAppropriateForPuzzle(slot.word, lang));
					for (int k = 0; k < slot.word.Length; k++)
					{
						int r = slot.horizontal ? slot.row : slot.row + k;
						int c = slot.horizontal ? slot.col + k : slot.col;
						Assert.AreEqual(slot.word[k], puzzle.Grid[r, c], $"Grid mismatch at ({r},{c}) for {slot.word}");
					}
				}
			}
		}
	}
}
