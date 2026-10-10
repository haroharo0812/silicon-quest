namespace SiliconQuest.Core.Sim;

/// <summary>
/// トランジスタ (MOSFET) 1 個の性質。値は 4 種の機器ごとの「推定の代表値」で、実際のプロセスの値は公開されていない。
/// </summary>
/// <param name="Vdd">電源電圧 (V)。</param>
/// <param name="Vth">しきい値電圧 (V、27℃)。</param>
/// <param name="Ispec">電流の大きさを決める係数 (A)。オン電流が数十µA になるように選んである。</param>
/// <param name="N">サブスレッショルド係数 (1.3 で 27℃ 約 78mV/桁)。</param>
public sealed record MosParams(string Name, double Vdd, double Vth, double Ispec, double N = 1.3, double Lambda = 0.08);

/// <summary>
/// MOSFET の模型 (EKV 型の式)。弱反転 (しきい値より下) では電流が指数で、強反転では 2 乗で増える。
/// 1 本の式で両方をなめらかにつなぐので、漏れ電流もオン電流も同じ式から出る。
/// </summary>
public static class Mosfet
{
    public static MosParams Pc { get; } = new("PC 向け CPU", 1.0, 0.30, 1.1e-6);
    public static MosParams Phone { get; } = new("スマホ向け SoC", 0.75, 0.32, 1.1e-6);
    public static MosParams Server { get; } = new("サーバー向け GPU", 0.80, 0.30, 1.1e-6);
    public static MosParams Mcu { get; } = new("電子機器のマイコン", 1.1, 0.45, 0.6e-6);

    public static IReadOnlyList<MosParams> Presets { get; } = [Pc, Phone, Server, Mcu];

    /// <summary>温度でしきい値が下がる (約 -0.8mV/℃)。</summary>
    public static double VthAt(MosParams p, double celsius) => p.Vth - 0.0008 * (celsius - 27);

    /// <summary>
    /// 温度で電子の動きが鈍くなる (移動度 ∝ T^-1.5)。Ispec は移動度 × (熱電圧)² に比例するので、合わせて T^0.5。
    /// </summary>
    private static double IspecAt(MosParams p, double celsius) => p.Ispec * Math.Sqrt(Semi.Kelvin(celsius) / 300.15);

    private static double F(double v, double nvt)
    {
        var x = v / (2 * nvt);
        var l = x > 40 ? x : Math.Log(1 + Math.Exp(x));
        return l * l;
    }

    /// <summary>ドレイン電流 (A)。Vgs・Vds は正の値で与える (pMOS も同じ式を向きを変えて使う)。</summary>
    public static double Id(MosParams p, double vgs, double vds, double celsius = 27)
    {
        var nvt = p.N * Semi.ThermalVoltage(celsius);
        var vth = VthAt(p, celsius);
        var i = IspecAt(p, celsius) * (F(vgs - vth, nvt) - F(vgs - vth - p.N * vds, nvt));
        return Math.Max(0, i * (1 + p.Lambda * vds));
    }

    /// <summary>オン電流 (ゲートもドレインも Vdd)。</summary>
    public static double Ion(MosParams p, double celsius = 27) => Id(p, p.Vdd, p.Vdd, celsius);

    /// <summary>オフのときの漏れ電流 (ゲート 0V・ドレイン Vdd)。</summary>
    public static double Ioff(MosParams p, double celsius = 27) => Id(p, 0, p.Vdd, celsius);

    /// <summary>しきい値より下で、電流が 10 倍になるゲート電圧の幅 (mV)。</summary>
    public static double SubthresholdSwing(MosParams p, double celsius = 27) => p.N * Semi.MillivoltsPerDecade(celsius);

    /// <summary>
    /// CMOS インバーターの出力電圧。nMOS (入力 Vin) と pMOS (入力 Vdd-Vin) の電流が等しくなる出力を二分法で探す。
    /// pMOS は幅を広げて nMOS と同じ強さにしてある前提。
    /// </summary>
    public static double InverterOut(MosParams p, double vin, double vdd = -1, double celsius = 27)
    {
        if (vdd < 0) vdd = p.Vdd;
        double lo = 0, hi = vdd;
        for (var i = 0; i < 50; i++)
        {
            var mid = (lo + hi) / 2;
            var down = Id(p, vin, mid, celsius);
            var up = Id(p, vdd - vin, vdd - mid, celsius);
            if (down > up) hi = mid;
            else lo = mid;
        }
        return (lo + hi) / 2;
    }

