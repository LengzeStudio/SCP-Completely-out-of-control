using UnityEngine;

public class Version : MonoBehaviour
{
    // 版本号定义
    public static long 主版本号 = 0;
    public static long 次版本号 = 0;
    public static long 修订号 = 1;
    public static VersionType versionType = VersionType.Development;
    public static string 版本号 = $"{主版本号}.{次版本号}.{修订号}_{VersionTypeName(versionType)}{VersionSpecialName(versionType)}";
    public static long 更新识别代号 = 1;
    
    // 版本类型定义
    public enum VersionType
    {
        PublicTest,
        PrivateTest,
        Release,
        Development
    }

    // 版本类型名称
    private static string VersionTypeName(VersionType versionType)
    {
        switch (versionType)
        {
            case VersionType.PublicTest:
                return "PuT";
            case VersionType.PrivateTest:
                return "PrT";
            case VersionType.Release:
                return "Rel";
            case VersionType.Development:
                return "Dev";
            default:
                return "Dev";
        }
    }
    
    // 版本特殊提示
    private static string VersionSpecialName(VersionType versionType)
    {
        switch (versionType)
        {
            case VersionType.PublicTest:
                return $"_{GetBuildTime()}";
            case VersionType.PrivateTest:
                return $"_{GetBuildTime()}";
            case VersionType.Development:
                return $"_{GetBuildTime()}";
            default:
                return null;
        }
    }
    
    private static string GetBuildTime()
    {
        if (Application.isEditor)
        {
            return "Build"+System.DateTime.Now.ToString("yyyyMMddHHmmss");
        }
        return "Build" + Application.buildGUID;
    }
}
