using SiliconQuest.Core.Content;
using SiliconQuest.Core.Game;
using SiliconQuest.Core.Knowledge;
using SiliconQuest.Core.Lab;
using SiliconQuest.Core.Sim;

namespace SiliconQuest.Tests;

/// <summary>テストで共有するもの (同梱の控えで計算)。</summary>
internal static class Shared
{
    public static PcSnapshot Pc { get; } = PcProbe.Embedded();
    public static QuestFacts Facts { get; } = new(Pc);
}

public static class SemiTests
{
    [Test]
    public static void 真性キャリア密度は27度で約1e10で温度とともに増える()
    {
        var ni = Semi.IntrinsicDensity(27);
        Assert.True(ni > 0.8e10 && ni < 1.3e10, $"ni={ni:E2}");
        Assert.True(Semi.IntrinsicDensity(125) > ni * 100, "125℃ では 2 桁以上増える");
        Assert.True(Math.Abs(Semi.Bandgap(27) - 1.12) < 0.01, $"Eg={Semi.Bandgap(27)}");
    }

    [Test]
    public static void ダイオードは60mVで10倍_熱いと同じ電流に要る電圧が下がる()
    {
        Assert.True(Math.Abs(Semi.MillivoltsPerDecade() - 59.6) < 0.5);
        var v = Semi.DiodeVoltageAt(1e-3);
        Assert.True(v > 0.55 && v < 0.75, $"1mA の電圧 {v}");
        var ratio = Semi.DiodeCurrent(v + 0.0596) / Semi.DiodeCurrent(v);
        Assert.True(Math.Abs(ratio - 10) < 0.3, $"比 {ratio}");
        var tc = (Semi.DiodeVoltageAt(1e-3, 27) - Semi.DiodeVoltageAt(1e-3, 87)) / 60 * 1000;
        Assert.True(tc > 1.5 && tc < 2.5, $"温度係数 {tc}mV/℃ (教科書は約 2mV/℃)");
    }

    [Test]
    public static void ドーピングで電子が増え正孔が減る()
    {
        var (n, p) = Semi.Doped(1e17);
        Assert.True(Math.Abs(n - 1e17) / 1e17 < 1e-6);
        var ni = Semi.IntrinsicDensity(27);
        Assert.True(Math.Abs(n * p - ni * ni) / (ni * ni) < 1e-6, "n·p = ni²");
    }

    [Test]
    public static void 科学表記()
    {
        Assert.Equal("1.0×10^10", Semi.Sci(1.0e10));
        Assert.Equal("5×10^22", Semi.Sci(5e22, 0));
        Assert.Equal("1.0×10^3", Semi.Sci(999.9));
    }
}

public static class MosfetTests
{
    [Test]
    public static void オンとオフの差は大きく_しきい値の下は約78mVで10倍()
    {
        foreach (var p in Mosfet.Presets)
        {
            var ratio = Mosfet.Ion(p) / Mosfet.Ioff(p);
            Assert.True(ratio > 1e3, $"{p.Name}: {ratio:E1}");
        }
        var ph = Mosfet.Phone;
        var a = Mosfet.Id(ph, 0.05, ph.Vdd);
        var b = Mosfet.Id(ph, 0.05 + Mosfet.SubthresholdSwing(ph) / 1000, ph.Vdd);
        Assert.True(Math.Abs(b / a - 10) < 0.5, $"比 {b / a}");
        Assert.True(Math.Abs(Mosfet.SubthresholdSwing(ph) - 77.5) < 1);
    }

    [Test]
    public static void 熱いと漏れが増えオン電流は減る()
    {
        var p = Mosfet.Phone;
        Assert.True(Mosfet.Ioff(p, 100) > Mosfet.Ioff(p, 27) * 10);
        Assert.True(Mosfet.Ion(p, 100) < Mosfet.Ion(p, 27));
    }

    [Test]
    public static void 電流はゲート電圧とドレイン電圧に対して単調()
    {
        var p = Mosfet.Pc;
        var prev = 0.0;
        for (var v = 0.0; v <= p.Vdd; v += 0.05)
        {
            var i = Mosfet.Id(p, v, p.Vdd);
            Assert.True(i >= prev, $"Vg={v}");
            prev = i;
        }
        prev = 0;
        for (var v = 0.0; v <= p.Vdd; v += 0.05)
        {
            var i = Mosfet.Id(p, p.Vdd, v);
            Assert.True(i >= prev, $"Vd={v}");
            prev = i;
        }
        Assert.Equal(0.0, Mosfet.Id(p, p.Vdd, 0));
    }

