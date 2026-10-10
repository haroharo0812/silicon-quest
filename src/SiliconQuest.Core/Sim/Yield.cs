namespace SiliconQuest.Core.Sim;

/// <summary>ウェハーの上の 1 区画 (ダイ)。位置は中心からの mm。</summary>
public sealed record Die(double X, double Y, double W, double H, bool Good);

/// <summary>ウェハー 1 枚の模型の結果。</summary>
public sealed record WaferMap(double DiameterMm, IReadOnlyList<Die> Dies, IReadOnlyList<(double X, double Y)> Defects)
{
    public int Total => Dies.Count;
    public int Good => Dies.Count(d => d.Good);
    public double Yield => Total == 0 ? 0 : Good / (double)Total;
}

/// <summary>
/// ウェハー 1 枚から取れるチップの数と、良品の割合 (歩留まり) の模型。
/// ・1 枚あたりのダイ数: 格子に並べて円 (端の除外を引いた半径) の中に収まる区画を数える
/// ・歩留まり: ポアソン Y = e^(-A·D0) と、欠陥の偏りを見込むマーフィー Y = ((1-e^(-AD0))/AD0)²
/// ・ウェハーマップ: 欠陥を乱数で落として、欠陥を含むダイを不良にする (種を固定するので毎回同じ絵)
/// </summary>
public static class Yield
{
    /// <summary>教科書の近似式 DPW ≈ π(d/2)²/S − πd/√(2S)。</summary>
    public static double DiesPerWaferFormula(double diameterMm, double areaMm2) =>
        Math.PI * diameterMm * diameterMm / 4 / areaMm2 - Math.PI * diameterMm / Math.Sqrt(2 * areaMm2);

    /// <summary>格子に並べて数える。格子のずらし方を 4 通り試し、いちばん多く取れる並べ方を使う。</summary>
    public static IReadOnlyList<(double X, double Y)> Place(double diameterMm, double w, double h, double edgeMm = 3, double scribeMm = 0.1)
    {
        var r = diameterMm / 2 - edgeMm;
        var pw = w + scribeMm;
        var ph = h + scribeMm;
        List<(double, double)> best = [];
        foreach (var (ox, oy) in new[] { (0.0, 0.0), (0.5, 0.0), (0.0, 0.5), (0.5, 0.5) })
        {
            var list = new List<(double, double)>();
            var nx = (int)Math.Ceiling(r / pw) + 1;
            var ny = (int)Math.Ceiling(r / ph) + 1;
            for (var i = -nx; i <= nx; i++)
                for (var j = -ny; j <= ny; j++)
                {
                    var x0 = (i + ox) * pw - w / 2;
                    var y0 = (j + oy) * ph - h / 2;
                    if (Inside(x0, y0, r) && Inside(x0 + w, y0, r) && Inside(x0, y0 + h, r) && Inside(x0 + w, y0 + h, r))
                        list.Add((x0 + w / 2, y0 + h / 2));
                }
            if (list.Count > best.Count) best = list;
        }
        return best;
    }

    private static bool Inside(double x, double y, double r) => x * x + y * y <= r * r;

    public static int DiesPerWafer(double diameterMm, double w, double h) => Place(diameterMm, w, h).Count;

    public static double Poisson(double areaMm2, double d0PerCm2) => Math.Exp(-areaMm2 / 100 * d0PerCm2);

    public static double Murphy(double areaMm2, double d0PerCm2)
    {
        var ad = areaMm2 / 100 * d0PerCm2;
        if (ad < 1e-9) return 1;
        var y = (1 - Math.Exp(-ad)) / ad;
        return y * y;
    }

    /// <summary>欠陥を落としてウェハーマップを作る。欠陥の数は面積 × D0 の期待値どおり (ポアソン乱数)。</summary>
    public static WaferMap Map(double diameterMm, double w, double h, double d0PerCm2, int seed = 7)
    {
        var rnd = new Random(seed);
        var places = Place(diameterMm, w, h);
        var r = diameterMm / 2;
        var expected = Math.PI * r * r / 100 * d0PerCm2;
        var n = PoissonSample(rnd, expected);
        var defects = new List<(double X, double Y)>();
        while (defects.Count < n)
        {
            var x = (rnd.NextDouble() * 2 - 1) * r;
            var y = (rnd.NextDouble() * 2 - 1) * r;
            if (x * x + y * y <= r * r) defects.Add((x, y));
        }
        var dies = places.Select(p => new Die(p.X, p.Y, w, h,
            !defects.Any(d => Math.Abs(d.X - p.X) <= w / 2 && Math.Abs(d.Y - p.Y) <= h / 2))).ToList();
        return new WaferMap(diameterMm, dies, defects);
    }

    private static int PoissonSample(Random rnd, double mean)
    {
        if (mean > 60) return Math.Max(0, (int)Math.Round(mean + Math.Sqrt(mean) * Gauss(rnd)));
        var l = Math.Exp(-mean);
        var k = 0;
        var p = 1.0;
        do
        {
            k++;
            p *= rnd.NextDouble();
        }
        while (p > l);
        return k - 1;
    }

    private static double Gauss(Random rnd) =>
        Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(2 * Math.PI * rnd.NextDouble());

    /// <summary>良品 1 個あたりのウェハー代 (ドル)。</summary>
    public static double CostPerGoodDie(double waferPriceUsd, int diesPerWafer, double yield) =>
        diesPerWafer <= 0 || yield <= 0 ? double.PositiveInfinity : waferPriceUsd / (diesPerWafer * yield);
}
