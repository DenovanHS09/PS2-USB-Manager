using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System;
using System.IO;
using System.Linq;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class OplDiagnosticReportExporterTests
    {
        [TestMethod]
        public void ExportsHeaderAndAllDiagnosticRows()
        {
            string root = CreateTempDirectory();
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "CD"));
                var report = new OplUsbLayoutInspector().Inspect(root);
                string csv = OplDiagnosticReportExporter.ToCsv(report);
                StringAssert.Contains(csv, "Categoria,Elemento,Estado,Detalle");
                StringAssert.Contains(csv, "Carpeta,CD,Encontrada");
                StringAssert.Contains(csv, "Seguridad,Inspección de solo lectura,Completada");
                Assert.AreEqual(report.Items.Count(x => x != null), csv.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries).Length - 1);
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void EscapesCommasQuotesAndLineBreaksAccordingToCsvRules()
        {
            Assert.AreEqual("\"juego, edición\"", OplDiagnosticReportExporter.EscapeCsvField("juego, edición"));
            Assert.AreEqual("\"Dijo \"\"cuidado\"\"\r\nsegunda línea\"", OplDiagnosticReportExporter.EscapeCsvField("Dijo \"cuidado\"\r\nsegunda línea"));
            Assert.AreEqual(String.Empty, OplDiagnosticReportExporter.EscapeCsvField(null));
        }

        [TestMethod]
        public void RejectsNullReport()
        {
            Assert.ThrowsException<ArgumentNullException>(() => OplDiagnosticReportExporter.ToCsv(null));
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "PS2UsbManager-Export-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}