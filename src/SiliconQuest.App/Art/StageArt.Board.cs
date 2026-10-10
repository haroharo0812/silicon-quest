using SiliconQuest.App.Engine;
using SiliconQuest.Core.Knowledge;
using SiliconQuest.Core.Lab;
using SiliconQuest.Core.Sim;
using static SiliconQuest.Core.Pixel.Palette;

namespace SiliconQuest.App.Art;

/// <summary>ステージ 4〜7 (基板の挙動: 層・電源・信号・電源投入の手順)。</summary>
public static partial class StageArt
{
    /// <summary>緑の基板に、上から見た部品を並べる (マザーボードの地図)。</summary>
    private static void Motherboard(PixelCanvas c, int x, int y, int w, int h, double t, int highlight = -1)
    {
        c.Fill(x, y, w, h, Forest);
        c.Rect(x, y, w, h, Black);
        c.Dither(x + 1, y + 1, w - 2, h - 2, Green, 1);
        // 配線
        for (var i = 0; i < 6; i++) c.Fill(x + 30 + i * 4, y + 20, 1, h - 40, Brown);
        // 部品: (番号, 名前, x, y, w, h, 色)
        (int No, string Name, int X, int Y, int W, int H, int Color)[] parts =
        [
            (0, "CPU", 40, 18, 38, 38, Silver),
            (1, "VRM", 10, 14, 24, 46, Slate),
            (2, "メモリ", 88, 10, 26, 56, Sky),
            (3, "チップセット", 60, 74, 34, 26, Slate),
            (4, "BIOS", 104, 80, 12, 10, Yellow),
            (5, "水晶", 100, 96, 10, 6, White),
            (6, "電池", 10, 84, 14, 14, Silver),
            (7, "M.2", 120, 66, 30, 10, Lavender),
            (8, "PCIe", 30, 110, 110, 8, Black),
        ];
        foreach (var p in parts)
        {
            var px = x + p.X * w / 160;
            var py = y + p.Y * h / 130;
            var pw = Math.Max(4, p.W * w / 160);
            var ph = Math.Max(3, p.H * h / 130);
            var hot = highlight == p.No && Blink(t, 2);
            c.Fill(px, py, pw, ph, hot ? Yellow : p.Color);
            c.Rect(px, py, pw, ph, Black);
            if (p.No == 2) for (var k = 1; k < 4; k++) c.Fill(px + k * pw / 4, py + 1, 1, ph - 2, Navy);
        }
    }

    /*================================================================ ステージ 4 */

    private static void B4Layers(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        (string Name, int Color)[] layers =
        [
            ("L1 信号 (部品の面)", Orange), ("L2 グラウンド", Slate), ("L3 信号", Orange), ("L4 電源", Red),
            ("L5 グラウンド", Slate), ("L6 信号", Orange), ("L7 グラウンド", Slate), ("L8 信号 (裏)", Orange),
        ];
        var spread = Ease(P(t, 0.3, 1.5));
        for (var i = 0; i < layers.Length; i++)
        {
            var y = L(60 + i * 3, 22 + i * 15, spread);
            c.Fill(30, y, 200, 3, layers[i].Color);
            c.Fill(30, y + 3, 200, spread > 0.5 ? 8 : 0, Forest);
            if (spread > 0.8) c.Text(layers[i].Name, 236, y - 3, layers[i].Color, FontSize.Small);
        }
        c.Text("8 層の例・厚さ 1.6mm (ATX)", 236, 136, Yellow, FontSize.Small);
    }

    private static void B4Map(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var hi = (int)(t * 0.8) % 9;
        Motherboard(c, 14, 18, 200, 124, t, hi);
        string[] names = ["CPU ソケット", "VRM (CPU の電源)", "メモリ (DIMM)", "チップセット (PCH)", "BIOS のフラッシュ", "水晶 (時計の元)", "CMOS 電池", "M.2 (SSD)", "PCIe スロット"];
        for (var i = 0; i < names.Length; i++)
            c.Text(names[i], 226, 20 + i * 13, i == hi ? Yellow : Silver, FontSize.Small);
    }

