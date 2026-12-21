using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PS2UsbManager.Core
{
    public sealed class UsbExtremeConfigRecord
    {
        public int Index { get; internal set; }
        public string Name { get; internal set; }
        public string Magic { get; internal set; }
        public string Startup { get; internal set; }
        public byte Parts { get; internal set; }
        public byte Media { get; internal set; }
        public string MediaName { get { return Media == 0x12 ? "CD" : Media == 0x14 ? "DVD" : "Desconocido"; } }
        public IList<string> Errors { get; internal set; }
        public IList<string> Warnings { get; internal set; }
        public bool IsValid { get { return Errors.Count == 0; } }
    }

    public sealed class UsbExtremeConfigReadResult
    {
        public IList<UsbExtremeConfigRecord> Records { get; internal set; }
        public long BytesRead { get; internal set; }
        public int TrailingBytes { get; internal set; }
        public int InvalidRecords { get; internal set; }
        public int WarningCount { get; internal set; }
        public bool IsStructurallyValid { get { return TrailingBytes == 0 && InvalidRecords == 0; } }
    }

    /// <summary>
    /// Read-only parser for the 64-byte USBExtreme entries documented by Open PS2 Loader.
    /// It never creates, truncates, or modifies the input file.
    /// </summary>
    public sealed class UsbExtremeConfigReader
    {
        public const int RecordLength = 64;
        private static readonly Encoding Ascii = Encoding.ASCII;

        public UsbExtremeConfigReadResult Read(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException("Selecciona un archivo ul.cfg.", "path");
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                return Read(stream);
        }

        public UsbExtremeConfigReadResult Read(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException("stream");
            if (!stream.CanRead) throw new ArgumentException("El flujo no permite lectura.", "stream");

            var result = new UsbExtremeConfigReadResult { Records = new List<UsbExtremeConfigRecord>() };
            var buffer = new byte[RecordLength];
            int index = 0;
            while (true)
            {
                int count = ReadUpTo(stream, buffer, RecordLength);
                if (count == 0) break;
                result.BytesRead += count;
                if (count != RecordLength)
                {
                    result.TrailingBytes = count;
                    break;
                }

                var record = ParseRecord(buffer, index++);
                result.Records.Add(record);
                if (!record.IsValid) result.InvalidRecords++;
                result.WarningCount += record.Warnings.Count;
            }
            return result;
        }

        private static UsbExtremeConfigRecord ParseRecord(byte[] bytes, int index)
        {
            var record = new UsbExtremeConfigRecord
            {
                Index = index,
                Name = ReadFixedString(bytes, 0, 32),
                Magic = ReadFixedString(bytes, 32, 3),
                Startup = ReadFixedString(bytes, 35, 12),
                Parts = bytes[47],
                Media = bytes[48],
                Errors = new List<string>(),
                Warnings = new List<string>()
            };

            if (!String.Equals(record.Magic, "ul.", StringComparison.Ordinal))
                record.Errors.Add("Firma inválida: se esperaba 'ul.' en los bytes 32–34.");
            if (String.IsNullOrWhiteSpace(record.Name))
                record.Errors.Add("Nombre de juego vacío.");
            if (String.IsNullOrWhiteSpace(record.Startup))
                record.Errors.Add("Identificador de arranque vacío.");
            if (record.Parts == 0)
                record.Errors.Add("Número de partes igual a cero.");
            if (record.Media != 0x12 && record.Media != 0x14)
                record.Errors.Add("Tipo de medio no reconocido: 0x" + record.Media.ToString("X2") + ".");

            for (int i = 49; i <= 52; i++)
                if (bytes[i] != 0) record.Warnings.Add("Byte reservado " + i + " distinto de cero.");
            if (bytes[53] != 0x08)
                record.Warnings.Add("Byte 53 distinto del valor habitual 0x08.");
            for (int i = 54; i < RecordLength; i++)
                if (bytes[i] != 0) record.Warnings.Add("Byte reservado " + i + " distinto de cero.");

            return record;
        }

        private static string ReadFixedString(byte[] bytes, int offset, int length)
        {
            int actualLength = 0;
            while (actualLength < length && bytes[offset + actualLength] != 0) actualLength++;
            return Ascii.GetString(bytes, offset, actualLength);
        }

        private static int ReadUpTo(Stream stream, byte[] buffer, int length)
        {
            int total = 0;
            while (total < length)
            {
                int read = stream.Read(buffer, total, length - total);
                if (read == 0) break;
                total += read;
            }
            return total;
        }
    }
}