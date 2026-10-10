using System.Text.RegularExpressions;
using SiliconQuest.Core.Knowledge;
using SiliconQuest.Core.Lab;
using SiliconQuest.Core.Sim;

namespace SiliconQuest.Core.Content;

/// <summary>
/// 台詞の {key} に入れる値。半導体・電源・信号・歩留まり・工程の模型で計算した値と、この PC の実測 (SMBIOS・デバイスツリー) から作る。
/// 模型の値は「傾向をつかむための計算」で、実物の測定値ではない (台詞でも「模型では」と書く)。
/// </summary>
public sealed partial class QuestFacts
{
    public PcSnapshot Pc { get; }

    public QuestFacts(PcSnapshot pc) => Pc = pc;

    private IReadOnlyDictionary<string, string>? _cache;

    public IReadOnlyDictionary<string, string> Placeholders() => _cache ??= Build();

    public string Fill(string text)
    {
        if (!text.Contains('{')) return text;
        foreach (var (k, v) in Placeholders()) text = text.Replace("{" + k + "}", v);
        return text;
    }

    public string this[string key] => Placeholders().TryGetValue(key, out var v) ? v : "?";

    /// <summary>歩留まりの実験の標準の結果 (チップの名前で)。</summary>
    public static (int Dies, double Yield, WaferMap Map) Wafer(ChipSpec c)
    {
        var map = Yield.Map(c.WaferMm, c.DieW, c.DieH, c.D0);
        return (map.Total, Yield.Poisson(c.Area, c.D0), map);
    }

    /// <summary>"Intel(R) Core(TM) i7-1165G7 CPU @ 2.80GHz" → "Intel Core i7-1165G7"。</summary>
    public static string ShortCpu(string name)
    {
        var s = name.Replace("(R)", "").Replace("(TM)", "").Replace("(tm)", "");
        s = AtClock().Replace(s, "");
        s = s.Replace(" CPU", "").Replace(" Processor", "");
        s = Spaces().Replace(s, " ").Trim();
        return s.Length == 0 ? "(不明)" : s.Length > 32 ? s[..32] : s;
    }

    [GeneratedRegex(@"@\s*[\d.]+\s*GHz", RegexOptions.IgnoreCase)]
    private static partial Regex AtClock();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    /// <summary>メモリの要約。"DDR4 SO-DIMM 16GB ×1 (2400MT/s で動作)"</summary>
    public static string MemorySummary(PcSnapshot pc)
    {
        if (pc.Memory.Count == 0) return "(読めず)";
        var m = pc.Memory[0];
        var total = pc.Memory.Sum(x => x.SizeMb) / 1024;
        var kind = $"{m.Type} {m.FormFactor}".Trim();
        var speed = m.ConfiguredMts > 0 ? m.ConfiguredMts : m.SpeedMts;
        return $"{kind} {total}GB ({pc.Memory.Count} 枚・{speed}MT/s)";
    }

    public static string BoardName(PcSnapshot pc) =>
        PcSnapshot.IsPlaceholder(pc.BoardProduct) ? $"{(pc.BoardProduct.Length == 0 ? "空欄" : pc.BoardProduct)}" : pc.BoardProduct;

    private static string N(double v) => v.ToString("N0");

    private static string F1(double v) => v.ToString("0.0");

