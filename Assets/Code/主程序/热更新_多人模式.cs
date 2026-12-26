using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;

public class 热更新_多人模式 : MonoBehaviour
{
    public bool 是否初始化完成 = false;
    private 加载界面_进度条_状态机 _进度条状态机;

    private void Start()
    {
        OnClick();
    }

    private void OnClick()
    {
        StartCoroutine(初始化热更新());
    }

    IEnumerator 初始化热更新()
    {
        _进度条状态机 = FindAnyObjectByType<加载界面_进度条_状态机>();
        DontDestroyOnLoad(gameObject);
        _进度条状态机.设置进度条Show(true);
        // 初始化资源系统
        if (!YooAssets.IsInitialized)
        {
            _进度条状态机.设置进度(0, "正在加载资源...");
            yield return null;
            YooAssets.Initialize();
        }
        
        ResourcePackage package;
        // 获取指定的资源包，如果没有找到不会报错
        if (YooAssets.TryGetPackage("多人模式包", out var _package))
        {
            // 找到资源包
            package = _package;
        }
        else
        {
            package = YooAssets.CreatePackage("多人模式包");
        }
        _进度条状态机.设置进度(10, "正在加载资源...");
        yield return null;
        if (Application.isEditor)
        {
            StartCoroutine(InitPackage_开发());
        }
        else
        {
            StartCoroutine(InitPackage_发布());
        }
    }
    private IEnumerator InitPackage_开发()
    {  
        var package = YooAssets.GetPackage("多人模式包");
        var buildResult = EditorSimulateBuildInvoker.Build("多人模式包", (int)EBundleType.VirtualAssetBundle);
        var packageRoot = buildResult.PackageRootDirectory;
        var fileSystemParams = FileSystemParameters.CreateDefaultEditorFileSystemParameters(packageRoot);

        var createParameters = new EditorSimulateModeOptions();
        createParameters.EditorFileSystemParameters = fileSystemParams;

        var initOperation = package.InitializePackageAsync(createParameters);
        yield return initOperation;

        if(initOperation.Status == EOperationStatus.Succeeded)
            Debug.Log("资源包初始化成功！");
        else 
            Debug.LogError($"资源包初始化失败：{initOperation.Error}");

        yield return RequestPackageVersion();
    }
    private IEnumerator InitPackage_发布()
    {
        var package = YooAssets.GetPackage("多人模式包");
        var fileSystemParams = FileSystemParameters.CreateDefaultBuiltinFileSystemParameters();

        var createParameters = new OfflinePlayModeOptions();
        createParameters.BuiltinFileSystemParameters = fileSystemParams;

        var initOperation = package.InitializePackageAsync(createParameters);
        yield return initOperation;

        if(initOperation.Status == EOperationStatus.Succeeded)
            Debug.Log("资源包初始化成功！");
        else 
            Debug.LogError($"资源包初始化失败：{initOperation.Error}");

        yield return RequestPackageVersion();
    }
    private IEnumerator RequestPackageVersion()
    {
        _进度条状态机.设置进度(20, "正在加载资源...");
        yield return null;
        var package = YooAssets.GetPackage("多人模式包");
        var operation = package.RequestPackageVersionAsync();
        yield return operation;

        if (operation.Status == EOperationStatus.Succeeded)
        {
            //请求成功
            string packageVersion = operation.PackageVersion;
            Debug.Log($"Request package Version : {packageVersion}");
            yield return UpdatePackageManifest(packageVersion);
        }
        else
        {
            //请求失败
            Debug.LogError(operation.Error);
        }
    }
    private IEnumerator UpdatePackageManifest(string packageVersion)
    {
        _进度条状态机.设置进度(50, "正在加载资源...");
        yield return null;
        var package = YooAssets.GetPackage("多人模式包");
        var operation = package.LoadPackageManifestAsync(new LoadPackageManifestOptions(packageVersion, 60));
        yield return operation;

        if (operation.Status == EOperationStatus.Succeeded)
        {
            _进度条状态机.设置进度(60, "正在加载资源...");
            yield return null;
            _进度条状态机.设置进度(80, "正在加载资源...");
            yield return null;
            _进度条状态机.设置进度(100, "正在加载资源...");
            yield return null;
            _进度条状态机.设置进度条Show(false);
            是否初始化完成 = true;
            // 获取所有资源信息，仅用于测试
            GetAllAssetInfos();
        }
        else
        {
            //更新失败
            Debug.LogError(operation.Error);
        }
    }
    
    void GetAllAssetInfos()
    {
        var package = YooAssets.GetPackage("多人模式包");
        AssetInfo[] assetInfos = package.GetAllAssetInfos();
        foreach (var assetInfo in assetInfos)
        {
            Debug.Log(assetInfo.AssetPath);
        }
    }
}
