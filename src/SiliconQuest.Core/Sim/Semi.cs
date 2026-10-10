namespace SiliconQuest.Core.Sim;

/// <summary>
/// シリコンの性質の模型。教科書の式 (Varshni のバンドギャップ・有効状態密度・Shockley のダイオード式) をそのまま計算する。
/// 値は「傾向をつかむための模型」で、実際のプロセスの値ではない。
/// </summary>
public static class Semi
{
    /// <summary>ボルツマン定数 (eV/K)。</summary>
    public const double K = 8.617333e-5;

    /// <summary>シリコンの原子の数 (個/cm³)。</summary>
    public const double SiliconAtoms = 5.0e22;

    public static double Kelvin(double celsius) => celsius + 273.15;

    /// <summary>熱電圧 kT/q (V)。27℃ で約 25.9mV。</summary>
    public static double ThermalVoltage(double celsius) => K * Kelvin(celsius);

    /// <summary>シリコンのバンドギャップ (eV)。Varshni の式 (Eg0=1.17, α=4.73e-4, β=636)。</summary>
    public static double Bandgap(double celsius)
    {
        var t = Kelvin(celsius);
        return 1.17 - 4.73e-4 * t * t / (t + 636);
    }

    /// <summary>真性キャリア密度 ni (個/cm³)。Nc=2.86e19・Nv=3.10e19 (300K、Green 1990) を T^1.5 で換算。27℃ で約 1×10^10。</summary>
    public static double IntrinsicDensity(double celsius)
    {
        var t = Kelvin(celsius);
        var s = Math.Pow(t / 300, 1.5);
        return Math.Sqrt(2.86e19 * s * 3.10e19 * s) * Math.Exp(-Bandgap(celsius) / (2 * K * t));
    }

    /// <summary>ドナーを donors 個/cm³ 入れた n 型の、電子と正孔の密度 (質量作用の法則 n·p = ni²)。</summary>
    public static (double Electrons, double Holes) Doped(double donors, double celsius = 27)
    {
        var ni = IntrinsicDensity(celsius);
        var n = donors / 2 + Math.Sqrt(donors * donors / 4 + ni * ni);
        return (n, ni * ni / n);
    }

    /// <summary>ダイオードの電流 (A)。I = Is (exp(V / nVt) - 1)。Is は 27℃ の値で、温度で ni² に比例して増える。</summary>
    public static double DiodeCurrent(double volts, double celsius = 27, double isat27 = 1e-14, double ideality = 1.0)
    {
        var ratio = IntrinsicDensity(celsius) / IntrinsicDensity(27);
        return isat27 * ratio * ratio * (Math.Exp(volts / (ideality * ThermalVoltage(celsius))) - 1);
    }

    /// <summary>電流が 10 倍になる電圧の幅 (mV)。27℃ で約 60mV。</summary>
    public static double MillivoltsPerDecade(double celsius = 27, double ideality = 1.0) =>
        ideality * ThermalVoltage(celsius) * Math.Log(10) * 1000;

    /// <summary>電流が target (A) になる順方向の電圧。</summary>
    public static double DiodeVoltageAt(double target, double celsius = 27, double isat27 = 1e-14)
    {
        double lo = 0, hi = 1.5;
        for (var i = 0; i < 60; i++)
        {
            var mid = (lo + hi) / 2;
            if (DiodeCurrent(mid, celsius, isat27) < target) lo = mid;
            else hi = mid;
        }
        return (lo + hi) / 2;
    }

    /// <summary>1.23e10 → "1.2×10^10" のような短い表記。</summary>
    public static string Sci(double v, int digits = 1)
    {
        if (v == 0) return "0";
        var e = (int)Math.Floor(Math.Log10(Math.Abs(v)));
        var m = v / Math.Pow(10, e);
        if (Math.Round(m, digits) >= 10) { m /= 10; e++; }
        return $"{m.ToString("F" + digits)}×10^{e}";
    }
}
