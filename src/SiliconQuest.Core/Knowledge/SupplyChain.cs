namespace SiliconQuest.Core.Knowledge;

/// <summary>材料から出荷までの 1 工程。Lane は図の段 (0 材料 / 1 チップ / 2 基板・部品 / 3 組立・出荷)。</summary>
public sealed record SupplyStep(string Id, string Name, string Where, int Lane, int Days, string[] After, Certainty Certainty);

/// <summary>工程の開始日と終了日を計算したもの。</summary>
public sealed record ScheduledStep(SupplyStep Step, int Start)
{
    public int End => Start + Step.Days;
}

/// <summary>
/// 機器ごとの「材料 → 各工場 → 出荷」の流れ。工程の順番と場所は公開情報にもとづく。
/// 日数はサイクルタイムの報道値 (先端ロジック 3〜6 か月) などからの推定で、在庫や待ちは含めない。
/// </summary>
public static class SupplyChain
{
    public static readonly string[] LaneNames = ["材料", "チップ", "基板・部品", "組立・出荷"];

    private static SupplyStep S(string id, string name, string where, int lane, int days, Certainty c, params string[] after) =>
        new(id, name, where, lane, days, after, c);

    private static readonly SupplyStep[] Silicon =
    [
        S("mg", "珪石→金属シリコン", "アーク炉 (ノルウェー・ブラジル・中国など)", 0, 10, Certainty.Estimated),
        S("poly", "ポリシリコン (11N)", "シーメンス法 (ドイツ・米国・日本など)", 0, 14, Certainty.Estimated, "mg"),
        S("wafer", "単結晶→ウェハー", "信越化学・SUMCO など (日本 2 社で過半)", 0, 30, Certainty.Estimated, "poly"),
    ];

    public static IReadOnlyList<SupplyStep> Steps(DeviceClass c) => c switch
    {
        DeviceClass.Pc =>
        [
            .. Silicon,
            S("fe", "前工程 (18A)", "Intel アリゾナ Fab 52", 1, 100, Certainty.Estimated, "wafer"),
            S("sort", "ウェハーテスト", "同じ工場", 1, 7, Certainty.Estimated, "fe"),
            S("be", "後工程 Foveros・パッケージ", "Intel の組立テスト拠点 (マレーシアなど)", 1, 30, Certainty.Estimated, "sort"),
            S("pcb", "マザーボードの基板 (8 層)", "台湾・中国の基板メーカー", 2, 21, Certainty.Estimated),
            S("parts", "VRM・コネクタなどの部品", "部品メーカー → 代理店", 2, 30, Certainty.Estimated),
            S("smt", "実装・BIOS 書込み・検査", "マザーボードメーカーの工場", 3, 10, Certainty.Estimated, "pcb", "parts"),
            S("pc", "PC に組立・出荷", "PC メーカー → 海上輸送", 3, 25, Certainty.Estimated, "be", "smt"),
        ],
        DeviceClass.Phone =>
        [
            .. Silicon,
            S("fe", "前工程 (N3P)", "TSMC 台湾", 1, 100, Certainty.Estimated, "wafer"),
            S("sort", "ウェハーテスト", "TSMC", 1, 7, Certainty.Estimated, "fe"),
            S("dram", "LPDDR5X (DRAM)", "メモリメーカー (韓国・日本・米国)", 2, 90, Certainty.Estimated, "wafer"),
            S("be", "後工程 InFO-PoP", "TSMC (DRAM を重ねる)", 1, 25, Certainty.Estimated, "sort", "dram"),
            S("pcb", "基板 (HDI・SLP)", "台湾・中国・韓国の基板メーカー", 2, 28, Certainty.Estimated),
            S("smt", "実装・RF 校正・検査", "EMS (中国・インド)", 3, 10, Certainty.Estimated, "be", "pcb"),
            S("set", "組立・出荷", "EMS → 航空便", 3, 7, Certainty.Estimated, "smt"),
        ],
        DeviceClass.Server =>
        [
            .. Silicon,
            S("fe", "前工程 (4NP)", "TSMC 台湾", 1, 110, Certainty.Estimated, "wafer"),
            S("sort", "ウェハーテスト", "TSMC", 1, 7, Certainty.Estimated, "fe"),
            S("hbm", "HBM (12 段に積む)", "SK hynix・Samsung・Micron", 2, 100, Certainty.Estimated, "wafer"),
            S("be", "後工程 CoWoS-L", "TSMC (GPU と HBM を並べる)", 1, 45, Certainty.Estimated, "sort", "hbm"),
            S("pcb", "GPU ベースボード (20 層超)", "台湾の高多層基板メーカー", 2, 45, Certainty.Estimated),
            S("smt", "実装・検査", "ODM (Wistron・Foxconn など)", 3, 14, Certainty.Estimated, "be", "pcb"),
            S("rack", "ラック統合・高温試験", "ODM (L11 = ラック完成品)", 3, 21, Certainty.Estimated, "smt"),
            S("ship", "出荷", "データセンターへ", 3, 10, Certainty.Estimated, "rack"),
        ],
        _ =>
        [
            .. Silicon,
            S("fe", "前工程 (40nm・200mm)", "マイコンメーカーの工場・ファウンドリー", 1, 60, Certainty.Estimated, "wafer"),
            S("sort", "ウェハーテスト", "同じ工場", 1, 5, Certainty.Estimated, "fe"),
            S("be", "後工程 QFN (ワイヤーボンド)", "東南アジアの OSAT", 1, 21, Certainty.Estimated, "sort"),
            S("dist", "代理店の在庫", "国内外の代理店", 1, 14, Certainty.Estimated, "be"),
            S("pcb", "基板 (2 層)", "国内・アジアの基板メーカー", 2, 7, Certainty.Estimated),
            S("smt", "実装・書込み・検査", "機器メーカー・EMS", 3, 5, Certainty.Estimated, "dist", "pcb"),
            S("set", "製品に組立・出荷", "機器メーカー", 3, 10, Certainty.Estimated, "smt"),
        ],
    };

    /// <summary>
    /// 前の工程が終わってから始める (いちばん早い日程)。前の工程の無い基板・部品は、
    /// 組立の日に間に合うよう「後ろから」合わせて始める (ジャストインタイム)。
    /// </summary>
    public static IReadOnlyList<ScheduledStep> Schedule(DeviceClass c)
    {
        var steps = Steps(c);
        var start = new Dictionary<string, int>();
        int End(string id) => start[id] + steps.First(s => s.Id == id).Days;
        foreach (var s in steps)
            start[s.Id] = s.After.Length == 0 ? 0 : s.After.Max(End);

        // 前の無い工程 (材料以外) は、後に続く工程の開始に間に合う最も遅い日に寄せる
        foreach (var s in steps.Where(x => x.After.Length == 0 && x.Lane != 0))
        {
            var next = steps.Where(x => x.After.Contains(s.Id)).Select(x => start[x.Id]).DefaultIfEmpty(0).Min();
            start[s.Id] = Math.Max(0, next - s.Days);
        }
        return steps.Select(s => new ScheduledStep(s, start[s.Id])).ToList();
    }

    public static int TotalDays(DeviceClass c) => Schedule(c).Max(s => s.End);
}
