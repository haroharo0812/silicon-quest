using SiliconQuest.App;
using SiliconQuest.App.Art;
using SiliconQuest.App.Engine;
using SiliconQuest.App.Scenes;
using SiliconQuest.Core.Content;
using SiliconQuest.Core.Knowledge;
using SiliconQuest.Core.Lab;
using SiliconQuest.Core.Game;
using SiliconQuest.Core.Sim;

namespace SiliconQuest.Tests;

internal static class TestGame
{
    public static Game Create(GameProgress? progress = null) =>
        new(progress ?? new GameProgress(), Path.Combine(Path.GetTempPath(), "sq_never.json"), Shared.Pc, null, headless: true);
}

public static class TextFitTests
{
    [Test]
    public static void すべての台詞が会話窓3行に収まる()
    {
        using var game = TestGame.Create();
        foreach (var s in StageCatalog.All)
            foreach (var b in s.Beats)
            {
                var text = game.Facts.Fill(b.Text);
                var n = PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count;
                Assert.True(n <= Ui.DialogMaxLines, $"STAGE {s.No} {b.Scene}: {n} 行「{text}」");
            }
    }

    /// <summary>名簿の欄が長い PC (ボード名・CPU 名・メモリが長い) でも収まる。</summary>
    internal static PcSnapshot LongPc() => new()
    {
        CpuName = "AMD Ryzen Threadripper PRO 7995WX 96-Cores",
        BoardMaker = "ASUSTeK COMPUTER INC.",
        BoardProduct = "Pro WS WRX90E-SAGE SE",
        Chassis = "タワー",
        Memory = [.. Enumerable.Range(0, 8).Select(i => new MemoryModule { Type = "DDR5", FormFactor = "DIMM", SizeMb = 131072, SpeedMts = 5200, ConfiguredMts = 5200 })],
    };

    [Test]
    public static void すべての台詞が会話窓3行に収まる_長い名前のPC()
    {
        foreach (var facts in new[] { new QuestFacts(LongPc()), new QuestFacts(new PcSnapshot()) })
            foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            {
                var text = facts.Fill(b.Text);
                Assert.True(PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, text);
            }
    }

    [Test]
    public static void クイズと用語が枠に収まる()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(PixelCanvas.Wrap(q.Question, 320).Count <= 2, q.Question);
            Assert.True(q.Choices.All(c => PixelCanvas.Measure(c) <= 300), q.Question);
            Assert.True(PixelCanvas.Wrap("せいかい!  " + q.Explanation, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, q.Explanation);
        }
        foreach (var t in StageCatalog.All.SelectMany(s => s.Terms))
        {
            var wl = PixelCanvas.Wrap(t.Word, 184).Count;
            Assert.True(wl <= 2, t.Word);
            Assert.True(PixelCanvas.Wrap(t.Description, 184).Count <= 9 - wl, t.Word);
        }
        foreach (var s in StageCatalog.All)
        {
            Assert.True(PixelCanvas.Measure(s.Goal) <= 350, s.Goal);
            Assert.True(PixelCanvas.Measure($"STAGE {s.No}  {s.Title}") <= 290, s.Title);
        }
    }
}

public static class ArtTests
{
    [Test]
    public static void 台本の場面と描画関数が一対一()
    {
        var used = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToHashSet();
        foreach (var u in used) Assert.True(StageArt.Has(u), $"描画関数がない: {u}");
        foreach (var n in StageArt.SceneNames) Assert.True(used.Contains(n), $"使われていない: {n}");
    }

    private static void DrawAll(QuestFacts facts)
    {
        using var c = new PixelCanvas();
        var ctx = new ArtContext(facts);
        var plain = new List<string>();
        foreach (var name in StageArt.SceneNames)
            foreach (var t in new[] { 0.0, 0.4, 1.9, 3.3, 5.2, 13.7 })
            {
                c.Clear(0);
                StageArt.Draw(name, c, t, ctx);
                var colors = new HashSet<int>();
                for (var y = StageArt.Top; y < StageArt.Bottom; y += 7)
                    for (var x = 0; x < PixelCanvas.W; x += 7)
                        colors.Add(c.Buffer.GetPixel(x, y).ToArgb());
                if (colors.Count < 3) plain.Add($"{name} t={t}");
                for (var y = StageArt.Bottom + 4; y < PixelCanvas.H; y += 3)
                    for (var x = 0; x < PixelCanvas.W; x += 3)
                        Assert.Equal(System.Drawing.Color.Black.ToArgb(), c.Buffer.GetPixel(x, y).ToArgb(), $"{name} t={t} が会話窓 ({x},{y}) に描いた");
            }
        Assert.True(plain.Count == 0, "ほぼ無地: " + string.Join(", ", plain));
    }

    [Test]
    public static void 控えのPCで全場面を描ける() => DrawAll(Shared.Facts);

    [Test]
    public static void 空のPCや長い名前のPCでも全場面を描ける()
    {
        DrawAll(new QuestFacts(new PcSnapshot()));
        DrawAll(new QuestFacts(TextFitTests.LongPc()));
    }
}

