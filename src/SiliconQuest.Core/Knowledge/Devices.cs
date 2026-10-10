using SiliconQuest.Core.Sim;

namespace SiliconQuest.Core.Knowledge;

/// <summary>このゲームで扱う 4 種の機器。</summary>
public enum DeviceClass
{
    Pc,
    Phone,
    Server,
    Embedded,
}

/// <summary>情報の確かさ。画面に札として出す。</summary>
public enum Certainty
{
    /// <summary>メーカー・標準化団体の発表などで確かめた。</summary>
    Confirmed,

    /// <summary>報道・業界の推計 (メーカーは非公表)。</summary>
    Reported,

    /// <summary>確かめられなかったので、合理的に推定した。</summary>
    Estimated,
}

/// <summary>機器 1 種の代表的な姿 (2026-10 時点)。</summary>
public sealed record DeviceProfile(
    DeviceClass Class,
    string Name,
    string Short,
    string Example,
    string Chip,
    string Node,
    string Package,
    string Memory,
    string BoardLayers,
    string BoardNote,
    string PowerIn,
    string Io,
    string Boot,
    int Parts,
    Certainty PartsCertainty);

/// <summary>チップ 1 種 (歩留まりの実験で使う)。面積・価格の多くは推定。</summary>
public sealed record ChipSpec(
    string Name,
    DeviceClass Class,
    string Node,
    double WaferMm,
    double DieW,
    double DieH,
    double D0,
    double WaferPriceUsd,
    Certainty Certainty,
    string Note)
{
    public double Area => DieW * DieH;
}

public static class Devices
{
    public static string Name(DeviceClass c) => c switch
    {
        DeviceClass.Pc => "PC 向け",
        DeviceClass.Phone => "スマホ向け",
        DeviceClass.Server => "ハイクラスサーバー向け",
        _ => "電子デバイス向け",
    };

    public static string CertaintyText(Certainty c) => c switch
    {
        Certainty.Confirmed => "確認済",
        Certainty.Reported => "報道",
        _ => "推定",
    };

    public static IReadOnlyList<DeviceProfile> All { get; } =
    [
        new(DeviceClass.Pc, "PC 向け", "PC",
            "ATX マザーボード + Core Ultra (Panther Lake 等)",
            "CPU (タイルを積んだもの)", "Intel 18A / TSMC N3",
            "Foveros・EMIB + FCBGA (ABF 基板)",
            "DDR5 DIMM (2 枚 × 2 サブチャネル)",
            "6〜8 層 (上位 8〜12 層)", "FR-4、厚さ 1.6mm、305×244mm (ATX)",
            "ATX 電源 12V・5VSB、CPU は 8 ピン 12V",
            "PCIe 5.0、USB4、M.2 NVMe",
            "EC/Super I/O → PS_ON# → PWR_OK → CSME → BIOS",
            2000, Certainty.Estimated),
        new(DeviceClass.Phone, "スマホ向け", "スマホ",
            "スマホのロジックボード + A19 Pro・Snapdragon 8 Elite Gen 5 等",
            "SoC (CPU・GPU・NPU・モデム制御を 1 枚に)", "TSMC N3P",
            "InFO-PoP (DRAM を真上に重ねる)",
            "LPDDR5X (最大 10.7Gbps)、UFS 4",
            "10〜12 層 Any-layer HDI / SLP", "2 枚重ねのサンドイッチ構造、厚さ 1mm 未満",
            "電池 3.85V → PMIC で十数系統",
            "LPDDR5X・UFS・MIPI・USB-C",
            "PMIC → Boot ROM → 署名つきローダー",
            1500, Certainty.Estimated),
        new(DeviceClass.Server, "ハイクラスサーバー向け", "サーバー",
            "2 ソケットのサーバー板 + AI GPU ベースボード (8 GPU)",
            "AI GPU (2 ダイ) + サーバー CPU", "TSMC 4NP・N3P・N2",
            "CoWoS-L + HBM3E/HBM4 (メモリを横に 8 個)",
            "HBM (1 スタック 2048 ビット) + DDR5 RDIMM",
            "16〜24 層、GPU ベースボードは 20〜32 層超", "低損失材 (MEGTRON 6〜8 級)、厚さ 2.4mm 以上",
            "ラックの 54V バスバー → 12V → 0.8V",
            "PCIe 6.0、NVLink、CXL、800G Ethernet",
            "BMC が先に起動 → CPLD が電源を順に → POST 数分",
            4000, Certainty.Estimated),
        new(DeviceClass.Embedded, "電子デバイス向け", "電子機器",
            "家電・IoT のマイコン基板 (STM32・RA 等)",
            "マイコン (CPU + フラッシュ + 周辺回路)", "40nm 前後 (先端は 18nm FD-SOI)",
            "QFN・LQFP (ワイヤーボンド)",
            "内蔵フラッシュ・SRAM",
            "2〜4 層", "FR-4 (家電の電源基板は紙フェノールも)",
            "USB 5V や AC アダプター → LDO で 3.3V",
            "UART・I2C・SPI・CAN・GPIO",
            "パワーオンリセット → リセットベクターから内蔵フラッシュ",
            100, Certainty.Estimated),
    ];

    public static DeviceProfile Get(DeviceClass c) => All.First(d => d.Class == c);

    /// <summary>
    /// 歩留まりの実験に使うチップ。ダイの面積は多くが非公表のため推定。ウェハー価格は報道値か推定。
    /// D0 (欠陥密度) は成熟した工程で 0.05〜0.1 個/cm² が通説 (推定)。
    /// </summary>
    public static IReadOnlyList<ChipSpec> Chips { get; } =
    [
        new("スマホ SoC", DeviceClass.Phone, "N3P", 300, 10.5, 10.0, 0.08, 20000, Certainty.Estimated, "面積約 100mm² 級 (非公表)・N3 ウェハー約 2 万ドル (推定)"),
        new("PC の CPU タイル", DeviceClass.Pc, "18A", 300, 10.0, 11.0, 0.15, 25000, Certainty.Estimated, "立上げ期は欠陥が多い想定 (D0 0.15)"),
        new("サーバー CPU のチップレット", DeviceClass.Server, "N2", 300, 8.0, 9.0, 0.10, 30000, Certainty.Reported, "N2 ウェハー約 3 万ドル (報道)"),
        new("AI GPU のダイ 1 枚", DeviceClass.Server, "4NP", 300, 26.0, 31.0, 0.07, 17000, Certainty.Estimated, "露光の上限 858mm² 近く (2 枚で 1 個の GPU)"),
        new("マイコン", DeviceClass.Embedded, "40nm", 200, 3.0, 3.0, 0.10, 1500, Certainty.Estimated, "200mm ウェハー・成熟した工程"),
        new("DRAM (16Gb)", DeviceClass.Pc, "1b", 300, 7.0, 9.5, 0.10, 8000, Certainty.Estimated, "メモリは予備の行・列で不良を救う"),
    ];
}
