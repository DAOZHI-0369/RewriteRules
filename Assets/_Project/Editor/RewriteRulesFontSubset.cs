using System;
using System.IO;
using System.Diagnostics;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class RewriteRulesFontSubset
{
    const string Asset = "Assets/_Project/Resources/Fonts/NotoSansCJKsc-Regular.otf";
    const string Guid = "daee34479e7a41d48929a75000fd757b";

    [MenuItem("Tools/RewriteRules/重新生成均衡字体")]
    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("请在编辑模式、构建结束后执行。");
        if (AssetDatabase.AssetPathToGUID(Asset) != Guid)
            throw new InvalidOperationException("目标字体 GUID 已变化，请检查引用。");
        string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Tools", "FontSubset");
        string candidate = Path.Combine(dir, "Balanced.otf");
        var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("RR_FONT_PYTHON") ?? "python.exe", "subset_font.py")
        {
            WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        string report;
        using (var process = Process.Start(info))
        {
            var errors = process.StandardError.ReadToEndAsync();
            report = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException("需要 Python 3 和 fonttools。生成失败 " + errors.Result);
        }
        if (!report.Contains("Unsupported in source: ''"))
            Debug.LogWarning(report);
        var original = File.ReadAllBytes(Asset);
        if (System.Linq.Enumerable.SequenceEqual(original, File.ReadAllBytes(candidate)))
        {
            File.Delete(candidate);
            Debug.Log("均衡字体已是最新版本 " + report);
            return;
        }
        File.Replace(candidate, Path.GetFullPath(Asset), null);
        try
        {
            AssetDatabase.ImportAsset(Asset, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var font = AssetDatabase.LoadAssetAtPath<Font>(Asset);
            if (!font || AssetDatabase.AssetPathToGUID(Asset) != Guid)
                throw new InvalidDataException("字体导入失败");
            foreach (char c in "打不过就改规则铸字间0123456789")
                if (!font.HasCharacter(c)) throw new InvalidDataException("字体缺字 " + c);
        }
        catch
        {
            File.WriteAllBytes(Asset, original);
            AssetDatabase.ImportAsset(Asset, ImportAssetOptions.ForceSynchronousImport);
            throw;
        }
        Debug.Log("已更新均衡字体 " + report);
    }
}