using System;
using System.IO;
using System.Text;

class LyricTimelineCheck {
    static int checks;
    static void Equal(string expected, string got) {
        checks++;
        if (expected != got) throw new Exception("Case " + checks + ": " + (got ?? "<null>") + " != " + (expected ?? "<null>"));
    }
    static int Main() {
        string dir = Path.GetFullPath(Path.Combine("Tests", "LrcQA-" + Guid.NewGuid().ToString("N")));
        string root = Path.Combine(dir, "Music"), sub = Path.Combine(root, "Lyrics");
        Directory.CreateDirectory(sub);
        try {
            var lrc = new LyricTimeline(root);
            Equal(null, lrc.Line(null, 0, 0));
            Equal(null, lrc.Line("测试", 0, 0));
            string local = Path.Combine(root, "测试.lrc");
            File.WriteAllText(local, "[ar:示例]\n[00:03.000]第三格\n[00:01.2][00:04.02]<00:01.200>第一<00:01.500>格\n[00:02.001] \n[offset:+100]", new UTF8Encoding(false));
            lrc.Refresh();
            Equal(null, lrc.Line("测试", 1099, 0));
            Equal("第一格", lrc.Line("测试", 1100, 0));
            Equal("第一格", lrc.Line("测试", 900, 200));
            Equal(null, lrc.Line("测试", 1901, 0));
            Equal("第三格", lrc.Line("测试", 2900, 0));
            Equal("第一格", lrc.Line("测试", 3920, 0));
            Equal("第三格", lrc.Line("测试", 3920, -1));
            Equal("第一格", lrc.Line("测试 · 作者", 1200, 0));
            File.WriteAllText(Path.Combine(sub, "测试 · 作者.lrc"), "[00:00]副本", Encoding.UTF8);
            Equal("第一格", lrc.Line("测试 · 作者", 1200, 0));
            lrc.Refresh();
            Equal("副本", lrc.Line("测试 · 作者", 1200, 0));
            File.WriteAllText(local, "[offset:-500]\n[00:00]零点", Encoding.GetEncoding(54936));
            Equal(null, lrc.Line("测试", 499, 0));
            Equal("零点", lrc.Line("测试", 500, 0));
            File.WriteAllText(local, "[00:01]甲\r[00:01]乙", Encoding.Unicode);
            lrc.Refresh(); Equal("乙", lrc.Line("测试", 1000, 0));
            File.WriteAllText(Path.Combine(dir, "其他.lrc"), "[00:00]其他");
            Equal(null, lrc.Line("../其他", 0, 0));
            Equal(null, lrc.Line("NUL", 0, 0));
            Console.WriteLine("PASS: LyricTimeline " + checks + " local assertions"); return 0;
        } finally {
            if (Path.GetDirectoryName(dir) == Path.GetFullPath("Tests") && Path.GetFileName(dir).StartsWith("LrcQA-", StringComparison.Ordinal)) Directory.Delete(dir, true);
        }
    }
}
