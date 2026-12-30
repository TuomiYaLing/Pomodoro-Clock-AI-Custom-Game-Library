using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

public sealed class Clock
{
    public string phase = "完成", speech = "";
    public int remaining, round;
    public bool paused, quit;
    public string historyError = "";

    const long Second = TimeSpan.TicksPerSecond;
    const string Goodnight = "早点睡~明天见~";
    readonly Config config;
    readonly string directory;
    readonly Random random = new Random();
    readonly List<Cue> cues = new List<Cue>();
    string focus;
    int focusSeconds, restSeconds, count;
    long elapsed, length, speechUntil, exitAt;
    DateTime last;

    struct Cue
    {
        public long at;
        public string text;
        public Cue(long at, string text) { this.at = at; this.text = text; }
    }

    public Clock(Config c, string savesDir)
    {
        config = c;
        directory = savesDir;
    }

    public void Start(DateTime now, bool greeting)
    {
        // Freeze durations for this run so an edit cannot change a past round.
        focus = config.working ? "工作" : "学习";
        focusSeconds = Seconds(config.working ? config.work : config.study);
        restSeconds = Seconds(config.rest);
        count = Math.Max(1, config.cycles);
        last = now;
        round = 1;
        paused = quit = false;
        historyError = "";
        exitAt = 0;
        Begin(false);
        if (!greeting) return;
        int h = now.Hour;
        if (h == 1)
        {
            exitAt = now.Ticks + Duration(Goodnight) + 10 * Second;
            Say(Goodnight, now.Ticks);
        }
        else if (h >= 5 && h < 11) Say("早上好！一早晨就开始卷了？", now.Ticks);
        else if (h >= 11 && h < 14) Say("中午了~趁着午休做点是吧！", now.Ticks);
        else if (h >= 14 && h < 18) Say("下午好！", now.Ticks);
        else Say(config.working ? "这么晚了还在工作？" : "这么晚了还在卷？", now.Ticks);
    }

    static int Seconds(int minutes) { return Math.Max(1, Math.Min(int.MaxValue / 60, minutes)) * 60; }
    static long Duration(string text) { return text.Length * (Second / 2); }
    string Pick(params string[] words) { return words[random.Next(words.Length)]; }

    void Say(string text, long start)
    {
        speech = config.showTalk ? text : "";
        speechUntil = start + Duration(text);
    }

    void Begin(bool rest)
    {
        phase = rest ? "休息" : focus;
        remaining = rest ? restSeconds : focusSeconds;
        elapsed = 0;
        length = remaining * Second;
        speech = "";
        cues.Clear();
        if (rest)
        {
            cues.Add(new Cue(10 * Second, Pick("是不是该出去走走？", "已经燃尽了……", "你还好吗？", "去吃点东西不？")));
            return;
        }
        string opening = Pick("开搞！开搞！", "又是咸鱼的一天~", "又要学习了……欸……");
        cues.Add(new Cue(10 * Second, opening));
        long firstFree = 10 * Second + Duration(opening);
        string reminder = Pick("快了！快了！", "马上要结束了！啊——燃烧吧！", "真的都要结束了吗……一切都要成埃落定了吗……");
        // The reminder finishes, rather than starts, at five minutes left.
        long reminderAt = length - 300 * Second - Duration(reminder);
        bool remind = reminderAt >= firstFree;
        if (remind) cues.Add(new Cue(reminderAt, reminder));

        // Pick one free slot, excluding the reminder and both its margins.
        string aside = Pick("还有多久啊——", "不要啊——", "摸摸鱼~");
        long from = firstFree + 5 * Second;
        long to = length - Duration(aside) - 5 * Second;
        long left = remind ? reminderAt - Duration(aside) - 5 * Second : to;
        long right = length - 295 * Second;
        long before = Math.Max(0L, left - from);
        long after = remind ? Math.Max(0L, to - right) : 0L;
        if (before + after > 0)
        {
            long offset = (long)(random.NextDouble() * (before + after));
            long at = offset < before ? from + offset : right + offset - before;
            cues.Add(new Cue(at, aside));
        }
    }

    public void Tick(DateTime now)
    {
        if (!config.showTalk || now.Ticks >= speechUntil) speech = "";
        if (exitAt != 0)
        {
            quit = now.Ticks >= exitAt || quit;
            return;
        }
        long delta = Math.Max(0L, (now - last).Ticks);
        last = now;
        if (paused || phase == "完成" || delta == 0) return;

        // Carry fractional seconds and overshoot across every missed boundary.
        while (delta >= length - elapsed)
        {
            delta -= length - elapsed;
            if (phase != "休息")
            {
                Record(now.AddTicks(-delta));
                Begin(true);
            }
            else if (round < count)
            {
                round++;
                Begin(false);
            }
            else
            {
                phase = "完成";
                remaining = 0;
                speech = "";
                return;
            }
        }
        long previous = elapsed;
        elapsed += delta;
        remaining = (int)((length - elapsed + Second - 1) / Second);
        foreach (Cue cue in cues)
        {
            if (previous < cue.at && cue.at <= elapsed && elapsed < cue.at + Duration(cue.text))
                Say(cue.text, now.Ticks - (elapsed - cue.at));
        }
    }

    public void Pause(DateTime now)
    {
        Tick(now);
        if (exitAt == 0 && phase != "完成") paused = !paused;
    }

    public void Touch(DateTime now)
    {
        Tick(now);
        if (exitAt == 0 && phase != "完成")
            Say(phase == "休息" ? "嗯~" : "忙死了！忙死了！消停会儿！", now.Ticks);
    }

    void Record(DateTime end)
    {
        if (string.IsNullOrEmpty(directory)) return;
        try
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "history.csv");
            using (StreamWriter writer = new StreamWriter(path, true, new UTF8Encoding(true)))
            {
                if (writer.BaseStream.Length == 0) writer.WriteLine("日期时间,类型,时长(分钟)");
                writer.WriteLine("{0},{1},{2}", end.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), focus, focusSeconds / 60);
            }
        }
        catch (IOException e) { historyError = e.Message; }
        catch (UnauthorizedAccessException e) { historyError = e.Message; }
    }
}
