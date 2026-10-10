using SiliconQuest.App.Engine;
using SiliconQuest.Core.Game;
using SiliconQuest.Core.Lab;

namespace SiliconQuest.App;

internal static class Program
{
    /// <summary>
    /// 起動。引数:
    ///   --shots &lt;フォルダ&gt;   全画面を PNG に書き出して終了 (窓は開かない。この PC は調べず控えで描く)
    ///   --probe            この PC を調べて JSON を標準出力へ出して終了
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var shots = Array.IndexOf(args, "--shots");
        if (shots >= 0 && shots + 1 < args.Length)
        {
            Shots.Run(Path.GetFullPath(args[shots + 1]), PcProbe.Embedded());
            return 0;
        }

        // 起動のたびに調べる (読むだけ・管理者権限なし・数十ミリ秒)。調べられなければ控え。
        var pc = PcProbe.TakeOrEmbedded(PcProbe.DefaultPath);
        var progressPath = GameProgress.DefaultPath;
        using var game = new Game(GameProgress.Load(progressPath), progressPath, pc, PcProbe.DefaultPath);
        Application.Run(new GameForm(game));
        return 0;
    }
}
