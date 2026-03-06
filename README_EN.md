# OverlayPlugin

Plugin to show customizable overlays for Advanced Combat Tracker.

## Download / Installation

To install OverlayPlugin, please use the `Get Plugins` button in ACT.
For more detailed instructions, please consult the [FFXIV ACT Setup Guide](https://overlayplugin.github.io/docs/setup/).

If you want to download current or prior versions of OverlayPlugin,
binaries and source code are available on the [release page][releases].

## System requirements

* .NET Framework 4.7.1
* MS Visual C++ Redistributable for Visual Studio 2019

## How to use

To use this plugin, add `OverlayPlugin.dll` in ACT's plugin tab. It can not be moved around alone, as the files around it are important.

In ACT, go to the `Plugins` tab and then to the `OverlayPlugin.dll` tab. You'll find all overlay related settings there.

Example HTML files are in the `resources` folder.

We also have [instructions for users who want to display their overlay in OBS](https://overlayplugin.github.io/OverlayPlugin/streamers).

## Overlays

* [A list of popular overlays](https://overlayplugin.github.io/docs/faq/#overlays)
* [Documentation for creating your own](https://overlayplugin.github.io/OverlayPlugin/devs/)


## Troubleshooting

[Check the ACT Discord's FAQ for troubleshooting steps](https://overlayplugin.github.io/docs/faq/)

## How to build

These instructions are only relevant to you if you want to modify the plugin. To install it, go to the [release page][releases] instead.

* Install Visual Studio 2019 (earlier versions might work as well but haven't been tested) and the .NET desktop workload through its installer
* Checkout source codes with git, or download source code as ZIP and extract.
* Run `tools/fetch_deps.ps1`
* For normal development builds, use the standard .NET CLI command:

```powershell
dotnet build .\OverlayPlugin.sln -c Debug
```

* If you only want to validate the Chromium / CefSharp side, you can build just the renderer project:

```powershell
dotnet build .\HtmlRenderer\HtmlRenderer.csproj -c Debug
```

* If you want the packaged release output instead of a normal development build, run `build.bat` or `build.ps1`.

`build.bat` / `build.ps1` are release packaging entry points, not just plain build commands. They call `dotnet publish`, collect output files into `out\Release`, and create archives.

* If you need to produce the standalone CEF redistribution archive, run `build-cef-redists.ps1`.

Once finished, the plugin file `OverlayPlugin.dll` will appear in the `out` folder. It will either be in the `Release` or `Debug` subfolder depending on which configuration you built.

## License

MIT license. See LICENSE.txt for details.

[releases]: https://github.com/OverlayPlugin/OverlayPlugin/releases
