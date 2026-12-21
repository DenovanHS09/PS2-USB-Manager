using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System;
using System.IO;
using System.Linq;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class GameLibraryCatalogTests
    {
        [TestMethod]
        public void ScanReturnsEmptyForLibraryWithoutCdOrDvd()
        {
            string root = Temp();
            try { Assert.AreEqual(0, new GameLibraryCatalog().Scan(root).Count); }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void ScanReportsInvalidIsoWithoutChangingSource()
        {
            string root = Temp(), dvd = Path.Combine(root, "DVD");
            Directory.CreateDirectory(dvd);
            string iso = Path.Combine(dvd, "sample.iso");
            byte[] original = { 1, 2, 3, 4, 5 };
            File.WriteAllBytes(iso, original);
            try
            {
                var items = new GameLibraryCatalog().Scan(root);
                Assert.AreEqual(1, items.Count);
                Assert.AreEqual("No validada", items[0].Status);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(iso));
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void FilterSearchesNameAndFiltersFolderAndStatus()
        {
            var entries = new[]
            {
                new GameLibraryEntryForTest().Create("DVD", "God of War.iso", "SLUS-123.45", "ISO válida"),
                new GameLibraryEntryForTest().Create("CD", "Demo.iso", "No identificado", "No validada")
            };
            var catalog = new GameLibraryCatalog();
            Assert.AreEqual(1, catalog.Filter(entries, "god", "DVD", "Válidas").Count);
            Assert.AreEqual(1, catalog.Filter(entries, "", "CD", "Con errores").Count);
            Assert.AreEqual(0, catalog.Filter(entries, "missing", "Todas", "Todos").Count);
        }

        [TestMethod]
        public void CsvEscapesCommasQuotesAndLineBreaks()
        {
            var item = new GameLibraryEntryForTest().Create("DVD", "A,\"B\".iso", "ID", "ISO válida");
            item.Details = "línea 1\nlínea 2";
            string csv = GameLibraryCsvExporter.ToCsv(new[] { item });
            StringAssert.Contains(csv, "\"A,\"\"B\"\".iso\"");
            StringAssert.Contains(csv, "\"línea 1\nlínea 2\"");
        }

        private static string Temp() { string p = Path.Combine(Path.GetTempPath(), "PS2Lib-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); return p; }

        private sealed class GameLibraryEntryForTest
        {
            public GameLibraryEntry Create(string folder, string name, string id, string status)
            {
                return (GameLibraryEntry)typeof(GameLibraryEntry).GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(null);
            }
        }
    }
}