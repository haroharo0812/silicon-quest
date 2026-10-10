namespace SiliconQuest.Core.Sim;

/// <summary>電圧を作る回路の種類。</summary>
public enum RegulatorKind
{
    /// <summary>スイッチで切り刻んでコイルとコンデンサでならす (降圧 DC-DC)。何相も並べられる。</summary>
    Buck,

    /// <summary>余った電圧を熱にして捨てる (リニアレギュレーター)。小さな電流向け。</summary>
    Ldo,
}

/// <summary>
/// 電源回路 1 つの設計値。部品の値はデータシートと業界の一般値からの推定 (機器ごとの実物の値は非公開)。
/// </summary>
public sealed record Regulator(
    string Name,
    RegulatorKind Kind,
    double Vin,
    double Vout,
    int Phases,
    double MaxCurrent,
    double PhaseRating = 0,
    double RdsHighMilliOhm = 0,
    double RdsLowMilliOhm = 0,
    double SwitchHz = 0,
    double InductorNanoH = 0,
    double DcrMilliOhm = 0,
    double LoadLineMilliOhm = 0,
    double TransitionNs = 0,
    double FixedPerPhaseW = 0);

/// <summary>ある電流での電源回路の計算結果。</summary>
public sealed record RegulatorResult(
    Regulator Reg,
    double Load,
    int ActivePhases,
    double PerPhase,
    double Duty,
    double VoutLoaded,
    double RippleA,
    double ConductionW,
    double SwitchingW,
    double FixedW,
    double OutputW)
{
    public double LossW => ConductionW + SwitchingW + FixedW;
    public double InputW => OutputW + LossW;
    public double Efficiency => InputW <= 0 ? 0 : OutputW / InputW;
    public bool OverRating => Reg.PhaseRating > 0 && PerPhase > Reg.PhaseRating;
}

/// <summary>
/// 電源の模型。
/// ・降圧 (バック) 回路: デューティ D = Vout/Vin。損失は導通 (I²R)・スイッチング (½·Vin·I·遷移時間·f)・固定分 (ゲート駆動など)
/// ・多相: 電流を相の数で割る。軽いときは相を減らす (フェーズシェディング) と固定分の損失が減る
/// ・ロードライン: 電流が増えるほど電圧を少し下げる (Vout − I·RLL)。急に負荷が抜けたときの跳ね上がりを抑える
/// ・LDO: 入力と出力の電圧の差 × 電流がそのまま熱になる
/// </summary>
public static class Power
{
    public static Regulator PcVcore { get; } = new("PC: CPU コア (VRM)", RegulatorKind.Buck, 12, 1.25, 16, 280,
        PhaseRating: 90, RdsHighMilliOhm: 4.0, RdsLowMilliOhm: 1.2, SwitchHz: 500e3, InductorNanoH: 150, DcrMilliOhm: 0.2,
        LoadLineMilliOhm: 0.9, TransitionNs: 8, FixedPerPhaseW: 0.35);

    public static Regulator PhoneCore { get; } = new("スマホ: SoC の CPU (PMIC)", RegulatorKind.Buck, 3.85, 0.75, 4, 12,
        PhaseRating: 5, RdsHighMilliOhm: 30, RdsLowMilliOhm: 15, SwitchHz: 2.4e6, InductorNanoH: 470, DcrMilliOhm: 25,
        LoadLineMilliOhm: 0, TransitionNs: 2, FixedPerPhaseW: 0.01);

    public static Regulator ServerGpu { get; } = new("サーバー: GPU コア (12V→0.8V)", RegulatorKind.Buck, 12, 0.80, 48, 1750,
        PhaseRating: 70, RdsHighMilliOhm: 4.0, RdsLowMilliOhm: 1.0, SwitchHz: 600e3, InductorNanoH: 100, DcrMilliOhm: 0.15,
        LoadLineMilliOhm: 0.05, TransitionNs: 6, FixedPerPhaseW: 0.35);

    public static Regulator McuLdo { get; } = new("電子機器: マイコン (LDO 5V→3.3V)", RegulatorKind.Ldo, 5.0, 3.3, 1, 0.8);

    public static IReadOnlyList<Regulator> Presets { get; } = [PcVcore, PhoneCore, ServerGpu, McuLdo];

    /// <summary>各プリセットの「ふだんの負荷」(A)。実験室の初期値。</summary>
    public static double TypicalLoad(Regulator r) => r == PcVcore ? 160 : r == PhoneCore ? 4 : r == ServerGpu ? 1200 : 0.05;

    /// <summary>電流 load (A) のときの計算。shedding=true なら、1 相 60% までに収まる最少の相数で動かす。</summary>
    public static RegulatorResult Compute(Regulator r, double load, bool shedding = false)
    {
        load = Math.Max(0, load);
        if (r.Kind == RegulatorKind.Ldo)
        {
            var heat = (r.Vin - r.Vout) * load;
            var quiescent = r.Vin * 0.0005;
            return new RegulatorResult(r, load, 1, load, r.Vout / r.Vin, r.Vout, 0, heat, 0, quiescent, r.Vout * load);
        }

        var phases = r.Phases;
        if (shedding && r.PhaseRating > 0)
            phases = Math.Clamp((int)Math.Ceiling(load / (r.PhaseRating * 0.6)), 1, r.Phases);
        var per = load / phases;
        var vout = r.Vout - load * r.LoadLineMilliOhm / 1000;
        var d = vout / r.Vin;
        var ripple = (r.Vin - vout) * d / (r.InductorNanoH * 1e-9 * r.SwitchHz);
        var irms2 = per * per + ripple * ripple / 12;
        var cond = phases * irms2 * (d * r.RdsHighMilliOhm + (1 - d) * r.RdsLowMilliOhm + r.DcrMilliOhm) / 1000;
        var sw = phases * 0.5 * r.Vin * per * r.TransitionNs * 1e-9 * r.SwitchHz;
        var fixedW = phases * r.FixedPerPhaseW * r.SwitchHz / 500e3;
        return new RegulatorResult(r, load, phases, per, d, vout, ripple, cond, sw, fixedW, vout * load);
    }

    /// <summary>電力 watts を、抵抗 milliOhm の配線 (バスバーなど) で volts で送ったときの損失 (W)。</summary>
    public static double DistributionLoss(double watts, double volts, double milliOhm) =>
        Math.Pow(watts / volts, 2) * milliOhm / 1000;
}
