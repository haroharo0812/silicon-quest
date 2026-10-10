using SiliconQuest.App.Engine;
using SiliconQuest.Core.Sim;
using static SiliconQuest.Core.Pixel.Palette;

namespace SiliconQuest.App.Art;

/// <summary>ステージ 1〜3 (半導体の挙動: シリコン・トランジスタ・メモリとクロック)。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 1 */

    /// <summary>格子状に並んだシリコン原子と、手をつなぐ電子 (結合)。</summary>
    private static void Lattice(PixelCanvas c, int x0, int y0, int cols, int rows, int step, double t, Func<int, int, int>? atomColor = null, bool bondElectrons = true)
    {
        for (var j = 0; j < rows; j++)
            for (var i = 0; i < cols; i++)
            {
                var x = x0 + i * step;
                var y = y0 + j * step;
                if (i + 1 < cols) { c.Fill(x + 6, y - 1, step - 12, 1, Slate); c.Fill(x + 6, y + 1, step - 12, 1, Slate); }
                if (j + 1 < rows) { c.Fill(x - 1, y + 6, 1, step - 12, Slate); c.Fill(x + 1, y + 6, 1, step - 12, Slate); }
                if (bondElectrons)
                {
                    if (i + 1 < cols) c.Fill(x + step / 2 - 1, y - 3 + ((i + j) % 2) * 5, 2, 2, Blink(t + i * 0.1, 1) ? Yellow : Orange);
                    if (j + 1 < rows) c.Fill(x - 3 + ((i + j) % 2) * 5, y + step / 2 - 1, 2, 2, Blink(t + j * 0.1, 1) ? Yellow : Orange);
                }
                var col = atomColor?.Invoke(i, j) ?? Lavender;
                c.Circle(x, y, 5, col, true);
                c.Circle(x, y, 5, Black);
            }
    }

    private static void SiChar(PixelCanvas c, int x, int y, double t, int scale = 2) =>
        c.Sprite("si", x, y + Bob(t, 1.4), scale);

    private static void BossChar(PixelCanvas c, int x, int y, double t, int scale = 2) =>
        c.Sprite("hakase", x, y + Bob(t, 1.0), scale);

    private static void Electron(PixelCanvas c, int x, int y, int color = Yellow)
    {
        c.Fill(x - 1, y - 1, 3, 3, color);
        c.Pixel(x - 1, y - 1, Black);
    }

    private static void Hole(PixelCanvas c, int x, int y) => c.Circle(x, y, 2, Pink);

    private static void P1Atom(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Lattice(c, 24, 34, 9, 4, 26, t);
        for (var i = 0; i < 9; i++)
            for (var j = 0; j < 4; j++)
                if ((i + j) % 4 == 0) c.Text("Si", 24 + i * 26 - 5, 34 + j * 26 - 5, Black, FontSize.Small);
        c.Window(250, 18, 128, 30, Black, Lavender);
        c.Text("外側の電子 4 個", 258, 22, Yellow, FontSize.Small);
        c.Text("→ 4 本の手で結合", 258, 33, White, FontSize.Small);
        SiChar(c, 330, 112, t);
        c.Text("1cm³ に 5×10^22 個", 240, 134, Silver, FontSize.Small);
    }

    private static void P1Band(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        (string Name, int Gap, int Color, string Ev)[] cols = [("金属", -6, Yellow, "段差なし"), ("半導体 Si", 26, Lavender, "1.12eV"), ("絶縁体 ガラス", 74, Slate, "約 9eV")];
        for (var i = 0; i < cols.Length; i++)
        {
            var bx = 20 + i * 124;
            c.TextCenter(cols[i].Name, bx + 50, 18, cols[i].Color, FontSize.Small);
            var top = 32;
            var bottom = 130;
            var mid = (top + bottom) / 2;
            var g = Math.Max(0, cols[i].Gap);
            var cbBottom = mid - g / 2;
            var vbTop = mid + g / 2 + (cols[i].Gap < 0 ? cols[i].Gap : 0);
            c.Fill(bx, top, 100, cbBottom - top, Sky);
            c.Dither(bx, top, 100, cbBottom - top, Navy, 2);
            c.Fill(bx, vbTop, 100, bottom - vbTop, Navy);
            c.Rect(bx, top, 100, bottom - top, Silver);
            c.Text("伝導帯", bx + 2, top + 2, White, FontSize.Small);
            c.Text("価電子帯", bx + 2, bottom - 12, White, FontSize.Small);
            if (g > 0)
            {
                c.Arrow(bx + 92, vbTop, bx + 92, cbBottom, Red);
                c.Text(cols[i].Ev, bx + 30, mid - 5, Red, FontSize.Small);
            }
            else c.Text(cols[i].Ev, bx + 30, mid - 5, Yellow, FontSize.Small);
            // 段差を越える電子
            var hops = i == 0 ? 6 : i == 1 ? 3 : 0;
            for (var k = 0; k < hops; k++)
            {
                var ph = Loop(t + k * 0.37, 1.6) / 1.6;
                var ex = bx + 12 + k * 14;
                var ey = L(vbTop + 8, cbBottom - 8, Ease(ph));
                Electron(c, ex, ey);
            }
        }
    }

    private static void P1Temp(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var hot = P(t, 0.5, 3);
        var temp = 27 + (int)(98 * hot);
        c.Fill(18, 30, 10, 90, White);
        c.Fill(20, 32 + (int)(86 * (1 - hot * 0.9 - 0.1)), 6, (int)(86 * (hot * 0.9 + 0.1)), Red);
        c.Circle(23, 124, 7, Red, true);
        c.Text($"{temp}℃", 34, 112, temp > 80 ? Red : White, FontSize.Normal);
        Lattice(c, 92, 40, 8, 4, 24, t, bondElectrons: true);
        var rnd = new Random(5);
        var n = 1 + (int)(hot * 14);
        for (var k = 0; k < n; k++)
        {
            var sx = 92 + rnd.Next(8) * 24 + 12;
            var sy = 40 + rnd.Next(4) * 24;
            var ph = Loop(t + k * 0.21, 1.2);
            Electron(c, sx + (int)(ph * 22) - 11, sy - 6 - (int)(ph * 6), Yellow);
            Hole(c, sx - 12, sy);
        }
        c.Window(92, 120, 286, 24, Black, Silver);
        c.Text($"27℃: {x.P("ni27")} 個/cm³   125℃: {x.P("ni125")} 個/cm³", 100, 127, Yellow, FontSize.Small);
    }

    private static void P1Dope(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Lattice(c, 30, 36, 7, 4, 26, t, (i, j) => i == 3 && j == 1 ? Orange : Lavender);
        c.Text("P", 30 + 3 * 26 - 3, 36 + 26 - 5, Black, FontSize.Small);
        // 余った電子が格子の中を動き回る
        var ph = Loop(t, 4) / 4;
        var ex = 30 + 3 * 26 + (int)(Math.Sin(ph * Math.PI * 2) * 70);
        var ey = 36 + 26 + (int)(Math.Cos(ph * Math.PI * 4) * 22);
        Electron(c, ex, ey, Yellow);
        c.Circle(ex, ey, 4, Yellow);
        c.Label("n 型 (リン)", 230, 30, Black, Sky);
        c.Text($"原子 {x.P("dope.ratio")} 個に 1 個", 230, 48, White, FontSize.Small);
        c.Text($"動ける電子 {x.P("dope.n")} 個/cm³", 230, 62, Yellow, FontSize.Small);
        c.Text($"混ぜる前の約 {x.P("dope.gain")} 倍", 230, 76, Green, FontSize.Small);
        c.Text("リンは外側の電子が 5 個", 230, 96, Silver, FontSize.Small);
        c.Text("→ 1 個余って動き回る", 230, 108, Silver, FontSize.Small);
        Tag(c, "模型の計算 (1e17 個/cm³)", 230, 128, false);
    }

    private static void P1PType(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Lattice(c, 30, 36, 7, 4, 26, t, (i, j) => i == 2 && j == 2 ? Pink : Lavender);
        c.Text("B", 30 + 2 * 26 - 3, 36 + 52 - 5, Black, FontSize.Small);
        // 穴が右へ移っていく (実際は電子が左へ跳んで埋める)
        var step = (int)(t * 1.5) % 5;
        var hx = 30 + 2 * 26 + 13 + step * 26;
        var hy = 36 + 52 - 3;
        c.Circle(hx, hy, 4, Pink);
        c.Circle(hx, hy, 3, Pink);
        if (step < 4) { Electron(c, hx + 26 - (int)(Loop(t * 1.5, 1) * 26), hy); }
        c.Arrow(80, 130, 200, 130, Pink);
        c.Text("穴の動き", 120, 120, Pink, FontSize.Small);
        c.Arrow(200, 140, 80, 140, Yellow);
        c.Label("p 型 (ホウ素)", 236, 30, Black, Pink);
        c.Text("ホウ素は外側の電子が 3 個", 236, 50, Silver, FontSize.Small);
        c.Text("→ 1 本足りず穴になる", 236, 62, Silver, FontSize.Small);
        c.Text("となりの電子が埋めると", 236, 80, White, FontSize.Small);
        c.Text("穴が移って見える", 236, 92, White, FontSize.Small);
    }

    private static void P1Pn(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var forward = Loop(t, 6) < 3;
        var dep = forward ? 10 : 36;
        const int x0 = 40, w = 300, y0 = 40, h = 56;
        var mid = x0 + w / 2;
        c.Fill(x0, y0, w / 2, h, Plum);
        c.Fill(mid, y0, w / 2, h, Navy);
        c.Fill(mid - dep / 2, y0, dep, h, Slate);
        c.Text("p 型", x0 + 6, y0 + 4, Pink, FontSize.Normal);
        c.Text("n 型", x0 + w - 36, y0 + 4, Sky, FontSize.Normal);
        c.Text("空乏層", mid - 15, y0 + h + 2, Silver, FontSize.Small);
        var rnd = new Random(2);
        for (var k = 0; k < 14; k++)
        {
            var px = x0 + 8 + rnd.Next(w / 2 - dep / 2 - 16);
            var nx = mid + dep / 2 + 8 + rnd.Next(w / 2 - dep / 2 - 16);
            var py = y0 + 18 + rnd.Next(h - 26);
            var drift = forward ? (int)(Loop(t + k * 0.3, 1.5) * 40) : 0;
            Hole(c, Math.Min(px + drift, x0 + w - 4), py);
            Electron(c, Math.Max(nx - drift, x0 + 4), py + 4);
        }
        // 電池と電流
        c.Fill(x0 - 20, y0 + h / 2 - 1, 20, 2, Silver);
        c.Fill(x0 + w, y0 + h / 2 - 1, 20, 2, Silver);
        c.Line(x0 - 20, y0 + h / 2, x0 - 20, 124, Silver);
        c.Line(x0 + w + 20, y0 + h / 2, x0 + w + 20, 124, Silver);
        c.Line(x0 - 20, 124, mid - 8, 124, Silver);
        c.Line(mid + 8, 124, x0 + w + 20, 124, Silver);
        c.Fill(mid - 8, 116, 2, 16, forward ? Red : Sky);
        c.Fill(mid + 6, 120, 2, 8, forward ? Sky : Red);
        c.Text(forward ? "+" : "-", mid - 16, 112, Red, FontSize.Small);
        c.Label(forward ? $"順向き: 約 {x.P("diode.v1ma")}V で 1mA 流れる" : "逆向き: ほぼ流れない", 120, 22, Black, forward ? Green : Orange);
        if (forward) for (var k = 0; k < 6; k++) Packet(c, x0 + w + 20, 124, x0 - 20, 124, Loop(t + k * 0.25, 1.5) / 1.5, Yellow, 2);
    }

    private static void P1Exp(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        const int gx = 40, gy = 24, gw = 200, gh = 110;
        c.Rect(gx, gy, gw, gh, Slate);
        c.Text("電流 (対数)", gx + 2, gy + 2, Silver, FontSize.Small);
        c.Text("電圧 0〜0.9V", gx + gw - 66, gy + gh - 11, Silver, FontSize.Small);
        for (var dec = 0; dec <= 10; dec++) c.Fill(gx + 1, gy + gh - dec * 11, gw - 2, 1, dec % 3 == 0 ? Navy : Black);
        var hotP = Loop(t, 8) > 4;
        Curve(c, gx, gy, gw, gh, v => Semi.DiodeCurrent(v, 27), 0, 0.9, 1e-12, 1e-1, Green, true);
        Curve(c, gx, gy, gw, gh, v => Semi.DiodeCurrent(v, 87), 0, 0.9, 1e-12, 1e-1, hotP ? Red : Brown, true);
        var mv = Semi.MillivoltsPerDecade();
        var v0 = 0.45 + Loop(t, 3) / 3 * 0.3;
        var mx = gx + (int)(gw * v0 / 0.9);
        c.Line(mx, gy, mx, gy + gh, Yellow, 2);
        c.Window(254, 24, 124, 104, Navy, Lavender);
        c.Text("27℃ (緑)", 262, 30, Green, FontSize.Small);
        c.Text("87℃ (赤)", 262, 42, Red, FontSize.Small);
        c.Text($"{x.P("diode.mv")}mV で 10 倍", 262, 60, Yellow, FontSize.Small);
        c.Text($"1℃ で -{x.P("diode.tc")}mV", 262, 74, Orange, FontSize.Small);
        c.Text($"今 {v0:0.00}V", 262, 92, White, FontSize.Small);
        c.Text($"→ {Semi.DiodeCurrent(v0) * 1000:0.000}mA", 262, 104, White, FontSize.Small);
        c.Text($"(1 桁 = {mv:0}mV)", 262, 116, Silver, FontSize.Small);
    }

    /// <summary>関数のグラフ (StageArt 用)。</summary>
    private static void Curve(PixelCanvas c, int x, int y, int w, int h, Func<double, double> f, double x0, double x1, double y0, double y1, int color, bool logY = false)
    {
        int? px = null, py = null;
        for (var i = 0; i <= w; i += 2)
        {
            var v = f(x0 + (x1 - x0) * i / w);
            var r = logY
                ? (Math.Log10(Math.Max(v, 1e-30)) - Math.Log10(y0)) / (Math.Log10(y1) - Math.Log10(y0))
                : (v - y0) / (y1 - y0);
            var yy = y + h - (int)Math.Round(Math.Clamp(r, 0, 1) * h);
            if (px is not null) c.Line(px.Value, py!.Value, x + i, yy, color);
            px = x + i;
            py = yy;
        }
    }

    /*================================================================ ステージ 2 */

    /// <summary>MOSFET の断面。on なら道 (チャネル) ができて電子が流れる。</summary>
    private static void MosSection(PixelCanvas c, int x, int y, int w, double t, bool on, string gateLabel)
    {
        c.Fill(x, y + 30, w, 44, Plum);
        c.Text("p 型の基板", x + w / 2 - 25, y + 60, Pink, FontSize.Small);
        c.Fill(x + 6, y + 30, 50, 20, Sky);
        c.Fill(x + w - 56, y + 30, 50, 20, Sky);
        c.Text("ソース", x + 12, y + 34, Black, FontSize.Small);
        c.Text("ドレイン", x + w - 54, y + 34, Black, FontSize.Small);
        c.Fill(x + 52, y + 26, w - 104, 4, White);
        c.Fill(x + 52, y + 8, w - 104, 18, Silver);
        c.TextCenter(gateLabel, x + w / 2, y + 12, Black, FontSize.Small);
        c.Fill(x + 26, y + 18, 4, 12, Silver);
        c.Fill(x + w - 30, y + 18, 4, 12, Silver);
        if (on)
        {
            c.Fill(x + 52, y + 30, w - 104, 4, Yellow);
            for (var k = 0; k < 5; k++)
            {
                var p = Loop(t + k * 0.3, 1.5) / 1.5;
                Electron(c, L(x + 30, x + w - 30, p), y + 32);
            }
        }
    }

    private static void T2Mos(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var on = Loop(t, 4) > 2;
        MosSection(c, 40, 30, 240, t, on, on ? "ゲート 0.75V" : "ゲート 0V");
        c.Label(on ? "開いた (オン)" : "閉じた (オフ)", 300, 40, Black, on ? Green : Red);
        c.Text("絶縁膜", 290, 60, White, FontSize.Small);
        c.Line(288, 64, 232, 58, White);
        c.Text("原子数層", 290, 72, Silver, FontSize.Small);
        c.Sprite("chip", 320, 104, 2);
        c.Text("数十億個が", 300, 132, Silver, FontSize.Small);
    }

    private static void T2Iv(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var p = Mosfet.Phone;
        const int gx = 30, gy = 22, gw = 220, gh = 112;
        c.Rect(gx, gy, gw, gh, Slate);
        for (var dec = 0; dec <= 9; dec++) c.Fill(gx + 1, gy + gh - dec * 12, gw - 2, 1, Navy);
        c.Text("電流 (対数・1 目盛 10 倍)", gx + 2, gy + 2, Silver, FontSize.Small);
        Curve(c, gx, gy, gw, gh, v => Mosfet.Id(p, v, p.Vdd), 0, p.Vdd, 1e-12, 1e-3, Green, true);
        var vthX = gx + (int)(gw * p.Vth / p.Vdd);
        c.Line(vthX, gy, vthX, gy + gh, Orange, 3);
        c.Text("Vth", vthX + 2, gy + gh - 22, Orange, FontSize.Small);
        var v = Loop(t, 4) / 4 * p.Vdd;
        var mx = gx + (int)(gw * v / p.Vdd);
        c.Line(mx, gy, mx, gy + gh, Yellow, 2);
        c.Window(260, 22, 118, 112, Navy, Green);
        c.Text("スマホ向けの模型", 266, 28, Green, FontSize.Small);
        c.Text($"ゲート {v:0.00}V", 266, 44, Yellow, FontSize.Small);
        c.Text($"電流 {Mosfet.Id(p, v, p.Vdd) * 1e6:0.0000}µA", 266, 56, White, FontSize.Small);
        c.Text($"{x.P("ss")}mV で 10 倍", 266, 76, Orange, FontSize.Small);
        c.Text($"オン/オフ", 266, 94, Silver, FontSize.Small);
        c.Text($"{x.P("onoff")} 倍", 266, 106, Green, FontSize.Small);
        Tag(c, "推定値の模型", 266, 120, false);
    }

    private static void T2Leak(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        for (var side = 0; side < 2; side++)
        {
            var bx = 20 + side * 186;
            var hot = side == 1;
            c.Window(bx, 20, 170, 104, Black, hot ? Red : Sky);
            c.Text(hot ? "100℃" : "27℃", bx + 8, 24, hot ? Red : Sky, FontSize.Normal);
            MosSection(c, bx + 6, 36, 158, t, false, "0V (オフ)");
            var drops = hot ? 9 : 1;
            for (var k = 0; k < drops; k++)
            {
                var p = Loop(t + k * 0.17, 1.4) / 1.4;
                Electron(c, L(bx + 34, bx + 136, p), 36 + 32 + (k % 3) * 2, hot ? Orange : Yellow);
            }
        }
        c.LabelCenter($"漏れ電流: 27℃ → 100℃ で約 {x.P("leak.hot")} 倍 (模型)", 192, 130, Black, Orange);
    }

    private static void T2Cmos(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var ph = Loop(t, 4);
        var input = ph > 2;
        var switching = Math.Abs(ph - 2) < 0.25 || ph < 0.25;
        // 電源線と GND
        c.Fill(120, 22, 120, 3, Red);
        c.Text("Vdd", 244, 18, Red, FontSize.Small);
        c.Fill(120, 128, 120, 3, Sky);
        c.Text("GND", 244, 124, Sky, FontSize.Small);
        // pMOS (上) と nMOS (下)
        Block(c, 160, 36, 44, 24, "pMOS", input ? Slate : Green, Black);
        Block(c, 160, 92, 44, 24, "nMOS", input ? Green : Slate, Black);
        c.Fill(181, 25, 2, 11, Silver);
        c.Fill(181, 60, 2, 32, Silver);
        c.Fill(181, 116, 2, 12, Silver);
        c.Line(120, 76, 160, 48, Silver);
        c.Line(120, 76, 160, 104, Silver);
        c.Fill(182, 75, 70, 2, Silver);
        c.Label($"入力 {(input ? 1 : 0)}", 70, 70, Black, input ? Yellow : Slate);
        c.Label($"出力 {(input ? 0 : 1)}", 256, 70, Black, input ? Slate : Yellow);
        if (switching) for (var k = 0; k < 4; k++) Electron(c, 182, L(26, 126, Loop(t * 3 + k * 0.25, 1)), Orange);
        // 電流のグラフ
        c.Rect(290, 92, 88, 40, Slate);
        c.Text("流れる電流", 292, 94, Silver, FontSize.Small);
        for (var i = 0; i < 86; i++)
        {
            var tt = (ph - 2 + i / 86.0 * 4 + 8) % 4;
            var spike = Math.Abs(tt - 2) < 0.15 || tt < 0.15 || tt > 3.85 ? 24 : 1;
            c.Fill(291 + i, 130 - spike, 1, spike, spike > 1 ? Orange : Green);
        }
        if (switching) c.Text("切り替えの瞬間だけ", 280, 40, Orange, FontSize.Small);
    }

    private static void T2Nand(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var (result, _, steps) = Logic.Add(9, 5);
        c.Text("4 桁の加算器 = 全加算器 4 個 (トランジスタ 112 個)", 10, 18, Yellow, FontSize.Small);
        var shown = Math.Min(4, (int)(t * 1.2));
        for (var i = 0; i < 4; i++)
        {
            var s = steps[i];
            var bx = 300 - i * 88;
            var lit = i < shown;
            Block(c, bx, 50, 70, 40, "", lit ? Lavender : Slate, Black);
            c.TextCenter("全加算器", bx + 35, 54, Black, FontSize.Small);
            c.TextCenter($"{(s.A ? 1 : 0)}+{(s.B ? 1 : 0)}+{(s.CarryIn ? 1 : 0)}", bx + 35, 68, Black, FontSize.Small);
            c.Text($"A{i}={(s.A ? 1 : 0)}", bx + 2, 34, White, FontSize.Small);
            c.Text($"B{i}={(s.B ? 1 : 0)}", bx + 38, 34, White, FontSize.Small);
            if (lit)
            {
                c.Label($"S{i}={(s.Sum ? 1 : 0)}", bx + 22, 96, Black, Yellow);
                if (i < 3) c.Arrow(bx, 80, bx - 17, 80, s.CarryOut ? Orange : Slate);
            }
        }
        if (shown >= 4)
        {
            c.LabelCenter($"9 (1001) + 5 (0101) = {result} (1110)", 192, 110, Black, Green, FontSize.Normal);
        }
        c.Text("CMOS 部品: インバーター 2・NAND 4・全加算器 28 個 (← が桁上げ)", 10, 128, Silver, FontSize.Small);
    }

    private static void T2Shape(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        (string Name, string Year, int Kind)[] shapes = [("平面", "〜2011", 0), ("FinFET", "2011〜 (Intel 22nm)", 1), ("GAA", "2022 Samsung / 2025 TSMC N2", 2)];
        for (var i = 0; i < 3; i++)
        {
            var bx = 14 + i * 124;
            var lit = t > i * 0.8;
            c.Window(bx, 20, 116, 106, Navy, lit ? Yellow : Slate);
            c.TextCenter(shapes[i].Name, bx + 58, 24, lit ? Yellow : Slate, FontSize.Normal);
            var cx = bx + 58;
            c.Fill(bx + 10, 100, 96, 12, Plum);
            switch (shapes[i].Kind)
            {
                case 0:
                    c.Fill(bx + 20, 94, 76, 6, Sky);
                    c.Fill(cx - 14, 80, 28, 14, Silver);
                    break;
                case 1:
                    c.Fill(cx - 4, 60, 8, 40, Sky);
                    c.Fill(cx - 16, 54, 32, 6, Silver);
                    c.Fill(cx - 16, 54, 6, 40, Silver);
                    c.Fill(cx + 10, 54, 6, 40, Silver);
                    break;
                default:
                    c.Fill(cx - 18, 52, 36, 46, Silver);
                    for (var k = 0; k < 3; k++)
                    {
                        c.Fill(cx - 24, 58 + k * 13, 48, 6, Sky);
                        c.Fill(cx - 18, 57 + k * 13, 36, 1, White);
                    }
                    break;
            }
            c.TextCenter(PixelCanvas.Ellipsis(shapes[i].Year, 110, FontSize.Small), cx, 113, Silver, FontSize.Small);
        }
        c.Text("ゲート (銀) が電流の道 (水色) を囲む面が増えるほど、漏れを抑えやすい", 14, 129, White, FontSize.Small);
    }

    private static void T2Node(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("SRAM 1 ビットの面積 (µm²)  ISSCC・報道より", 14, 18, Yellow, FontSize.Small);
        (string Node, double Area)[] bars = [("N5", 0.021), ("N3E", 0.021), ("N3B", 0.0199), ("N2", 0.021), ("18A", 0.021)];
        for (var i = 0; i < bars.Length; i++)
        {
            var y = 34 + i * 18;
            var grow = Ease(P(t, i * 0.2, 0.8));
            c.Text(bars[i].Node, 14, y, White, FontSize.Small);
            c.Fill(50, y + 1, (int)(bars[i].Area / 0.025 * 200 * grow), 10, Sky);
            c.Text($"{bars[i].Area:0.0000}", 56 + (int)(bars[i].Area / 0.025 * 200 * grow), y, White, FontSize.Small);
        }
        c.Window(270, 30, 108, 80, Black, Orange);
        c.Text("「2nm」は", 278, 36, Orange, FontSize.Small);
        c.Text("世代の名前。", 278, 48, White, FontSize.Small);
        c.Text("どこかの長さが", 278, 64, White, FontSize.Small);
        c.Text("2nm なのでは", 278, 76, White, FontSize.Small);
        c.Text("ない", 278, 88, White, FontSize.Small);
        Tag(c, "確認済 (ISSCC 2025)", 14, 128, true);
    }

    /*================================================================ ステージ 3 */

    private static void C3Sram(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var bit = Loop(t, 4) > 2;
        // 2 つのインバーターの輪
        Block(c, 140, 40, 50, 24, "反転", Lavender);
        Block(c, 140, 90, 50, 24, "反転", Lavender);
        c.Arrow(190, 52, 220, 52, Silver);
        c.Line(220, 52, 220, 102, Silver);
        c.Arrow(220, 102, 190, 102, Silver);
        c.Arrow(140, 102, 110, 102, Silver);
        c.Line(110, 102, 110, 52, Silver);
        c.Arrow(110, 52, 140, 52, Silver);
        c.Label(bit ? "1" : "0", 104, 74, Black, bit ? Yellow : Slate, FontSize.Normal);
        c.Label(bit ? "0" : "1", 216, 74, Black, bit ? Slate : Yellow, FontSize.Normal);
        Block(c, 40, 66, 44, 20, "通路", Green);
        Block(c, 250, 66, 44, 20, "通路", Green);
        c.Fill(84, 75, 22, 2, Silver);
        c.Fill(224, 75, 26, 2, Silver);
        c.Text("2 + 2 + 2 = トランジスタ 6 個で 1 ビット", 40, 124, Yellow, FontSize.Small);
        c.Text("電源がある間は自分で保つ", 40, 18, White, FontSize.Small);
        c.Sprite("chip", 320, 30, 3);
        c.Text("キャッシュ", 318, 70, Silver, FontSize.Small);
    }

    private static void C3Dram(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        const int gx = 20, gy = 22, gw = 240, gh = 100;
        c.Rect(gx, gy, gw, gh, Slate);
        c.Text("コンデンサの電荷", gx + 2, gy + 2, Silver, FontSize.Small);
        var th = gy + gh - (int)(gh * 0.5);
        c.Line(gx, th, gx + gw, th, Red, 3);
        c.Text("読める限界", gx + gw - 52, th - 11, Red, FontSize.Small);
        // 85℃: 64ms ごとに書き戻す (電荷がのこぎり状)
        var period = 64.0;
        var span = 200.0;
        var shift = Loop(t * 40, period);
        int? px = null, py = null;
        for (var i = 0; i <= gw; i += 2)
        {
            var ms = i / (double)gw * span + shift;
            var since = ms % period;
            var q = Memory.ChargeLeft(since, 85);
            var yy = gy + gh - (int)(gh * q);
            if (px is not null) c.Line(px.Value, since < 3 ? gy + gh : py!.Value, gx + i, yy, Green);
            px = gx + i;
            py = yy;
        }
        c.Text($"0〜{span:0}ms", gx + 2, gy + gh + 2, Silver, FontSize.Small);
        c.Window(270, 22, 108, 112, Navy, Green);
        c.Text("1 ビット =", 278, 28, White, FontSize.Small);
        c.Text("TR 1 + コンデンサ 1", 278, 40, Yellow, FontSize.Small);
        c.Text($"{x.P("dram.win")}ms ごとに", 278, 58, Green, FontSize.Small);
        c.Text("読んで書き戻す", 278, 70, Green, FontSize.Small);
        c.Text("85℃ 超は 32ms", 278, 88, Orange, FontSize.Small);
        Tag(c, "JEDEC", 278, 104, true);
        c.Text("弱いセルの模型", 278, 118, Silver, FontSize.Small);
    }

    private static void C3Nand(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        // セルの電圧の窓を段に分ける
        for (var b = 1; b <= 4; b++)
        {
            var y = 22 + (b - 1) * 22;
            var levels = Memory.Levels(b);
            c.Text($"{Memory.CellName(b)} {b}bit", 10, y + 3, White, FontSize.Small);
            for (var l = 0; l < levels; l++)
            {
                var w = 180 / levels;
                c.Fill(76 + l * w, y, Math.Max(1, w - 1), 16, l % 2 == 0 ? Sky : Lavender);
            }
            c.Text($"{Memory.LevelMarginMv(b):0}mV", 262, y + 3, b == 4 ? Yellow : Silver, FontSize.Small);
        }
        // 3D に積む
        var layers = Math.Min(30, (int)(t * 10));
        for (var i = 0; i < layers; i++) c.Fill(320, 130 - i * 3, 50, 2, i % 2 == 0 ? Silver : Slate);
        c.Text("300 層以上", 316, 18, Yellow, FontSize.Small);
        c.Text("(3D NAND)", 316, 30, Silver, FontSize.Small);
        c.Text("段が細かいほど 1 段の余裕が小さい", 10, 112, Orange, FontSize.Small);
        Tag(c, "SK hynix 321 層 (確認済)", 10, 128, true);
    }

    private static void C3Clock(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        c.Text("クロック 5GHz (1 拍 0.2ns)", 10, 18, Yellow, FontSize.Small);
        var shift = (int)(t * 40) % 40;
        for (var i = -1; i < 10; i++)
        {
            var bx = 10 + i * 40 + shift;
            c.Line(bx, 50, bx, 32, Green);
            c.Line(bx, 32, bx + 20, 32, Green);
            c.Line(bx + 20, 32, bx + 20, 50, Green);
            c.Line(bx + 20, 50, bx + 40, 50, Green);
        }
        // パイプライン
        string[] stages = ["取り出し", "解読", "実行", "書き戻し"];
        var step = (int)(t * 1.5);
        for (var s = 0; s < 4; s++)
        {
            Block(c, 16 + s * 72, 62, 66, 18, stages[s], Slate, White);
            var inst = step - s;
            if (inst >= 0) c.Label($"命令{inst % 9 + 1}", 26 + s * 72, 84, Black, (inst % 3) switch { 0 => Yellow, 1 => Sky, _ => Pink });
        }
        c.Text("1 拍ごとに全員が 1 つ進む", 16, 100, White, FontSize.Small);
        c.Fill(16, 120, 300, 4, Slate);
        var dist = (int)(300 * Math.Min(1, double.Parse(x.P("clk.cm")) / 10));
        c.Fill(16, 120, (int)(dist * P(t, 0, 1.5)), 4, Orange);
        c.Text($"1 拍で信号が進めるのは約 {x.P("clk.cm")}cm (基板の上)", 16, 128, Orange, FontSize.Small);
    }

    private static void C3Power(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.TextCenter("P = α × C × V² × f", 192, 20, Yellow, FontSize.Normal);
        (string Label, double V)[] rows = [("1.0V", 1.0), ("0.9V", 0.9), ("0.75V", 0.75)];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 44 + i * 26;
            var pw = rows[i].V * rows[i].V;
            var grow = Ease(P(t, i * 0.3, 0.8));
            c.Text(rows[i].Label, 30, y + 3, White, FontSize.Normal);
            c.Fill(90, y, (int)(210 * pw * grow), 18, i == 0 ? Orange : i == 1 ? Yellow : Green);
            c.Text($"{pw * 100:0}%", 96 + (int)(210 * pw * grow), y + 3, White, FontSize.Small);
        }
        c.Text($"電圧 1 割減 → 電力は約 {x.P("pow.v10")}% 減 (2 乗で効く)", 30, 124, Green, FontSize.Small);
        c.Sprite("phone", 346, 40, 2);
        c.Sprite("pc", 340, 90, 2);
    }

    private static void C3Four(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        // 面積に比例した四角 (1 ドット = 約 2mm²)
        (string Name, string Node, double Area, int Color, int Count)[] chips =
        [
            ("PC の CPU", "18A・N3", 110, Sky, 1), ("スマホ SoC", "N3P", 105, Green, 1),
            ("AI GPU", "4NP", 800, Orange, 2), ("マイコン", "40nm", 9, Lavender, 1),
        ];
        var bx = 10;
        for (var i = 0; i < chips.Length; i++)
        {
            var side = Math.Max(2, (int)Math.Round(Math.Sqrt(chips[i].Area) * 2.4));
            var show = Ease(P(t, i * 0.4, 0.6));
            var s = Math.Max(2, (int)(side * show));
            for (var k = 0; k < chips[i].Count; k++)
                c.Fill(bx + k * (s + 2), 108 - s, s, s, chips[i].Color);
            c.Text(chips[i].Name, bx, 111, chips[i].Color, FontSize.Small);
            c.Text(chips[i].Node, bx, 122, Silver, FontSize.Small);
            c.Text($"{chips[i].Area:0}mm²", bx, 96 - Math.Max(side, 8), White, FontSize.Small);
            bx += Math.Max(side * chips[i].Count + 18, 70);
        }
        c.Text("ダイの面積 (推定・同じ縮尺)", 10, 18, Yellow, FontSize.Small);
        Tag(c, "推定", 340, 18, false);
    }
}
