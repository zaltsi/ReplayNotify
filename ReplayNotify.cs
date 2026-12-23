using System;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Threading;
using System.Media;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class Program
{
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", SetLastError=true)] [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();

    [STAThread]
    private static void Main(string[] args)
    {
        int seconds = 3;
        if (args.Length > 0 && !int.TryParse(args[0], out seconds)) seconds = 3;
        seconds = Math.Max(1, Math.Min(10, seconds));
        string corner = args.Length > 1 ? args[1] : "tr";
        string sound = args.Length > 2 ? args[2] : "silent";
        if (sound == "sound") sound = "system";
        bool preview = args.Length > 3 && args[3] == "preview";
        bool requested = args.Length > 3 && args[3] == "request";
        bool warning = args.Length > 3 && args[3] == "warning";
        int opacity = 96;
        if (args.Length > 4 && !int.TryParse(args[4], out opacity)) opacity = 96;
        opacity = Math.Max(10, Math.Min(100, opacity));
        Color background = ParseColor(args, 5, Color.FromArgb(23, 28, 36));
        Color accent = ParseColor(args, 6, Color.FromArgb(103, 230, 168));
        Color text = ParseColor(args, 7, Color.FromArgb(244, 246, 249));
        string customPath = args.Length > 8 ? args[8] : "";
        int volume = 65;
        if (args.Length > 9 && !int.TryParse(args[9], out volume)) volume = 65;
        volume = Math.Max(0, Math.Min(100, volume));
        int size = 100;
        if (args.Length > 10 && !int.TryParse(args[10], out size)) size = 100;
        size = Math.Max(75, Math.Min(150, size));
        string animation = args.Length > 11 ? args[11] : "none";
        if (animation != "fade" && animation != "slide") animation = "none";
        if (args.Length > 3 && args[3] == "audio")
        {
            Popup.Audition(sound, customPath, volume);
            return;
        }
        IntPtr foreground = GetForegroundWindow();
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool primaryOnly = args.Length > 12 && args[12] == "primary";
        Rectangle bounds = !primaryOnly && foreground != IntPtr.Zero ? Screen.FromHandle(foreground).Bounds : Screen.PrimaryScreen.Bounds;
        using (var popup = new Popup(bounds, seconds, corner, sound, preview, requested, warning, opacity, background, accent, text, customPath, volume, size, animation))
            Application.Run(popup);
    }
    private static Color ParseColor(string[] args, int index, Color fallback)
    {
        int value;
        if (args.Length <= index || args[index].Length != 6 || !int.TryParse(args[index], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value)) return fallback;
        return Color.FromArgb((value >> 16) & 255, (value >> 8) & 255, value & 255);
    }
}

internal sealed class Popup : Form
{
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    private readonly bool preview, requested, warning;
    private readonly string sound, customPath;
    private readonly Color accent, text;
    private readonly int volume;
    private SoundPlayer player;
    private MemoryStream audio;
    private readonly float scale;
    private readonly Stopwatch lifetime = new Stopwatch();
    private readonly int durationMs;
    private readonly string animation;
    private readonly double targetOpacity;
    private readonly Point targetLocation;
    private readonly int slideOffset;
    private int voiceDurationMs;
    private bool hidden;
    private bool initialFrameReady;

    internal Popup(Rectangle screen, int seconds, string corner, string sound, bool preview, bool requested, bool warning, int opacity, Color background, Color accent, Color text, string customPath, int volume, int size, string animation)
    {
        this.sound = sound;
        this.preview = preview;
        this.requested = requested;
        this.warning = warning;
        this.accent = warning ? Color.FromArgb(255, 183, 77) : accent;
        this.text = text;
        this.customPath = customPath;
        this.volume = volume;
        using (var graphics = Graphics.FromHwnd(IntPtr.Zero)) scale = graphics.DpiX / 96f * size / 100f;
        this.animation = animation;
        durationMs = seconds * 1000;
        targetOpacity = opacity / 100.0;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = background;
        // Reveal only after the first fully painted frame. Avoid a blank/white
        // non-client or background frame being exposed during startup.
        Opacity = 0;
        DoubleBuffered = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        ClientSize = new Size(Px(warning ? 252 : (preview || requested ? 222 : 185)), Px(54));
        int margin = Px(22);
        Location = new Point(corner.EndsWith("l", StringComparison.Ordinal) ? screen.Left + margin : screen.Right - Width - margin,
            corner.StartsWith("b", StringComparison.Ordinal) ? screen.Bottom - Height - margin : screen.Top + margin);
        targetLocation = Location;
        slideOffset = corner.EndsWith("l", StringComparison.Ordinal) ? -Px(18) : Px(18);
        if (animation == "slide") Location = new Point(targetLocation.X + slideOffset, targetLocation.Y);
        using (GraphicsPath shape = Rounded(new RectangleF(0, 0, Width, Height), Px(11))) Region = new Region(shape);
        timer.Interval = 16;
        timer.Tick += UpdateAnimation;
    }

