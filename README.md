# AssetStudio
[English](README.en.md) | 简体中文

[![Build status](https://github.com/PeanutOno/AssetStudio/actions/workflows/build.yml/badge.svg)](https://github.com/PeanutOno/AssetStudio/actions/workflows/build.yml)

**本仓库、工具及仓库所有者均未与 Unity Technologies 或其关联公司建立隶属、赞助或授权关系。**

AssetStudio 是用于浏览、提取和导出 Unity 资源及 AssetBundle 的工具。

## 功能

* 支持版本：
  * 3.4 - 2022.1；并对 Unity 2022.3 和 Unity 6 增加了兼容性改进。部分较新的序列化格式尚不支持，尤其不支持 SerializedFile v26 的共享 TypeTree。
* 支持的资源类型：
  * **Texture2D**：转换为 PNG、TGA、JPEG、BMP
  * **Sprite**：裁切 Texture2D，支持合并 Alpha 纹理并恢复原始尺寸
  * **AudioClip**：MP3、OGG、WAV、M4A、FSB；支持将 FSB 转换为 WAV（PCM）
  * **Font**：TTF、OTF
  * **Mesh**：OBJ
  * **TextAsset**、**Shader**、**MovieTexture**、**VideoClip**
  * **MonoBehaviour**：JSON
  * **Animator**：连同绑定的 AnimationClip 导出为 FBX
  * **Texture2DArray**：浏览、预览并逐层导出
  * **AnimationClip**：将选中的动画片段导出为独立 `.anim` YAML 文件；部分曲线类型尚不支持

其他功能包括资源列表高级筛选、可选的 Mesh 延迟预处理，以及用于比较不同构建资源对象哈希的 AssetMap。Nintendo Switch 纹理去重排为实验性实现，尚未通过代表性样本集验证。

## 环境要求

* AssetStudio.net10
* [.NET Desktop Runtime 10.0](https://dotnet.microsoft.com/download/dotnet/10.0)

## 使用方法

### 加载资源与 AssetBundle

使用 **File-Load file** 或 **File-Load folder**。

加载 AssetBundle 时需要解压并读取其内容，可能占用较多内存。对于大型 Bundle，可先使用 **File-Extract file** 或 **File-Extract folder** 解包到其他目录，再加载解包后的文件。

### 提取/解压 AssetBundle

使用 **File-Extract file** 选择一个或多个 Bundle/WebFile 容器，或使用 **File-Extract folder** 递归扫描目录。随后选择输出目录。每个容器会解包到 `<容器文件名>_unpacked` 子目录，并保留容器内部路径；已存在的文件会跳过。

提取只负责解包容器条目，不解析或转换 Unity 资源对象，也不会提取普通 `.assets` 文件。要导出图片、模型等资源，请使用 **Export** 菜单。

### 导出资源

使用 **Export** 菜单。

资源列表筛选支持 `-text` 排除匹配项，以及 `regex:pattern` 正则表达式。**Options-Pre-process Mesh assets** 可控制 Mesh 是在加载时预处理，还是在预览/导出时按需解析。AssetMap 命令位于 **File** 菜单；索引记录序列化资源对象字节的 SHA-256，可用于比较不同构建。

选中 AnimationClip 后，可从 **Export** 菜单导出独立 `.anim` 文件。当前遇到压缩旋转、streamed/dense muscle 曲线、对象引用曲线或不支持的事件参数时会拒绝导出，避免产生内容不完整的文件。

### 导出模型

从 **Scene Hierarchy** 选择模型，使用 **Model** 菜单导出。

从 **Asset List** 选择 Animator，使用 **Export** 菜单导出。

#### 连同 AnimationClip 导出

从 **Scene Hierarchy** 选择模型，再从 **Asset List** 选择 AnimationClip，使用 **Model-Export selected objects with AnimationClip**。

导出 Animator 时会导出其绑定的 AnimationClip；也可以按住 **Ctrl**，在 **Asset List** 中同时选择 Animator 和 AnimationClip，再使用 **Export-Export Animator with selected AnimationClip**。

### 导出 MonoBehaviour

首次选择 MonoBehaviour 资源时，AssetStudio 会要求选择程序集目录，例如 `Managed` 文件夹。

#### Il2Cpp

先使用 [Il2CppDumper](https://github.com/Perfare/Il2CppDumper) 生成 dummy DLL，再在 AssetStudio 选择程序集目录时指定该 DLL 文件夹。

## 构建

* Visual Studio 2022 或更新版本、.NET 10 SDK
* **AssetStudioFBXNative** 使用 [FBX SDK 2020.3.2](https://www.autodesk.com/developer-network/platform-technologies/fbx-sdk-2020-3)。构建前需安装 FBX SDK，并修改项目文件中的 include 和 library 路径。

## 致谢与第三方组件

### 使用的库

Texture2DDecoder：

* [Ishotihadus/mikunyan](https://github.com/Ishotihadus/mikunyan)
* [BinomialLLC/crunch](https://github.com/BinomialLLC/crunch)
* [Unity-Technologies/crunch](https://github.com/Unity-Technologies/crunch/tree/unity)

### 参考项目

* [Perfare/AssetStudio](https://github.com/Perfare/AssetStudio)：上游项目及原始实现。
* [RazTools/Studio](https://github.com/RazTools/Studio) 与 [aelurum/AssetStudioMod](https://github.com/aelurum/AssetStudioMod)：功能与格式兼容性调研时参考的项目。

感谢上述库和项目的维护者及贡献者。此处列出仅用于致谢和说明调研来源，不代表任何形式的背书或关联；各组件仍分别遵循其自身许可证。
