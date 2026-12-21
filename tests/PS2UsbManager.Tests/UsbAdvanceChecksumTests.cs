using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class UsbAdvanceChecksumTests
    {
        [TestMethod]
        public void MatchesGoldenVectorForShortName()
        {
            Assert.AreEqual(0x1C5B5D3Eu, UsbAdvanceChecksum.Compute("Game One"));
        }

        [TestMethod]
        public void MatchesGoldenVectorForLongerName()
        {
            Assert.AreEqual(0xC45A5E1Du, UsbAdvanceChecksum.Compute("Gran Turismo 4"));
        }

        [TestMethod]
        public void MatchesGoldenVectorAtExact32CharacterBoundary()
        {
            Assert.AreEqual(0x184D9DA5u, UsbAdvanceChecksum.Compute(new string('A', 32)));
        }

        [TestMethod]
        public void BuildsOplPartNameWithUppercaseChecksumAndLowercaseHexPart()
        {
            Assert.AreEqual("ul.1C5B5D3E.SLUS_209.84.0a",
                UsbAdvanceChecksum.GetPartFileName("Game One", "SLUS_209.84", 10));
        }

        [TestMethod]
        public void RejectsNamesLongerThanUlCfgField()
        {
            Assert.ThrowsException<ArgumentException>(() => UsbAdvanceChecksum.Compute(new string('A', 33)));
        }

        [TestMethod]
        public void RejectsNonAsciiNamesInsteadOfSilentlyChangingChecksumInput()
        {
            Assert.ThrowsException<ArgumentException>(() => UsbAdvanceChecksum.Compute("Juego ñ"));
        }

        [TestMethod]
        public void RejectsPathCharactersInStartup()
        {
            Assert.ThrowsException<ArgumentException>(() => UsbAdvanceChecksum.GetPartFileName("Game", "../SLUS", 0));
        }
    }
}