using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

// Local sidecars only; cache a single timeline until title change or explicit Refresh.
sealed class LyricTimeline {
    static readonly Regex Stamp = new Regex(@"\G\s*\[([0-9]{1,5}):([0-5][0-9])(?:[.:]([0-9]{1,3}))?\]");
    static readonly Regex Word = new Regex(@"<[0-9]{1,5}:[0-5][0-9](?:[.:][0-9]{1,3})?>");
    static readonly Regex Shift = new Regex(@"^\s*\[offset\s*:\s*([+-]?[0-9]{1,9})\s*\]\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex Device = new Regex(@"^(?:CON|PRN|AUX|NUL|CLOCK\$|COM[0-9¹²³]|LPT[0-9¹²³]) *(?:\.|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    readonly string root;
    readonly SortedList<long,string> cues = new SortedList<long,string>();
    string current;
    long fileOffset;
    public string Status { get; private set; }
    public LyricTimeline(string musicDirectory) { root = Path.GetFullPath(musicDirectory); Refresh(); }
    public void Refresh() { current = null; cues.Clear(); fileOffset = 0; Status = "等待曲目"; }
    public string Line(string trackKey, int positionMs, int offsetMs) {
        if (!String.Equals(trackKey, current, StringComparison.Ordinal)) {
            Refresh(); current = trackKey;
            if (!String.IsNullOrWhiteSpace(trackKey)) Load(trackKey);
        }
        long target = (long)positionMs + fileOffset + offsetMs;
        int lo = 0, hi = cues.Count;
        while (lo < hi) {
            int mid = lo + (hi - lo) / 2;
            if (cues.Keys[mid] <= target) lo = mid + 1; else hi = mid;
        }
        return lo == 0 ? null : cues.Values[lo - 1];
    }
    public static bool SafeName(string name) {
        return name.Length > 0 && name.Length <= 251 && !name.EndsWith(".", StringComparison.Ordinal)
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !Device.IsMatch(name);
    }
    static bool Regular(string path, bool directory) {
        if (!(directory ? Directory.Exists(path) : File.Exists(path))) return false;
        return (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
    }
    void Load(string key) {
        Status = "未匹配本地歌词";
        int split = key.LastIndexOf(" · ", StringComparison.Ordinal);
        var names=new List<string>{key.Trim()};
        if(split>0){
            string title=key.Substring(0,split).Trim(),artist=key.Substring(split+3).Trim();
            names.Add(artist+" - "+title);names.Add(title+" - "+artist);names.Add(title);
        }
        try {
            foreach (string name in names) {
                if (!SafeName(name)) continue;
                foreach (string dir in new[]{root, Path.Combine(root, "Lyrics")}) {
                    if (!Regular(dir, true)) continue;
                    string path = Path.Combine(dir, name + ".lrc");
                    if (!Regular(path, false)) continue;
                    Parse(Read(path));
                    Status = cues.Count == 0 ? "未找到有效时间标签" : "已匹配：" + Path.GetFileName(path);
                    return;
                }
            }
        } catch (Exception e) {
            if (!(e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidDataException || e is System.Security.SecurityException)) throw;
            cues.Clear(); fileOffset = 0; Status = "本地歌词读取失败";
        }
    }
    static string Read(string path) {
        byte[] data;
        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete)) {
            if (f.Length > 1024 * 1024) throw new InvalidDataException();
            data = new byte[(int)f.Length];
            for (int n = 0; n < data.Length;) {
                int got = f.Read(data, n, data.Length - n);
                if (got == 0) throw new EndOfStreamException();
                n += got;
            }
        }
        try {
            using (var reader = new StreamReader(new MemoryStream(data), new UTF8Encoding(false, true), true)) return reader.ReadToEnd();
        } catch (DecoderFallbackException) {
            return Encoding.GetEncoding(54936, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback).GetString(data);
        }
    }
    void Parse(string text) {
        var rows = new SortedDictionary<long,string>();
        var stamps = new List<long>();
        int count = 0;
        using (var input = new StringReader(text)) {
            string line;
            while ((line = input.ReadLine()) != null) {
                Match offset = Shift.Match(line);
                if (offset.Success) { fileOffset = long.Parse(offset.Groups[1].Value, CultureInfo.InvariantCulture); continue; }
                int start = 0; stamps.Clear();
                for (Match m = Stamp.Match(line); m.Success; m = m.NextMatch()) {
                    if (++count > 32000) throw new InvalidDataException();
                    long min = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    int sec = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    int ms = int.Parse(m.Groups[3].Value.PadRight(3, '0'), CultureInfo.InvariantCulture);
                    stamps.Add(min * 60000 + sec * 1000 + ms);
                    start = m.Index + m.Length;
                }
                if (stamps.Count == 0) continue;
                string value = Word.Replace(line.Substring(start), "").Trim();
                foreach (long time in stamps) rows[time] = value.Length == 0 ? null : value;
            }
        }
        foreach (var row in rows) cues.Add(row.Key, row.Value);
    }
}
