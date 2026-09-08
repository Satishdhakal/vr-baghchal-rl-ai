using NUnit.Framework;

namespace Baghchal.Core.Tests
{
    public class BoardTopologyTests
    {
        [Test]
        public void HasExactly25Nodes()
        {
            Assert.AreEqual(25, BoardTopology.NodeCount);
            Assert.AreEqual(25, BoardTopology.Neighbors.Length);
            Assert.AreEqual(25, BoardTopology.CaptureOptions.Length);
        }

        [Test]
        public void AdjacencyIsSymmetric()
        {
            for (int a = 0; a < BoardTopology.NodeCount; a++)
            {
                foreach (int b in BoardTopology.Neighbors[a])
                {
                    CollectionAssert.Contains(BoardTopology.Neighbors[b], a,
                        $"Edge {a}-{b} is not symmetric.");
                }
            }
        }

        [Test]
        public void NoNodeIsItsOwnNeighbor()
        {
            for (int i = 0; i < BoardTopology.NodeCount; i++)
                CollectionAssert.DoesNotContain(BoardTopology.Neighbors[i], i);
        }

        [TestCase(0, 3)]
        [TestCase(4, 3)]
        [TestCase(20, 3)]
        [TestCase(24, 3)]
        [TestCase(12, 8)]
        [TestCase(6, 8)]
        [TestCase(8, 8)]
        [TestCase(16, 8)]
        [TestCase(18, 8)]
        [TestCase(2, 5)]
        [TestCase(10, 5)]
        [TestCase(14, 5)]
        [TestCase(22, 5)]
        public void NodeHasExpectedDegree(int node, int expectedDegree)
        {
            Assert.AreEqual(expectedDegree, BoardTopology.Neighbors[node].Count);
        }

        [Test]
        public void TotalUndirectedEdgeCountIs56()
        {
            int total = 0;
            for (int i = 0; i < BoardTopology.NodeCount; i++)
                total += BoardTopology.Neighbors[i].Count;

            Assert.AreEqual(56, total / 2);
        }

        [Test]
        public void CaptureOptionsAreGeometricallyConsistent()
        {
            // Every (from -> over -> to) capture must chain through two real
            // board edges, and all three nodes must be distinct.
            for (int from = 0; from < BoardTopology.NodeCount; from++)
            {
                foreach (var option in BoardTopology.CaptureOptions[from])
                {
                    CollectionAssert.Contains(BoardTopology.Neighbors[from], option.Over);
                    CollectionAssert.Contains(BoardTopology.Neighbors[option.Over], option.To);
                    Assert.AreNotEqual(from, option.Over);
                    Assert.AreNotEqual(from, option.To);
                    Assert.AreNotEqual(option.Over, option.To);
                }
            }
        }

        [Test]
        public void TotalDirectedCaptureCountIs80()
        {
            int total = 0;
            for (int i = 0; i < BoardTopology.NodeCount; i++)
                total += BoardTopology.CaptureOptions[i].Count;

            Assert.AreEqual(80, total);
        }

        [Test]
        public void TigerStartNodesAreTheFourCorners()
        {
            CollectionAssert.AreEquivalent(new[] { 0, 4, 20, 24 }, BoardTopology.TigerStartNodes);
        }

        [Test]
        public void MoveFactoriesProduceExpectedShape()
        {
            var placement = Move.PlaceGoat(7);
            Assert.AreEqual(MoveType.PlaceGoat, placement.Type);
            Assert.AreEqual(Move.NoNode, placement.From);
            Assert.AreEqual(7, placement.To);
            Assert.IsFalse(placement.IsCapture);

            var goatStep = Move.MoveGoat(3, 8);
            Assert.AreEqual(MoveType.MoveGoat, goatStep.Type);
            Assert.AreEqual(3, goatStep.From);
            Assert.AreEqual(8, goatStep.To);

            var tigerStep = Move.MoveTiger(0, 1);
            Assert.AreEqual(MoveType.MoveTiger, tigerStep.Type);

            var capture = Move.CaptureTiger(0, 1, 2);
            Assert.IsTrue(capture.IsCapture);
            Assert.AreEqual(0, capture.From);
            Assert.AreEqual(1, capture.CapturedNode);
            Assert.AreEqual(2, capture.To);
        }

        [Test]
        public void MoveEqualityIsValueBased()
        {
            Assert.AreEqual(Move.PlaceGoat(5), Move.PlaceGoat(5));
            Assert.AreNotEqual(Move.PlaceGoat(5), Move.PlaceGoat(6));
            Assert.AreNotEqual(Move.MoveTiger(0, 1), Move.MoveGoat(0, 1));
        }
    }
}