    private Dictionary<string, string> Build()
    {
        var d = new Dictionary<string, string>();

        // ステージ 1: シリコン
        d["ni27"] = Semi.Sci(Semi.IntrinsicDensity(27));
        d["ni125"] = Semi.Sci(Semi.IntrinsicDensity(125));
        const double donors = 1e17;
        d["dope.ratio"] = N(Semi.SiliconAtoms / donors);
        d["dope.n"] = Semi.Sci(Semi.Doped(donors).Electrons, 0);
        d["dope.gain"] = (Semi.Doped(donors).Electrons / Semi.IntrinsicDensity(27) / 1e4).ToString("N0") + " 万";
        d["diode.v1ma"] = Semi.DiodeVoltageAt(1e-3).ToString("0.00");
        d["diode.mv"] = Semi.MillivoltsPerDecade().ToString("0");
        d["diode.tc"] = ((Semi.DiodeVoltageAt(1e-3, 27) - Semi.DiodeVoltageAt(1e-3, 87)) / 60 * 1000).ToString("0.0");

        // ステージ 2: トランジスタ
        var ph = Mosfet.Phone;
        d["ss"] = Mosfet.SubthresholdSwing(ph).ToString("0");
        d["onoff"] = (Mosfet.Ion(ph) / Mosfet.Ioff(ph) / 1e4).ToString("N0") + " 万";
        d["leak.hot"] = (Mosfet.Ioff(ph, 100) / Mosfet.Ioff(ph, 27)).ToString("0");
        var (sum, _, _) = Logic.Add(9, 5);
        d["add.a"] = "9";
        d["add.b"] = "5";
        d["add.r"] = sum.ToString();

        // ステージ 3: メモリ・クロック・電力
        d["dram.win"] = Memory.RefreshWindowMs(45).ToString();
        d["qlc.mv"] = Memory.LevelMarginMv(4).ToString("0");
        var cmPerNs = 29.98 / Math.Sqrt(Channel.Materials[0].Dk);
        d["clk.cm"] = F1(cmPerNs * 0.2);
        d["pow.v10"] = ((1 - 0.9 * 0.9) * 100).ToString("0");

        // ステージ 4: この PC
        d["pc.cpu"] = ShortCpu(Pc.CpuName);
        d["pc.mem"] = MemorySummary(Pc);
        d["pc.board"] = BoardName(Pc);
        d["pc.chassis"] = Pc.Chassis.Length == 0 ? "(不明)" : Pc.Chassis;
        d["pc.pci"] = Pc.Pci.Count.ToString();
        d["pc.cpuv"] = Pc.CpuVoltage > 0 ? Pc.CpuVoltage.ToString("0.0") : "?";

        // ステージ 5: 電源
        var pc = Power.Compute(Power.PcVcore, Power.TypicalLoad(Power.PcVcore));
        d["vrm.duty"] = (pc.Duty * 100).ToString("0");
        d["vrm.vout"] = Power.PcVcore.Vout.ToString("0.00");
        d["vrm.phases"] = Power.PcVcore.Phases.ToString();
        d["vrm.load"] = N(pc.Load);
        d["vrm.per"] = N(pc.PerPhase);
        d["vrm.eff"] = (pc.Efficiency * 100).ToString("0");
        d["vrm.droop"] = N((Power.PcVcore.Vout - pc.VoutLoaded) * 1000);
        d["bus.12"] = F1(Power.DistributionLoss(1000, 12, 1));
        d["bus.48"] = Power.DistributionLoss(1000, 48, 1).ToString("0.00");
        var ldo = Power.Compute(Power.McuLdo, Power.TypicalLoad(Power.McuLdo));
        d["ldo.loss"] = N(ldo.ConductionW * 1000);

        // ステージ 6: 信号
        var fr4 = Channel.Materials[0];
        var m6 = Channel.Materials[2];
        d["p5.fr4"] = N(Channel.Compute(Channel.Links.First(l => l.Name == "PCIe 5.0"), fr4).MaxCm);
        d["p6.m6"] = N(Channel.Compute(Channel.Links.First(l => l.Name == "PCIe 6.0"), m6).MaxCm);

        // ステージ 10: 歩留まり
        var phone = Devices.Chips.First(c => c.Class == DeviceClass.Phone);
        var gpu = Devices.Chips.First(c => c.Name.StartsWith("AI GPU", StringComparison.Ordinal));
        var (pn, py, _) = Wafer(phone);
        var (gn, gy, _) = Wafer(gpu);
        d["y.phone.n"] = N(pn);
        d["y.phone.y"] = (py * 100).ToString("0");
        d["y.gpu.n"] = N(gn);
        d["y.gpu.y"] = (gy * 100).ToString("0");

        // ステージ 12: 工程表
        d["days.pc"] = SupplyChain.TotalDays(DeviceClass.Pc).ToString();
        d["days.phone"] = SupplyChain.TotalDays(DeviceClass.Phone).ToString();
        d["days.server"] = SupplyChain.TotalDays(DeviceClass.Server).ToString();
        d["days.mcu"] = SupplyChain.TotalDays(DeviceClass.Embedded).ToString();
        return d;
    }
}
