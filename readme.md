# X4: Foundations Complex Calculator

> This is a fork of [Ocelot1210/X4_ComplexCalculator](https://github.com/Ocelot1210/X4_ComplexCalculator) (v3.1.11). The screens and operations are being rebuilt.  
> Changes from upstream: .NET 11, the automatic update is disabled, and tests for the calculator are added.  
> Licensed under the [Apache License 2.0](./LICENSE), the same as upstream.

![top.jpg](./.img/en/top.jpg)

# Other languages
- [日本語](./readme.ja.md)

# Table of contents
<!-- TOC depthFrom:2 -->

- [1. Summary](#1-summary)
- [2. Main features](#2-main-features)
- [3. Tested environment](#3-tested-environment)
- [4. How to install](#4-how-to-install)
- [5. How to use](#5-how-to-use)
- [6. How to Uninstall](#6-how-to-uninstall)
- [7. Licenses](#7-licenses)
- [8. Acknowledgment](#8-acknowledgment)
- [9. Used libraries](#9-used-libraries)

<!-- /TOC -->

## 1. Summary
This application is a station calculator for the game [X4: Foundations](http://www.egosoft.com/games/x4/info_en.php) from [Egosoft](http://www.egosoft.com/).  
<br>

## 2. Main features
1. Direct data extraction from game files.
    1. Support mods.
    1. Support for future versions.
    1. Browsing feature of extracted data.
1. Calculation of product/resource for the entire station.
1. Calculation of the ware required for construction, taking into account the armament.
1. Storage allocation capacity calculation.
1. Support multilingual.  
<br>


## 3. Tested environment
- Windows 11 64bit
- .NET 11 (Desktop Runtime)  
<br>


## 4. How to install
This fork has no release yet. Please build it from source (.NET 11 SDK is required).  
Get the source with `git clone` (a ZIP download fails to build because the version information cannot be generated).  
`dotnet build X4_ComplexCalculator.sln -c Release`  
The application is created in `X4_ComplexCalculator/bin/Release/net11.0-windows/`.  

If you need the upstream version, download it from the [upstream Release](https://github.com/Ocelot1210/X4_ComplexCalculator/releases) page.  
<br>

## 5. How to use
Please refer to the upstream [Wiki](https://github.com/Ocelot1210/X4_ComplexCalculator/wiki).  
The screens are being rebuilt, so some parts of the Wiki differ from this version.
<br>


## 6. How to Uninstall
The registry is not edited at all, so please delete the entire folder.  
<br>


## 7. Licenses
X4 Complex Calclator is licensed under the [Apache License 2.0](https://github.com/Ocelot1210/X4_ComplexCalculator/blob/master/LICENSE).   
Contributions are welcomed!  
<br>

## 8. Acknowledgment
| Repository | Description |
| --- | --- |
| [X4FProjector](https://github.com/bno1/X4FProjector) | I was allowed to reference data export processing from X4. |
<br>

## 9. Used libraries
- [.NET Extensions](https://github.com/dotnet/extensions)
- [AvalonDock](https://github.com/Dirkster99/AvalonDock)
- [Coverlet](https://github.com/coverlet-coverage/coverlet)
- [Dapper](https://github.com/StackExchange/Dapper)
- [DataGridExtensions](https://github.com/dotnet/DataGridExtensions)
- [GitInfo](https://github.com/devlooped/GitInfo)
- [GongSolutions.WPF.DragDrop](https://github.com/punker76/gong-wpf-dragdrop)
- [ImageSharp](https://github.com/SixLabors/ImageSharp)
- [Json.NET](https://github.com/JamesNK/Newtonsoft.Json)
- [Microsoft.Extensions.Configuration](https://github.com/dotnet/runtime)
- [Microsoft.NET.Test.Sdk](https://github.com/microsoft/vstest/)
- [Microsoft.Xaml.Behaviors.Wpf](https://github.com/microsoft/XamlBehaviorsWpf)
- [Pfim](https://github.com/nickbabcock/Pfim)
- [Prism](https://github.com/PrismLibrary/Prism)
- [ReactiveProperty](https://github.com/runceel/ReactiveProperty)
- [System.Data.SQLite.Core](https://system.data.sqlite.org/index.html/doc/trunk/www/index.wiki)
- [Throttle.Fody](https://github.com/tom-englert/Throttle.Fody)
- [Windows-API-Code-Pack-1.1.4](https://github.com/contre/Windows-API-Code-Pack-1.1)
- [WpfExToolkit](https://github.com/dotnetprojects/WpfExtendedToolkit)
- [WpfLocalizeExtension](https://github.com/XAMLMarkupExtensions/WPFLocalizationExtension/)
- [XamlBehaviors for WPF](https://github.com/Microsoft/XamlBehaviorsWpf)
- [xUnit](https://github.com/xunit/xunit)
- [xunit.runner.visualstudio](https://github.com/xunit/visualstudio.xunit)
