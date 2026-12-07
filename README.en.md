# AssetStudio
[简体中文](README.md) | English
[![Build status](https://github.com/PeanutOno/AssetStudio/actions/workflows/build.yml/badge.svg)](https://github.com/PeanutOno/AssetStudio/actions/workflows/build.yml)

**None of the repo, the tool, nor the repo owner is affiliated with, or sponsored or authorized by, Unity Technologies or its affiliates.**

AssetStudio is a tool for exploring, extracting and exporting assets and assetbundles.

## Features
* Support version:
  * 3.4 - 2022.1, with compatibility improvements for Unity 2022.3 and Unity 6. Some newer serialization formats are not supported; in particular, SerializedFile format v26 shared TypeTrees are not supported.
* Support asset types:
  * **Texture2D** : convert to png, tga, jpeg, bmp
  * **Sprite** : crop Texture2D to png, tga, jpeg, bmp
  * **AudioClip** : mp3, ogg, wav, m4a, fsb. support convert FSB file to WAV(PCM)
  * **Font** : ttf, otf
  * **Mesh** : obj
  * **TextAsset**
  * **Shader**
  * **MovieTexture**
  * **VideoClip**
  * **MonoBehaviour** : json
  * **Animator** : export to FBX file with bound AnimationClip
  * **Texture2DArray** : browse, preview, and export individual layers
  * **AnimationClip** : export selected clips as standalone `.anim` YAML files (some curve types are unsupported)

Additional features include Sprite alpha-texture support and original-size reconstruction, asset-list filtering with `-text` exclusions and `regex:pattern`, optional deferred Mesh preprocessing, and AssetMap JSON indexes for comparing raw asset-object hashes between builds. Nintendo Switch texture unswizzling is experimental and has not been validated against a representative sample set.

## Requirements

- AssetStudio.net10
   - [.NET Desktop Runtime 10.0](https://dotnet.microsoft.com/download/dotnet/10.0)


## Usage

### Load Assets/AssetBundles

Use **File-Load file** or **File-Load folder**.

When AssetStudio loads AssetBundles, it decompresses and reads them directly, which may use a large amount of memory. For large bundles, **Tools-Extract file** or **Tools-Extract folder** can unpack their entries to another folder before loading. Extraction does not parse or convert Unity assets; use **Export** for that.

### Extract/Decompress AssetBundles

Use **Tools-Extract file** to select one or more Bundle/WebFile containers, or **Tools-Extract folder** to scan a folder recursively. Choose an output directory when prompted. Each container is unpacked to `<container-name>_unpacked`, preserving its internal paths. Existing files are skipped. This does not extract ordinary `.assets` files or convert individual Unity objects.

### Export Assets

use **Export** menu.

The asset-list supports multi-select filtering by asset type; its text filter accepts `-text` to exclude matching rows and `regex:pattern` for regular expressions. **Settings-Pre-process Mesh assets** controls whether Mesh data is decoded during loading or on demand. AssetMap commands are available from the **Tools** menu; indexes contain SHA-256 hashes of serialized asset-object bytes and can be compared across builds.

Selected AnimationClips can be exported as standalone `.anim` files from the **Export** menu. Clips containing compressed rotations, streamed/dense muscle curves, object-reference curves, or unsupported event parameters are currently rejected rather than exported incompletely.

### Export Model

Export a model from "Scene Hierarchy" using **Export-Model**.

Export Animator from "Asset List" using the **Export** menu.

#### With AnimationClip

Select a model from "Scene Hierarchy" and the AnimationClip from "Asset List", then use **Export-Model-Export selected objects (split) + selected AnimationClips**.

Exporting an Animator includes its bound AnimationClips. Alternatively, hold **Ctrl**, select an Animator and AnimationClip from "Asset List", then use **Export-Animator + selected AnimationClips**.

### Export MonoBehaviour

When you select an asset of the MonoBehaviour type for the first time, AssetStudio will ask you the directory where the assembly is located, please select the directory where the assembly is located, such as the `Managed` folder.

#### For Il2Cpp

First, use my another program [Il2CppDumper](https://github.com/Perfare/Il2CppDumper) to generate dummy dll, then when using AssetStudio to select the assembly directory, select the dummy dll folder.

## Build

* Visual Studio 2022 or newer, .NET 10 SDK
* **AssetStudioFBXNative** uses [FBX SDK 2020.3.2](https://www.autodesk.com/developer-network/platform-technologies/fbx-sdk-2020-3), before building, you need to install the FBX SDK and modify the project file, change include directory and library directory to point to the FBX SDK directory

## Acknowledgements and third-party components

### Libraries used

Texture2DDecoder:
* [Ishotihadus/mikunyan](https://github.com/Ishotihadus/mikunyan)
* [BinomialLLC/crunch](https://github.com/BinomialLLC/crunch)
* [Unity-Technologies/crunch](https://github.com/Unity-Technologies/crunch/tree/unity)

### Reference projects

* [Perfare/AssetStudio](https://github.com/Perfare/AssetStudio) — upstream project and original implementation.
* [RazTools/Studio](https://github.com/RazTools/Studio) and [aelurum/AssetStudioMod](https://github.com/aelurum/AssetStudioMod) — reference projects consulted during feature and format-support research.

Thanks to the maintainers and contributors of these libraries and projects. References are provided for attribution and research context only; they do not imply endorsement or affiliation. Each component remains subject to its respective license.
