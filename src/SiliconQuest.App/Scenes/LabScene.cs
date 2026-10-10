using SiliconQuest.App.Engine;
using SiliconQuest.Core.Content;
using SiliconQuest.Core.Knowledge;
using SiliconQuest.Core.Lab;
using SiliconQuest.Core.Sim;
using static SiliconQuest.Core.Pixel.Palette;

namespace SiliconQuest.App.Scenes;

/// <summary>
/// 実験室。トランジスタ・歩留まり・電源・信号の模型を自分で動かし、4 種の機器の工程表と、この PC の実測を見る。
/// 模型の値は「傾向をつかむための計算」で、実物の測定値ではない。この PC タブだけは実測 (読めなければ控え)。
/// </summary>
public sealed class LabScene : Scene
{
    public static readonly string[] Tabs = ["トランジスタ", "歩留まり", "電源", "信号", "工程表", "この PC", "4 種の機器"];

    public static readonly string[] PcSections = ["ボード・BIOS", "CPU", "メモリ", "スロット", "PCI デバイス"];

    private static readonly double[] Temps = [27, 85, 125];

    private readonly Func<Scene> _back;
    private readonly int[] _sel = new int[7];
    private string _status;

    public int Tab { get; set; }

    /// <summary>トランジスタ: ゲート電圧 (Vdd に対する割合 0〜1)。</summary>
    public double GateRatio { get; set; } = 0.5;

    /// <summary>トランジスタ: 温度の段 (27 / 85 / 125℃)。</summary>
    public int TempIndex { get; set; }

    /// <summary>歩留まり: 欠陥密度 D0 (個/cm²)。チップを選ぶとその標準値に戻る。</summary>
    public double D0 { get; set; }

    /// <summary>電源: 負荷の電流 (最大に対する割合)。</summary>
    public double LoadRatio { get; set; }

    public bool Shedding { get; set; }

    /// <summary>信号: 配線の長さ (inch) と材料。</summary>
    public int Inches { get; set; } = 10;

    public int MaterialIndex { get; set; }

    private WaferMap? _map;
    private (int Chip, double D0) _mapKey = (-1, -1);

    public LabScene(Game game, Func<Scene> back) : base(game)
    {
        _back = back;
        _status = "←→ でタブ、↑↓ で選ぶ、Q / E で値を変える。模型の計算です (この PC タブだけ実測)。";
        D0 = Devices.Chips[0].D0;
        LoadRatio = Power.TypicalLoad(Power.Presets[0]) / Power.Presets[0].MaxCurrent;
    }

    private int Count => Tab switch
    {
        0 => Mosfet.Presets.Count,
        1 => Devices.Chips.Count,
        2 => Power.Presets.Count,
        3 => Channel.Links.Count,
        4 => Devices.All.Count,
        5 => PcSections.Length,
        _ => Devices.All.Count,
    };

    public int Selected => _sel[Tab];

    public void Select(int i)
    {
        _sel[Tab] = Math.Clamp(i, 0, Math.Max(0, Count - 1));
        if (Tab == 1) D0 = Devices.Chips[Selected].D0;
        if (Tab == 2) LoadRatio = Power.TypicalLoad(Power.Presets[Selected]) / Power.Presets[Selected].MaxCurrent;
    }

    public MosParams Mos => Mosfet.Presets[_sel[0]];
    public double Temp => Temps[TempIndex];
    public ChipSpec Chip => Devices.Chips[_sel[1]];
    public Regulator Reg => Power.Presets[_sel[2]];
    public Link Link => Channel.Links[_sel[3]];
    public BoardMaterial Material => Channel.Materials[MaterialIndex];

    public WaferMap Map()
    {
        if (_map is null || _mapKey != (_sel[1], D0))
        {
            _map = Yield.Map(Chip.WaferMm, Chip.DieW, Chip.DieH, D0);
            _mapKey = (_sel[1], D0);
        }
        return _map;
    }

    public RegulatorResult PowerResult() => Power.Compute(Reg, Reg.MaxCurrent * LoadRatio, Shedding);

