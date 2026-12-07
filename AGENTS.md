# AssetStudio

Windows 工具：解析 Unity 资源文件与 AssetBundle，并导出纹理、音频、模型、动画等资源。

## 结构

- `AssetStudio/`：核心解析库。加载入口为 `AssetsManager`，按文件类型（SerializedFile、BundleFile、WebFile、压缩包）分派。
- `AssetStudioUtility/`：资源转换与导出逻辑（纹理、音频、Shader、MonoBehaviour、FBX 模型）。
- `AssetStudioGUI/`：WinForms 入口（`Program.cs` → `AssetStudioGUIForm`）。
- `AssetStudio.PInvoke/`、`AssetStudioFBXWrapper/`、`Texture2DDecoderWrapper/`：托管 P/Invoke 层。
- `AssetStudioFBXNative/`、`Texture2DDecoderNative/`：C++ 原生 DLL。
- 仓库没有测试项目，也没有 lint/typecheck 配置；验证手段是构建。

## 工具链

- 目标框架：类库 `net10.0`，GUI `net10.0-windows`；均为单目标。
- GUI 用 OpenTK 4.6.7 加本地 `Libraries\OpenTK.WinForms.dll`；该 DLL 内的控件类型是 `OpenTK.GLControl`（非上游的 `OpenTK.WinForms.GLControl`），`AssetStudioGUIForm.Designer.cs` 直接引用它，换 DLL 时注意命名空间。
- 原生项目用 C++ 工具集 `v143`；构建 `Win32` 后其 `AfterBuild` 会再构建 `x64`。
- 原生 DLL 必须在输出目录的 `x86/`、`x64/` 子目录中；`DllLoader` 按进程位数选择子目录。

## 构建

前置：Visual Studio 2022+ 或 Build Tools（需 MSVC v143 与 .NET SDK 组件）；安装 FBX SDK 2020.3.2。`AssetStudioFBXNative.vcxproj` 硬编码了 `C:\Program Files\Autodesk\FBX\FBX SDK\2020.3.2` 下的 include/lib 路径，其他机器需改项目文件。

在根目录执行（与 CI 一致）：

```powershell
nuget restore
msbuild /p:Configuration=Release /verbosity=minimal
msbuild /t:AssetStudioGUI:publish /p:Configuration=Release /p:TargetFramework=net10.0-windows /p:SelfContained=false /verbosity:minimal
```

- 第一步 msbuild 构建整个解决方案（含原生项目），publish 步骤依赖原生 DLL 已在 `AssetStudioFBXNative\bin\*`、`Texture2DDecoderNative\bin\*`。
- `AssetStudioGUI.csproj` 的 `CopyExtraFiles` 使用 `ContinueOnError="true"`：原生 DLL 缺失时构建仍会“成功”。验证时检查 `bin/Release/net10.0-windows/x86`、`x64` 下是否都有 `AssetStudioFBXNative.dll`、`Texture2DDecoderNative.dll`、`fmod.dll`。
- 发布输出：`AssetStudioGUI/bin/Release/net10.0-windows/publish`。
- 仅验证托管代码时可直接 `dotnet build AssetStudioGUI/AssetStudioGUI.csproj -c Release`；此时 `SolutionDir` 未定义，`CopyExtraFiles` 会报 MSB3030 警告，属预期。

## 注意

- 改 P/Invoke 签名或原生导出时，同时改 wrapper 与 native 两侧，并重新构建两种位数。
- 设置、资源与窗体布局分别编辑 `Properties/Settings.settings`、`Properties/Resources.resx` 和窗体源码，让 Visual Studio 重新生成 `*.Designer.cs`。

CI：`.github/workflows/build.yml`（Windows runner 安装 FBX SDK 后执行上述构建并上传产物）。