    [Test]
    public static void インバーターは反転し中央で切り替わる()
    {
        foreach (var p in Mosfet.Presets)
        {
            Assert.True(Mosfet.InverterOut(p, 0) > p.Vdd * 0.95, p.Name);
            Assert.True(Mosfet.InverterOut(p, p.Vdd) < p.Vdd * 0.05, p.Name);
            var mid = Mosfet.InverterOut(p, p.Vdd / 2);
            Assert.True(Math.Abs(mid - p.Vdd / 2) < p.Vdd * 0.05, $"{p.Name}: {mid}");
            Assert.True(Mosfet.InverterCurrent(p, p.Vdd / 2) > Mosfet.InverterCurrent(p, 0) * 100, "途中だけ大きく流れる");
        }
    }

    [Test]
    public static void 動的電力は電圧の2乗()
    {
        var a = Mosfet.DynamicPower(0.1, 1e-9, 1.0, 1e9);
        var b = Mosfet.DynamicPower(0.1, 1e-9, 0.9, 1e9);
        Assert.True(Math.Abs(b / a - 0.81) < 1e-9);
        Assert.True(Mosfet.GateDelay(Mosfet.Phone) is > 1e-12 and < 1e-10, "数 ps〜数十 ps");
    }
}

public static class LogicTests
{
    [Test]
    public static void NANDだけの全加算器と4桁の加算()
    {
        for (var a = 0; a < 2; a++)
            for (var b = 0; b < 2; b++)
                for (var c = 0; c < 2; c++)
                {
                    var (s, co) = Logic.FullAdd(a == 1, b == 1, c == 1);
                    var total = a + b + c;
                    Assert.Equal(total % 2 == 1, s);
                    Assert.Equal(total >= 2, co);
                }
        for (var a = 0; a < 16; a++)
            for (var b = 0; b < 16; b++)
            {
                var (r, over, steps) = Logic.Add(a, b);
                Assert.Equal((a + b) & 15, r);
                Assert.Equal(a + b > 15, over);
                Assert.Equal(4, steps.Count);
            }
        Assert.Equal(1792, Logic.AdderTransistors(64));
    }
}

public static class MemoryTests
{
    [Test]
    public static void DRAMのリフレッシュとNANDの段()
    {
        Assert.Equal(64, Memory.RefreshWindowMs(85));
        Assert.Equal(32, Memory.RefreshWindowMs(90));
        Assert.True(Memory.WeakestRetentionMs(85) > Memory.RefreshWindowMs(85), "85℃ でも規格の周期に余裕がある");
        Assert.True(Memory.WeakestRetentionMs(95) > Memory.RefreshWindowMs(95));
        Assert.True(Memory.WeakestRetentionMs(105) < Memory.RefreshWindowMs(85), "熱いのに 64ms のままだと足りない");
        Assert.True(Math.Abs(Memory.ChargeLeft(Memory.WeakestRetentionMs(60), 60) - 0.5) < 1e-9);
        Assert.Equal(16, Memory.Levels(4));
        Assert.Equal(375.0, Memory.LevelMarginMv(4));
        Assert.Equal("QLC", Memory.CellName(4));
    }
}

public static class YieldTests
{
    [Test]
    public static void ダイ数は近似式と近く_大きいほど少ない()
    {
        foreach (var c in Devices.Chips)
        {
            var n = Yield.DiesPerWafer(c.WaferMm, c.DieW, c.DieH);
            var f = Yield.DiesPerWaferFormula(c.WaferMm, c.Area);
            Assert.True(n > 0, c.Name);
            Assert.True(Math.Abs(n - f) / f < 0.15, $"{c.Name}: 数えた {n} / 式 {f:0}");
        }
        Assert.True(Yield.DiesPerWafer(300, 26, 31) < Yield.DiesPerWafer(300, 10, 10) / 5);
    }

