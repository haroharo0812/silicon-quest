using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace SiliconQuest.Core.Lab;

/// <summary>メモリ 1 枚。</summary>
public sealed class MemoryModule
{
    public string Locator { get; set; } = "";
    public int SizeMb { get; set; }
    public string Type { get; set; } = "";
    public string FormFactor { get; set; } = "";
    public int SpeedMts { get; set; }
    public int ConfiguredMts { get; set; }
    public int VoltageMv { get; set; }
    public string Maker { get; set; } = "";
    public string Part { get; set; } = "";
}

/// <summary>拡張スロット 1 つ。</summary>
public sealed class SlotInfo
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public bool InUse { get; set; }
}

/// <summary>PCI のデバイス 1 つ (ベンダー ID・デバイス ID・名前・種類)。個体を区別する番号は持たない。</summary>
public sealed class PciDevice
{
    public string Vendor { get; set; } = "";
    public string Device { get; set; } = "";
    public string Name { get; set; } = "";
    public string Class { get; set; } = "";
}

/// <summary>
/// この PC の「基板まわり」の実測。SMBIOS (ファームウェアが残す機械の名簿) と PnP のデバイスツリーから読む。
/// 製造番号・UUID・資産番号は読まない。
/// </summary>
public sealed class PcSnapshot
{
    public string TakenAt { get; set; } = "";
    public bool FromThisPc { get; set; }
    public string SmbiosVersion { get; set; } = "";
    public string BiosVendor { get; set; } = "";
    public string BiosVersion { get; set; } = "";
    public string BiosDate { get; set; } = "";
    public string SystemMaker { get; set; } = "";
    public string SystemProduct { get; set; } = "";
    public string BoardMaker { get; set; } = "";
    public string BoardProduct { get; set; } = "";
    public string Chassis { get; set; } = "";
    public string CpuName { get; set; } = "";
    public string CpuSocket { get; set; } = "";
    public double CpuVoltage { get; set; }
    public int CpuExternalClockMhz { get; set; }
    public int CpuMaxMhz { get; set; }
    public int CpuCores { get; set; }
    public int CpuThreads { get; set; }
    public List<MemoryModule> Memory { get; set; } = [];
    public List<SlotInfo> Slots { get; set; } = [];
    public List<PciDevice> Pci { get; set; } = [];
    public int DeviceNodes { get; set; }
    public int UsbDevices { get; set; }
    public int SmbiosStructures { get; set; }

    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static PcSnapshot? FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<PcSnapshot>(json, Json);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>名簿に名前が入っていないとき (OEM が "Default string" のまま出荷した場合など)。</summary>
    public static bool IsPlaceholder(string s) =>
        string.IsNullOrWhiteSpace(s) || s.Equals("Default string", StringComparison.OrdinalIgnoreCase)
        || s.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase) || s.Equals("System Product Name", StringComparison.OrdinalIgnoreCase);

    /// <summary>ベンダー ID ごとの数 (多い順)。</summary>
    public IReadOnlyList<(string Vendor, int Count)> PciByVendor() =>
        Pci.GroupBy(p => p.Vendor).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ToList();
}

/// <summary>SMBIOS の 1 構造 (書式部分のバイト列と、うしろの文字列)。</summary>
public sealed record SmbiosStructure(int Type, byte[] Data, IReadOnlyList<string> Strings)
{
    public int Length => Data.Length;

    public byte Byte(int off) => off < Data.Length ? Data[off] : (byte)0;

    public int Word(int off) => off + 1 < Data.Length ? BitConverter.ToUInt16(Data, off) : 0;

    public long DWord(int off) => off + 3 < Data.Length ? BitConverter.ToUInt32(Data, off) : 0;

    /// <summary>書式部分の off バイト目が指す文字列 (1 始まり、0 は「なし」)。</summary>
    public string Str(int off)
    {
        var i = Byte(off);
        return i >= 1 && i <= Strings.Count ? Strings[i - 1].Trim() : "";
    }
}

