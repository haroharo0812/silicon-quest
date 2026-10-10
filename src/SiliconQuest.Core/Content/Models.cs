namespace SiliconQuest.Core.Content;

/// <summary>
/// 1 コマ分の解説。画面上のアニメーション (Scene) と、下の会話窓に出す台詞の組。
/// 台詞の {key} は <see cref="QuestFacts"/> の値 (模型で計算した値・この PC の実測) に置き換えて表示する。
/// </summary>
public sealed record Beat(string Scene, string Speaker, string Text);

/// <summary>ステージ終わりのクイズ 1 問。Answer は Choices の添字。</summary>
public sealed record QuizQuestion(string Question, string[] Choices, int Answer, string Explanation);

/// <summary>図鑑に載る用語。クリアしたステージの用語だけ読める。</summary>
public sealed record Term(string Word, string Description, int Stage);

public sealed class Stage
{
    public required int No { get; init; }
    public required string Title { get; init; }
    public required string MapName { get; init; }
    public required Phase Phase { get; init; }
    public required string Goal { get; init; }
    public required IReadOnlyList<Beat> Beats { get; init; }
    public required IReadOnlyList<QuizQuestion> Quiz { get; init; }
    public required IReadOnlyList<Term> Terms { get; init; }
}

/// <summary>旅の地方 (半導体の挙動 → 基板の挙動 → チップの工場 → 基板の工場 → 出荷)。</summary>
public enum Phase
{
    Semi,
    Board,
    Fab,
    Pcb,
    Ship,
}

public static class PhaseText
{
    public static string Name(Phase p) => p switch
    {
        Phase.Semi => "半導体",
        Phase.Board => "基板",
        Phase.Fab => "チップ工場",
        Phase.Pcb => "基板工場",
        _ => "出荷",
    };
}