    [Test]
    public static void 歩留まりの式()
    {
        Assert.True(Math.Abs(Yield.Poisson(100, 0.1) - Math.Exp(-0.1)) < 1e-12);
        Assert.True(Math.Abs(Yield.Poisson(800, 0.1) - 0.449) < 0.001, "800mm²・D0 0.1 で約 45%");
        Assert.True(Yield.Murphy(800, 0.1) > Yield.Poisson(800, 0.1), "マーフィーの方が楽観的");
        Assert.Equal(1.0, Yield.Murphy(100, 0));
        Assert.True(double.IsPositiveInfinity(Yield.CostPerGoodDie(10000, 0, 0.5)));
    }

    [Test]
    public static void ウェハーマップは同じ種で同じ絵_欠陥が多いと良品が減る()
    {
        var a = Yield.Map(300, 10, 10, 0.1);
        var b = Yield.Map(300, 10, 10, 0.1);
        Assert.Equal(a.Good, b.Good);
        var bad = Yield.Map(300, 10, 10, 0.8);
        Assert.True(bad.Good < a.Good);
        Assert.True(Math.Abs(a.Yield - Yield.Poisson(100, 0.1)) < 0.06, $"絵 {a.Yield:P1} / 式 {Yield.Poisson(100, 0.1):P1}");
        foreach (var d in a.Dies) Assert.True(Math.Sqrt(Math.Pow(Math.Abs(d.X) + 5, 2) + Math.Pow(Math.Abs(d.Y) + 5, 2)) <= 147.01, "端の除外 3mm の内側");
    }
}

public static class PowerTests
{
    [Test]
    public static void 降圧回路のデューティと相ごとの電流()
    {
        var r = Power.Compute(Power.PcVcore, 160);
        Assert.Equal(16, r.ActivePhases);
        Assert.True(Math.Abs(r.PerPhase - 10) < 1e-9);
        Assert.True(Math.Abs(r.Duty - r.VoutLoaded / 12) < 1e-9);
        Assert.True(r.Efficiency is > 0.8 and < 0.97, $"効率 {r.Efficiency:P1}");
        Assert.True(Math.Abs(r.VoutLoaded - (1.25 - 160 * 0.0009)) < 1e-9, "ロードライン");
        Assert.False(r.OverRating);
        Assert.True(Power.Compute(Power.PcVcore, 2000).OverRating);
    }

    [Test]
    public static void 軽い負荷では相を減らすと効率が上がる()
    {
        foreach (var reg in Power.Presets.Where(p => p.Kind == RegulatorKind.Buck))
        {
            var light = reg.MaxCurrent * 0.03;
            var all = Power.Compute(reg, light);
            var shed = Power.Compute(reg, light, shedding: true);
            Assert.True(shed.ActivePhases < all.ActivePhases, reg.Name);
            Assert.True(shed.Efficiency > all.Efficiency, $"{reg.Name}: {all.Efficiency:P1} → {shed.Efficiency:P1}");
        }
    }

    [Test]
    public static void LDOは電圧差かける電流が熱になり_配電は電圧4倍で損失16分の1()
    {
        var r = Power.Compute(Power.McuLdo, 0.05);
        Assert.True(Math.Abs(r.ConductionW - 0.085) < 1e-9);
        Assert.True(r.Efficiency < 0.66 && r.Efficiency > 0.64);
        var l12 = Power.DistributionLoss(1000, 12, 1);
        var l48 = Power.DistributionLoss(1000, 48, 1);
        Assert.True(Math.Abs(l12 / l48 - 16) < 1e-9);
    }
}

public static class ChannelTests
{
    [Test]
    public static void 低損失の材料ほど遠くへ届き_速い規格ほど近い()
    {
        foreach (var link in Channel.Links)
        {
            var prev = 0.0;
            foreach (var m in Channel.Materials)
            {
                var r = Channel.Compute(link, m);
                Assert.True(r.MaxInches > prev, $"{link.Name} {m.Name}");
                prev = r.MaxInches;
            }
        }
        var fr4 = Channel.Materials[0];
        Assert.True(Channel.Compute(Channel.Links.First(l => l.Name == "PCIe 7.0"), fr4).MaxInches
                    < Channel.Compute(Channel.Links.First(l => l.Name == "PCIe 5.0"), fr4).MaxInches);
        var p5 = Channel.Compute(Channel.Links.First(l => l.Name == "PCIe 5.0"), fr4);
        Assert.True(p5.MaxCm is > 10 and < 60, $"PCIe 5.0 on FR-4: {p5.MaxCm:0}cm");
    }