    private int Px(float value) { return Math.Max(1, (int)Math.Round(value * scale)); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= 0x08000000 | 0x00000080 | 0x00000020 | 0x00080000; // no activate, tool, transparent, layered
            return p;
        }
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Best-effort exclusion from supported Windows screen capture APIs.
        Program.SetWindowDisplayAffinity(Handle, 0x11);
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0021) { m.Result = new IntPtr(3); return; } // MA_NOACTIVATE
        if (m.Msg == 0x0084) { m.Result = new IntPtr(-1); return; } // HTTRANSPARENT
        base.WndProc(ref m);
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Refresh();
        PlaySound();
        timer.Start();
    }
    private void UpdateAnimation(object sender, EventArgs e)
    {
        const int transitionMs = 160;
        if (!initialFrameReady)
        {
            initialFrameReady = true;
            Opacity = animation == "none" ? targetOpacity : .01;
            lifetime.Start();
            timer.Interval = animation == "none" ? durationMs : 16;
            return;
        }
        int elapsed = (int)lifetime.ElapsedMilliseconds;
        if (elapsed >= durationMs || hidden)
        {
            if (!hidden && voiceDurationMs > elapsed)
            {
                hidden = true;
                Hide();
                timer.Interval = Math.Max(1, voiceDurationMs - elapsed);
                return;
            }
            timer.Stop();
            Close();
            return;
        }
        if (animation == "none") { timer.Interval = Math.Max(1, durationMs - elapsed); return; }
        double progress = Math.Min(1.0, Math.Min(elapsed, durationMs - elapsed) / (double)transitionMs);
        double eased = progress * progress * (3 - 2 * progress);
        Opacity = Math.Max(.01, targetOpacity * eased);
        if (animation == "slide")
            Location = new Point(targetLocation.X + (int)Math.Round(slideOffset * (1 - eased)), targetLocation.Y);
        // No frame-by-frame timer while the notification is stationary.
        timer.Interval = elapsed >= transitionMs && elapsed < durationMs - transitionMs
            ? Math.Max(1, durationMs - transitionMs - elapsed) : 16;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(scale, scale);
        using (var border = new Pen(Color.FromArgb(65, accent), 1))
        using (var path = Rounded(new RectangleF(0.5f, 0.5f, Width / scale - 1, Height / scale - 1), 11))
            g.DrawPath(border, path);
        using (var fill = new SolidBrush(Color.FromArgb(47, accent)))
            g.FillEllipse(fill, 11, 10, 34, 34);
        using (var pen = new Pen(accent, 2.6f))
        {
            pen.StartCap = pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
            if (warning)
            {
                g.DrawLine(pen, 28, 18, 28, 28);
                g.DrawLine(pen, 28, 34, 28, 35);
            }
            else g.DrawLines(pen, new PointF[] { new PointF(18, 27), new PointF(25, 34), new PointF(36, 21) });
        }
        using (var title = new Font("Segoe UI", 16, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var ink = new SolidBrush(text))
        using (var format = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
        {
            g.DrawString(warning ? "Replay unconfirmed" : (preview ? "Test notification" : (requested ? "Replay requested" : "Replay saved")), title, ink,
                new RectangleF(54, 0, Width / scale - 60, 54), format);
        }
    }
    // Preview uses exactly the same audio data as the replay notification.
    internal static void Audition(string name, string path, int volume)
    {
        try
        {
            if (name == "silent") return;
            if (name == "system") { SystemSounds.Asterisk.Play(); System.Threading.Thread.Sleep(750); return; }
            using (var stream = GetAudio(name, path, volume))
            {
                if (stream == null) return;
                using (var p = new SoundPlayer(stream)) { p.Load(); p.PlaySync(); }
            }
        }
        catch (Exception) { }
    }
    private void PlaySound()
    {
        try
        {
            if (sound == "silent") return;
            if (sound == "system") { SystemSounds.Asterisk.Play(); return; }
            audio = GetAudio(sound, customPath, volume);
            if (audio == null) return;
            player = new SoundPlayer(audio);
            player.Load();
            player.Play();
            if (sound.StartsWith("voice_", StringComparison.Ordinal))
                voiceDurationMs = (int)lifetime.ElapsedMilliseconds + PcmDurationMs(audio) + 100;
        }
        catch (Exception) { /* Audio failure never prevents the visual notification. */ }
    }
    private static MemoryStream GetAudio(string name, string path, int volume)
    {
        if (name.StartsWith("voice_", StringComparison.Ordinal)) return GetVoiceAudio(name, volume);
        if (name == "custom")
        {
            if (!Path.IsPathRooted(path) || path.StartsWith(@"\") ||
                !string.Equals(Path.GetExtension(path), ".wav", StringComparison.OrdinalIgnoreCase)) return null;
            string fullPath = Path.GetFullPath(path);
            var drive = new DriveInfo(Path.GetPathRoot(fullPath));
            if (drive.DriveType == DriveType.Network) return null;
            var file = new FileInfo(fullPath);
            if (!file.Exists || file.Length > 10 * 1024 * 1024) return null;
            return new MemoryStream(File.ReadAllBytes(fullPath), false);
        }
        return BuiltInSound(name, volume);
    }
    private static MemoryStream GetVoiceAudio(string name, int volume)
    {
        switch (name)
        {
            case "voice_bruh": case "voice_gamer": case "voice_chill": case "voice_tactical":
            case "voice_sarcastic": case "voice_hype": case "voice_robotic": case "voice_whisper":
            case "voice_cinematic": break;
            default: return null;
        }
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "voices");
        string path = Path.Combine(dir, name + ".wav");
        if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 ||
            (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) return null;
        var file = new FileInfo(path);
        if (file.Length < 44 || file.Length > 2 * 1024 * 1024) return null;
        byte[] bytes = File.ReadAllBytes(path);
        int offset, count, byteRate;
        if (!ReadPcm(bytes, out offset, out count, out byteRate) || count > byteRate * 5L) return null;
        double gain = Math.Max(0, Math.Min(100, volume)) / 100.0;
        for (int i = offset; i < offset + count; i += 2)
        {
            short sample = (short)(BitConverter.ToInt16(bytes, i) * gain);
            bytes[i] = (byte)(sample & 255);
            bytes[i + 1] = (byte)((sample >> 8) & 255);
        }
        return new MemoryStream(bytes, false);
    }
    private static int PcmDurationMs(MemoryStream stream)
    {
        int offset, count, byteRate;
        return ReadPcm(stream.ToArray(), out offset, out count, out byteRate)
            ? (int)Math.Ceiling(count * 1000.0 / byteRate) : 0;
    }
    private static bool ReadPcm(byte[] bytes, out int offset, out int count, out int byteRate)
    {
        offset = count = byteRate = 0;
        if (bytes.Length < 44 || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" ||
            Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE") return false;
        long end = 8L + BitConverter.ToUInt32(bytes, 4);
        if (end != bytes.Length) return false;
        int align = 0;
        for (int p = 12; p + 8 <= end;)
        {
            int len = BitConverter.ToInt32(bytes, p + 4);
            long next = (long)p + 8 + len + (len & 1);
            if (len < 0 || next > end) return false;
            string id = Encoding.ASCII.GetString(bytes, p, 4);
            int start = p + 8;
            if (id == "fmt ")
            {
                if (len < 16 || byteRate != 0 || BitConverter.ToUInt16(bytes, start) != 1) return false;
                int channels = BitConverter.ToUInt16(bytes, start + 2);
                int rate = BitConverter.ToInt32(bytes, start + 4);
                if (channels < 1 || channels > 2 || rate < 8000 || rate > 48000 ||
                    BitConverter.ToUInt16(bytes, start + 14) != 16) return false;
                align = BitConverter.ToUInt16(bytes, start + 12);
                byteRate = BitConverter.ToInt32(bytes, start + 8);
                if (align != channels * 2 || byteRate != rate * align) return false;
            }
            else if (id == "data")
            {
                if (offset != 0 || len <= 0) return false;
                offset = start;
                count = len;
            }
            p = (int)next;
        }
        return byteRate > 0 && offset > 0 && count % align == 0;
    }
    // All sounds are original short sound effects, synthesized without samples or downloads.
    private const int Rate = 44100;
    private const double Tau = 2 * Math.PI;
    private static void Voice(double[] a, double start, double length, double hz, double gain, double decay, int type, double sweep)
    {
        int first = (int)(start * Rate), count = (int)(length * Rate);
        for (int i = 0; i < count && first + i < a.Length; i++)
        {
            double t = i / (double)Rate;
            double attack = type == 4 ? .014 : .004;
            double fade = Math.Min(1, Math.Max(0, (length - t) / .035));
            double rise = Math.Sin(Math.PI * .5 * Math.Min(1, t / attack));
            double envelope = rise * rise * Math.Exp(-t * decay) * fade * fade;
            double phase = Tau * (hz * t + 0.5 * sweep * t * t);
            double tone = Math.Sin(phase);
            switch (type)
            {
                case 1: // struck glass: inharmonic partials with separate decay rates
                    tone = (tone + .38 * Math.Sin(phase * 2.76) * Math.Exp(-t * 15) + .13 * Math.Sin(phase * 5.41) * Math.Exp(-t * 34)) / 1.51; break;
                case 2: // rounded mallet: brightness fades as the note settles
                    tone = Math.Sin(phase + .85 * Math.Exp(-t * 24) * Math.Sin(phase * 2.0)); break;
                case 3: // warm plucked tine
                    tone = (tone + .32 * Math.Sin(phase * 2.0) * Math.Exp(-t * 13) + .14 * Math.Sin(phase * 3.01) * Math.Exp(-t * 30)) / 1.46; break;
                case 4: // gently detuned pad
                    tone = (tone + .28 * Math.Sin(phase * 1.003) + .19 * Math.Sin(phase * 2.0) * Math.Exp(-t * 9)) / 1.47; break;
                case 5: // wooden resonances
                    tone = (tone + .52 * Math.Sin(phase * 2.39) * Math.Exp(-t * 30) + .22 * Math.Sin(phase * 4.12) * Math.Exp(-t * 75)) / 1.74; break;
            }
            a[first+i] += gain * Math.Max(0, envelope) * tone;
        }
    }
    private static void Tap(double[] a, double start, double length, double gain, int seed)
    {
        var random = new Random(seed);
        int first = (int)(start * Rate), count = (int)(length * Rate);
        double smooth = 0, previous = 0;
        for (int i = 0; i < count && first+i < a.Length; i++)
        {
            double t = i / (double)Rate;
            smooth = 0.65 * smooth + 0.35 * (random.NextDouble() * 2 - 1);
            double noise = smooth - previous * 0.7;
            previous = smooth;
            double envelope = Math.Min(1, t / 0.0015) * Math.Exp(-t * 95) * Math.Min(1, (length-t)/0.008);
            a[first+i] += gain * noise * Math.Max(0, envelope);
        }
    }
    private static MemoryStream BuiltInSound(string name, int volume)
    {
        // Each voice is tapered; peak normalized with a conservative ceiling.
        double length;
        switch (name)
        {
            case "tick": length = .16; break;
            case "pop": length = .23; break;
            case "mechanical": length = .19; break;
            case "digital": length = .42; break;
            case "message": length = .44; break;
            case "glass": length = .66; break;
            case "warm": length = .70; break;
            case "arcade": length = .46; break;
            case "chime": length = .64; break;
            case "capture": length = .26; break;
            case "sonar": length = .48; break;
            case "wood": length = .22; break;
            // Migrate pre-existing choice IDs without breaking saved settings.
            case "double": name = "digital"; length = .42; break;
            case "click": name = "tick"; length = .16; break;
            default: return null;
        }
        double[] samples = new double[(int)(length * Rate)];
        switch (name)
        {
            case "tick": // very short dry UI tap
                Tap(samples, 0, .041, .24, 17);
                Voice(samples, 0, .115, 760, .55, 54, 5, -850);
                break;
            case "pop": // rounded low-mid pluck with a subtle texture
                Voice(samples, 0, .19, 480, .8, 23, 2, -1650);
                Voice(samples, 0, .10, 240, .21, 29, 3, -600);
                Tap(samples, 0, .033, .08, 81);
                break;
            case "mechanical": // layered button press and release
                Tap(samples, 0, .041, .80, 96);
                Voice(samples, 0, .075, 290, .48, 54, 5, -330);
                Tap(samples, .065, .045, .42, 19);
                Voice(samples, .061, .073, 410, .23, 44, 5, 0);
                break;
            case "digital": // two smooth, high-tech confirmation impulses
                Voice(samples, 0, .20, 466.16, .63, 17, 2, 0);
                Voice(samples, .09, .25, 698.46, .72, 13, 3, 0);
                Voice(samples, .09, .22, 932.33, .15, 16, 4, 0);
                break;
            case "message": // modern messaging-style paired plucks (original)
                Voice(samples, 0, .24, 587.33, .61, 13, 2, 0);
                Voice(samples, .085, .27, 783.99, .65, 12, 3, 0);
                Voice(samples, .085, .23, 392.0, .18, 13, 4, 0);
                break;
            case "glass": // bright bell, soft high partials
                Voice(samples, 0, .48, 783.99, .62, 7, 1, 0);
                Voice(samples, .12, .45, 1046.50, .40, 8, 1, 0);
                break;
            case "warm": // a warm, layered chord
                Voice(samples, 0, .54, 261.63, .40, 5, 4, 0);
                Voice(samples, .035, .54, 329.63, .40, 6, 3, 0);
                Voice(samples, .085, .52, 392, .43, 6, 4, 0);
                Voice(samples, .12, .45, 523.25, .13, 8, 3, 0);
                break;
            case "arcade": // energetic rising electronic signal
                Voice(samples, 0, .14, 392, .54, 15, 2, 90);
                Voice(samples, .083, .15, 523.25, .60, 13, 2, 90);
                Voice(samples, .17, .21, 659.25, .72, 12, 3, 0);
                Voice(samples, .17, .17, 329.63, .18, 15, 4, 0);
                break;
            case "chime": // calm two-note system-like confirmation
                Voice(samples, 0, .41, 523.25, .58, 7, 4, 0);
                Voice(samples, .13, .40, 698.46, .58, 7, 3, 0);
                Voice(samples, .13, .36, 349.23, .19, 7, 4, 0);
                break;
            case "capture": // a tactile camera-like double shutter
                Tap(samples, 0, .036, .85, 321);
                Voice(samples, .003, .12, 185, .54, 32, 5, -160);
                Tap(samples, .032, .055, .49, 123);
                Tap(samples, .103, .042, .65, 55);
                Voice(samples, .105, .09, 310, .27, 45, 5, 0);
                break;
            case "sonar": // soft, single ascending pulse with a small echo
                Voice(samples, 0, .32, 500, .7, 8, 4, 650);
                Voice(samples, .025, .28, 1000, .10, 15, 2, 1300);
                break;
            case "wood": // physical-sounding, compact wooden tap
                Tap(samples, 0, .035, .18, 100);
                Voice(samples, 0, .16, 350, .73, 27, 5, -240);
                Voice(samples, .006, .11, 540, .22, 35, 5, 0);
                break;
        }
        // A small stereo early-reflection field softens tonal sounds without a long tail.
        bool dry = name == "tick" || name == "mechanical" || name == "capture" || name == "wood";
        double wet = dry ? .035 : .16;
        double[] left = new double[samples.Length], right = new double[samples.Length];
        int d1 = (int)(Rate * .017), d2 = (int)(Rate * .029), d3 = (int)(Rate * .047);
        double peak = 0, energy = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double a = i >= d1 ? samples[i-d1] : 0;
            double b = i >= d2 ? samples[i-d2] : 0;
            double c = i >= d3 ? samples[i-d3] : 0;
            double edge = Math.Min(1, (samples.Length - 1 - i) / (Rate * .025));
            left[i] = (samples[i] + wet * (a + .42*b + .22*c)) * edge;
            right[i] = (samples[i] + wet * (.48*a + b + .25*c)) * edge;
            peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
            energy += (left[i]*left[i] + right[i]*right[i]) * .5;
        }
        // RMS normalization with a peak ceiling keeps styles comparable without clipping.
        double rms = Math.Sqrt(energy / samples.Length);
        double gain = peak > 0 && rms > 0 ? Math.Min(.48 / peak, .095 / rms) * volume / 100.0 : 0;
        int bytes = samples.Length * 4;
        var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.ASCII, true))
        {
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
            w.Write((short)1); w.Write((short)2); w.Write(Rate); w.Write(Rate * 4);
            w.Write((short)4); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            for (int i = 0; i < samples.Length; i++)
            {
                w.Write((short)(32767 * gain * left[i]));
                w.Write((short)(32767 * gain * right[i]));
            }
        }
        stream.Position = 0;
        return stream;
    }
    private static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            if (player != null) { player.Stop(); player.Dispose(); }
            if (audio != null) audio.Dispose();
        }
        base.Dispose(disposing);
    }
}

