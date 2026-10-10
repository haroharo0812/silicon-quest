using SiliconQuest.App.Engine;
using SiliconQuest.Core.Content;
using SiliconQuest.Core.Knowledge;
using SiliconQuest.Core.Sim;
using static SiliconQuest.Core.Pixel.Palette;

namespace SiliconQuest.App.Art;

/// <summary>ステージ 8〜10 (チップの工場: 材料・前工程・後工程)。</summary>
public static partial class StageArt
{
    /// <summary>工程の流れの帯 (上に小さく、今どこかを示す)。</summary>
    private static void ProcessBar(PixelCanvas c, string[] steps, int current)
    {
        var w = PixelCanvas.W / steps.Length;
        for (var i = 0; i < steps.Length; i++)
        {
            c.Fill(i * w, Top, w - 1, 10, i == current ? Yellow : i < current ? Forest : Black);
            c.TextCenter(PixelCanvas.Ellipsis(steps[i], w - 4, FontSize.Small), i * w + w / 2, Top, i == current ? Black : i < current ? White : Slate, FontSize.Small);
        }
    }

    private static readonly string[] MaterialSteps = ["珪石", "金属 Si", "TCS・ポリ", "単結晶", "ウェハー", "メーカー"];

    /*================================================================ ステージ 8 */