    public ChannelResult ChannelResult() => Channel.Compute(Link, Material);

    /// <summary>値を 1 段変える (Q で -1、E で +1)。</summary>
    public void Adjust(int dir)
    {
        switch (Tab)
        {
            case 0:
                GateRatio = Math.Clamp(Math.Round(GateRatio + dir * 0.05, 2), 0, 1);
                break;
            case 1:
                D0 = Math.Clamp(Math.Round(D0 + dir * (D0 < 0.1 || (D0 == 0.1 && dir < 0) ? 0.01 : 0.05), 2), 0.01, 1.0);
                break;
            case 2:
                LoadRatio = Math.Clamp(Math.Round(LoadRatio + dir * 0.05, 2), 0.01, 1.2);
                break;
            case 3:
                Inches = Math.Clamp(Inches + dir, 1, 40);
                break;
        }
    }

    /// <summary>この PC を調べ直す。</summary>
    public void Remeasure()
    {
        if (Game.Headless)
        {
            _status = "自動撮影・テスト中は調べ直しません (控えのまま)。";
            return;
        }
        Game.Remeasure();
        _status = Game.Pc.FromThisPc ? $"この PC を調べ直しました ({Game.Pc.TakenAt})。" : "調べられなかったので、控えを表示しています。";
        Game.Sfx.Play(Sound.Correct);
    }

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        Ui.Hud(c, "実験室", Tab == 5 ? (Game.Pc.FromThisPc ? "この PC の実測" : "控え (作者の PC)") : Tab == 6 ? "公開情報と推定" : "模型の計算", Pink);
        var tx = 4;
        for (var i = 0; i < Tabs.Length; i++)
        {
            var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 10;
            c.Fill(tx, 16, w, 12, i == Tab ? Yellow : Slate);
            c.Text(Tabs[i], tx + 5, 17, Black, FontSize.Small);
            tx += w + 2;
        }
        switch (Tab)
        {
            case 0: DrawMos(c); break;
            case 1: DrawYield(c); break;
            case 2: DrawPower(c); break;
            case 3: DrawSignal(c); break;
            case 4: DrawSchedule(c); break;
            case 5: DrawPc(c); break;
            default: DrawDevices(c); break;
        }
        c.Window(2, 150, 380, 64, Navy, Pink);
        var st = PixelCanvas.Wrap(_status, 362, FontSize.Small);
        for (var i = 0; i < st.Count && i < 2; i++) c.Text(st[i], 10, 155 + i * 11, White, FontSize.Small);
        c.Text(Help(), 10, 182, Yellow, FontSize.Small);
        c.Text("←→ タブ  ↑↓ 選ぶ  Q/E 値を変える  Esc もどる", 10, 196, Silver, FontSize.Small);
    }

    private string Help() => Tab switch
    {
        0 => $"Q/E: ゲート電圧  T: 温度 {Temp:0}℃",
        1 => $"Q/E: 欠陥密度 D0 = {D0:0.00} 個/cm²",
        2 => $"Q/E: 負荷の電流  S: 相を減らす {(Shedding ? "ON" : "OFF")}",
        3 => $"Q/E: 配線の長さ {Inches} inch  M: 材料を替える",
        4 => "材料 → チップ → 基板 → 組立・出荷 (日数は推定)",
        5 => "R: この PC を調べ直す (読むだけ・管理者権限なし)",
        _ => "2026-10 時点の代表的な姿 (部品点数は推定)",
    };

    private void List(PixelCanvas c, IReadOnlyList<(string Text, int Color)> items, int width = 100)
    {
        c.Window(2, 30, width, 118, Black, Silver);
        for (var i = 0; i < items.Count && i < 10; i++)
        {
            var y = 34 + i * 11;
            if (i == Selected) c.Fill(4, y - 1, width - 4, 11, Plum);
            c.Text(PixelCanvas.Ellipsis(items[i].Text, width - 10, FontSize.Small), 7, y, i == Selected ? Yellow : items[i].Color, FontSize.Small);
        }
    }

    /// <summary>折れ線グラフ。logY なら縦軸は対数。</summary>
    private static void Plot(PixelCanvas c, int x, int y, int w, int h, Func<double, double> f, double x0, double x1, double y0, double y1, int color, bool logY = false)
    {
        int? px = null, py = null;
        for (var i = 0; i <= w; i += 2)
        {
            var xv = x0 + (x1 - x0) * i / w;
            var v = f(xv);
            double r;
            if (logY) r = (Math.Log10(Math.Max(v, 1e-30)) - Math.Log10(y0)) / (Math.Log10(y1) - Math.Log10(y0));
            else r = (v - y0) / (y1 - y0);
            var yy = y + h - (int)Math.Round(Math.Clamp(r, 0, 1) * h);
            if (px is not null) c.Line(px.Value, py!.Value, x + i, yy, color);
            px = x + i;
            py = yy;
        }
    }

    private static void Frame(PixelCanvas c, int x, int y, int w, int h, string title)
    {
        c.Fill(x, y, w, h, Black);
        c.Rect(x, y, w, h, Slate);
        c.Text(title, x + 2, y + 1, Silver, FontSize.Small);
    }

    /*---------------------------------------------------------------- トランジスタ */

    private void DrawMos(PixelCanvas c)
    {
        List(c, Mosfet.Presets.Select(p => (p.Name, White)).ToList(), 104);
        var p = Mos;
        var t = Temp;
        var vg = p.Vdd * GateRatio;

        // 左のグラフ: ゲート電圧と電流 (対数)
        Frame(c, 108, 30, 136, 72, "Id-Vg (対数)");
        var ioff = Mosfet.Ioff(p, t);
        var ion = Mosfet.Ion(p, t);
        Plot(c, 112, 42, 128, 56, v => Mosfet.Id(p, v, p.Vdd, t), 0, p.Vdd, 1e-12, 1e-3, Green, true);
        Plot(c, 112, 42, 128, 56, v => Mosfet.Id(p, v, p.Vdd, 27), 0, p.Vdd, 1e-12, 1e-3, Forest, true);
        var mx = 112 + (int)(128 * GateRatio);
        c.Line(mx, 42, mx, 98, Yellow, 2);
        var vthX = 112 + (int)(128 * Math.Clamp(Mosfet.VthAt(p, t) / p.Vdd, 0, 1));
        c.Text("Vth", vthX - 6, 90, Orange, FontSize.Small);

        // 右のグラフ: インバーターの入出力
        Frame(c, 248, 30, 134, 72, "インバーター 入力→出力");
        Plot(c, 252, 42, 126, 56, v => Mosfet.InverterOut(p, v, p.Vdd, t), 0, p.Vdd, 0, p.Vdd, Sky);
        var outV = Mosfet.InverterOut(p, vg, p.Vdd, t);
        var ox = 252 + (int)(126 * GateRatio);
        var oy = 42 + 56 - (int)(56 * outV / p.Vdd);
        c.Circle(ox, oy, 2, Yellow, true);

        var id = Mosfet.Id(p, vg, p.Vdd, t);
        c.Text($"Vdd {p.Vdd:0.00}V  Vth {Mosfet.VthAt(p, t):0.000}V  {t:0}℃", 108, 106, White, FontSize.Small);
        c.Text($"ゲート {vg:0.00}V → 電流 {Amp(id)}  出力 {outV:0.00}V", 108, 117, Yellow, FontSize.Small);
        c.Text($"オン {Amp(ion)} / オフ {Amp(ioff)} = {ion / ioff:N0} 倍", 108, 128, Green, FontSize.Small);
        c.Text($"{Mosfet.SubthresholdSwing(p, t):0}mV/桁  1 段の遅れ {Mosfet.GateDelay(p, 1e-15, t) * 1e12:0.0}ps (1fF)", 108, 139, Silver, FontSize.Small);
    }

    private static string Amp(double a) => a switch
    {
        >= 1e-3 => $"{a * 1e3:0.00}mA",
        >= 1e-6 => $"{a * 1e6:0.0}µA",
        >= 1e-9 => $"{a * 1e9:0.0}nA",
        _ => $"{a * 1e12:0.00}pA",
    };

    /*---------------------------------------------------------------- 歩留まり */

    private void DrawYield(PixelCanvas c)
    {
        List(c, Devices.Chips.Select(x => (x.Name, White)).ToList(), 118);
        var chip = Chip;
        var map = Map();
        const int cx = 184, cy = 89;
        const double scale = 56.0 / 150;   // 300mm を半径 56 ドットに
        var r = (int)(chip.WaferMm / 2 * scale);
        c.Circle(cx, cy, r + 1, Silver, true);
        c.Circle(cx, cy, r, Slate, true);
        foreach (var d in map.Dies)
        {
            var x0 = cx + (int)Math.Floor((d.X - d.W / 2) * scale);
            var y0 = cy + (int)Math.Floor((d.Y - d.H / 2) * scale);
            var w = Math.Max(1, (int)Math.Floor(d.W * scale) - (d.W * scale >= 3 ? 1 : 0));
            var h = Math.Max(1, (int)Math.Floor(d.H * scale) - (d.H * scale >= 3 ? 1 : 0));
            c.Fill(x0, y0, w, h, d.Good ? Green : Red);
        }
        c.Label($"{chip.WaferMm:0}mm", 124, 32, Black, Silver);

        var dpw = map.Total;
        var poisson = Yield.Poisson(chip.Area, D0);
        var murphy = Yield.Murphy(chip.Area, D0);
        var x = 250;
        c.Text($"{chip.Node}  {chip.DieW:0.#}×{chip.DieH:0.#}mm = {chip.Area:0}mm²", x, 32, Yellow, FontSize.Small);
        c.Text($"1 枚のダイ {dpw:N0} 個 (式 {Yield.DiesPerWaferFormula(chip.WaferMm, chip.Area):N0})", x, 44, White, FontSize.Small);
        c.Text($"D0 {D0:0.00} 個/cm²", x, 56, White, FontSize.Small);
        c.Text($"ポアソン {poisson * 100:0.0}%", x, 68, Green, FontSize.Small);
        c.Text($"マーフィー {murphy * 100:0.0}%", x, 79, Green, FontSize.Small);
        c.Text($"この絵 {map.Good:N0} 個 = {map.Yield * 100:0.0}%", x, 90, Sky, FontSize.Small);
        var cost = Yield.CostPerGoodDie(chip.WaferPriceUsd, dpw, poisson);
        c.Text($"ウェハー ${chip.WaferPriceUsd:N0}", x, 103, Silver, FontSize.Small);
        c.Text($"良品 1 個 ${cost:N0}", x, 114, Orange, FontSize.Small);
        c.Label(Devices.CertaintyText(chip.Certainty), x + 2, 127, Black, chip.Certainty == Certainty.Reported ? Yellow : Lavender);
        c.Text(PixelCanvas.Ellipsis(chip.Note, 380 - x - 40, FontSize.Small), x + 34, 127, Silver, FontSize.Small);
        c.Text($"{Devices.Name(chip.Class)}", x, 139, Pink, FontSize.Small);
    }

    /*---------------------------------------------------------------- 電源 */

    private void DrawPower(PixelCanvas c)
    {
        List(c, Power.Presets.Select(p => (p.Name, White)).ToList(), 118);
        var r = PowerResult();
        var reg = r.Reg;
        var x = 124;
        c.Text($"{reg.Vin:0.##}V → {reg.Vout:0.00}V  負荷 {r.Load:0.##}A (最大 {reg.MaxCurrent:N0}A)", x, 32, Yellow, FontSize.Small);
        if (reg.Kind == RegulatorKind.Ldo)
        {
            Frame(c, x, 44, 256, 60, "LDO: 余った電圧を熱にする");
            var hv = (int)(46 * reg.Vout / reg.Vin);
            c.Fill(x + 20, 96 - 46, 30, 46, Slate);
            c.Fill(x + 20, 96 - hv, 30, hv, Green);
            c.Fill(x + 20, 96 - 46, 30, 46 - hv, Red);
            c.Text($"{reg.Vin:0.0}V", x + 54, 52, Red, FontSize.Small);
            c.Text($"{reg.Vout:0.0}V", x + 54, 86, Green, FontSize.Small);
            var flick = (int)(Time * 8) % 3;
            for (var i = 0; i < 4; i++) c.Fill(x + 120 + i * 14, 70 - (i + flick) % 3 * 3, 6, 10, Orange);
            c.Text("熱", x + 128, 84, Orange, FontSize.Small);
        }
        else
        {
            Frame(c, x, 44, 256, 60, $"{r.ActivePhases}/{reg.Phases} 相の電流 (ずらして動かす)");
            var n = Math.Min(reg.Phases, 24);
            var bw = Math.Max(2, 244 / n - 1);
            for (var i = 0; i < n; i++)
            {
                var active = i < r.ActivePhases * n / reg.Phases;
                var phase = (Time * 2 + i / (double)n) % 1;
                var tri = phase < r.Duty ? phase / Math.Max(r.Duty, 0.01) : 1 - (phase - r.Duty) / Math.Max(1 - r.Duty, 0.01);
                // 縦軸は「最大負荷で全相を使ったときの 1 相の電流」の 1.5 倍を上端にする
                var full = Math.Max(reg.MaxCurrent / reg.Phases * 1.5, r.PerPhase * 1.1);
                var amp = r.PerPhase / full;
                var ripple = r.RippleA / full;
                var h = active ? (int)Math.Clamp((amp + (tri - 0.5) * ripple) * 44, 1, 46) : 0;
                c.Fill(x + 6 + i * (bw + 1), 100 - h, bw, h, r.OverRating ? Red : Green);
            }
            var ratingY = 100 - (int)(44 * reg.PhaseRating / Math.Max(reg.MaxCurrent / reg.Phases * 1.5, r.PerPhase * 1.1));
            if (ratingY > 56) c.Line(x + 4, ratingY, x + 252, ratingY, Red, 3);
            c.Text($"1 相 {r.PerPhase:0.0}A (定格 {reg.PhaseRating:0}A)  ゆれ {r.RippleA:0.0}A", x + 4, 106, White, FontSize.Small);
        }
        c.Text($"出力 {r.VoutLoaded:0.000}V  ({(reg.LoadLineMilliOhm > 0 ? $"ロードライン -{(reg.Vout - r.VoutLoaded) * 1000:0}mV" : "ロードラインなし")})", x, 117, Sky, FontSize.Small);
        c.Text($"損失 {W(r.LossW)} = 導通 {W(r.ConductionW)} + 切替 {W(r.SwitchingW)} + 固定 {W(r.FixedW)}", x, 128, Orange, FontSize.Small);
        c.Text($"効率 {r.Efficiency * 100:0.0}%", x, 139, Green, FontSize.Small);
        c.Bar(x + 60, 141, 190, 6, r.Efficiency, Green, Red);
    }

    private static string W(double w) => w >= 10 ? $"{w:0}W" : w >= 1 ? $"{w:0.0}W" : $"{w * 1000:0}mW";

    /*---------------------------------------------------------------- 信号 */

    private void DrawSignal(PixelCanvas c)
    {
        List(c, Channel.Links.Select(l => (l.Name, White)).ToList(), 92);
        var r = ChannelResult();
        var l = r.Link;
        var x = 98;
        c.Text($"{l.GigaTransfers:0.#}GT/s {(l.BitsPerSymbol == 2 ? "PAM4" : "NRZ")}  Nyquist {l.NyquistGHz:0.#}GHz  予算 {l.BudgetDb:0}dB{(l.BudgetEstimated ? " (推定)" : "")}", x, 32, Yellow, FontSize.Small);
        c.Text($"材料: {r.Material.Name}", x, 43, White, FontSize.Small);
        c.Text($"1 inch で {r.LossPerInchDb:0.00}dB  → 届くのは約 {r.MaxCm:0}cm", x, 54, Green, FontSize.Small);

        // 予算の帯: 基板以外 / この長さの配線 / 残り
        var total = r.TotalLoss(Inches);
        const int bx = 98, by = 66, bw = 280;
        c.Fill(bx, by, bw, 8, Slate);
        var other = (int)(bw * l.OtherLossDb / l.BudgetDb);
        var wire = (int)Math.Min(bw - other, bw * r.LossPerInchDb * Inches / l.BudgetDb);
        c.Fill(bx, by, other, 8, Lavender);
        c.Fill(bx + other, by, wire, 8, total > l.BudgetDb ? Red : Orange);
        c.Text($"パッケージ等 {l.OtherLossDb:0}dB + 配線 {Inches}inch ({Inches * 2.54:0}cm) = {total:0.0}dB", x, 76, total > l.BudgetDb ? Red : White, FontSize.Small);

        // アイパターン
        Frame(c, 98, 88, 150, 58, "受け側の目");
        DrawEye(c, 102, 100, 142, 42, r.EyeOpening(Inches), l.BitsPerSymbol == 2, Time);
        var open = r.EyeOpening(Inches);
        c.Text(open <= 0.02 ? "目が閉じた" : open < 0.15 ? "ぎりぎり" : "読める", 254, 96, open <= 0.02 ? Red : open < 0.15 ? Orange : Green, FontSize.Normal);
        c.Text($"開き {open * 100:0}%", 254, 112, White, FontSize.Small);
        c.Text(open <= 0.02 ? "リタイマーか低損失材が要る" : "", 254, 124, Orange, FontSize.Small);
        c.Text(r.Material.Where, 254, 136, Silver, FontSize.Small);
    }

    /// <summary>重ね描きの目。opening 0〜1。PAM4 は 4 段で 3 つの目。</summary>
    private static void DrawEye(PixelCanvas c, int x, int y, int w, int h, double opening, bool pam4, double time)
    {
        var levels = pam4 ? 4 : 2;
        var rnd = new Random(3);
        var shift = (int)(time * 30) % w;
        for (var k = 0; k < 18; k++)
        {
            var a = rnd.Next(levels);
            var b = rnd.Next(levels);
            var noise = (rnd.NextDouble() - 0.5) * (1 - opening) * h / (pam4 ? 3.0 : 1.4);
            double Level(int lv) => y + h - h * (lv / (double)(levels - 1));
            int? px = null, py = null;
            for (var i = 0; i <= w; i += 3)
            {
                var u = i / (double)w;
                var s = 0.5 - 0.5 * Math.Cos(Math.PI * Math.Clamp((u - 0.2) / 0.6, 0, 1));
                var yy = (int)(Level(a) + (Level(b) - Level(a)) * s + noise * Math.Sin(u * 7 + k));
                if (px is not null) c.Line(px.Value, py!.Value, x + i, yy, (k + shift / 10) % 3 == 0 ? Sky : Navy);
                px = x + i;
                py = yy;
            }
        }
        for (var e = 0; e < levels - 1; e++)
        {
            var ch = (int)(h / (double)(levels - 1) * opening * 0.8);
            var ey = y + h - (int)(h * (e + 0.5) / (levels - 1)) - ch / 2;
            if (ch > 0) c.Rect(x + w / 2 - 12, ey, 24, ch, Yellow);
        }
    }

    /*---------------------------------------------------------------- 工程表 */

    private void DrawSchedule(PixelCanvas c)
    {
        List(c, Devices.All.Select(d => (d.Name, White)).ToList(), 100);
        var dev = Devices.All[_sel[4]];
        var plan = SupplyChain.Schedule(dev.Class);
        var total = plan.Max(p => p.End);
        const int x0 = 106, w = 272;
        c.Text($"{dev.Name}: 材料から出荷まで 約 {total} 日 (推定)", x0, 31, Yellow, FontSize.Small);
        for (var lane = 0; lane < 4; lane++)
        {
            var y = 42 + lane * 23;
            c.Fill(x0, y, w, 22, lane % 2 == 0 ? Black : Navy);
            c.Text(SupplyChain.LaneNames[lane], x0 + w - PixelCanvas.Measure(SupplyChain.LaneNames[lane], FontSize.Small) - 2, y + 11, Slate, FontSize.Small);
        }
        var drawn = Math.Min(total, (int)(Time * 120));
        var rows = new int[4];
        foreach (var s in plan)
        {
            var lane = s.Step.Lane;
            var y = 42 + lane * 23 + 1 + rows[lane] % 2 * 10;
            rows[lane]++;
            var sx = x0 + (int)(w * s.Start / (double)total);
            var ex = x0 + (int)(w * Math.Min(s.End, drawn) / (double)total);
            if (ex <= sx) continue;
            var col = lane switch { 0 => Lavender, 1 => Sky, 2 => Green, _ => Orange };
            c.Fill(sx, y, Math.Max(2, ex - sx), 10, col);
            c.Text(PixelCanvas.Ellipsis(s.Step.Name, Math.Max(0, ex - sx - 2), FontSize.Small), sx + 1, y, Black, FontSize.Small);
        }
        c.Text("0 日", x0, 136, Silver, FontSize.Small);
        c.Text($"{total} 日", x0 + w - PixelCanvas.Measure($"{total} 日", FontSize.Small), 136, Silver, FontSize.Small);
    }

    /*---------------------------------------------------------------- この PC */

    private void DrawPc(PixelCanvas c)
    {
        List(c, PcSections.Select(s => (s, White)).ToList(), 92);
        var pc = Game.Pc;
        var x = 98;
        c.Window(94, 30, 288, 118, Black, pc.FromThisPc ? Green : Lavender);
        var rows = new List<(string Key, string Value)>();
        string V(string s) => PcSnapshot.IsPlaceholder(s) ? $"({(s.Length == 0 ? "空欄" : s)})" : s;
        switch (_sel[5])
        {
            case 0:
                rows.Add(("SMBIOS", $"{pc.SmbiosVersion} 版・{pc.SmbiosStructures} 構造"));
                rows.Add(("PC の名前", $"{V(pc.SystemMaker)} / {V(pc.SystemProduct)}"));
                rows.Add(("ボード", $"{V(pc.BoardMaker)} / {V(pc.BoardProduct)}"));
                rows.Add(("筐体", pc.Chassis));
                rows.Add(("BIOS", $"{pc.BiosVendor} {pc.BiosVersion}"));
                rows.Add(("BIOS の日付", pc.BiosDate));
                rows.Add(("デバイス", $"{pc.DeviceNodes} 個 (PCI {pc.Pci.Count}・USB {pc.UsbDevices})"));
                if (PcSnapshot.IsPlaceholder(pc.BoardProduct)) rows.Add(("メモ", "名簿にボード名が書かれていない (OEM の未記入)"));
                break;
            case 1:
                rows.Add(("名前", QuestFacts.ShortCpu(pc.CpuName)));
                rows.Add(("ソケット", V(pc.CpuSocket)));
                rows.Add(("コア / スレッド", $"{pc.CpuCores} / {pc.CpuThreads}"));
                rows.Add(("最大 (名簿)", pc.CpuMaxMhz > 0 ? $"{pc.CpuMaxMhz:N0} MHz" : "?"));
                rows.Add(("外部クロック", pc.CpuExternalClockMhz > 0 ? $"{pc.CpuExternalClockMhz} MHz" : "?"));
                rows.Add(("電圧 (名簿)", pc.CpuVoltage > 0 ? $"{pc.CpuVoltage:0.0} V" : "?"));
                rows.Add(("倍率の目安", pc.CpuExternalClockMhz > 0 && pc.CpuMaxMhz > 0 ? $"{pc.CpuMaxMhz / (double)pc.CpuExternalClockMhz:0} 倍 (PLL)" : "?"));
                break;
            case 2:
                foreach (var m in pc.Memory.Take(8))
                {
                    rows.Add((PixelCanvas.Ellipsis(m.Locator, 90, FontSize.Small), $"{m.Type} {m.FormFactor} {m.SizeMb / 1024}GB"));
                    rows.Add(("", $"定格 {m.SpeedMts} → 動作 {m.ConfiguredMts} MT/s  {(m.VoltageMv > 0 ? $"{m.VoltageMv / 1000.0:0.00}V" : "")}"));
                    rows.Add(("", $"{m.Maker} {m.Part}"));
                }
                if (pc.Memory.Count == 0) rows.Add(("", "メモリの情報が読めませんでした"));
                break;
            case 3:
                foreach (var s in pc.Slots.Take(9)) rows.Add((s.Name, $"{(s.Type.Length == 0 ? "?" : s.Type)}  {(s.InUse ? "使用中" : "空き")}"));
                if (pc.Slots.Count == 0) rows.Add(("", "スロットの情報がありません"));
                break;
            default:
                foreach (var (ven, n) in pc.PciByVendor().Take(4)) rows.Add((PcProbe.VendorName(ven), $"{n} 個"));
                foreach (var d in pc.Pci.Where(d => d.Class is "Display" or "Net" or "SCSIAdapter" or "HDC" or "USB").Take(5))
                    rows.Add((d.Class, d.Name));
                break;
        }
        for (var i = 0; i < rows.Count && i < 10; i++)
        {
            c.Text(PixelCanvas.Ellipsis(rows[i].Key, 86, FontSize.Small), x + 2, 34 + i * 11, Silver, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(rows[i].Value, 190, FontSize.Small), x + 90, 34 + i * 11, White, FontSize.Small);
        }
        var stamp = pc.FromThisPc ? $"実測 {pc.TakenAt}" : $"控え {pc.TakenAt}";
        c.Label(stamp, 376 - PixelCanvas.Measure(stamp, FontSize.Small), 136, Black, pc.FromThisPc ? Green : Lavender);
    }

    /*---------------------------------------------------------------- 4 種の機器 */

    private void DrawDevices(PixelCanvas c)
    {
        List(c, Devices.All.Select(d => (d.Name, White)).ToList(), 100);
        var d = Devices.All[_sel[6]];
        c.Window(104, 30, 278, 118, Black, Sky);
        (string K, string V)[] rows =
        [
            ("例", d.Example), ("チップ", d.Chip), ("工程", d.Node), ("パッケージ", d.Package), ("メモリ", d.Memory),
            ("基板の層", d.BoardLayers), ("基板", d.BoardNote), ("電源", d.PowerIn), ("つなぐ", d.Io),
            ("起動", d.Boot), ("部品の数", $"約 {d.Parts:N0} 点 ({Devices.CertaintyText(d.PartsCertainty)})"),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            c.Text(rows[i].K, 110, 34 + i * 10, Silver, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(rows[i].V, 214, FontSize.Small), 164, 34 + i * 10, i == rows.Length - 1 ? Lavender : White, FontSize.Small);
        }
    }

    /*================================================================ 操作 */

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Left:
                Tab = (Tab + Tabs.Length - 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Up:
                Select(Selected - 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                Select(Selected + 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Q:
                Adjust(-1);
                break;
            case Keys.E:
                Adjust(1);
                break;
            case Keys.T when Tab == 0:
                TempIndex = (TempIndex + 1) % Temps.Length;
                break;
            case Keys.S when Tab == 2:
                Shedding = !Shedding;
                break;
            case Keys.M when Tab == 3:
                MaterialIndex = (MaterialIndex + 1) % Channel.Materials.Count;
                break;
            case Keys.R when Tab == 5:
                Remeasure();
                break;
            case Keys.Escape:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right)
        {
            Game.Go(_back());
            return;
        }
        if (y >= 16 && y < 28)
        {
            var tx = 4;
            for (var i = 0; i < Tabs.Length; i++)
            {
                var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 10;
                if (x >= tx && x < tx + w) { Tab = i; return; }
                tx += w + 2;
            }
        }
        if (x < 92 && y >= 34 && y < 144) Select((y - 34) / 11);
        else if (y >= 34 && y < 148) Adjust(x < 240 ? -1 : 1);
    }
}
