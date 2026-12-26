using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// 根据 Version.versionType 自动维护当前构建目标的 ENABLE_DEV_TOOLS 编译符号。
/// 只有 Development 类型会加入该符号，其余类型都会移除。
/// </summary>
[InitializeOnLoad]
public sealed class DevVersionDefineSync : IActiveBuildTargetChanged
{
    private const string DefineSymbol = "ENABLE_DEV_TOOLS";
    private const string MenuPath = "Tools/版本/同步开发版编译符号";

    static DevVersionDefineSync()
    {
        EditorApplication.delayCall += SyncAutomatically;
    }

    public int callbackOrder => 0;

    public void OnActiveBuildTargetChanged(BuildTarget previousTarget, BuildTarget newTarget)
    {
        SyncAutomatically();
    }

    private static void SyncAutomatically()
    {
        Sync(false);
    }

    [MenuItem(MenuPath, false, 22)]
    private static void SyncFromMenu()
    {
        Sync(true);
    }

    private static void Sync(bool logWhenUnchanged)
    {
        // Version.versionType 是硬编码的静态版本类型。修改它后 Unity 会重新编译，
        // 随后重新执行此同步逻辑。
        var versionType = global::Version.versionType;
        var isDevelopment = versionType == global::Version.VersionType.Development;

        NamedBuildTarget target;
        try
        {
            var group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            target = NamedBuildTarget.FromBuildTargetGroup(group);
        }
        catch (Exception exception)
        {
            Debug.LogError($"[版本编译符号] 无法获取当前构建目标：{exception.Message}");
            return;
        }

        var defines = (PlayerSettings.GetScriptingDefineSymbols(target) ?? string.Empty)
            .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(define => define.Trim())
            .Where(define => !string.IsNullOrWhiteSpace(define))
            .ToList();
        var hadSymbol = defines.Contains(DefineSymbol);

        if (hadSymbol == isDevelopment)
        {
            if (logWhenUnchanged)
            {
                Debug.Log(
                    $"[版本编译符号] 当前为 {versionType}，{DefineSymbol} " +
                    $"{(isDevelopment ? "已经存在" : "不在定义中")}，无需更改。");
            }
            return;
        }

        var newDefines = defines
            .Where(define => define != DefineSymbol)
            .Distinct()
            .ToList();

        if (isDevelopment)
        {
            newDefines.Add(DefineSymbol);
        }

        PlayerSettings.SetScriptingDefineSymbols(target, newDefines.ToArray());

        Debug.Log(
            $"[版本编译符号] 当前为 {versionType}，" +
            $"已{(isDevelopment ? "加入" : "移除")} {DefineSymbol}（{target}）。");
    }
}
