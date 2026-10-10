using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using SiliconQuest.App.Engine;
using SiliconQuest.App.Scenes;
using SiliconQuest.Core.Content;
using SiliconQuest.Core.Game;
using SiliconQuest.Core.Lab;

namespace SiliconQuest.App;

/// <summary>画面を自動で描いて PNG に保存する (--shots &lt;フォルダ&gt;)。窓は開かず、この PC も調べない (控えで描く)。</summary>
public static class Shots
{
    public static void SaveScaled(Bitmap src, string path, int scale)
    {
        using var big = new Bitmap(src.Width * scale, src.Height * scale, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(big))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(src, 0, 0, big.Width, big.Height);
        }
        big.Save(path, ImageFormat.Png);
    }

    public static int Run(string dir, PcSnapshot pc, int scale = 2)
    {
        Directory.CreateDirectory(dir);
        var progress = new GameProgress();
        for (var i = 1; i <= 5; i++) progress.Record(i, 300 + i * 30, 2 + i % 2);
        using var game = new Game(progress, Path.Combine(dir, "progress.json"), pc, null, headless: true);
        using var canvas = new PixelCanvas();
        var n = 0;

        void Shot(string name, Scene scene, double time = 1.0)
        {
            scene.Time = time;
            game.Go(scene, fade: false);
            game.Draw(canvas);
            SaveScaled(canvas.Buffer, Path.Combine(dir, name + ".png"), scale);
            n++;
        }

        Shot("00_title", new TitleScene(game));
        Shot("01_map", new MapScene(game, 6), 0.5);
        foreach (var stage in StageCatalog.All)
            for (var b = 0; b < stage.Beats.Count; b++)
            {
                var s = new StageScene(game, stage, b) { ArtTime = 4.5 };
                s.CompleteText();
                Shot($"s{stage.No:00}_{b + 1:00}_{stage.Beats[b].Scene}", s, 4.5);
            }

        var quiz = new QuizScene(game, StageCatalog.Get(5));
        Shot("90_quiz", quiz, 0.4);
        quiz.Choose(quiz.CorrectShownIndex);
        quiz.Update(3);
        Shot("91_quiz_correct", quiz, 1.0);
        Shot("92_result", new ResultScene(game, StageCatalog.Get(5), [1, 1, 2]), 3.0);
        var glossary = new GlossaryScene(game, () => new TitleScene(game));
        glossary.Select(20);
        Shot("93_glossary", glossary);
        var lab = new LabScene(game, () => new TitleScene(game));
        // (タブ, 選ぶ行, 名前): 代表的な画面を撮る
        (int Tab, int Row, string Name)[] labShots =
        [
            (0, 1, "transistor"), (1, 0, "yield_phone"), (1, 3, "yield_gpu"), (2, 0, "power_pc"), (2, 2, "power_server"),
            (3, 2, "signal_pcie5"), (3, 4, "signal_pcie7"), (4, 0, "schedule_pc"), (4, 2, "schedule_server"), (5, 0, "pc_board"), (5, 2, "pc_memory"), (6, 1, "devices_phone"), (6, 2, "devices_server"),
        ];
        foreach (var (tab, row, name) in labShots)
        {
            lab.Tab = tab;
            lab.Select(row);
            Shot($"95_lab_{tab}_{name}", lab, 2.5);
        }
        return n;
    }
}
