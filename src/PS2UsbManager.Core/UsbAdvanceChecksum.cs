using System;
using System.Globalization;

namespace PS2UsbManager.Core
{
    /// <summary>
    /// Reproduces the USBAdvance checksum routine used by Open PS2 Loader for USBExtreme part names.
    /// This is not the standard CRC-32 algorithm.
    /// </summary>
    public static class UsbAdvanceChecksum
    {
        public const int MaximumNameLength = 32;
        private const uint Polynomial = 0x04C11DB7;

        public static uint Compute(string gameName)
        {
            if (gameName == null) throw new ArgumentNullException("gameName");
            if (gameName.Length > MaximumNameLength)
                throw new ArgumentException("El nombre USBExtreme no puede superar 32 caracteres.", "gameName");

            var input = new byte[MaximumNameLength + 1];
            for (int i = 0; i < gameName.Length; i++)
            {
                char value = gameName[i];
                if (value == '\0' || value > 0x7F)
                    throw new ArgumentException("El nombre debe contener únicamente caracteres ASCII imprimibles.", "gameName");
                if (Char.IsControl(value))
                    throw new ArgumentException("El nombre no puede contener caracteres de control.", "gameName");
                input[i] = (byte)value;
            }

            var table = new uint[256];
            for (int item = 0; item < 256; item++)
            {
                uint crc = (uint)item << 24;
                for (int bit = 8; bit > 0; bit--)
                    crc = (crc & 0x80000000) != 0 ? crc << 1 : (crc << 1) ^ Polynomial;
                table[255 - item] = crc;
            }

            uint result = 0;
            int count = 0;
            do
            {
                byte value = input[count++];
                int index = value ^ (int)((result >> 24) & 0xFF);
                result = table[index] ^ ((result << 8) & 0xFFFFFF00);
            }
            while (input[count - 1] != 0 && count <= MaximumNameLength);

            return result;
        }

        public static string GetPartFileName(string gameName, string startup, byte part)
        {
            if (String.IsNullOrWhiteSpace(startup))
                throw new ArgumentException("Falta el identificador de arranque.", "startup");
            if (startup.IndexOfAny(new[] { '/', '\\', ':' }) >= 0)
                throw new ArgumentException("El identificador de arranque contiene caracteres no permitidos.", "startup");

            uint checksum = Compute(gameName);
            return "ul." + checksum.ToString("X8", CultureInfo.InvariantCulture) + "." +
                   startup + "." + part.ToString("x2", CultureInfo.InvariantCulture);
        }
    }
}