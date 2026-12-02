using NUnit.Framework;
using Queens.Data;
using Queens.Generation;
using Queens.Model;
using Queens.Patches.Model;
using Queens.WordLadder.Model;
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
	}
}