public static class SceneTests
{
    [Test]
    public static void 台詞は1回目で全文2回目で次へ()
    {
        using var game = TestGame.Create();
        var s = new StageScene(game, StageCatalog.Get(1));
        game.Go(s, fade: false);
        s.Update(0.05);
        Assert.False(s.TextDone);
        s.Next();
        Assert.True(s.TextDone);
        s.Next();
        Assert.Equal(1, s.BeatIndex);
        s.Prev();
        Assert.Equal(0, s.BeatIndex);
    }

    [Test]
    public static void 最後のコマの次はクイズ_クイズの後は結果()
    {
        using var game = TestGame.Create();
        var st = StageCatalog.Get(10);
        var s = new StageScene(game, st, st.Beats.Count - 1);
        game.Go(s, fade: false);
        s.CompleteText();
        s.Next();
        var q = (QuizScene)game.Current;
        for (var i = 0; i < st.Quiz.Count; i++)
        {
            q.Choose(q.CorrectShownIndex);
            q.NextQuestion();
        }
        Assert.True(game.Current is ResultScene);
        Assert.True(game.Progress.Of(10).Cleared);
    }

    [Test]
    public static void マップは12ステージで鍵のかかった所には入れない()
    {
        using var game = TestGame.Create();
        Assert.Equal(12, MapScene.Nodes.Length);
        var m = new MapScene(game, 5);
        game.Go(m, fade: false);
        m.Key(Keys.Enter);
        Assert.True(game.Current is MapScene);
        game.Go(new MapScene(game, 1), fade: false);
        game.Current.Key(Keys.Enter);
        Assert.True(game.Current is StageScene);
    }

    [Test]
    public static void タイトルから各画面へ()
    {
        using var game = TestGame.Create();
        void Pick(int index, Type expected)
        {
            var t = new TitleScene(game);
            game.Go(t, fade: false);
            for (var i = 0; i < index; i++) t.Key(Keys.Down);
            t.Key(Keys.Enter);
            Assert.Equal(expected, game.Current.GetType());
        }
        Pick(0, typeof(MapScene));
        Pick(1, typeof(LabScene));
        Pick(2, typeof(GlossaryScene));
    }

    [Test]
    public static void 図鑑の全項目を描ける()
    {
        using var game = TestGame.Create();
        var g = new GlossaryScene(game, () => new TitleScene(game));
        game.Go(g, fade: false);
        using var c = new PixelCanvas();
        var n = StageCatalog.All.Sum(s => s.Terms.Count);
        for (var i = 0; i < n; i++)
        {
            g.Select(i);
            g.Draw(c);
        }
        g.Key(Keys.Escape);
        Assert.True(game.Current is TitleScene);
    }

    [Test]
    public static void 実験室の全タブ全行を描ける()
    {
        using var game = TestGame.Create();
        var w = new LabScene(game, () => new TitleScene(game));
        game.Go(w, fade: false);
        using var c = new PixelCanvas();
        for (var tab = 0; tab < LabScene.Tabs.Length; tab++)
        {
            w.Tab = tab;
            for (var i = 0; i < 12; i++)
            {
                w.Select(i);
                foreach (var dir in new[] { -1, 1, 1, 1 }) { w.Adjust(dir); w.Time += 0.7; w.Draw(c); }
            }
        }
        w.Key(Keys.Right);
        w.Key(Keys.Down);
        w.Key(Keys.Q);
        w.Key(Keys.E);
        w.Key(Keys.Escape);
        Assert.True(game.Current is TitleScene);
    }

    [Test]
    public static void 実験室の値の変え方()
    {
        using var game = TestGame.Create();
        var w = new LabScene(game, () => new TitleScene(game));
        game.Go(w, fade: false);
        w.Tab = 0;
        for (var i = 0; i < 30; i++) w.Key(Keys.E);
        Assert.Equal(1.0, w.GateRatio);
        w.Key(Keys.T);
        Assert.Equal(85.0, w.Temp);
        w.Tab = 1;
        w.Select(3);
        Assert.Equal(Devices.Chips[3].D0, w.D0);
        var before = w.Map().Good;
        for (var i = 0; i < 10; i++) w.Key(Keys.E);
        Assert.True(w.D0 > Devices.Chips[3].D0);
        Assert.True(w.Map().Good < before, "欠陥を増やすと良品が減る");
        w.Tab = 2;
        w.Select(0);
        w.Key(Keys.S);
        Assert.True(w.Shedding);
        for (var i = 0; i < 40; i++) w.Key(Keys.Q);
        Assert.True(w.PowerResult().ActivePhases < Power.PcVcore.Phases, "軽い負荷で相が減る");
        w.Tab = 3;
        w.Key(Keys.M);
        Assert.Equal(1, w.MaterialIndex);
        for (var i = 0; i < 50; i++) w.Key(Keys.E);
        Assert.Equal(40, w.Inches);
        w.Tab = 5;
        w.Key(Keys.R);
        Assert.False(game.Pc.FromThisPc, "テスト中は調べ直さない");
    }
}

public static class ShotTests
{
    [Test]
    public static void 自動撮影で全画面を保存する()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sq_shots_" + Guid.NewGuid().ToString("N")[..8]);
        var n = Shots.Run(dir, Shared.Pc, 1);
        var beats = StageCatalog.All.Sum(s => s.Beats.Count);
        Assert.Equal(2 + beats + 4 + 13, n);
        Assert.Equal(n, Directory.GetFiles(dir, "*.png").Length);
        Directory.Delete(dir, true);
    }
}
