using System.Linq;
using NUnit.Framework;
using LogicLibrary;

namespace Tests.EditMode
{
    public class BoardColorsTest
    {
        private sealed class SeqRandom : IRandom
        {
            private int _i;
            public int Next(int maxExclusive) => (_i++ * 7 + 3) % maxExclusive;
        }

        private sealed class RefillMatchRandom : IRandom
        {
            private readonly int _matchingDraws;
            private int _draws;

            public RefillMatchRandom(int matchingDraws)
            {
                _matchingDraws = matchingDraws;
            }

            public int Next(int maxExclusive)
            {
                int draw = _draws++ - _matchingDraws;
                return draw < 0 ? 0 : draw % maxExclusive;
            }
        }

        [TestCase(4, PieceKind.Rocket)]
        [TestCase(5, PieceKind.LightBall)]
        public void Refill_CanCreateSpecialFromNewPieces(int width, PieceKind expected)
        {
            var board = new Board(width, 1);
            board.SetColors(new[] { PieceColor.Red, PieceColor.Blue, PieceColor.Green });
            board.SetCell(0, 0, new RocketPiece(board.NextId(), RocketDirection.Horizontal));
            for (int x = 1; x < width; x++)
                board.SetCell(x, 0, new ColoredPiece(board.NextId(), PieceColor.Blue));

            var result = TurnResolver.Resolve(board, new TapCommand(0, 0), new RefillMatchRandom(width));
            var refill = result.OfType<RefillStepData>().First();
            Assert.AreEqual(width, refill.Moves.Count);
            Assert.IsTrue(refill.Moves.All(move => move.color == PieceColor.Red));
            Assert.AreEqual(expected, result.OfType<SpecialCreatedData>().Single().Kind);
        }

        [Test]
        public void FillAllEmptyCells_UsesOnlyBoardColors()
        {
            Board board = new Board(6, 6);
            board.SetColors(new[] { PieceColor.Red, PieceColor.Blue, PieceColor.Green });

            OrganizationLogic.FillAllEmptyCells(board, new SeqRandom());

            for (int x = 0; x < 6; x++)
            for (int y = 0; y < 6; y++)
            {
                Piece piece = board.GetCell(x, y);
                Assert.IsNotNull(piece);
                Assert.AreNotEqual(PieceColor.Yellow, piece.Color);
            }
        }

        [Test]
        public void FillAllEmptyCells_FillsBelowBlockers()
        {
            Board board = new Board(3, 3);
            board.SetCell(1, 0, new BoxPiece(board.NextId(), PieceColor.Empty));

            OrganizationLogic.FillAllEmptyCells(board, new SeqRandom());

            Assert.IsNotNull(board.GetCell(1, 1), "Cell under a box must be filled at level start");
            Assert.IsNotNull(board.GetCell(1, 2));
        }
    }
}