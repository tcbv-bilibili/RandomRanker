using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace RandomRanker;

public sealed class LicenseState
{
    public bool Activated { get; init; }
    public bool IsMaster { get; init; }
    public int CodeIndex { get; init; }
    public string MachineIdShort { get; init; } = string.Empty;
}

/// <summary>
/// 离线激活管理：
/// · 20 个 256 位激活码 → 一机一码（激活码与本机指纹绑定，并写入公共绑定记录，阻止同一激活码在第二台设备上激活）
/// · 1 个个人主激活码 → 支持多机激活
/// 程序内只保存激活码的 SHA-256 摘要，不保存明文。
/// </summary>
public static class LicenseManager
{
    private const string MasterHash = "b9c9139f29f682123f45d6eb231a0a097f4685e430bcc8173595ecab2487634b";
    private const string VaultCodeKeyMaster = "MASTER";

    // 20 个 256 位一机一码激活码的 SHA-256（对应「激活码清单.txt」中 01–20）
    private static readonly string[] CodeHashes =
    {
        "93f7efa627e32e93668c35b81e8134c3e6e890fc6df2eaef4e7b71cc19f34c9c",
        "c890f7a4d94bf341dc0ac48cf97b2c862d26509dcfa6ad1f1a70c3f04ddc0a35",
        "30ac75c3b335441afb1b89e7a5444c59d02d9afd5b8887d70555ee81e103458d",
        "e57cc838ddbb860c9b91d3d15bfddff020d148951c78272ebd5004a4cc38766a",
        "242063610bc2949d8ffdf010118fd44b2050060251ae673127640098133abad2",
        "1d1af5865ea9c436801577fa3a1c63714c89e3da82a5b33ea35f05d6cca2143a",
        "660b15621b310bf5c709a025c4ca50565fa40fc9e7046d29dabb75fab6a3e9b3",
        "e84d7ea560c35a7e7a99cb6d445db67120f2aaa5c5e6b80074d8a1fb8cb08d1b",
        "f39c551fb493260c1faafa2c6f0add330f6271fe6a556c9fbffe05c511e4ad1a",
        "d72f54396b98ad61f742b5d13da9743e49c42b6a94b3d563482a7ef22768f807",
        "668c1e4473f05b8df2b3b69de044dc6aba1215bd01c7bbc017aaa468fa5f80bc",
        "a1b6d4cefbb2318f3adc0c314e0368a191d803c861fdd811d46e0320f1dac9dd",
        "db214a57309b3a7b57b91a7ddc016c39b4df9160b5a1fe30d2f0898274e5db5c",
        "2cdebb1a539c7c730ee1f458078d8ac81293df89d0c5a383043177e6edde292c",
        "d82b7be1dd6d781d0def8a6d2d9a7a0d7752077c73116c6605f0987a067a2e08",
        "e4c2ed1ec336c26089c3cfae07f8dc8c5843e5ac6c5c20661695e619b94bad90",
        "348310a472dafea5fbd76388a1b27483ad5e3dd936e6676c46f4368a9eaa1dad",
        "abdca3d84fff04639c9a9043dcb4d7956bd861718ffa643292044b70e879a0e1",
        "748d7cb74223448e06fd3d8bde7cc08439ec9a652d794138bcaaf9cdff180980",
        "c8e88a1dc6afe5e6cc7737eac9b7c5f3f6977379c265f22e7d22d0b4b99b8996",
    };

    private sealed class LicenseFile
    {
        public bool IsMaster { get; set; }
        public int CodeIndex { get; set; }
        public string MachineHash { get; set; } = "";
        public string ActivatedAtUtc { get; set; } = "";
    }

    private static string AppDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RandomRanker");

    private static string LicensePath => Path.Combine(AppDir, "license.json");

    private static IEnumerable<string> VaultCandidates()
    {
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        if (!string.IsNullOrEmpty(programData))
            yield return Path.Combine(programData, "RandomRanker", "bindings.json");
        yield return Path.Combine(AppDir, "bindings.json");
    }

    // ───────────────────────── 机器指纹 ─────────────────────────