    [Test]
    public static void 目は損失が予算を超えると閉じ_PAM4は3分の1()
    {
        var link = Channel.Links.First(l => l.Name == "PCIe 6.0");
        var r = Channel.Compute(link, Channel.Materials[2]);
        Assert.True(r.EyeOpening(1) > 0);
        Assert.Equal(0.0, r.EyeOpening(r.MaxInches * 1.5));
        Assert.True(r.EyeOpening(1) <= 1.0 / 3 + 1e-9);
        Assert.Equal(512.0, Channel.X16GBps(Channel.Links.First(l => l.Name == "PCIe 7.0")) * 2);
    }
}

public static class SupplyChainTests
{
    [Test]
    public static void 工程表は前の工程の後に始まり_4種とも日数が出る()
    {
        foreach (var d in Devices.All)
        {
            var plan = SupplyChain.Schedule(d.Class);
            foreach (var s in plan)
                foreach (var a in s.Step.After)
                    Assert.True(s.Start >= plan.First(p => p.Step.Id == a).End, $"{d.Name}: {s.Step.Id} は {a} の後");
            Assert.True(plan.All(p => p.Start >= 0));
            var total = SupplyChain.TotalDays(d.Class);
            Assert.True(total is > 60 and < 400, $"{d.Name}: {total} 日");
        }
        Assert.True(SupplyChain.TotalDays(DeviceClass.Server) > SupplyChain.TotalDays(DeviceClass.Embedded));
    }
}

public static class PcProbeTests
{
    private static byte[] Struct(byte type, byte[] body, params string[] strings)
    {
        var head = new List<byte> { type, (byte)(4 + body.Length), 0, 0 };
        head.AddRange(body);
        foreach (var s in strings) { head.AddRange(System.Text.Encoding.ASCII.GetBytes(s)); head.Add(0); }
        if (strings.Length == 0) head.Add(0);
        head.Add(0);
        return [.. head];
    }

    [Test]
    public static void SMBIOSの構造を読み名簿に入れる()
    {
        var t2 = new byte[] { 1, 2, 0 };
        var t17 = new byte[0x28 - 4];
        void W(int off, int v) { t17[off - 4] = (byte)v; t17[off - 3] = (byte)(v >> 8); }
        W(0x0C, 16384);
        t17[0x0E - 4] = 0x0D;
        t17[0x10 - 4] = 1;
        t17[0x12 - 4] = 0x22;
        W(0x15, 5600);
        t17[0x17 - 4] = 2;
        t17[0x1A - 4] = 3;
        W(0x20, 5200);
        W(0x26, 1100);
        var body = Struct(2, t2, "ACME", "B-650").Concat(Struct(17, t17, "DIMM_A1", "Hynix", "HMCG78")).Concat(Struct(127, [])).ToArray();
        var raw = new byte[] { 0, 3, 7, 0 }.Concat(BitConverter.GetBytes(body.Length)).Concat(body).ToArray();
        var (ver, items) = PcProbe.ParseSmbios(raw);
        Assert.Equal("3.7", ver);
        Assert.Equal(3, items.Count);
        var pc = new PcSnapshot();
        PcProbe.Fill(pc, ver, items);
        Assert.Equal("ACME", pc.BoardMaker);
        Assert.Equal("B-650", pc.BoardProduct);
        var m = pc.Memory.Single();
        Assert.Equal(16384, m.SizeMb);
        Assert.Equal("DDR5", m.Type);
        Assert.Equal("SO-DIMM", m.FormFactor);
        Assert.Equal(5600, m.SpeedMts);
        Assert.Equal(5200, m.ConfiguredMts);
        Assert.Equal(1100, m.VoltageMv);
        Assert.Equal("Hynix", m.Maker);
        Assert.Equal("DIMM_A1", m.Locator);
    }

    [Test]
    public static void PCIのIDと名前の補助()
    {
        Assert.Equal(("8086", "46D3"), PcProbe.PciIds(@"PCI\VEN_8086&DEV_46D3&SUBSYS_72708086&REV_00\3&11583659&0&10"));
        Assert.Equal("Intel", PcProbe.VendorName("8086"));
        Assert.True(PcSnapshot.IsPlaceholder("Default string"));
        Assert.False(PcSnapshot.IsPlaceholder("PRIME B650"));
        Assert.Equal("Intel N95", QuestFacts.ShortCpu("Intel(R) N95"));
        Assert.Equal("Intel Core i7-1165G7", QuestFacts.ShortCpu("11th Gen Intel(R) Core(TM) i7-1165G7 @ 2.80GHz").Replace("11th Gen ", ""));
    }