    /// <summary>インバーターに流れる電流 (入力が途中の電圧のときだけ大きい = 貫通電流)。</summary>
    public static double InverterCurrent(MosParams p, double vin, double celsius = 27) =>
        Id(p, vin, InverterOut(p, vin, p.Vdd, celsius), celsius);

    /// <summary>ゲート 1 段の遅れ (秒)。負荷の容量を Vdd まで充電する時間の目安 C·V / (2·Ion)。</summary>
    public static double GateDelay(MosParams p, double loadFarad = 1e-15, double celsius = 27) =>
        loadFarad * p.Vdd / (2 * Ion(p, celsius));

    /// <summary>動的電力 P = α·C·V²·f (W)。</summary>
    public static double DynamicPower(double activity, double farad, double volts, double hertz) => activity * farad * volts * volts * hertz;
}

/// <summary>トランジスタで作る論理回路。足し算を 1 桁ずつ計算し、途中の様子を返す。</summary>
public static class Logic
{
    /// <summary>CMOS の部品ごとのトランジスタ数。</summary>
    public const int Inverter = 2, Nand2 = 4, Nor2 = 4, FullAdder = 28;

    public static bool Nand(bool a, bool b) => !(a && b);

    /// <summary>NAND だけで作った全加算器 (NAND 9 個)。</summary>
    public static (bool Sum, bool Carry) FullAdd(bool a, bool b, bool cin)
    {
        var n1 = Nand(a, b);
        var n2 = Nand(a, n1);
        var n3 = Nand(b, n1);
        var x = Nand(n2, n3);
        var n5 = Nand(x, cin);
        var n6 = Nand(x, n5);
        var n7 = Nand(cin, n5);
        var sum = Nand(n6, n7);
        var carry = Nand(n1, n5);
        return (sum, carry);
    }

    public sealed record AddStep(int Bit, bool A, bool B, bool CarryIn, bool Sum, bool CarryOut);

    /// <summary>a + b を bits 桁の順次桁上げ加算器で計算する。</summary>
    public static (int Result, bool Overflow, IReadOnlyList<AddStep> Steps) Add(int a, int b, int bits = 4)
    {
        var steps = new List<AddStep>();
        var carry = false;
        var result = 0;
        for (var i = 0; i < bits; i++)
        {
            var x = (a >> i & 1) == 1;
            var y = (b >> i & 1) == 1;
            var (s, c) = FullAdd(x, y, carry);
            steps.Add(new AddStep(i, x, y, carry, s, c));
            if (s) result |= 1 << i;
            carry = c;
        }
        return (result, carry, steps);
    }

    /// <summary>n 桁の加算器のトランジスタ数 (全加算器 28 個ずつ)。</summary>
    public static int AdderTransistors(int bits) => bits * FullAdder;
}

/// <summary>
/// メモリの模型。DRAM はコンデンサの電荷が漏れるので読み直して書き戻す (リフレッシュ)。
/// NAND フラッシュは 1 つのセルの電圧の幅を 2^n 段に分けて n ビットを覚える。
/// </summary>
public static class Memory
{
    /// <summary>規格のリフレッシュ周期 (ms)。85℃ までは 64ms、85℃ を超えたら 32ms (JEDEC DDR4/DDR5)。</summary>
    public static int RefreshWindowMs(double celsius) => celsius > 85 ? 32 : 64;

    /// <summary>
    /// いちばん弱いセルが電荷を保てる時間 (ms) の模型。85℃ で 128ms とし、10℃ 上がるごとに半分になる (推定)。
    /// </summary>
    public static double WeakestRetentionMs(double celsius) => 128 * Math.Pow(2, (85 - celsius) / 10);

    /// <summary>t ms 後にセルに残る電荷の割合 (指数で減る)。保持時間で半分 (読める限界) になるとする。</summary>
    public static double ChargeLeft(double ms, double celsius) => Math.Pow(0.5, ms / WeakestRetentionMs(celsius));

    /// <summary>NAND の 1 セルのしきい値電圧の段の数。</summary>
    public static int Levels(int bitsPerCell) => 1 << bitsPerCell;

    /// <summary>電圧の窓 (V) を段に分けたときの 1 段の幅 (mV)。</summary>
    public static double LevelMarginMv(int bitsPerCell, double windowVolts = 6.0) => windowVolts * 1000 / Levels(bitsPerCell);

    public static string CellName(int bits) => bits switch
    {
        1 => "SLC",
        2 => "MLC",
        3 => "TLC",
        4 => "QLC",
        _ => "PLC",
    };
}
