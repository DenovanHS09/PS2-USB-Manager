using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System.Collections.Generic;
using System.IO;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class OplDiagnosticReportExporterTests
    {
        [TestMethod]
        public void ExportsHeaderAndAllDiagnosticRows()
        {
            var report = new OplDiagnosticReport
            {
                Items = new List<OplDiagnosticItem>
                {
                    new OplDiagnosticItem { Category = "Imagen ISO", Name = "DVD/GAME.iso", Status = "ISO9660 válida", Details = "ID: SLUS-123.45" },
                    new OplDiagnosticItem { Category = "Seguridad", Name = "Solo lectura", Status = "Completada", Details = "Sin cambios." }
                }
            };

            string csv = OplDiagnosticReportExporter.ToCsv(report);

            StringAssert.Contains(csv, "Categoria,Elemento,Estado,Detalle");
            StringAssert.Contains(csv, "Imagen ISO,DVD/GAME.iso,ISO9660 válida,ID: SLUS-123.45");
            StringAssert.Contains(csv, "Seguridad,Solo lectura,Completada,Sin cambios.");
        }

        [TestMethod]
        public void EscapesCommasQuotesAndLineBreaksAccordingToCsvRules()
        {
            var report = new OplDiagnosticReport
            {
                Items = new List<OplDiagnosticItem>
                {
                    new OplDiagnosticItem { Category = "Prueba", Name = "juego, edición", Status = "Revisar", Details = "Dijo \"cuidado\"\r\nsegunda línea" }
                }
            };

            string csv = OplDiagnosticReportExporter.ToCsv(report);

            StringAssert.Contains(csv, "\"juego, edición\"");
            StringAssert.Contains(csv, "\"Dijo \"\"cuidado\"\"\r\nsegunda línea\"");
        }

        [TestMethod]
        public void RejectsNullReport()
        {
            Assert.ThrowsException<System.ArgumentNullException>(() => OplDiagnosticReportExporter.ToCsv(null));
        }
    }
}