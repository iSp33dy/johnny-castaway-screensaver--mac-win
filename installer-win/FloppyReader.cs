using System;
using System.Collections.Generic;
using System.Text;

namespace JohnnyCastawaySetup
{
    public class FloppyReader
    {
        private readonly byte[] _img;
        private readonly int _bytesPerSector, _sectorsPerCluster, _reserved, _numFats, _rootEntries, _sectorsPerFat;
        private readonly int _rootOff, _dataOff;
        private readonly byte[] _fat;

        public FloppyReader(byte[] img)
        {
            _img = img;
            _bytesPerSector = BitConverter.ToUInt16(img, 11);
            _sectorsPerCluster = img[13];
            _reserved = BitConverter.ToUInt16(img, 14);
            _numFats = img[16];
            _rootEntries = BitConverter.ToUInt16(img, 17);
            _sectorsPerFat = BitConverter.ToUInt16(img, 22);
            int fatOff = _reserved * _bytesPerSector;
            _rootOff = (_reserved + _numFats * _sectorsPerFat) * _bytesPerSector;
            int rootSize = _rootEntries * 32;
            _dataOff = _rootOff + ((rootSize + _bytesPerSector - 1) / _bytesPerSector) * _bytesPerSector;
            _fat = new byte[_sectorsPerFat * _bytesPerSector];
            Array.Copy(img, fatOff, _fat, 0, _fat.Length);
        }

        private int FatEntry(int n)
        {
            int off = n + n / 2;
            int v = _fat[off] | (_fat[off + 1] << 8);
            return (n & 1) != 0 ? v >> 4 : v & 0xFFF;
        }

        public Dictionary<string, byte[]> ReadAll()
        {
            var result = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _rootEntries; i++)
            {
                int e = _rootOff + i * 32;
                if (_img[e] == 0) break;
                if (_img[e] == 0xE5) continue;
                if ((_img[e + 11] & 0x08) != 0) continue;
                var name = Encoding.ASCII.GetString(_img, e, 8).TrimEnd();
                var ext = Encoding.ASCII.GetString(_img, e + 8, 3).TrimEnd();
                var full = ext.Length > 0 ? name + "." + ext : name;
                int cluster = BitConverter.ToUInt16(_img, e + 26);
                int size = BitConverter.ToInt32(_img, e + 28);
                if (size <= 0 || size > 4 * 1024 * 1024) continue;
                var data = new byte[size];
                int c = cluster;
                int written = 0;
                int guard = 0;
                while (c >= 2 && c < 0xFF8 && written < size && guard++ < 100000)
                {
                    int off = _dataOff + (c - 2) * _sectorsPerCluster * _bytesPerSector;
                    int n = Math.Min(_sectorsPerCluster * _bytesPerSector, size - written);
                    Array.Copy(_img, off, data, written, n);
                    written += n;
                    c = FatEntry(c);
                }
                result[full] = data;
            }
            return result;
        }
    }
}
