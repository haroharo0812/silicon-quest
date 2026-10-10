using SiliconQuest.App.Engine;
using SiliconQuest.Core.Knowledge;
using static SiliconQuest.Core.Pixel.Palette;

namespace SiliconQuest.App.Art;

/// <summary>ステージ 11〜12 (基板の工場・実装・出荷)。</summary>
public static partial class StageArt
{
    private static readonly string[] PcbSteps = ["材料", "内層", "積層", "穴・めっき", "仕上げ", "実装", "検査"];

    /*================================================================ ステージ 11 */

    private static void M11Ccl(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, PcbSteps, 0);
        var press = P(t, 0.4, 1.2);
        // ガラス布 + 樹脂 → 銅箔ではさむ
        var gap = (int)((1 - press) * 20);
        c.Fill(60, 50 - gap, 200, 4, Orange);
        for (var k = 0; k < 40; k++) c.Fill(60 + k * 5, 60, 3, 16, (k % 2 == 0) ? White : Silver);
        c.Dither(60, 60, 200, 16, Yellow, 1);
        c.Fill(60, 82 + gap, 200, 4, Orange);
        c.Text("銅箔 (1oz ≈ 35µm)", 270, 46, Orange, FontSize.Small);
        c.Text("ガラス布 + 樹脂", 270, 64, White, FontSize.Small);
        c.Text("銅箔", 270, 84, Orange, FontSize.Small);
        c.Text("銅張積層板 (CCL)", 60, 110, Yellow, FontSize.Normal);
        c.Text("FR-4: ガラスエポキシ。速い信号には低損失の樹脂", 20, 128, Silver, FontSize.Small);
    }

    private static void M11Inner(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, PcbSteps, 1);
        var phase = (int)(t / 1.4) % 4;
        string[] names = ["感光フィルムを貼る", "模様を光で焼く", "要らない銅を溶かす", "AOI (カメラで検査)"];
        c.Text(names[phase], 20, 30, Yellow, FontSize.Normal);
        c.Fill(40, 70, 300, 30, Forest);
        if (phase <= 2) c.Fill(40, 64, 300, 6, Orange);
        if (phase == 0) c.Fill(40, 60, (int)(300 * Loop(t, 1.4) / 1.4), 4, Sky);
        if (phase == 1)
        {
            c.Fill(40, 60, 300, 4, Sky);
            for (var k = 0; k < 10; k++) c.Line(56 + k * 28, 40, 56 + k * 28, 60, Lavender, 2, (int)(t * 8));
        }
        if (phase >= 2)
            for (var k = 0; k < 10; k++) c.Fill(50 + k * 29, 64, 14, 6, Orange);
        if (phase == 3)
        {
            var cx = 40 + (int)(Loop(t, 1.4) / 1.4 * 280);
            c.Rect(cx, 56, 24, 20, Yellow);
            c.Text("断線・ショートなし", 140, 112, Green, FontSize.Small);
        }
    }

    private static void M11Press(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, PcbSteps, 2);
        var press = Ease(P(t, 0.3, 1.5));
        var top = L(26, 52, press);
        c.Fill(60, top, 260, 10, Slate);
        c.Fill(60, 118, 260, 10, Slate);
        var stackTop = top + 10;
        var h = 118 - stackTop;
        for (var i = 0; i < 6; i++)
        {
            var y = stackTop + i * h / 6;
            c.Fill(70, y, 240, Math.Max(1, h / 12), i % 2 == 0 ? Orange : Forest);
            c.Fill(70, y + h / 12, 240, Math.Max(1, h / 12), i % 2 == 0 ? Yellow : Forest);
        }
        if (press > 0.9) c.Text("180〜200℃・1〜2 時間・真空", 100, 132, Orange, FontSize.Small);
        c.Text("プリプレグ", 324, 70, Yellow, FontSize.Small);
        c.Text("内層", 324, 84, Orange, FontSize.Small);
    }

    private static void M11Drill(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var phase = (int)(t / 1.6) % 3;
        ProcessBar(c, PcbSteps, phase == 2 ? 4 : 3);
        c.Fill(40, 70, 300, 36, Forest);
        for (var k = 0; k < 6; k++) c.Fill(40, 74 + k * 6, 300, 1, Orange);
        var holes = phase == 0 ? Math.Min(8, (int)(Loop(t, 1.6) * 6)) : 8;
        for (var k = 0; k < holes; k++)
        {
            c.Fill(56 + k * 36, 70, 6, 36, Black);
            if (phase >= 1) { c.Fill(56 + k * 36, 70, 1, 36, Orange); c.Fill(61 + k * 36, 70, 1, 36, Orange); }
        }
        if (phase == 0)
        {
            var dx = 56 + holes * 36;
            c.Fill(dx + 1, 30 + (int)(Loop(t * 5, 1) * 30), 4, 30, Silver);
            c.Text("ドリル (毎分数万〜20 万回転)", 40, 30, White, FontSize.Small);
        }
        else if (phase == 1) c.Text("穴の壁に銅をめっき → 層がつながる", 40, 30, Orange, FontSize.Small);
        else
        {
            c.Fill(40, 64, 300, 6, Green);
            c.Text("ソルダーレジスト (緑)", 40, 30, Green, FontSize.Small);
            c.Text("R12  C7  U3", 140, 52, White, FontSize.Small);
            c.Text("シルク (白い文字) → 金めっき (ENIG) など", 40, 116, Yellow, FontSize.Small);
        }
    }

    private static void M11Smt(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var phase = (int)(t / 1.5) % 3;
        ProcessBar(c, PcbSteps, 5);
        c.Fill(20, 96, 344, 14, Green);
        // はんだ印刷
        for (var k = 0; k < 10; k++) c.Fill(34 + k * 33, 92, 12, 4, phase == 0 && 34 + k * 33 > (int)(Loop(t, 1.5) / 1.5 * 360) ? Green : Silver);
        if (phase == 0)
        {
            var sx = 20 + (int)(Loop(t, 1.5) / 1.5 * 340);
            c.Fill(sx, 70, 6, 22, Slate);
            c.Text("はんだペースト印刷 (SAC305)", 20, 30, Silver, FontSize.Small);
        }
        if (phase >= 1)
        {
            var placed = phase == 1 ? (int)(Loop(t, 1.5) / 1.5 * 10) : 10;
            for (var k = 0; k < placed; k++) c.Fill(32 + k * 33, 86, 16, 6, k % 3 == 0 ? Black : Brown);
            if (phase == 1)
            {
                var hx = 32 + placed * 33;
                c.Fill(hx + 6, 40, 4, 40, Silver);
                c.Fill(hx, 34, 16, 8, Slate);
                c.Text("マウンター: 1 時間に十数万個", 20, 30, Yellow, FontSize.Small);
            }
        }
        if (phase == 2)
        {
            c.Fill(20, 40, 344, 40, Red);
            c.Dither(20, 40, 344, 40, Orange, 2);
            c.Text("リフロー炉 ピーク 240〜250℃", 30, 52, White, FontSize.Normal);
        }
        c.Text("部品の最小は 0201mm (0.25×0.125mm)", 20, 128, Silver, FontSize.Small);
    }

    private static void M11Inspect(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        ProcessBar(c, PcbSteps, 6);
        Motherboard(c, 14, 28, 150, 104, t, (int)(t * 2) % 9);
        string[] steps = ["AOI (カメラ)", "X 線 (BGA の下)", "ICT (電気の試験)", "BIOS を書き込む", "電源を入れて機能試験", "梱包 (防湿袋)"];
        var n = Math.Min(steps.Length, (int)(t * 1.4) + 1);
        for (var i = 0; i < n; i++)
        {
            Check(c, 180, 32 + i * 18);
            c.Text(steps[i], 194, 30 + i * 18, i == n - 1 ? Yellow : White, FontSize.Small);
        }
        if (n >= 2)
        {
            c.Window(300, 80, 76, 56, Black, Slate);
            for (var k = 0; k < 16; k++) c.Circle(310 + k % 4 * 14, 90 + k / 4 * 11, 3, k == 6 ? Red : Silver, true);
            c.Text("X 線", 306, 82, Silver, FontSize.Small);
        }
    }

    private static void M11Four(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, string Sprite, string Point, int Count)[] rows =
        [
            ("PC", "pc", "BIOS を書いて箱へ", 2000), ("スマホ", "phone", "0201mm・RF 校正", 1500),
            ("サーバー", "server", "高温で長時間試験・ラックで出荷", 4000), ("マイコン", "mcu", "2 層・数十〜数百点", 100),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 22 + i * 30;
            c.Sprite(rows[i].Sprite, 10, y, rows[i].Sprite == "server" ? 1 : 2);
            c.Text(rows[i].Name, 46, y + 2, Yellow, FontSize.Small);
            c.Text(rows[i].Point, 46, y + 14, White, FontSize.Small);
            var w = (int)(Math.Log10(rows[i].Count) * 22 * Ease(P(t, i * 0.3, 0.8)));
            c.Fill(240, y + 6, w, 8, Green);
            c.Text($"約 {rows[i].Count:N0} 点", 244 + w, y + 4, Silver, FontSize.Small);
        }
        Tag(c, "部品点数は推定 (長さは対数)", 240, 134, false);
    }

    /*================================================================ ステージ 12 */

    /// <summary>工程表 (ガント図) を小さく描く。</summary>
    private static void Gantt(PixelCanvas c, DeviceClass dev, int x, int y, int w, int laneH, double t)
    {
        var plan = SupplyChain.Schedule(dev);
        var total = plan.Max(p => p.End);
        var drawn = Math.Min(total, (int)(t * 150));
        var rows = new int[4];
        for (var lane = 0; lane < 4; lane++) c.Fill(x, y + lane * laneH, w, laneH - 1, lane % 2 == 0 ? Black : Navy);
        foreach (var s in plan)
        {
            var lane = s.Step.Lane;
            var yy = y + lane * laneH + 1 + rows[lane]++ % 2 * (laneH / 2);
            var sx = x + (int)(w * s.Start / (double)total);
            var ex = x + (int)(w * Math.Min(s.End, drawn) / (double)total);
            if (ex <= sx) continue;
            var col = lane switch { 0 => Lavender, 1 => Sky, 2 => Green, _ => Orange };
            c.Fill(sx, yy, Math.Max(2, ex - sx), laneH / 2 - 1, col);
            if (laneH >= 20) c.Text(PixelCanvas.Ellipsis(s.Step.Name, Math.Max(0, ex - sx - 2), FontSize.Small), sx + 1, yy - 1, Black, FontSize.Small);
        }
    }

    private static void X12Flow(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var devs = Devices.All;
        var max = devs.Max(d => SupplyChain.TotalDays(d.Class));
        for (var i = 0; i < devs.Count; i++)
        {
            var y = 18 + i * 28;
            var total = SupplyChain.TotalDays(devs[i].Class);
            var w = (int)(250.0 * total / max);
            c.Text(devs[i].Short, 6, y + 6, Yellow, FontSize.Small);
            Gantt(c, devs[i].Class, 56, y, w, 7, t);
            c.Text($"{total} 日", 60 + w, y + 8, White, FontSize.Small);
        }
        c.Text("材料 / チップ / 基板・部品 / 組立・出荷 (日数は推定)", 110, 134, Silver, FontSize.Small);
    }

    private static void ShipStory(PixelCanvas c, double t, DeviceClass dev, string[] stops, string vehicle)
    {
        Bg(c, Navy);
        c.Fill(0, 100, PixelCanvas.W, 46, Navy);
        c.Dither(0, 100, PixelCanvas.W, 46, Sky, 1);
        for (var i = 0; i < stops.Length; i++)
        {
            var sx = 16 + i * (352 / Math.Max(1, stops.Length - 1));
            c.Sprite("factory", sx - 8, 64, 1);
            var label = PixelCanvas.Ellipsis(stops[i], 2 * 352 / Math.Max(1, stops.Length - 1) - 10, FontSize.Small);
            var lw = PixelCanvas.Measure(label, FontSize.Small);
            c.Text(label, Math.Clamp(sx - lw / 2, 2, 382 - lw), 80 + (i % 2) * 10, White, FontSize.Small);
            if (i + 1 < stops.Length) c.Line(sx + 8, 72, sx + 352 / Math.Max(1, stops.Length - 1) - 8, 72, Silver, 3, (int)(t * 6));
        }
        var p = Loop(t, 6) / 6;
        var vx = L(10, 340, p);
        c.Sprite(vehicle, vx, vehicle == "ship" ? 108 : 48, vehicle == "ship" ? 2 : 1);
        Gantt(c, dev, 10, 20, 364, 9, t);
    }

    private static void X12Pc(PixelCanvas c, double t, ArtContext x) =>
        ShipStory(c, t, DeviceClass.Pc, ["ウェハー (日本)", "18A (米国)", "パッケージ (東南アジア)", "基板・実装 (台湾・中国)", "PC 組立", "店へ"], "ship");

    private static void X12Phone(PixelCanvas c, double t, ArtContext x) =>
        ShipStory(c, t, DeviceClass.Phone, ["ウェハー (日本)", "N3P (台湾)", "DRAM (韓国など)", "InFO (台湾)", "EMS (中国・インド)", "空輸"], "truck");

    private static void X12Server(PixelCanvas c, double t, ArtContext x) =>
        ShipStory(c, t, DeviceClass.Server, ["ウェハー", "4NP (台湾)", "HBM (韓国)", "CoWoS (台湾)", "ODM 実装", "ラック試験・出荷"], "truck");

    private static void X12Mcu(PixelCanvas c, double t, ArtContext x) =>
        ShipStory(c, t, DeviceClass.Embedded, ["ウェハー 200mm", "40nm の工場", "QFN (東南アジア)", "代理店の棚", "2 層の基板", "家電へ"], "truck");

    private static void X12Recap(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        string[] path = ["電子", "トランジスタ", "メモリ・時計", "基板", "電源", "信号", "起動", "砂", "前工程", "後工程", "基板工場", "出荷"];
        for (var i = 0; i < path.Length; i++)
        {
            var col = i < 3 ? Lavender : i < 7 ? Green : i < 10 ? Sky : i < 11 ? Orange : Pink;
            var bx = 6 + i % 4 * 94;
            var by = 20 + i / 4 * 26;
            var lit = t > i * 0.2;
            Block(c, bx, by, 88, 20, path[i], lit ? col : Slate, Black);
            if (i % 4 != 3) c.Arrow(bx + 88, by + 10, bx + 93, by + 10, lit ? Yellow : Slate);
        }
        SiChar(c, 40, 106, t);
        Pico(c, 120, 106, t);
        c.Sprite("hakase", 190, 106 + Bob(t, 1), 2);
        c.Sprite("chip", 270, 112, 2);
        c.Sprite("phone", 310, 108, 2);
        c.Sprite("server", 344, 118, 2);
        if (Blink(t, 1)) c.Text("L で実験室へ", 280, 96, Yellow, FontSize.Small);
    }
}