    private static void B4Via(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        const int x0 = 20, y0 = 26;
        for (var i = 0; i < 8; i++)
        {
            c.Fill(x0, y0 + i * 12, 250, 2, Orange);
            c.Fill(x0, y0 + i * 12 + 2, 250, 10, Forest);
        }
        // 貫通・ブラインド・ベリード・マイクロビア・バックドリル
        (string Name, int X, int From, int To, int W, int Color)[] vias =
        [
            ("貫通", 40, 0, 7, 6, Yellow), ("ブラインド", 90, 0, 3, 5, Sky), ("ベリード", 140, 2, 5, 5, Lavender),
            ("マイクロビア", 190, 0, 1, 3, Pink), ("バックドリル", 236, 0, 7, 6, Yellow),
        ];
        for (var i = 0; i < vias.Length; i++)
        {
            var v = vias[i];
            var show = t > i * 0.5;
            if (!show) continue;
            var top = y0 + v.From * 12;
            var bottom = y0 + v.To * 12 + 2;
            c.Fill(v.X, top, v.W, bottom - top, v.Color);
            if (v.Name == "バックドリル")
            {
                c.Fill(v.X - 1, y0 + 4 * 12, v.W + 2, 3 * 12 + 2, Black);
                c.Text("削った", v.X + 8, y0 + 5 * 12, Red, FontSize.Small);
            }
            c.Text(v.Name, Math.Min(v.X - 8, 300), 124 + (i % 2) * 10, v.Color, FontSize.Small);
        }
        c.Text("レーザー", 280, 30, Pink, FontSize.Small);
        c.Text("φ75〜150µm", 280, 42, Silver, FontSize.Small);
        c.Text("余った先 (スタブ)", 280, 80, Yellow, FontSize.Small);
        c.Text("は信号を反射", 280, 92, Silver, FontSize.Small);
    }

    private static void B4Imp(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        (string Name, string Ohm, int Color)[] pairs = [("PCIe", "85Ω", Yellow), ("USB", "90Ω", Sky), ("Ethernet", "100Ω", Green), ("1 本の線", "50Ω", Orange)];
        for (var i = 0; i < pairs.Length; i++)
        {
            var y = 26 + i * 26;
            c.Text(pairs[i].Name, 10, y + 3, pairs[i].Color, FontSize.Small);
            var single = i == 3;
            c.Fill(70, y + 4, 200, 2, pairs[i].Color);
            if (!single) c.Fill(70, y + 10, 200, 2, pairs[i].Color);
            var p = Loop(t + i * 0.3, 1.5) / 1.5;
            var px = L(70, 270, p);
            c.Fill(px, y + 2, 4, 6, White);
            if (!single) c.Fill(px, y + 8, 4, 6, Navy);
            c.Text(pairs[i].Ohm, 280, y + 3, White, FontSize.Normal);
        }
        c.Text("2 本に逆向きの信号 → 外からの雑音は打ち消し合う", 10, 128, Silver, FontSize.Small);
    }

