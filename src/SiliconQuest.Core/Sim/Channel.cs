namespace SiliconQuest.Core.Sim;

/// <summary>基板の材料。Dk = 比誘電率、Df = 誘電正接 (どれだけ信号のエネルギーを熱に変えるか)。値は代表値 (推定)。</summary>
public sealed record BoardMaterial(string Name, double Dk, double Df, double CopperFactor, string Where);

/// <summary>高速の信号の規格。Nyquist = 1 記号の時間の半分の周期の周波数 (ここで損失を測る)。</summary>
public sealed record Link(string Name, double GigaTransfers, int BitsPerSymbol, double NyquistGHz, double BudgetDb, double OtherLossDb, bool BudgetEstimated);

/// <summary>ある材料・規格での計算結果。</summary>
public sealed record ChannelResult(Link Link, BoardMaterial Material, double LossPerInchDb, double BoardBudgetDb, double MaxInches)
{
    public double MaxCm => MaxInches * 2.54;

    /// <summary>距離 inches の配線での損失の合計 (dB、基板以外を含む)。</summary>
    public double TotalLoss(double inches) => LossPerInchDb * inches + Link.OtherLossDb;

    /// <summary>目の開き (0〜1)。損失の予算に対する余裕で決める模型。PAM4 は 3 つの目に分けるので 1/3。</summary>
    public double EyeOpening(double inches)
    {
        var margin = 1 - TotalLoss(inches) / Link.BudgetDb;
        var open = Math.Clamp(margin * 2.2, 0, 1);
        return Link.BitsPerSymbol == 2 ? open / 3 : open;
    }
}

/// <summary>
/// 基板の配線の損失の模型。
/// ・誘電体の損失 (dB/inch) ≈ 2.3 · f(GHz) · Df · √Dk
/// ・導体 (銅) の損失 (dB/inch) ≈ 係数 · √f(GHz) (表面の凸凹が大きいほど係数が大きい)
/// 規格の損失の予算から、基板以外 (パッケージ・コネクタ・相手の基板) の分を引いた残りが、配線に使える分。
/// </summary>
public static class Channel
{
    public static IReadOnlyList<BoardMaterial> Materials { get; } =
    [
        new("FR-4 (標準)", 4.2, 0.020, 0.10, "普及帯の PC・電子機器"),
        new("FR-4 (中損失)", 3.8, 0.010, 0.09, "ハイエンド PC"),
        new("低損失 (MEGTRON 6 級)", 3.4, 0.004, 0.075, "サーバー"),
        new("超低損失 (MEGTRON 7/8 級)", 3.3, 0.002, 0.07, "AI サーバー"),
    ];

    /// <summary>
    /// PCIe の予算は PCI-SIG の基本仕様で示される全体の損失 (Gen3 22dB・Gen4 28dB・Gen5 36dB・Gen6 32dB)。
    /// Gen7 と DDR5 の予算はこのゲームの推定。
    /// </summary>
    public static IReadOnlyList<Link> Links { get; } =
    [
        new("PCIe 3.0", 8, 1, 4, 22, 9, false),
        new("PCIe 4.0", 16, 1, 8, 28, 11, false),
        new("PCIe 5.0", 32, 1, 16, 36, 15, false),
        new("PCIe 6.0", 64, 2, 16, 32, 14, false),
        new("PCIe 7.0", 128, 2, 32, 36, 16, true),
        new("DDR5-6400", 6.4, 1, 3.2, 12, 5, true),
    ];

    public static double LossPerInch(BoardMaterial m, double ghz) =>
        2.3 * ghz * m.Df * Math.Sqrt(m.Dk) + m.CopperFactor * Math.Sqrt(ghz);

    public static ChannelResult Compute(Link link, BoardMaterial m)
    {
        var per = LossPerInch(m, link.NyquistGHz);
        var board = Math.Max(0, link.BudgetDb - link.OtherLossDb);
        return new ChannelResult(link, m, per, board, board / per);
    }

    /// <summary>1 レーン片方向の生の速さ (Gbps) = 転送数 (GT/s)。PAM4 は 1 回に 2 ビット送るので、周波数は同じでも 2 倍。</summary>
    public static double LaneGbps(Link l) => l.GigaTransfers;

    /// <summary>PCIe x16 の片方向のおおよその帯域 (GB/s)。</summary>
    public static double X16GBps(Link l) => l.GigaTransfers * 16 / 8 * (l.Name.Contains("3.0") || l.Name.Contains("4.0") || l.Name.Contains("5.0") ? 128.0 / 130 : 1.0);
}