/// <summary>
/// 管理者権限なしで、Windows の API を直接呼んで調べる。どれも読むだけ。
/// ・GetSystemFirmwareTable('RSMB') … SMBIOS (DMTF DSP0134) の生データ
/// ・cfgmgr32 (CM_*) … PnP のデバイスツリー (PCI・USB の数)
/// ・レジストリ HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0 … CPU の名前
/// </summary>
public static class PcProbe
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetSystemFirmwareTable(uint provider, uint tableId, byte[]? buffer, uint size);

    public static byte[] RawSmbios()
    {
        if (!OperatingSystem.IsWindows()) return [];
        const uint rsmb = 'R' << 24 | 'S' << 16 | 'M' << 8 | 'B';
        var size = GetSystemFirmwareTable(rsmb, 0, null, 0);
        if (size == 0) return [];
        var buf = new byte[size];
        GetSystemFirmwareTable(rsmb, 0, buf, size);
        return buf;
    }

    /// <summary>[種類 1][長さ 1][ハンドル 2][本体…] のあとに NUL 区切りの文字列、NUL NUL で終わる。先頭 8 バイトは Windows のヘッダー。</summary>
    public static (string Version, IReadOnlyList<SmbiosStructure> Items) ParseSmbios(byte[] raw)
    {
        var list = new List<SmbiosStructure>();
        if (raw.Length < 8) return ("", list);
        var version = $"{raw[1]}.{raw[2]}";
        var len = BitConverter.ToInt32(raw, 4);
        var pos = 8;
        var end = Math.Min(raw.Length, 8 + len);
        while (pos + 4 <= end)
        {
            var type = raw[pos];
            var flen = raw[pos + 1];
            if (flen < 4 || pos + flen > end) break;
            var data = raw.AsSpan(pos, flen).ToArray();
            var s = pos + flen;
            var strings = new List<string>();
            var start = s;
            while (s + 1 < end && !(raw[s] == 0 && raw[s + 1] == 0))
            {
                if (raw[s] == 0)
                {
                    strings.Add(Encoding.ASCII.GetString(raw, start, s - start));
                    start = s + 1;
                }
                s++;
            }
            if (s > start) strings.Add(Encoding.ASCII.GetString(raw, start, s - start));
            list.Add(new SmbiosStructure(type, data, strings));
            if (type == 127) break;
            pos = s + 2;
        }
        return (version, list);
    }

    public static string MemoryType(int code) => code switch
    {
        0x12 => "DDR",
        0x13 => "DDR2",
        0x18 => "DDR3",
        0x1A => "DDR4",
        0x1B => "LPDDR",
        0x1C => "LPDDR2",
        0x1D => "LPDDR3",
        0x1E => "LPDDR4",
        0x20 => "HBM",
        0x21 => "HBM2",
        0x22 => "DDR5",
        0x23 => "LPDDR5",
        0x24 => "HBM3",
        _ => code == 0 ? "" : $"種類 0x{code:X2}",
    };

    public static string FormFactor(int code) => code switch
    {
        0x09 => "DIMM",
        0x0D => "SO-DIMM",
        0x05 => "基板に直付け",
        0x0F => "FB-DIMM",
        0x10 => "ダイ",
        0x11 => "CAMM",
        _ => code == 0 ? "" : $"形 0x{code:X2}",
    };

    public static string ChassisType(int code) => (code & 0x7F) switch
    {
        0x03 => "デスクトップ",
        0x04 => "薄型デスクトップ",
        0x06 => "ミニタワー",
        0x07 => "タワー",
        0x08 => "ポータブル",
        0x09 => "ラップトップ",
        0x0A => "ノートブック",
        0x0D => "一体型",
        0x0E => "サブノート",
        0x11 => "サーバー",
        0x17 => "ラックマウント",
        0x1E => "タブレット",
        0x1F => "2 in 1",
        0x20 => "取り外せるノート",
        0x23 => "ミニ PC",
        0x24 => "スティック PC",
        _ => $"種類 {code & 0x7F}",
    };

    public static string SlotType(int code) => code switch
    {
        >= 0xA5 and <= 0xAA => "PCI Express",
        >= 0xB0 and <= 0xB6 => "PCI Express Gen2",
        >= 0xB8 and <= 0xBD => "PCI Express Gen3",
        >= 0xC3 and <= 0xC6 => "M.2",
        >= 0xC9 and <= 0xCE => "PCI Express Gen4",
        >= 0xD0 and <= 0xD5 => "PCI Express Gen5",
        >= 0xD7 and <= 0xDC => "PCI Express Gen6",
        0x1F => "M.2 Socket 3",
        _ => code == 0 ? "" : $"種類 0x{code:X2}",
    };

    /// <summary>SMBIOS の構造から、名簿の値を取り出す (製造番号・UUID は取らない)。</summary>
    public static void Fill(PcSnapshot pc, string version, IReadOnlyList<SmbiosStructure> items)
    {
        pc.SmbiosVersion = version;
        pc.SmbiosStructures = items.Count;
        foreach (var s in items)
        {
            switch (s.Type)
            {
                case 0:
                    pc.BiosVendor = s.Str(4);
                    pc.BiosVersion = s.Str(5);
                    pc.BiosDate = s.Str(8);
                    break;
                case 1:
                    pc.SystemMaker = s.Str(4);
                    pc.SystemProduct = s.Str(5);
                    break;
                case 2 when pc.BoardProduct.Length == 0:
                    pc.BoardMaker = s.Str(4);
                    pc.BoardProduct = s.Str(5);
                    break;
                case 3 when pc.Chassis.Length == 0:
                    pc.Chassis = ChassisType(s.Byte(5));
                    break;
                case 4 when pc.CpuSocket.Length == 0:
                    pc.CpuSocket = s.Str(4);
                    if (pc.CpuName.Length == 0) pc.CpuName = s.Str(0x10);
                    var v = s.Byte(0x11);
                    pc.CpuVoltage = (v & 0x80) != 0 ? (v & 0x7F) / 10.0 : (v & 1) != 0 ? 5 : (v & 2) != 0 ? 3.3 : (v & 4) != 0 ? 2.9 : 0;
                    pc.CpuExternalClockMhz = s.Word(0x12);
                    pc.CpuMaxMhz = s.Word(0x14);
                    if (s.Length > 0x23) pc.CpuCores = s.Byte(0x23) == 0xFF && s.Length > 0x2B ? s.Word(0x2A) : s.Byte(0x23);
                    if (s.Length > 0x25) pc.CpuThreads = s.Byte(0x25) == 0xFF && s.Length > 0x2F ? s.Word(0x2E) : s.Byte(0x25);
                    break;
                case 9:
                    pc.Slots.Add(new SlotInfo { Name = s.Str(4), Type = SlotType(s.Byte(5)), InUse = s.Byte(7) == 4 });
                    break;
                case 17:
                    var size = s.Word(0x0C);
                    if (size == 0 || size == 0xFFFF) break;
                    var mb = size == 0x7FFF ? (int)s.DWord(0x1C) : (size & 0x8000) != 0 ? (size & 0x7FFF) / 1024 : size;
                    pc.Memory.Add(new MemoryModule
                    {
                        Locator = s.Str(0x10),
                        SizeMb = mb,
                        Type = MemoryType(s.Byte(0x12)),
                        FormFactor = FormFactor(s.Byte(0x0E)),
                        SpeedMts = s.Word(0x15),
                        Maker = s.Str(0x17),
                        Part = s.Str(0x1A),
                        ConfiguredMts = s.Length > 0x21 ? s.Word(0x20) : 0,
                        VoltageMv = s.Length > 0x27 ? s.Word(0x26) : 0,
                    });
                    break;
            }
        }
    }

    /*================================================================ デバイスツリー */

    private const int CR_SUCCESS = 0;
    private const int CM_DRP_DEVICEDESC = 0x01;
    private const int CM_DRP_CLASS = 0x08;
    private const int CM_DRP_FRIENDLYNAME = 0x0D;

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNodeW(out uint devInst, string? deviceId, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_Child(out uint child, uint devInst, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_Sibling(out uint sibling, uint devInst, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_IDW(uint devInst, char[] buffer, int len, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_DevNode_Registry_PropertyW(uint devInst, int property, out uint regType, byte[]? buffer, ref int len, uint flags);

    private static string DeviceId(uint dn)
    {
        var buf = new char[512];
        return CM_Get_Device_IDW(dn, buf, buf.Length, 0) == CR_SUCCESS ? new string(buf).TrimEnd('\0') : "";
    }

    private static string Prop(uint dn, int prop)
    {
        var len = 0;
        CM_Get_DevNode_Registry_PropertyW(dn, prop, out _, null, ref len, 0);
        if (len <= 0) return "";
        var buf = new byte[len];
        return CM_Get_DevNode_Registry_PropertyW(dn, prop, out _, buf, ref len, 0) == CR_SUCCESS
            ? Encoding.Unicode.GetString(buf).Split('\0')[0]
            : "";
    }

    /// <summary>"PCI\VEN_8086&amp;DEV_46D3&amp;…" から VEN と DEV を取り出す。</summary>
    public static (string Vendor, string Device) PciIds(string id)
    {
        string Part(string key)
        {
            var i = id.IndexOf(key, StringComparison.OrdinalIgnoreCase);
            return i < 0 || i + key.Length + 4 > id.Length ? "" : id.Substring(i + key.Length, 4).ToUpperInvariant();
        }
        return (Part("VEN_"), Part("DEV_"));
    }

    public static string VendorName(string ven) => ven switch
    {
        "8086" => "Intel",
        "1022" => "AMD",
        "10DE" => "NVIDIA",
        "10EC" => "Realtek",
        "14E4" => "Broadcom",
        "1B4B" => "Marvell",
        "144D" => "Samsung",
        "15B7" => "Sandisk/WD",
        "1987" => "Phison",
        "126F" => "Silicon Motion",
        "1C5C" => "SK hynix",
        "17CB" => "Qualcomm",
        "168C" => "Qualcomm Atheros",
        "1AF4" => "virtio",
        "1414" => "Microsoft",
        "15AD" => "VMware",
        "1D0F" => "Amazon",
        "1E0F" => "KIOXIA",
        "1344" => "Micron",
        "1B21" => "ASMedia",
        "1A03" => "ASPEED",
        "1002" => "AMD (GPU)",
        "2646" => "Kingston",
        "1CC1" => "ADATA",
        _ => ven.Length == 0 ? "?" : "0x" + ven,
    };

    private static void ReadDevices(PcSnapshot pc)
    {
        if (!OperatingSystem.IsWindows()) return;
        if (CM_Locate_DevNodeW(out var root, null, 0) != CR_SUCCESS) return;
        var count = 0;

        void Walk(uint dn, int depth)
        {
            if (count >= 3000 || depth > 40) return;
            count++;
            var id = DeviceId(dn);
            if (id.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase))
            {
                var (v, d) = PciIds(id);
                var name = Prop(dn, CM_DRP_FRIENDLYNAME);
                if (name.Length == 0) name = Prop(dn, CM_DRP_DEVICEDESC);
                pc.Pci.Add(new PciDevice { Vendor = v, Device = d, Name = name.Trim(), Class = Prop(dn, CM_DRP_CLASS) });
            }
            else if (id.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase))
            {
                pc.UsbDevices++;
            }
            if (CM_Get_Child(out var child, dn, 0) != CR_SUCCESS) return;
            do
            {
                Walk(child, depth + 1);
            }
            while (CM_Get_Sibling(out child, child, 0) == CR_SUCCESS);
        }

        Walk(root, 0);
        pc.DeviceNodes = count;
    }

    private static string RegistryCpuName()
    {
        if (!OperatingSystem.IsWindows()) return "";
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            return (k?.GetValue("ProcessorNameString") as string ?? "").Trim();
        }
        catch
        {
            return "";
        }
    }

    /// <summary>この PC を調べる (数十ミリ秒)。失敗した項目は空のまま。</summary>
    public static PcSnapshot Take()
    {
        var pc = new PcSnapshot { TakenAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), FromThisPc = true };
        try
        {
            var (ver, items) = ParseSmbios(RawSmbios());
            Fill(pc, ver, items);
        }
        catch
        {
            /* SMBIOS が読めない PC (仮想マシンの一部など) でも続ける */
        }
        var reg = RegistryCpuName();
        if (reg.Length > 0) pc.CpuName = reg;
        try
        {
            ReadDevices(pc);
        }
        catch
        {
            /* デバイスツリーが読めなくても続ける */
        }
        return pc;
    }

    /// <summary>同梱の控え (作者の PC で 2026-10-10 に測った値)。</summary>
    public static PcSnapshot Embedded()
    {
        using var s = typeof(PcProbe).Assembly.GetManifestResourceStream("SiliconQuest.Core.Data.pc-snapshot.json");
        if (s is null) return new PcSnapshot { TakenAt = "(控えなし)" };
        using var r = new StreamReader(s, Encoding.UTF8);
        var pc = PcSnapshot.FromJson(r.ReadToEnd()) ?? new PcSnapshot();
        pc.FromThisPc = false;
        return pc;
    }

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SiliconQuest", "pc.json");

    /// <summary>この PC を調べて保存する。調べられなければ控えを返す。</summary>
    public static PcSnapshot TakeOrEmbedded(string? savePath = null)
    {
        try
        {
            var pc = Take();
            if (pc.SmbiosStructures == 0 && pc.Pci.Count == 0) return Embedded();
            if (savePath is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                File.WriteAllText(savePath, pc.ToJson(), Encoding.UTF8);
            }
            return pc;
        }
        catch
        {
            return Embedded();
        }
    }
}