    private static void B4Four(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, string Layers, int Count, string Sprite, int Color)[] boards =
        [
            ("PC", "6〜8 層", 8, "pc", Green), ("スマホ", "10〜12 層×2", 12, "phone", Sky),
            ("サーバー", "16〜24 層", 20, "server", Orange), ("AI GPU 板", "20〜32 層超", 30, "chip", Red), ("マイコン", "2〜4 層", 2, "mcu", Lavender),
        ];
        for (var i = 0; i < boards.Length; i++)
        {
            var bx = 10 + i * 74;
            c.Sprite(boards[i].Sprite, bx + 18, 20, 2);
            var n = Math.Min(boards[i].Count, (int)(t * 12));
            for (var k = 0; k < n; k++) c.Fill(bx + 6, 108 - k * 2, 56, 1, k % 2 == 0 ? boards[i].Color : Forest);
            c.Text(boards[i].Name, bx + 6, 112, White, FontSize.Small);
            c.Text(boards[i].Layers, bx + 6, 123, Silver, FontSize.Small);
        }
        Tag(c, "業界の推定", 320, 50, false);
    }

    private static void B4ThisPc(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var pc = x.Pc;
        c.AppWindow(10, 18, 230, 124, "SMBIOS (機械の名簿)", pc.FromThisPc ? Green : Lavender, Navy);
        (string K, string V)[] rows =
        [
            ("CPU", x.P("pc.cpu")), ("ソケット", pc.CpuSocket), ("メモリ", x.P("pc.mem")),
            ("ボード名", PcSnapshot.IsPlaceholder(pc.BoardProduct) ? $"「{x.P("pc.board")}」= 未記入" : pc.BoardProduct),
            ("筐体", x.P("pc.chassis")), ("BIOS", $"{pc.BiosVendor} {pc.BiosDate}"),
            ("PCI", $"{pc.Pci.Count} 個  USB {pc.UsbDevices} 個"),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            if (t < i * 0.25) break;
            c.Text(rows[i].K, 16, 34 + i * 14, Silver, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(rows[i].V, 160, FontSize.Small), 70, 34 + i * 14, White, FontSize.Small);
        }
        c.Sprite("pc", 280, 30, 3);
        Tag(c, pc.FromThisPc ? $"この PC の実測" : "控え (作者の PC)", 252, 86, pc.FromThisPc);
        c.Text(pc.TakenAt, 252, 100, Silver, FontSize.Small);
        c.Text("読むだけ・管理者権限なし", 252, 120, Silver, FontSize.Small);
    }

    /*================================================================ ステージ 5 */

    private static void V5Psu(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        c.Sprite("psu", 14, 40, 5);
        (string Name, int Color)[] rails = [("12V", Yellow), ("5V", Red), ("3.3V", Orange), ("5VSB (待機)", Lavender)];
        for (var i = 0; i < rails.Length; i++)
        {
            var y = 34 + i * 20;
            c.Fill(76, y + 4, 120, 2, rails[i].Color);
            Packet(c, 76, y + 5, 196, y + 5, Loop(t + i * 0.2, 1.2) / 1.2, rails[i].Color, 3);
            c.Text(rails[i].Name, 200, y, rails[i].Color, FontSize.Small);
        }
        c.Sprite("chip", 300, 40, 3);
        c.Text("CPU が欲しいのは", 280, 84, White, FontSize.Small);
        c.Text("1V 前後 × 100A 超", 280, 96, Yellow, FontSize.Small);
        c.Text("24 ピン + CPU 用 8 ピン (12V)", 14, 124, Silver, FontSize.Small);
    }

    private static void V5Buck(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var r = Power.Compute(Power.PcVcore, Power.TypicalLoad(Power.PcVcore));
        var ph = Loop(t * 2, 1);
        var on = ph < r.Duty;
        // 回路: 12V ─ スイッチ ─ コイル ─ 出力 (コンデンサ)
        c.Text("12V", 10, 40, Yellow, FontSize.Normal);
        c.Fill(36, 46, 30, 2, Yellow);
        c.Line(66, 47, on ? 90 : 86, on ? 47 : 36, on ? Yellow : Slate);
        c.Fill(90, 46, 30, 2, on ? Yellow : Slate);
        for (var k = 0; k < 4; k++) c.Circle(128 + k * 8, 46, 4, Orange);
        c.Fill(160, 46, 60, 2, Green);
        c.Fill(190, 52, 2, 8, Green);
        c.Fill(182, 60, 18, 2, Green);
        c.Fill(182, 64, 18, 2, Green);
        c.Text($"{Power.PcVcore.Vout:0.00}V", 224, 40, Green, FontSize.Normal);
        c.Text("スイッチ", 64, 24, on ? Yellow : Silver, FontSize.Small);
        c.Text("コイル", 124, 24, Orange, FontSize.Small);
        c.Text("コンデンサ", 172, 70, Green, FontSize.Small);
        // 波形
        const int gx = 20, gy = 88, gw = 340;
        c.Rect(gx, gy, gw, 40, Slate);
        var prevY = -1;
        for (var i = 0; i < gw; i++)
        {
            var u = (i / (double)gw * 4 + t * 2) % 1;
            var yy = u < r.Duty ? gy + 4 : gy + 36;
            if (prevY >= 0 && prevY != yy) c.Line(gx + i, prevY, gx + i, yy, Yellow);
            c.Pixel(gx + i, yy, Yellow);
            prevY = yy;
        }
        c.Fill(gx, gy + 36 - (int)(32 * r.Duty), gw, 1, Green);
        c.Text($"開いている割合 {x.P("vrm.duty")}% → 平均すると {Power.PcVcore.Vout:0.00}V", gx + 80, 130, White, FontSize.Small);
    }

    private static void V5Phase(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var r = Power.Compute(Power.PcVcore, Power.TypicalLoad(Power.PcVcore));
        var n = Power.PcVcore.Phases;
        for (var i = 0; i < n; i++)
        {
            var bx = 20 + i * 21;
            Block(c, bx, 22, 18, 14, "", Slate);
            c.Fill(bx + 4, 25, 10, 8, Black);
            for (var k = 0; k < 2; k++) c.Circle(bx + 5 + k * 8, 44, 3, Orange);
            var phase = (t * 2 + i / (double)n) % 1;
            var tri = phase < r.Duty ? phase / r.Duty : 1 - (phase - r.Duty) / (1 - r.Duty);
            var h = (int)(20 + tri * 14);
            c.Fill(bx + 3, 100 - h, 12, h, Green);
        }
        c.Text("16 相の電流 (少しずつずらして動く)", 20, 104, Silver, FontSize.Small);
        c.Text($"{x.P("vrm.load")}A ÷ {x.P("vrm.phases")} 相 = 1 相 {x.P("vrm.per")}A  (定格 90A)", 20, 118, Yellow, FontSize.Small);
        c.Text($"模型の効率 {x.P("vrm.eff")}%  (損失 {r.LossW:0}W は熱に)", 20, 130, Green, FontSize.Small);
    }

    private static void V5LoadLine(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        const int gx = 30, gy = 22, gw = 220, gh = 100;
        c.Rect(gx, gy, gw, gh, Slate);
        c.Text("電圧", gx + 2, gy + 2, Silver, FontSize.Small);
        c.Text("電流 0〜280A", gx + gw - 70, gy + gh - 11, Silver, FontSize.Small);
        var reg = Power.PcVcore;
        Curve(c, gx, gy, gw, gh, a => reg.Vout - a * reg.LoadLineMilliOhm / 1000, 0, reg.MaxCurrent, 0.9, 1.3, Green);
        c.Fill(gx, gy + gh - (int)(gh * (reg.Vout - 0.9) / 0.4), gw, 1, Slate);
        var a0 = Loop(t, 4) / 4 * reg.MaxCurrent;
        var v = reg.Vout - a0 * reg.LoadLineMilliOhm / 1000;
        var mx = gx + (int)(gw * a0 / reg.MaxCurrent);
        var my = gy + gh - (int)(gh * (v - 0.9) / 0.4);
        c.Circle(mx, my, 3, Yellow, true);
        c.Window(260, 22, 118, 100, Navy, Green);
        c.Text($"ロードライン", 266, 28, Green, FontSize.Small);
        c.Text($"{reg.LoadLineMilliOhm}mΩ (推定)", 266, 40, Silver, FontSize.Small);
        c.Text($"{a0:0}A", 266, 58, Yellow, FontSize.Small);
        c.Text($"→ {v:0.000}V", 266, 70, Yellow, FontSize.Small);
        c.Text($"{x.P("vrm.load")}A で -{x.P("vrm.droop")}mV", 266, 84, White, FontSize.Small);
        c.Text("負荷が抜けても", 266, 98, Silver, FontSize.Small);
        c.Text("上に余裕が残る", 266, 109, Silver, FontSize.Small);
    }

    private static void V5Server(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        c.Sprite("server", 14, 24, 3);
        for (var i = 0; i < 2; i++)
        {
            var y = 38 + i * 44;
            var v = i == 0 ? 12 : 48;
            var loss = Power.DistributionLoss(1000, v, 1);
            c.Text($"{v}V で 1kW", 80, y, i == 0 ? Orange : Green, FontSize.Normal);
            c.Text($"電流 {1000.0 / v:0}A", 80, y + 16, White, FontSize.Small);
            var thick = i == 0 ? 8 : 3;
            c.Fill(170, y + 6 - thick / 2, 140, thick, i == 0 ? Orange : Green);
            for (var k = 0; k < (i == 0 ? 8 : 2); k++) Packet(c, 170, y + 6, 310, y + 6, Loop(t * (i == 0 ? 1 : 2) + k * 0.12, 1), Yellow, 3);
            c.Text($"損失 {loss:0.00}W", 316, y, i == 0 ? Red : Green, FontSize.Small);
        }
        c.Text("損失 = 電流² × 抵抗 (1mΩ)。電圧 4 倍 → 損失 16 分の 1", 14, 118, White, FontSize.Small);
        c.Text("AI ラックは 54V のバスバー、次は 800V 直流の計画", 14, 130, Silver, FontSize.Small);
    }

    private static void V5Phone(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("phone", 14, 26, 3);
        c.Text("電池 3.85V", 10, 66, Yellow, FontSize.Small);
        Block(c, 70, 30, 46, 30, "PMIC", Lavender);
        string[] rails = ["CPU 0.75V", "GPU", "DRAM", "I/O 1.8V", "画面", "カメラ"];
        for (var i = 0; i < rails.Length; i++)
        {
            var y = 22 + i * 10;
            c.Line(116, 45, 140, y + 4, Silver);
            c.Text(rails[i], 142, y, i <= (int)(t * 3) ? Green : Slate, FontSize.Small);
        }
        c.Sprite("mcu", 222, 26, 3);
        Block(c, 260, 34, 40, 20, "LDO", Orange);
        c.Text("5V", 222, 66, Yellow, FontSize.Small);
        c.Text("→ 3.3V", 302, 40, Green, FontSize.Small);
        var flick = (int)(t * 6) % 3;
        for (var i = 0; i < 3; i++) c.Fill(268 + i * 10, 26 - (i + flick) % 3 * 2, 4, 6, Orange);
        c.Text($"熱 {x.P("ldo.loss")}mW (50mA のとき)", 222, 80, Orange, FontSize.Small);
        c.Text("効率 = 3.3 ÷ 5 = 66%", 222, 92, Silver, FontSize.Small);
        c.Text("スマホ: 十数種類を順番に入れる", 10, 116, White, FontSize.Small);
        c.Text("マイコン: 小さな電流なら LDO で十分", 10, 130, White, FontSize.Small);
    }

    /*================================================================ ステージ 6 */

    private static void S6Clock(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        Block(c, 14, 40, 40, 20, "水晶", White);
        c.Text("24MHz", 16, 64, Silver, FontSize.Small);
        var shake = Blink(t, 6) ? 1 : 0;
        c.Rect(13 - shake, 39, 42 + shake * 2, 22, Yellow);
        c.Arrow(54, 50, 80, 50, Silver);
        Block(c, 80, 40, 50, 20, "PLL ×N", Lavender);
        c.Arrow(130, 50, 160, 50, Silver);
        // 遅い波 → 速い波
        for (var i = 0; i < 200; i++)
        {
            var slow = (i + (int)(t * 20)) / 50 % 2 == 0;
            var fast = (i + (int)(t * 80)) / 5 % 2 == 0;
            c.Pixel(170 + i, slow ? 36 : 44, Green);
            c.Pixel(170 + i, fast ? 54 : 62, Yellow);
        }
        c.Text("基準 (遅い)", 172, 24, Green, FontSize.Small);
        c.Text("CPU (速い)", 172, 66, Yellow, FontSize.Small);
        Block(c, 14, 92, 70, 20, "100MHz", Sky);
        for (var k = 0; k < 4; k++)
        {
            c.Arrow(84, 102, 140 + k * 56, 122, Sky);
            Block(c, 120 + k * 56, 122, 48, 16, k == 0 ? "GPU" : k == 1 ? "SSD" : k == 2 ? "LAN" : "Wi-Fi", Slate, White);
        }
        c.Text("PCIe の基準クロック", 14, 80, Sky, FontSize.Small);
        c.Text("時計 (RTC) は 32.768kHz", 250, 92, Silver, FontSize.Small);
    }

    private static void S6Lane(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        (string Gen, int Gts, bool Pam4, int Year)[] gens = [("3.0", 8, false, 2010), ("4.0", 16, false, 2017), ("5.0", 32, false, 2019), ("6.0", 64, true, 2022), ("7.0", 128, true, 2025)];
        for (var i = 0; i < gens.Length; i++)
        {
            var y = 22 + i * 20;
            var grow = Ease(P(t, i * 0.3, 0.8));
            c.Text($"PCIe {gens[i].Gen}", 10, y + 2, White, FontSize.Small);
            c.Fill(70, y, (int)(gens[i].Gts * 1.9 * grow), 14, gens[i].Pam4 ? Orange : Sky);
            c.Text($"{gens[i].Gts}GT/s {(gens[i].Pam4 ? "PAM4" : "NRZ")} ({gens[i].Year})", 76 + (int)(gens[i].Gts * 1.9 * grow), y + 2, White, FontSize.Small);
        }
        c.Text("x16 (16 本) の片方向: 7.0 で 256GB/s (双方向 512GB/s)", 10, 126, Yellow, FontSize.Small);
        Tag(c, "PCI-SIG", 330, 18, true);
    }

    private static void S6Loss(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var link = Channel.Links.First(l => l.Name == "PCIe 5.0");
        for (var i = 0; i < Channel.Materials.Count; i++)
        {
            var m = Channel.Materials[i];
            var r = Channel.Compute(link, m);
            var y = 24 + i * 26;
            c.Text(PixelCanvas.Ellipsis(m.Name, 120, FontSize.Small), 10, y, White, FontSize.Small);
            var len = (int)Math.Min(190, r.MaxCm * 1.4 * Ease(P(t, i * 0.3, 1)));
            c.Fill(140, y + 2, len, 6, i < 2 ? Orange : Green);
            var amp = 1 - len / 260.0;
            var px = 140 + (int)(Loop(t + i * 0.2, 1.5) / 1.5 * len);
            var a = (int)(6 * amp);
            c.Fill(px, y + 5 - a, 3, Math.Max(1, a * 2), Yellow);
            c.Text($"{r.MaxCm:0}cm", 144 + len, y, Silver, FontSize.Small);
            c.Text($"{r.LossPerInchDb:0.00}dB/inch", 10, y + 10, Slate, FontSize.Small);
        }
        c.Text("PCIe 5.0 (16GHz) が届く長さの模型", 10, 128, Yellow, FontSize.Small);
        Tag(c, "模型", 300, 128, false);
    }

    private static void S6Eye(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        c.Window(10, 18, 176, 108, Navy, Sky);
        c.Text("NRZ (2 段)", 16, 22, Sky, FontSize.Small);
        EyeArt(c, 20, 38, 156, 78, 0.8, false, t);
        c.Window(198, 18, 176, 108, Navy, Orange);
        c.Text("PAM4 (4 段・目が 3 つ)", 204, 22, Orange, FontSize.Small);
        EyeArt(c, 208, 38, 156, 78, 0.8, true, t);
        c.Text("同じ周波数で 2 倍運べるが、1 つの目の高さは 1/3", 14, 129, White, FontSize.Small);
    }

    private static void EyeArt(PixelCanvas c, int x, int y, int w, int h, double opening, bool pam4, double t)
    {
        var levels = pam4 ? 4 : 2;
        var rnd = new Random(11);
        for (var k = 0; k < 16; k++)
        {
            var a = rnd.Next(levels);
            var b = rnd.Next(levels);
            var n = (rnd.NextDouble() - 0.5) * 6;
            int? px = null, py = null;
            for (var i = 0; i <= w; i += 3)
            {
                var u = i / (double)w;
                var s = 0.5 - 0.5 * Math.Cos(Math.PI * Math.Clamp((u - 0.25) / 0.5, 0, 1));
                double Lv(int lv) => y + h - h * (lv / (double)(levels - 1));
                var yy = (int)(Lv(a) + (Lv(b) - Lv(a)) * s + n);
                if (px is not null) c.Line(px.Value, py!.Value, x + i, yy, (k + (int)(t * 4)) % 4 == 0 ? White : Sky);
                px = x + i;
                py = yy;
            }
        }
        for (var e = 0; e < levels - 1; e++)
        {
            var ch = (int)(h / (double)(levels - 1) * opening * 0.6);
            var ey = y + h - (int)(h * (e + 0.5) / (levels - 1)) - ch / 2;
            c.Rect(x + w / 2 - 10, ey, 20, ch, Yellow);
        }
    }

    private static void S6Ddr(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Forest);
        c.Dither(0, Top, PixelCanvas.W, AreaH, Black, 1);
        Block(c, 14, 50, 50, 50, "CPU", Silver);
        Block(c, 300, 24, 70, 110, "", Sky);
        c.Text("DIMM", 316, 28, Black, FontSize.Small);
        for (var k = 0; k < 4; k++) c.Fill(306 + k * 16, 44, 12, 18, Navy);
        Block(c, 318, 74, 34, 14, "PMIC", Lavender);
        c.Text("A 32bit", 306, 98, Black, FontSize.Small);
        c.Text("B 32bit", 306, 110, Black, FontSize.Small);
        // 等長配線: 近い線ほどくねくね
        for (var i = 0; i < 6; i++)
        {
            var y0 = 56 + i * 7;
            var y1 = 40 + i * 14;
            var wig = (5 - i) * 2;
            var px = 64;
            var py = y0;
            for (var xx = 64; xx <= 300; xx += 4)
            {
                var yy = xx > 120 && xx < 120 + wig * 8 ? y0 + ((xx / 4) % 2 == 0 ? -3 : 3) : L(y0, y1, (xx - 64) / 236.0);
                c.Line(px, py, xx, yy, Yellow);
                px = xx;
                py = yy;
            }
            Packet(c, 64, y0, 300, y1, Loop(t, 1.2) / 1.2, White, 2);
        }
        c.Text("長さをそろえるための蛇行", 110, 124, Yellow, FontSize.Small);
    }

    private static void S6Four(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        c.Window(10, 20, 170, 112, Navy, Green);
        c.Text("スマホ: PoP", 16, 24, Green, FontSize.Small);
        var lift = (int)(Math.Max(0, 1 - P(t, 0.3, 1)) * 20);
        Block(c, 50, 54 - lift, 90, 18, "LPDDR5X", Sky);
        Block(c, 50, 76, 90, 18, "SoC", Silver);
        c.Fill(46, 96, 98, 6, Forest);
        c.Text("線は数 mm", 60, 108, Yellow, FontSize.Small);
        c.Window(194, 20, 180, 110, Navy, Orange);
        c.Text("AI GPU: HBM を横に", 200, 24, Orange, FontSize.Small);
        Block(c, 258, 56, 56, 46, "GPU", Silver);
        for (var k = 0; k < 4; k++)
        {
            Block(c, 206, 40 + k * 18, 44, 14, "HBM", Lavender);
            Block(c, 322, 40 + k * 18, 44, 14, "HBM", Lavender);
        }
        for (var k = 0; k < 8; k++) c.Fill(250, 44 + k * 8, 8, 1, Yellow);
        c.Text("2048bit × 8 個", 214, 112, Yellow, FontSize.Small);
        c.Text("HBM4: 1 スタック 2TB/s (JEDEC)", 194, 134, White, FontSize.Small);
    }

    /*================================================================ ステージ 7 */

    /// <summary>電源投入の手順の一覧。step 番目まで明るくする。</summary>
    private static void Sequence(PixelCanvas c, IReadOnlyList<string> steps, int step, int x, int y, int w)
    {
        for (var i = 0; i < steps.Count; i++)
        {
            var lit = i <= step;
            c.Fill(x, y + i * 13, w, 11, lit ? (i == step ? Yellow : Forest) : Black);
            c.Text($"{i + 1}. {steps[i]}", x + 3, y + i * 13, lit ? (i == step ? Black : White) : Slate, FontSize.Small);
        }
    }

    private static void O7Standby(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        Motherboard(c, 150, 20, 160, 110, t, -1);
        c.Sprite("psu", 20, 50, 4);
        c.Text("コンセント", 20, 30, Silver, FontSize.Small);
        c.Fill(70, 66, 80, 2, Lavender);
        Packet(c, 70, 67, 150, 67, Loop(t, 1), Lavender, 3);
        c.Text("5VSB", 92, 56, Lavender, FontSize.Small);
        c.Label("起きている", 316, 40, Black, Green);
        c.Text("EC / Super I/O", 316, 56, White, FontSize.Small);
        c.Text("PCH の一部", 316, 68, White, FontSize.Small);
        c.Text("RTC (電池)", 316, 80, White, FontSize.Small);
        c.Label("寝ている", 316, 100, Black, Slate);
        c.Text("CPU・メモリ", 316, 116, Slate, FontSize.Small);
    }

    private static void O7Button(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var pressed = t > 0.6;
        c.Circle(36, 60, 16, pressed ? Green : Slate, true);
        c.Circle(36, 60, 16, White);
        c.Fill(35, 48, 3, 10, White);
        c.Text("電源ボタン", 10, 82, Silver, FontSize.Small);
        // タイミング図
        string[] sig = ["ボタン", "PS_ON#", "12V/5V/3.3V", "PWR_OK"];
        const int x0 = 150, w = 220;
        for (var i = 0; i < sig.Length; i++)
        {
            var y = 30 + i * 24;
            c.Text(sig[i], 70, y, White, FontSize.Small);
            var edge = i switch { 0 => 0.15, 1 => 0.25, 2 => 0.35, _ => 0.75 };
            var lowActive = i == 1;
            var cut = x0 + (int)(w * edge);
            var drawn = x0 + (int)(w * Math.Min(1, t / 3));
            for (var xx = x0; xx < drawn; xx++)
            {
                var high = xx >= cut;
                if (lowActive) high = !high;
                if (i == 0) high = xx >= cut && xx < cut + 20;
                c.Pixel(xx, high ? y : y + 10, i == 3 ? Green : Yellow);
            }
        }
        c.Line(x0 + (int)(w * 0.35), 120, x0 + (int)(w * 0.75), 120, Orange);
        c.Text("100〜500ms", x0 + (int)(w * 0.42), 124, Orange, FontSize.Small);
        Tag(c, "ATX 仕様 (報道経由)", 10, 128, false);
    }

    private static void O7Seq(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] rails = ["3.3V / 5V (主電源)", "VCCIN_AUX など補助", "VDDQ (メモリ)", "VCCSA など", "VCORE (CPU コア)", "全部そろった", "リセット解除 (PLTRST#)"];
        var step = Math.Min(rails.Length - 1, (int)(t * 1.6));
        Sequence(c, rails, step, 20, 22, 190);
        for (var i = 0; i < 5; i++)
        {
            var y = 30 + i * 22;
            var up = i <= step;
            c.Fill(232, y + 10, 140, 1, Slate);
            if (up)
            {
                var start = 232 + i * 18;
                c.Line(232, y + 10, start, y + 10, Green);
                c.Line(start, y + 10, start + 6, y, Green);
                c.Line(start + 6, y, 372, y, Green);
            }
        }
        c.Text("電圧の立ち上がり (順番に)", 232, 132, Silver, FontSize.Small);
    }

    private static void O7Rot(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        Block(c, 30, 30, 140, 90, "", Silver);
        c.Text("CPU", 36, 34, Black, FontSize.Small);
        for (var k = 0; k < 4; k++) Block(c, 40 + k * 32, 50, 28, 28, "コア", t > 3 ? Green : Slate, Black);
        Block(c, 40, 88, 60, 24, "CSME/PSP", t > 0.5 ? Yellow : Slate);
        Block(c, 260, 70, 70, 30, "BIOS", Yellow);
        c.Text("SPI フラッシュ", 256, 104, Silver, FontSize.Small);
        if (t > 1)
        {
            for (var k = 0; k < 3; k++) Packet(c, 260, 85, 100, 100, Loop(t + k * 0.3, 1), Orange, 3);
            c.Text("読んで署名を確かめる", 180, 52, Orange, FontSize.Small);
        }
        if (t > 3) c.Label("x86 コア起動", 60, 124, Black, Green);
        c.Text("Intel: Boot Guard", 260, 22, Silver, FontSize.Small);
        c.Text("AMD: PSP が DRAM まで", 260, 34, Silver, FontSize.Small);
    }

    private static void O7Train(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        Block(c, 20, 54, 60, 40, "CPU", Silver);
        Block(c, 300, 30, 60, 90, "DDR5", Sky);
        for (var i = 0; i < 8; i++)
        {
            var y = 40 + i * 10;
            c.Fill(80, y, 220, 1, Slate);
            var done = t * 3 > i;
            var p = Loop(t * 2 + i * 0.13, 1);
            var win = done ? 0.5 : p;
            c.Fill(120 + (int)(win * 140), y - 3, 6, 6, done ? Green : Orange);
            if (done) Check(c, 290, y - 4);
        }
        c.Text("線ごとに「読める時間の窓」の真ん中を探す", 20, 118, Yellow, FontSize.Small);
        c.Text("DDR5 の初回は数十秒〜数分 (2 回目からは記憶を使う)", 20, 130, Silver, FontSize.Small);
    }

    private static void O7Four(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, string Sprite, string[] Steps)[] rows =
        [
            ("サーバー", "server", ["待機電源", "BMC 起動", "CPLD が電源", "POST 数分"]),
            ("スマホ", "phone", ["PMIC", "Boot ROM", "署名つきローダー", "カーネル"]),
            ("マイコン", "mcu", ["電源投入", "POR 解除", "リセットベクター", "内蔵フラッシュ"]),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 22 + i * 40;
            c.Sprite(rows[i].Sprite, 10, y, 2);
            c.Text(rows[i].Name, 46, y + 2, Yellow, FontSize.Small);
            var lit = (int)(t * 1.5);
            Chain(c, rows[i].Steps.Select((s, k) => (s, k <= lit ? Green : Slate)).ToList(), 46, y + 14, 74, 8, t, 0.6, 16);
        }
    }
}
