# This assumes Visual Studio 2019 is installed in C:. You might have to change this depending on your system.
$VS_PATH = "C:\Program Files\Microsoft Visual Studio\2022\Community"

$ENV:PATH = "$VS_PATH\MSBuild\Current\Bin;${ENV:PATH}";
if (Test-Path "C:\Program Files\7-Zip-Zstandard\7z.exe") {
  $ENV:PATH = "C:\Program Files\7-Zip-Zstandard;${ENV:PATH}";
}

$OutDir = Join-Path $PWD out

Write-Output "==> Building PrintCEFDir to find CEF redist path..."

dotnet build -c release -t:PrintCEFDir .\HtmlRenderer\HtmlRenderer.csproj
if (-not $?) { exit 1 }

$CEFRedistBaseDir = ([System.IO.File]::ReadAllText("$OutDir\Release\cef.redist.x64.Path.txt")).Trim();
$CEFRedistDir = [IO.Path]::Combine($CEFRedistBaseDir, 'CEF', 'win-x64');
$CEFRuntimeDir = [IO.Path]::Combine($CEFRedistBaseDir, 'runtimes', 'win-x64', 'native');
$CEFSharpCommonDir = Join-Path ([System.IO.File]::ReadAllText("$OutDir\Release\CefSharp.Common.Path.txt")).Trim() "lib\net462";
$CEFSharpCommonDepsDir = Join-Path ([System.IO.File]::ReadAllText("$OutDir\Release\CefSharp.Common.Path.txt")).Trim() "CefSharp\x64";
$CEFSharpOffscreenDir = Join-Path ([System.IO.File]::ReadAllText("$OutDir\Release\CefSharp.OffScreen.Path.txt")).Trim() "lib\net462";

Write-Output "==> Building CEF archive from contents of:"
Write-Output "`$CEFRedistDir = $CEFRedistDir"
Write-Output "`$CEFRuntimeDir = $CEFRuntimeDir"
Write-Output "`$CEFSharpCommonDir = $CEFSharpCommonDir"
Write-Output "`$CEFSharpCommonDepsDir = $CEFSharpCommonDepsDir"
Write-Output "`$CEFSharpOffscreenDir = $CEFSharpOffscreenDir"

if (!$CEFRedistDir -or !$CEFRuntimeDir -or !$CEFSharpCommonDir -or !$CEFSharpCommonDepsDir -or !$CEFSharpOffscreenDir) { exit 1 }

Write-Host $PWD

$text = [System.IO.File]::ReadAllText("$CEFRedistBaseDir\README.txt");
$regex = [regex]::New("CEF Version:\s*([0-9.]+)");
$m = $regex.Match($text);

if (-not $m) {
  Write-Output "Error: Version number not found in CEF's README.txt!"
  exit 1
}

$version = $m.Groups[1]
$archive = Join-Path $OutDir "CefSharp-$version-x64.7z"

if (Test-Path $archive) { Remove-Item $archive }
7z a $archive "-x!*.xml" "-x!*.pdb" "$CEFRedistDir\*" "$CEFRuntimeDir\*" "$CEFSharpCommonDir\*" "$CEFSharpOffscreenDir\*" "$CEFSharpCommonDepsDir\*"
