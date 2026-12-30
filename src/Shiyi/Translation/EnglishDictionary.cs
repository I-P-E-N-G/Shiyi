using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Shiyi;

internal sealed record DictionaryEntry(string Word, string Phonetic, string[] Meanings);

internal static class EnglishDictionary
{
    // The TSV sections are UTF-8. Decode just the matching row, reusing one decompression buffer.
    private static readonly OrderedDictionary<string, string[]> Words = new();
    private static ZipArchive? _dictionary;
    private static byte[] _buffer = [];
    private static string? _loadedPrefix;

    private static string[]? FindWord(string key)
    {
        lock (Words)
        {
            if (Words.TryGetValue(key, out var fields))
                return fields;

            string prefix = key[..Math.Min(2, key.Length)];
            _dictionary ??= ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory, "ECDICT.zip"));
            var section = _dictionary.GetEntry(prefix);
            if (section is null || section.Length is 0 or > 2 * 1024 * 1024)
                return null;

            int length = (int)section.Length + 1;
            if (_loadedPrefix != prefix)
            {
                _loadedPrefix = null;
                if (_buffer.Length < length)
                    _buffer = new byte[length];
                _buffer[0] = (byte)'\n';
                using var stream = section.Open();
                stream.ReadExactly(_buffer.AsSpan(1, length - 1));
                _loadedPrefix = prefix;
            }

            ReadOnlySpan<byte> rows = _buffer.AsSpan(0, length);
            int offset = rows.IndexOf(Encoding.UTF8.GetBytes("\n" + key + "\t"));
            if (offset < 0)
                return null;
            rows = rows[(offset + 1)..];
            int end = rows.IndexOf((byte)'\n');
            fields = Encoding.UTF8.GetString(end < 0 ? rows : rows[..end]).Split('\t');
            if (fields.Length != 3)
                return null;
            if (Words.Count >= 128)
                Words.RemoveAt(0);
            Words.Add(key, fields);
            return fields;
        }
    }

    [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int LCMapStringEx(string locale, uint flags, string source, int length,
        StringBuilder destination, int capacity, nint version, nint reserved, nint sortHandle);

    internal static string? GetWord(string text, string language)
    {
        if (language is not ("简体中文" or "繁體中文") || text.Length > 80)
            return null;

        var word = text.Trim(' ', '.', ',', '!', '?', ';', ':', '"', '“', '”', '(', ')', '[', ']',
            '‘', '’', '\'', '。', '，', '！', '？').Replace('’', '\'');
        return Regex.IsMatch(word, @"\A[A-Za-z]+(?:['-][A-Za-z]+)*\z") ? word : null;
    }

    internal static DictionaryEntry? Lookup(string word, bool traditional)
    {
        string key = word.ToLowerInvariant();
        try
        {
            var fields = FindWord(key);
            if (fields is null)
                return null;
            string meanings = fields[2];
            if (traditional)
            {
                const uint traditionalChinese = 0x04000000;
                var buffer = new StringBuilder(meanings.Length + 1);
                if (LCMapStringEx("zh-CN", traditionalChinese, meanings, -1, buffer, buffer.Capacity, 0, 0, 0) == 0)
                    return null;
                meanings = buffer.ToString();
            }
            return new(word, fields[1], meanings.Split("\\n", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // Missing or damaged dictionary data should not block ordinary translation.
        }
        return null;
    }
}
