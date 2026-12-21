using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PS2UsbManager.Core
{
    public static class GameLibraryCsvExporter
    {
        public static string ToCsv(IEnumerable<GameLibraryEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            var builder = new StringBuilder();
            builder.AppendLine("Carpeta,Archivo,ID de juego,Etiqueta de volumen,Tamaño (bytes),Estado,Detalles,Ruta");
            foreach (var item in entries)
            {
                if (item == null) continue;
                builder.Append(Escape(item.Folder)).Append(',')
                    .Append(Escape(item.FileName)).Append(',')
                    .Append(Escape(item.GameId)).Append(',')
                    .Append(Escape(item.VolumeLabel)).Append(',')
                    .Append(item.Length).Append(',')
                    .Append(Escape(item.Status)).Append(',')
                    .Append(Escape(item.Details)).Append(',')
                    .Append(Escape(item.FullPath)).AppendLine();
            }
            return builder.ToString();
        }

        private static string Escape(string value)
        {
            value = value ?? String.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}