    public static string GetMachineHash()
    {
        var guid = "";
        try
        {
            using var k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                .OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            guid = k?.GetValue("MachineGuid") as string ?? "";
        }
        catch { }
        if (guid.Length == 0)
        {
            try { guid = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", "") as string ?? ""; }
            catch { }
        }
        var raw = (guid.Length > 0 ? guid : Environment.MachineName) + "|" + Environment.MachineName;
        return Sha256Hex(raw);
    }

    public static string GetMachineIdShort()
    {
        var h = GetMachineHash().ToUpperInvariant().Substring(0, 16);
        return $"{h[..4]}-{h[4..8]}-{h[8..12]}-{h[12..16]}";
    }

    // ───────────────────────── 状态查询 ─────────────────────────

    public static LicenseState GetState()
    {
        var mh = GetMachineHash();
        var shortId = GetMachineIdShort();
        var lic = ReadLicense();
        if (lic == null)
            return new LicenseState { Activated = false, MachineIdShort = shortId };

        if (lic.IsMaster)
        {
            // 主激活码：多机可用，不绑定机器
            return new LicenseState
            {
                Activated = true, IsMaster = true, CodeIndex = 0,
                MachineIdShort = shortId
            };
        }

        if (lic.CodeIndex < 1 || lic.CodeIndex > CodeHashes.Length)
            return new LicenseState { Activated = false, MachineIdShort = shortId };

        if (!FixedEquals(lic.MachineHash, mh))
            return new LicenseState { Activated = false, MachineIdShort = shortId };

        // 若存在绑定记录，必须与本机一致，防止复制授权文件到其它设备
        var vault = ReadVault();
        var key = lic.CodeIndex.ToString("D2");
        if (vault.TryGetValue(key, out var bound) && !FixedEquals(bound, mh))
            return new LicenseState { Activated = false, MachineIdShort = shortId };

        return new LicenseState
        {
            Activated = true, IsMaster = false, CodeIndex = lic.CodeIndex,
            MachineIdShort = shortId
        };
    }

    public static bool IsActivated(out LicenseState state)
    {
        state = GetState();
        return state.Activated;
    }

    // ───────────────────────── 激活 ─────────────────────────

    /// <summary>尝试激活；失败时 message 为双语提示。</summary>
    public static bool TryActivate(string? input, out string message)
    {
        var normalized = Normalize(input);
        if (normalized.Length == 0)
        {
            message = "请输入激活码。\nPlease enter an activation code.";
            return false;
        }

        var mh = GetMachineHash();

        // 个人主激活码（不区分大小写、忽略分隔符），多机可用
        if (FixedEquals(Sha256Hex(normalized.ToLowerInvariant()), MasterHash))
        {
            if (!WriteLicense(new LicenseFile
            {
                IsMaster = true,
                CodeIndex = 0,
                MachineHash = mh,
                ActivatedAtUtc = DateTime.UtcNow.ToString("O")
            }, out var werr))
            {
                message = "激活成功，但授权信息写入失败：" + werr + "\nActivated, but failed to save license.";
                return false;
            }
            message = "激活成功！已启用个人主激活码（多机可用）。\nActivated! Personal master code enabled.";
            return true;
        }

        // 一机一码：20 个 256 位激活码
        var hash = Sha256Hex(normalized.ToUpperInvariant());
        var idx = -1;
        for (var i = 0; i < CodeHashes.Length; i++)
        {
            if (FixedEquals(hash, CodeHashes[i])) { idx = i; break; }
        }
        if (idx < 0)
        {
            message = "激活码无效，请检查后重新输入。\nInvalid activation code.";
            return false;
        }

        var key = (idx + 1).ToString("D2");
        var vault = ReadVault();
        if (vault.TryGetValue(key, out var bound) && !FixedEquals(bound, mh))
        {
            message = "该激活码已绑定到其他设备，无法在本机使用（一机一码）。\nThis code is already bound to another device.";
            return false;
        }
        // 一机一码：本机只能绑定一个一机一码激活码
        foreach (var kv in vault)
        {
            if (kv.Key != key && FixedEquals(kv.Value, mh))
            {
                message = $"本机已绑定激活码 #{kv.Key}，一机一码不可更换其他激活码。\nThis device is already bound to code #{kv.Key} (one code per device).";
                return false;
            }
        }

        vault[key] = mh;
        SaveVault(vault); // 公共绑定记录写入失败不阻断本机激活（授权文件仍绑定本机指纹）

        if (!WriteLicense(new LicenseFile
        {
            IsMaster = false,
            CodeIndex = idx + 1,
            MachineHash = mh,
            ActivatedAtUtc = DateTime.UtcNow.ToString("O")
        }, out var err))
        {
            message = "激活成功，但授权信息写入失败：" + err + "\nActivated, but failed to save license.";
            return false;
        }

        message = $"激活成功！激活码 #{idx + 1:D2} 已绑定到本机（一机一码）。\nActivated! Code #{idx + 1:D2} is bound to this device.";
        return true;
    }

    // ───────────────────────── 内部实现 ─────────────────────────

    private static string Normalize(string? s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            if (char.IsLetterOrDigit(c)) sb.Append(c);
        return sb.ToString();
    }

    private static string Sha256Hex(string s)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(s));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static bool FixedEquals(string? a, string? b)
    {
        if (a == null || b == null) return false;
        var ba = Encoding.UTF8.GetBytes(a);
        var bb = Encoding.UTF8.GetBytes(b);
        return ba.Length == bb.Length && CryptographicOperations.FixedTimeEquals(ba, bb);
    }

    private static LicenseFile? ReadLicense()
    {
        try
        {
            if (!File.Exists(LicensePath)) return null;
            var lic = JsonSerializer.Deserialize<LicenseFile>(File.ReadAllText(LicensePath));
            return lic;
        }
        catch { return null; }
    }

    private static bool WriteLicense(LicenseFile lic, out string error)
    {
        try
        {
            Directory.CreateDirectory(AppDir);
            File.WriteAllText(LicensePath, JsonSerializer.Serialize(lic,
                new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            error = string.Empty;
            return true;
        }
        catch (Exception ex) { error = ex.Message; return false; }
    }

    private static Dictionary<string, string> ReadVault()
    {
        foreach (var path in VaultCandidates())
        {
            try
            {
                if (!File.Exists(path)) continue;
                var d = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                if (d != null) return d;
            }
            catch { }
        }
        return new Dictionary<string, string>();
    }

    private static void SaveVault(Dictionary<string, string> vault)
    {
        foreach (var path in VaultCandidates())
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, JsonSerializer.Serialize(vault,
                    new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                return;
            }
            catch { }
        }
    }
}