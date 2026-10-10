using System.Text;
using SiliconQuest.Core.Lab;

namespace SiliconQuest.Tests;

internal static class Program
{
    /// <summary>
    /// dotnet run                          … 全テストを実行
    /// dotnet run -- --filter Yield        … 名前に Yield を含むものだけ
    /// dotnet run -- --dump-pc &lt;パス&gt;      … この PC を調べて控え (pc-snapshot.json) を書き出す
    /// dotnet run -- --make-icon &lt;パス&gt;
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var dump = Array.IndexOf(args, "--dump-pc");
        if (dump >= 0 && dump + 1 < args.Length)
        {
            var pc = PcProbe.Take();
            File.WriteAllText(args[dump + 1], pc.ToJson() + "\n", new UTF8Encoding(false));
            Console.WriteLine($"書き出しました: {args[dump + 1]} (SMBIOS {pc.SmbiosStructures} 構造・PCI {pc.Pci.Count} 個)");
            return 0;
        }

        var icon = Array.IndexOf(args, "--make-icon");
        if (icon >= 0 && icon + 1 < args.Length)
        {
            IconMaker.Write(args[icon + 1]);
            Console.WriteLine($"アイコンを書き出しました: {args[icon + 1]}");
            return 0;
        }

        var fi = Array.IndexOf(args, "--filter");
        return TestRunner.Run(fi >= 0 && fi + 1 < args.Length ? args[fi + 1] : null);
    }
}