    [Test]
    public static void 同梱の控えが読める_製造番号は持たない()
    {
        var pc = Shared.Pc;
        Assert.False(pc.FromThisPc);
        Assert.True(pc.SmbiosStructures > 0, "控えに SMBIOS の構造数がある");
        Assert.True(pc.CpuName.Length > 0);
        Assert.True(pc.Memory.Count > 0);
        var json = pc.ToJson();
        Assert.False(json.Contains("Serial", StringComparison.OrdinalIgnoreCase), "製造番号の欄は無い");
        Assert.False(json.Contains("UUID", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public static void この_PC_を実際に調べられる()
    {
        if (!OperatingSystem.IsWindows()) return;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var pc = PcProbe.Take();
        Assert.True(pc.FromThisPc);
        Assert.True(pc.DeviceNodes > 10, $"デバイス {pc.DeviceNodes}");
        Assert.True(pc.CpuName.Length > 0, "CPU の名前 (レジストリ)");
        Assert.True(sw.Elapsed.TotalSeconds < 10, $"{sw.Elapsed.TotalSeconds:0.0} 秒");
        var back = PcSnapshot.FromJson(pc.ToJson())!;
        Assert.Equal(pc.Pci.Count, back.Pci.Count);
    }
}

public static class FactsTests
{
    [Test]
    public static void 台詞の差し込みが全部埋まる()
    {
        var keys = Shared.Facts.Placeholders();
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
        {
            var text = Shared.Facts.Fill(b.Text);
            Assert.False(text.Contains('{') || text.Contains('}'), $"{b.Scene}: 埋まっていない「{text}」");
        }
        Assert.True(keys.Values.All(v => v.Length > 0 && !v.Contains("NaN") && !v.Contains("∞")), "空・NaN の値がない");
    }

    [Test]
    public static void 空のPCでも差し込みが壊れない()
    {
        var f = new QuestFacts(new PcSnapshot());
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats)) Assert.False(f.Fill(b.Text).Contains('{'), b.Scene);
        Assert.Equal("(読めず)", f["pc.mem"]);
        Assert.Equal("空欄", f["pc.board"]);
    }

    [Test]
    public static void 台本は12ステージで各3問_答えの位置が範囲内()
    {
        Assert.Equal(12, StageCatalog.All.Count);
        foreach (var s in StageCatalog.All)
        {
            Assert.True(s.Beats.Count >= 5, $"STAGE {s.No}");
            Assert.Equal(3, s.Quiz.Count);
            foreach (var q in s.Quiz) Assert.True(q.Answer >= 0 && q.Answer < q.Choices.Length, q.Question);
            Assert.True(s.Terms.All(t => t.Stage == s.No), $"STAGE {s.No} の用語の番号");
        }
        var scenes = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToList();
        Assert.Equal(scenes.Count, scenes.Distinct().Count());
        var words = StageCatalog.All.SelectMany(s => s.Terms).Select(t => t.Word).ToList();
        Assert.Equal(words.Count, words.Distinct().Count());
    }

    [Test]
    public static void 四種の機器がそろっている()
    {
        Assert.Equal(4, Devices.All.Count);
        foreach (var c in Enum.GetValues<DeviceClass>())
        {
            Assert.NotNull(Devices.Get(c));
            Assert.True(Devices.Chips.Any(x => x.Class == c), $"{c} のチップ");
            Assert.True(SupplyChain.Steps(c).Count >= 8, $"{c} の工程");
        }
    }
}

public static class ProgressTests
{
    [Test]
    public static void 採点と保存()
    {
        Assert.Equal(150 + 50 + 0, GameProgress.Score([1, 2, 3]));
        var path = Path.Combine(Path.GetTempPath(), "sq_progress_" + Guid.NewGuid().ToString("N")[..8] + ".json");
        var p = new GameProgress();
        p.Record(1, 300, 3);
        p.Save(path);
        var q = GameProgress.Load(path);
        Assert.True(q.Of(1).Cleared);
        Assert.True(q.IsUnlocked(2));
        Assert.False(q.IsUnlocked(3));
        File.Delete(path);
    }
}