    private static void W8Quartz(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, MaterialSteps, 0);
        // 炉
        c.Fill(140, 50, 100, 80, Slate);
        c.Fill(150, 60, 80, 70, Brown);
        var glow = Blink(t, 4) ? Orange : Yellow;
        c.Fill(160, 90, 60, 36, glow);
        c.Dither(160, 90, 60, 36, Red, 2);
        for (var k = 0; k < 3; k++) c.Fill(170 + k * 20, 30, 6, 64, Silver);
        if (Blink(t, 8)) c.Line(176, 94, 196, 104, White);
        c.Text("アーク炉 約 2000℃", 140, 132, Orange, FontSize.Small);
        // 原料の投入と、出てくる金属シリコン
        for (var k = 0; k < 4; k++)
        {
            var p = Loop(t + k * 0.4, 1.6) / 1.6;
            c.Fill(L(30, 150, p), 70 + (k % 2) * 6, 6, 5, k % 2 == 0 ? White : Black);
        }
        c.Text("珪石 SiO₂", 20, 52, White, FontSize.Small);
        c.Text("+ 炭素 C", 20, 90, Silver, FontSize.Small);
        var out1 = Loop(t, 2) / 2;
        c.Fill(L(240, 340, out1), 112, 10, 8, Silver);
        c.Text("金属シリコン", 270, 92, Silver, FontSize.Small);
        c.Text("純度 98〜99%", 270, 124, Yellow, FontSize.Small);
        c.Text("SiO₂ + 2C → Si + 2CO", 264, 40, Sky, FontSize.Small);
    }

    private static void W8Siemens(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, MaterialSteps, 2);
        Block(c, 14, 40, 70, 24, "Si + HCl", Silver);
        c.Arrow(84, 52, 110, 52, Silver);
        // 蒸留塔
        c.Fill(114, 30, 24, 100, Slate);
        for (var k = 0; k < 6; k++) c.Fill(116, 40 + k * 14, 20, 2, Silver);
        for (var k = 0; k < 4; k++) c.Circle(126, 120 - (int)(Loop(t + k * 0.4, 1.6) / 1.6 * 80), 2, Sky, true);
        c.Text("蒸留", 112, 132, Sky, FontSize.Small);
        c.Text("TCS (液体)", 40, 76, Sky, FontSize.Small);
        c.Arrow(138, 60, 172, 60, Sky);
        // ベルジャーの中で棒が太る
        c.Fill(180, 30, 120, 100, Navy);
        c.Rect(180, 30, 120, 100, Silver);
        var grow = (int)(P(t, 0.3, 4) * 10);
        for (var k = 0; k < 3; k++)
        {
            var rx = 200 + k * 36;
            c.Fill(rx - 1 - grow / 2, 48, 3 + grow, 76, Silver);
            c.Fill(rx - 1 - grow / 2, 48, 3 + grow, 1, Yellow);
        }
        c.Text("約 1100℃", 210, 34, Orange, FontSize.Small);
        c.Text("シーメンス法", 310, 40, White, FontSize.Small);
        c.Text("11N", 310, 60, Yellow, FontSize.Normal);
        c.Text("99.999999999%", 304, 80, Yellow, FontSize.Small);
    }

    private static void W8Cz(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, MaterialSteps, 3);
        var pull = P(t, 0.3, 5);
        var len = (int)(80 * pull);
        // るつぼ
        c.Fill(120, 104, 140, 30, Silver);
        c.Fill(126, 106, 128, 24, Orange);
        c.Dither(126, 106, 128, 24, Yellow, 2);
        c.Text("融液 1414℃ 超", 150, 134, Orange, FontSize.Small);
        // 引き上げ (回転しながら)
        c.Fill(189, 24, 2, 104 - len - 24, White);
        var stripe = (int)(t * 8) % 6;
        c.Fill(170, 104 - len, 40, len, Silver);
        for (var y = 104 - len; y < 104; y += 6) c.Fill(170 + stripe * 6, y, 2, 3, White);
        c.Fill(180, 104 - len - 6, 20, 6, Silver);
        c.Text("↑ ゆっくり引き上げる", 230, 50, White, FontSize.Small);
        c.Text("→ 回しながら", 230, 64, White, FontSize.Small);
        SiChar(c, 40, 50, t);
        c.Text("直径 300mm", 280, 90, Yellow, FontSize.Small);
        c.Text("200〜300kg", 280, 102, Yellow, FontSize.Small);
    }

    private static void W8Slice(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, MaterialSteps, 4);
        c.Sprite("ingot", 20, 34, 6);
        // ワイヤーソー
        for (var k = 0; k < 10; k++)
        {
            var y = 40 + k * 7;
            c.Line(10, y, 90, y + (int)(Math.Sin(t * 10 + k) * 1), Yellow);
        }
        c.Text("ワイヤーソー", 14, 120, Yellow, FontSize.Small);
        // ウェハーが並ぶ → 磨かれて光る
        var n = Math.Min(6, (int)(t * 2));
        for (var k = 0; k < n; k++)
        {
            var bx = 120 + k * 42;
            c.Circle(bx + 16, 64, 16, Silver, true);
            if (k < n - 1) c.Circle(bx + 16, 64, 16, White);
            if (k == n - 1 && Blink(t, 3)) c.Line(bx + 6, 58, bx + 12, 52, White);
        }
        c.Text("削る → 磨く → 鏡のように", 120, 92, White, FontSize.Small);
        c.Text("300mm の厚さ 775µm (SEMI)", 120, 108, Yellow, FontSize.Small);
        c.Text("200mm は 725µm", 120, 120, Silver, FontSize.Small);
    }

    private static void W8Makers(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        ProcessBar(c, MaterialSteps, 5);
        (string Name, int Pct, int Color)[] shares = [("信越化学", 28, Red), ("SUMCO", 23, Orange), ("GlobalWafers", 15, Yellow), ("Siltronic", 12, Green), ("SK siltron", 11, Sky), ("その他", 11, Slate)];
        var acc = 0.0;
        for (var i = 0; i < shares.Length; i++)
        {
            var a0 = acc / 100 * Math.PI * 2;
            acc += shares[i].Pct * Ease(P(t, 0, 1.5));
            var a1 = acc / 100 * Math.PI * 2;
            for (var a = a0; a < a1; a += 0.02)
                c.Line(80, 80, 80 + (int)(Math.Cos(a - Math.PI / 2) * 46), 80 + (int)(Math.Sin(a - Math.PI / 2) * 46), shares[i].Color);
            c.Fill(150, 32 + i * 14, 8, 8, shares[i].Color);
            c.Text($"{shares[i].Name} 約 {shares[i].Pct}%", 162, 30 + i * 14, White, FontSize.Small);
        }
        c.Text("2025 年の出荷 12,973 百万平方インチ (SEMI)", 150, 120, Yellow, FontSize.Small);
        Tag(c, "シェアは報道で幅あり", 150, 134, false);
    }

    /*================================================================ ステージ 9 */

    private static readonly string[] FrontSteps = ["洗浄", "成膜", "露光", "エッチ", "注入", "CMP", "配線"];

    /// <summary>ウェハーの断面 (層を重ねていく)。</summary>
    private static void Section(PixelCanvas c, int x, int y, int w, IReadOnlyList<(int H, int Color)> layers)
    {
        c.Fill(x, y, w, 20, Lavender);
        c.Text("シリコン", x + 4, y + 6, Black, FontSize.Small);
        var yy = y;
        foreach (var (h, col) in layers)
        {
            yy -= h;
            c.Fill(x, yy, w, h, col);
        }
    }

    private static void F9Clean(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, White);
        ProcessBar(c, FrontSteps, 0);
        c.Fill(0, 30, PixelCanvas.W, 4, Silver);
        // 天井のレールを走る FOUP
        var p = Loop(t, 3) / 3;
        var fx = L(-30, 400, p);
        c.Fill(fx, 34, 26, 18, Orange);
        c.Fill(fx + 10, 52, 6, 6, Slate);
        for (var k = 0; k < 4; k++)
        {
            Block(c, 20 + k * 92, 80, 70, 56, "", Silver);
            c.Fill(30 + k * 92, 90, 50, 20, Navy);
            c.Text(k switch { 0 => "洗浄", 1 => "成膜", 2 => "露光", _ => "エッチ" }, 34 + k * 92, 116, Black, FontSize.Small);
        }
        c.Sprite("person", 330, 52, 2, false, "07");
        c.Text("FOUP (25 枚入り)", 120, 58, Brown, FontSize.Small);
        c.Text("防塵服", 320, 66, Slate, FontSize.Small);
    }

    private static void F9Film(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, FrontSteps, 1);
        var n = Math.Min(3, (int)(t * 1.2) + 1);
        (string Name, int H, int Color)[] films = [("熱酸化 SiO₂", 8, White), ("CVD (ガスで積む)", 10, Sky), ("ALD (原子 1 層ずつ)", 3, Yellow)];
        var layers = films.Take(n).Select(f => (f.H, f.Color)).ToList();
        Section(c, 30, 110, 200, layers);
        for (var i = 0; i < n; i++) c.Text(films[i].Name, 244, 40 + i * 20, films[i].Color, FontSize.Small);
        // ALD: 原子が 1 つずつ並ぶ
        if (n == 3)
            for (var k = 0; k < 20; k++)
                if (k < (int)((t - 1.6) * 12)) c.Fill(32 + k * 10, 110 - 21 - 4, 4, 3, Yellow);
        for (var k = 0; k < 8; k++)
        {
            var p = Loop(t + k * 0.2, 1.4) / 1.4;
            c.Fill(40 + k * 24, L(30, 80, p), 2, 2, Sky);
        }
        c.Text("ゲートの膜は原子数層ぶん", 244, 120, White, FontSize.Small);
    }

    private static void F9Litho(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, FrontSteps, 2);
        var euv = Loop(t, 6) > 3;
        // 光 → マスク → レンズ (鏡) → ウェハー
        var light = euv ? Lavender : Sky;
        c.Text(euv ? "EUV 13.5nm" : "ArF 液浸 193nm", 20, 30, light, FontSize.Normal);
        c.Fill(140, 30, 100, 8, Slate);
        for (var k = 0; k < 8; k++) if (k % 3 != 1) c.Fill(146 + k * 12, 30, 8, 8, Black);
        c.Text("マスク", 246, 30, Silver, FontSize.Small);
        for (var k = 0; k < 8; k++)
            if (k % 3 != 1)
                c.Line(150 + k * 12, 40, 180 + k * 3, 100, light, 2, (int)(t * 8));
        c.Fill(140, 104, 100, 6, Pink);
        c.Fill(140, 110, 100, 12, Lavender);
        c.Text("感光剤", 246, 104, Pink, FontSize.Small);
        for (var k = 0; k < 8; k++) if (k % 3 != 1) c.Fill(180 + k * 3, 104, 2, 6, Yellow);
        c.Text("縮小して焼き付ける", 20, 70, White, FontSize.Small);
        c.Text("EUV 1 回 = ArF 3 回分以上", 20, 128, Yellow, FontSize.Small);
    }

    private static void F9Euv(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, FrontSteps, 2);
        c.Fill(10, 26, 364, 116, Navy);
        c.Text("真空", 16, 30, Silver, FontSize.Small);
        // スズのしずく + レーザー
        var drop = Loop(t * 4, 1);
        c.Fill(40, 34 + (int)(drop * 60), 3, 3, Silver);
        if (drop > 0.5 && drop < 0.6)
        {
            c.Circle(41, 66, 8, Lavender, true);
            c.Circle(41, 66, 12, Pink);
        }
        c.Line(10, 66, 36, 66, Red);
        c.Text("レーザー", 10, 70, Red, FontSize.Small);
        c.Text("スズ", 50, 36, Silver, FontSize.Small);
        // 鏡でジグザグに運ぶ
        (int X, int Y)[] mirrors = [(80, 60), (140, 110), (200, 50), (260, 110), (320, 70)];
        var prev = (41, 66);
        foreach (var m in mirrors)
        {
            c.Line(prev.Item1, prev.Item2, m.X, m.Y, Lavender, 3, (int)(t * 10));
            c.Fill(m.X - 6, m.Y - 2, 12, 4, Silver);
            prev = (m.X, m.Y);
        }
        c.Fill(300, 126, 60, 6, Pink);
        c.Line(320, 70, 330, 126, Lavender, 3, (int)(t * 10));
        c.Text("鏡で運ぶ", 150, 80, White, FontSize.Small);
        c.Text("High-NA (NA 0.55): Intel 14A", 120, 128, Yellow, FontSize.Small);
    }

    private static void F9Etch(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var phase = (int)(t / 1.5) % 3;
        ProcessBar(c, FrontSteps, 3 + phase);
        c.Fill(40, 90, 300, 30, Lavender);
        c.Fill(40, 80, 300, 10, White);
        switch (phase)
        {
            case 0:
                for (var k = 0; k < 6; k++)
                {
                    var depth = (int)(P(t, 0, 1.4) * 10);
                    c.Fill(60 + k * 46, 80, 14, depth, Black);
                    c.Fill(62 + k * 46, 50 + (int)(Loop(t * 3 + k * 0.2, 1) * 26), 2, 4, Pink);
                }
                c.Text("エッチング: プラズマで削る", 40, 30, Pink, FontSize.Normal);
                break;
            case 1:
                for (var k = 0; k < 10; k++)
                {
                    var p = Loop(t * 2 + k * 0.1, 1);
                    c.Fill(50 + k * 30, L(30, 92, p), 2, 4, Orange);
                }
                for (var k = 0; k < 6; k++) c.Fill(56 + k * 50, 92, 20, 6, Sky);
                c.Text("イオン注入: n 型・p 型を作る", 40, 30, Orange, FontSize.Normal);
                break;
            default:
                var pos = (int)(Loop(t, 1) * 260);
                c.Fill(40 + pos, 60, 50, 16, Silver);
                c.Fill(40, 78, Math.Min(300, pos + 50), 2, Yellow);
                c.Text("CMP: 削って平らに磨く", 40, 30, Yellow, FontSize.Normal);
                break;
        }
        c.Text("→ また膜を作る (これを何百回もくり返す)", 40, 128, White, FontSize.Small);
    }

    private static void F9Wire(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, FrontSteps, 6);
        c.Fill(20, 126, 220, 14, Lavender);
        for (var k = 0; k < 8; k++) c.Fill(30 + k * 26, 120, 10, 6, Sky);
        var layers = Math.Min(13, (int)(t * 4));
        for (var i = 0; i < layers; i++)
        {
            var y = 116 - i * 7;
            var pitch = 6 + i;
            var thick = 2 + i / 4;
            for (var xx = 24 + i % 3; xx < 236; xx += pitch * 2) c.Fill(xx, y, pitch, thick, Orange);
            if (i % 2 == 0) for (var xx = 30; xx < 236; xx += pitch * 4) c.Fill(xx, y + thick, 2, 7 - thick, Yellow);
        }
        c.Text("下は細かく、上は太い", 250, 40, Orange, FontSize.Small);
        c.Text("銅の配線 15〜20 層", 250, 60, White, FontSize.Small);
        c.Text("(推定)", 250, 72, Silver, FontSize.Small);
        c.Text("工程 1,000 超", 250, 96, Yellow, FontSize.Small);
        c.Text("3〜6 か月", 250, 110, Yellow, FontSize.Small);
    }

    private static void F9Fabs(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, string Where, string Note)[] fabs =
        [
            ("TSMC", "台湾", "N2 (GAA) の量産 2025 年 4Q"),
            ("Samsung", "韓国", "SF2 の初製品 Exynos 2600"),
            ("Intel", "米国アリゾナ", "18A (Fab 52)・Panther Lake"),
            ("JASM", "熊本", "12〜28nm を 2024 年 12 月から"),
            ("Rapidus", "北海道", "2nm 試作 2025-07 → 量産 2027 目標"),
        ];
        for (var i = 0; i < fabs.Length; i++)
        {
            if (t < i * 0.4) break;
            var y = 20 + i * 22;
            c.Sprite("factory", 10, y, 1);
            c.Text($"{fabs[i].Name} ({fabs[i].Where})", 34, y, Yellow, FontSize.Small);
            c.Text(fabs[i].Note, 34, y + 10, White, FontSize.Small);
        }
        c.Window(250, 24, 126, 96, Black, Sky);
        c.Text("先端ファブ 1 棟", 258, 30, Sky, FontSize.Small);
        c.Text("200 億ドル超 (報道)", 258, 42, White, FontSize.Small);
        c.Text("EUV 装置 1 台", 258, 60, Sky, FontSize.Small);
        c.Text("約 1.8 億ドル (報道)", 258, 72, White, FontSize.Small);
        c.Text("N2 ウェハー 1 枚", 258, 90, Sky, FontSize.Small);
        c.Text("約 3 万ドル (報道)", 258, 102, White, FontSize.Small);
    }

    /*================================================================ ステージ 10 */

    private static readonly string[] BackSteps = ["テスト", "薄く", "切る", "つなぐ", "包む", "試験・選別"];

    private static void SmallWafer(PixelCanvas c, int cx, int cy, int r, WaferMap map, double t, int reveal)
    {
        c.Circle(cx, cy, r + 1, Silver, true);
        c.Circle(cx, cy, r, Slate, true);
        var scale = r / (map.DiameterMm / 2);
        var i = 0;
        foreach (var d in map.Dies)
        {
            var x0 = cx + (int)Math.Floor((d.X - d.W / 2) * scale);
            var y0 = cy + (int)Math.Floor((d.Y - d.H / 2) * scale);
            var w = Math.Max(1, (int)Math.Floor(d.W * scale) - 1);
            var h = Math.Max(1, (int)Math.Floor(d.H * scale) - 1);
            var shown = i++ < reveal;
            c.Fill(x0, y0, w, h, shown ? (d.Good ? Green : Red) : Lavender);
        }
    }

    private static void A10Probe(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, BackSteps, 0);
        var chip = Devices.Chips[0];
        var (_, _, map) = QuestFacts.Wafer(chip);
        var reveal = (int)(t * 120);
        SmallWafer(c, 100, 82, 56, map, t, reveal);
        // 針
        var cur = map.Dies[Math.Min(map.Dies.Count - 1, reveal)];
        var px = 100 + (int)(cur.X * 56 / 150);
        var py = 82 + (int)(cur.Y * 56 / 150);
        c.Line(px, py, px + 40, py - 50, Silver);
        c.Line(px + 2, py, px + 42, py - 50, Silver);
        c.Window(200, 30, 176, 90, Navy, Green);
        c.Text("プローブカードの針で", 208, 36, White, FontSize.Small);
        c.Text("全部のチップを試験", 208, 48, White, FontSize.Small);
        c.Text("■ 良品", 208, 70, Green, FontSize.Small);
        c.Text("■ 不良 → 地図に記録", 208, 82, Red, FontSize.Small);
        c.Text($"試験済み {Math.Min(reveal, map.Total)} / {map.Total}", 208, 100, Yellow, FontSize.Small);
    }

    private static void A10Yield(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var phone = Devices.Chips.First(ch => ch.Class == DeviceClass.Phone);
        var gpu = Devices.Chips.First(ch => ch.Name.StartsWith("AI GPU", StringComparison.Ordinal));
        var (_, _, pm) = QuestFacts.Wafer(phone);
        var (_, _, gm) = QuestFacts.Wafer(gpu);
        SmallWafer(c, 66, 90, 50, pm, t, (int)(t * 200));
        SmallWafer(c, 270, 90, 50, gm, t, (int)(t * 30));
        c.Text($"スマホ SoC 約 {phone.Area:0}mm²", 4, 16, Green, FontSize.Small);
        c.Text($"{x.P("y.phone.n")} 個・良品 {x.P("y.phone.y")}%", 4, 27, Green, FontSize.Small);
        c.Text($"AI GPU 約 {gpu.Area:0}mm²", 290, 16, Orange, FontSize.Small);
        c.Text($"{x.P("y.gpu.n")} 個・良品 {x.P("y.gpu.y")}%", 290, 27, Orange, FontSize.Small);
        c.Text("Y = e^(-面積×D0)", 128, 64, Yellow, FontSize.Small);
        Tag(c, "模型・推定", 136, 80, false);
    }

    private static void A10Dice(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, BackSteps, 2);
        // 裏から削る
        var thin = P(t, 0, 1.5);
        c.Fill(20, 60, 120, (int)(20 - thin * 14), Lavender);
        c.Text($"775µm → 薄く", 20, 90, White, FontSize.Small);
        var gx = (int)(Loop(t * 2, 1) * 120);
        c.Circle(20 + gx, 56, 6, Silver, true);
        // 刃で切る
        c.Fill(170, 50, 190, 40, Lavender);
        var cuts = Math.Min(8, (int)((t - 1) * 3));
        for (var k = 0; k < cuts; k++) c.Fill(170 + 22 + k * 22, 50, 2, 40, Black);
        if (cuts < 8 && t > 1)
        {
            var bx = 170 + 22 + Math.Max(0, cuts) * 22;
            c.Circle(bx, 46 + (int)(Loop(t * 6, 1) * 4), 10, Silver);
            c.Text("ダイヤの刃", bx - 20, 30, Silver, FontSize.Small);
        }
        c.Text("ステルス: レーザーで中に傷 → 広げて割る", 170, 104, Pink, FontSize.Small);
        for (var k = 0; k < 6; k++) c.Fill(176 + k * 30, 120, 2, 10, Pink);
    }

    private static void A10Bond(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, BackSteps, 3);
        c.Window(10, 28, 176, 112, Navy, Lavender);
        c.Text("ワイヤーボンド (マイコン)", 16, 32, Lavender, FontSize.Small);
        Block(c, 70, 70, 50, 34, "チップ", Silver);
        var wires = Math.Min(8, (int)(t * 3));
        for (var k = 0; k < wires; k++)
        {
            var sx = 74 + (k % 4) * 12;
            var top = k < 4;
            var ey = top ? 50 : 124;
            var sy = top ? 72 : 102;
            c.Line(sx, sy, sx - 4, (sy + ey) / 2 - (top ? 6 : -6), Yellow);
            c.Line(sx - 4, (sy + ey) / 2 - (top ? 6 : -6), sx - 8, ey, Yellow);
            c.Fill(sx - 10, ey - 1, 6, 3, Silver);
        }
        c.Window(198, 28, 176, 112, Navy, Sky);
        c.Text("フリップチップ (CPU・SoC)", 204, 32, Sky, FontSize.Small);
        var drop = (int)((1 - P(t, 0.5, 1.5)) * 30);
        Block(c, 236, 60 - drop, 100, 20, "裏返したチップ", Silver);
        for (var k = 0; k < 10; k++) c.Circle(242 + k * 10, 84 - drop, 2, Yellow, true);
        c.Fill(222, 92, 128, 14, Forest);
        c.Text("基板 (ABF)", 260, 108, Green, FontSize.Small);
    }

    private static void A10Adv(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, BackSteps, 4);
        (string Name, string Who, int Color)[] kinds = [("CoWoS", "AI GPU + HBM", Orange), ("InFO-PoP", "スマホ SoC", Green), ("Foveros", "PC の CPU", Sky)];
        for (var i = 0; i < 3; i++)
        {
            var bx = 10 + i * 124;
            c.Window(bx, 28, 118, 112, Navy, kinds[i].Color);
            c.Text(kinds[i].Name, bx + 6, 32, kinds[i].Color, FontSize.Small);
            c.Text(kinds[i].Who, bx + 6, 126, Silver, FontSize.Small);
            var cx = bx + 59;
            switch (i)
            {
                case 0:
                    c.Fill(bx + 8, 100, 102, 8, Forest);
                    c.Fill(bx + 12, 92, 94, 8, Slate);
                    Block(c, cx - 18, 66, 36, 26, "GPU", Silver);
                    for (var k = 0; k < 2; k++)
                    {
                        for (var s = 0; s < 6; s++) c.Fill(bx + 14 + k * 74, 86 - s * 4, 16, 3, s % 2 == 0 ? Lavender : Pink);
                    }
                    c.Text("中継層", bx + 14, 112, Slate, FontSize.Small);
                    break;
                case 1:
                    c.Fill(bx + 8, 100, 102, 8, Forest);
                    Block(c, cx - 30, 80, 60, 18, "SoC", Silver);
                    Block(c, cx - 30, 56 - (int)((1 - P(t, 0.4, 1)) * 16), 60, 18, "DRAM", Sky);
                    break;
                default:
                    c.Fill(bx + 8, 100, 102, 8, Forest);
                    Block(c, cx - 40, 84, 80, 14, "土台のタイル", Slate);
                    for (var k = 0; k < 3; k++) Block(c, cx - 38 + k * 26, 64, 22, 18, "", k == 0 ? Sky : k == 1 ? Green : Pink);
                    break;
            }
        }
    }

    private static void A10Bin(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, BackSteps, 5);
        Block(c, 8, 44, 84, 50, "高温・高電圧", Red);
        c.Text("バーンイン", 20, 98, Orange, FontSize.Small);
        (string Name, int Color)[] bins = [("上位 (速い)", Yellow), ("中位", Green), ("下位", Sky), ("不良", Red)];
        for (var i = 0; i < bins.Length; i++)
        {
            var bx = 140 + i * 60;
            c.Fill(bx, 100, 50, 30, Slate);
            c.Text(bins[i].Name, bx, 132, bins[i].Color, FontSize.Small);
        }
        for (var k = 0; k < 8; k++)
        {
            var p = Loop(t + k * 0.45, 3.6) / 3.6;
            var bin = (k * 7 + 3) % 4;
            var tx = 140 + bin * 60 + 20;
            var cx = p < 0.4 ? L(92, 116, p / 0.4) : L(116, tx, (p - 0.4) / 0.6);
            var cy = p < 0.4 ? 70 : L(70, 104, (p - 0.4) / 0.6);
            c.Sprite("chip", cx - 6, cy - 6, 1);
            if (p > 0.95) c.Fill(tx - 4, 116, 10, 4, bins[bin].Color);
        }
        c.Text("同じウェハーから、別の型番が生まれる", 120, 28, White, FontSize.Small);
    }
}
