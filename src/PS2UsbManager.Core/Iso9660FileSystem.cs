using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PS2UsbManager.Core
{
    public sealed class IsoDirectoryEntry
    {
        public string Name { get; internal set; }
        public string RelativePath { get; internal set; }
        public bool IsDirectory { get; internal set; }
        public string Type { get { return IsDirectory ? "Carpeta" : "Archivo"; } }
        public uint Extent { get; internal set; }
        public uint Length { get; internal set; }
    }

    /// <summary>Read-only ISO9660 directory browsing and safe file extraction.</summary>
    public sealed class Iso9660FileSystem
    {
        private const int SectorSize = 2048;
        private const int MaxDirectoryBytes = 64 * 1024 * 1024;
        private readonly string _imagePath;

        public Iso9660FileSystem(string imagePath)
        {
            if (String.IsNullOrWhiteSpace(imagePath)) throw new ArgumentException("Ruta ISO no válida.", "imagePath");
            _imagePath = Path.GetFullPath(imagePath);
            if (!File.Exists(_imagePath)) throw new FileNotFoundException("No se encontró la imagen ISO.", _imagePath);
        }

        public IList<IsoDirectoryEntry> ListDirectory(string relativeDirectory)
        {
            using (var stream = new FileStream(_imagePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var root = ReadRoot(stream);
                var current = root;
                string normalized = NormalizeDirectory(relativeDirectory);
                if (normalized.Length > 0)
                {
                    foreach (string segment in normalized.Split('/'))
                    {
                        IsoDirectoryEntry next = FindChildDirectory(stream, current, segment);
                        if (next == null) throw new DirectoryNotFoundException("No existe el directorio ISO: " + normalized);
                        current = next;
                    }
                }
                return ReadEntries(stream, current);
            }
        }

        public void ExtractFile(IsoDirectoryEntry entry, string destinationPath)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            if (entry.IsDirectory) throw new InvalidOperationException("No se puede extraer un directorio como archivo.");
            if (String.IsNullOrWhiteSpace(destinationPath)) throw new ArgumentException("Destino no válido.", "destinationPath");
            string destination = Path.GetFullPath(destinationPath);
            string directory = Path.GetDirectoryName(destination);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            if (File.Exists(destination)) throw new IOException("El destino ya existe; no se sobrescribirá.");
            string temporary = Path.Combine(directory, "." + Path.GetFileName(destination) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var source = new FileStream(_imagePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    long offset = checked((long)entry.Extent * SectorSize);
                    long end = checked(offset + entry.Length);
                    if (end > source.Length) throw new InvalidDataException("El archivo apunta fuera de la imagen ISO.");
                    source.Position = offset;
                    CopyExactly(source, output, entry.Length);
                    output.Flush(true);
                }
                File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static string NormalizeDirectory(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value == "/") return String.Empty;
            string path = value.Replace('\\', '/').Trim('/');
            foreach (string part in path.Split('/'))
                if (part.Length == 0 || part == "." || part == ".." || part.IndexOf(':') >= 0)
                    throw new ArgumentException("Ruta ISO no válida.", "relativeDirectory");
            return path;
        }

        private static IsoDirectoryEntry ReadRoot(Stream stream)
        {
            if (stream.Length < 17L * SectorSize) throw new InvalidDataException("Imagen ISO demasiado pequeña.");
            var descriptor = new byte[SectorSize];
            stream.Position = 16L * SectorSize;
            ReadExactly(stream, descriptor);
            ValidateDescriptor(descriptor);
            return ParseRecord(descriptor, 156, stream.Length, String.Empty);
        }

        private static void ValidateDescriptor(byte[] p)
        {
            if (p[0] != 1 || Encoding.ASCII.GetString(p, 1, 5) != "CD001" || p[6] != 1)
                throw new InvalidDataException("Descriptor primario ISO9660 inválido.");
        }

        private static IsoDirectoryEntry FindChildDirectory(Stream stream, IsoDirectoryEntry parent, string name)
        {
            foreach (var entry in ReadEntries(stream, parent))
                if (entry.IsDirectory && String.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)) return entry;
            return null;
        }

        private static IList<IsoDirectoryEntry> ReadEntries(Stream stream, IsoDirectoryEntry directory)
        {
            if (!directory.IsDirectory) throw new InvalidOperationException("La ruta seleccionada no es un directorio.");
            if (directory.Length > MaxDirectoryBytes) throw new InvalidDataException("Directorio ISO demasiado grande.");
            long offset = checked((long)directory.Extent * SectorSize);
            if (checked(offset + directory.Length) > stream.Length) throw new InvalidDataException("Directorio fuera de los límites de la ISO.");
            var bytes = new byte[(int)directory.Length];
            stream.Position = offset;
            ReadExactly(stream, bytes);
            var entries = new List<IsoDirectoryEntry>();
            int index = 0;
            while (index < bytes.Length)
            {
                int recordLength = bytes[index];
                if (recordLength == 0)
                {
                    index = ((index / SectorSize) + 1) * SectorSize;
                    continue;
                }
                if (recordLength < 34 || index + recordLength > bytes.Length)
                    throw new InvalidDataException("Registro de directorio ISO malformado.");
                var entry = ParseRecord(bytes, index, stream.Length, directory.RelativePath);
                byte flags = bytes[index + 25];
                if ((flags & 0x80) != 0) throw new NotSupportedException("Archivos ISO de múltiples extensiones aún no están soportados.");
                if (!(entry.Name == "." || entry.Name == "..")) entries.Add(entry);
                index += recordLength;
            }
            return entries;
        }

        private static IsoDirectoryEntry ParseRecord(byte[] data, int offset, long imageLength, string parent)
        {
            int recordLength = data[offset];
            if (recordLength < 34 || offset + recordLength > data.Length) throw new InvalidDataException("Registro ISO inválido.");
            int nameLength = data[offset + 32];
            if (33 + nameLength > recordLength) throw new InvalidDataException("Nombre ISO inválido.");
            uint extent = ReadBothEndian(data, offset + 2);
            uint length = ReadBothEndian(data, offset + 10);
            long start = checked((long)extent * SectorSize);
            if (checked(start + length) > imageLength) throw new InvalidDataException("Referencia ISO fuera de límites.");
            string rawName = nameLength == 1 && data[offset + 33] == 0 ? "." :
                nameLength == 1 && data[offset + 33] == 1 ? ".." :
                Encoding.ASCII.GetString(data, offset + 33, nameLength);
            string name = rawName;
            int version = name.LastIndexOf(';');
            if (version >= 0) name = name.Substring(0, version);
            if (rawName != "." && rawName != ".." && name.EndsWith(".", StringComparison.Ordinal)) name = name.TrimEnd('.');
            bool isDirectory = (data[offset + 25] & 0x02) != 0;
            string relative = rawName == "." && parent.Length == 0 ? String.Empty : parent.Length == 0 ? name :
                rawName == ".." ? parent : parent + "/" + name;
            return new IsoDirectoryEntry { Name = name, RelativePath = relative, IsDirectory = isDirectory, Extent = extent, Length = length };
        }

        private static uint ReadBothEndian(byte[] data, int offset)
        {
            uint little = (uint)(data[offset] | data[offset + 1] << 8 | data[offset + 2] << 16 | data[offset + 3] << 24);
            uint big = ((uint)data[offset + 4] << 24) | ((uint)data[offset + 5] << 16) | ((uint)data[offset + 6] << 8) | data[offset + 7];
            if (little != big) throw new InvalidDataException("Campo endian ISO inconsistente.");
            return little;
        }

        private static void ReadExactly(Stream stream, byte[] buffer)
        {
            int read = 0;
            while (read < buffer.Length)
            {
                int count = stream.Read(buffer, read, buffer.Length - read);
                if (count <= 0) throw new EndOfStreamException();
                read += count;
            }
        }

        private static void CopyExactly(Stream input, Stream output, uint length)
        {
            byte[] buffer = new byte[81920];
            long remaining = length;
            while (remaining > 0)
            {
                int wanted = (int)Math.Min(buffer.Length, remaining);
                int count = input.Read(buffer, 0, wanted);
                if (count <= 0) throw new EndOfStreamException("La imagen terminó durante la extracción.");
                output.Write(buffer, 0, count);
                remaining -= count;
            }
        }
    }
}