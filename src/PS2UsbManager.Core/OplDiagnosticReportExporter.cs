using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace PS2UsbManager.Core
{
    /// <summary>Genera un informe CSV del diagnóstico sin acceder ni modificar la unidad inspeccionada.</summary>
    public static class OplDiagnosticReportExporter
    {
        public static string ToCsv(OplDiagnosticReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            var output = new StringBuilder();
            output.AppendLine("Categoria,Elemento,Estado,Detalle");
            if (report.Items == null) return output.ToString();
            foreach (OplDiagnosticItem item in report.Items)
            {
                if (item == null) continue;
                output.Append(Csv(item.Category)).Append(',')
                    .Append(Csv(item.Name)).Append(',')
                    .Append(Csv(item.Status)).Append(',')
                    .Append(Csv(item.Details)).AppendLine();
            }
            return output.ToString();
        }

        private static string Csv(string value)
        {
            string text = value ?? String.Empty;
            if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0) return text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}