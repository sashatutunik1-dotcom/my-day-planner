# Windows PowerShell 5.1 / PowerShell 7
param(
    [switch]$Test,
    [string]$Output = 'Мой день.exe'
)
$ErrorActionPreference = 'Stop'

if ($Output -notmatch '^.+\.exe$' -or $Output.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0) {
    throw 'В -Output укажите только имя файла с расширением .exe, без пути.'
}
$destination = Join-Path $PSScriptRoot 'Готовое'
$target = Join-Path $destination $Output
if (Test-Path -LiteralPath $target) {
    throw "Файл уже существует. Выберите другое имя, например -Output 'Мой день 2.exe'."
}

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath "$framework\csc.exe")) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'Для сборки нужен .NET Framework 4.8 с компилятором csc.exe.'
}

function Invoke-MyDayCompiler([string[]]$Options) {
    & $compiler /nologo /optimize+ /codepage:65001 "/lib:$framework\WPF" @Options
    if ($LASTEXITCODE -ne 0) { throw 'Ошибка компиляции.' }
}
function Invoke-MyDayTool([string]$Program, [string[]]$Options) {
    & $Program @Options
    if ($LASTEXITCODE -ne 0) { throw "Сбой при запуске $Program." }
}

$previousTemp = $env:TEMP
$previousTmp = $env:TMP
$work = Join-Path $PSScriptRoot 'work'
$stage = Join-Path $work ('build-' + [Guid]::NewGuid().ToString('N'))
Push-Location -LiteralPath $PSScriptRoot
try {
    [IO.Directory]::CreateDirectory($stage) | Out-Null
    $env:TEMP = $env:TMP = $stage
    $refs = '/r:System.dll,System.Core.dll,System.Xml.dll,System.Drawing.dll,System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,UIAutomationTypes.dll'
    $icon = Join-Path $stage 'MyDay.ico'
    $generator = Join-Path $stage 'Icon.exe'
    Invoke-MyDayCompiler @($refs, "/out:$generator", 'src\Art.cs', 'tools\Icon.cs')
    Invoke-MyDayTool $generator @($icon)

    $application = @($refs, "/win32icon:$icon", '/resource:src\Planner.xaml,Planner.xaml')
    $result = Join-Path $stage 'MyDay.exe'
    Invoke-MyDayCompiler ($application + @('/target:winexe', '/main:MyDay.Program', "/out:$result", 'src\*.cs'))
    if ($Test) {
        $storageTests = Join-Path $stage 'StorageTests.exe'
        Invoke-MyDayCompiler @("/out:$storageTests", 'src\Storage.cs', 'tests\StorageTests.cs')
        Invoke-MyDayTool $storageTests

        $plannerTests = Join-Path $stage 'PlannerTests.exe'
        Invoke-MyDayCompiler ($application + @('/target:exe', '/main:MyDay.PlannerTests', "/out:$plannerTests", 'src\*.cs', 'tests\PlannerTests.cs'))
        Invoke-MyDayTool $plannerTests
    }

    [IO.Directory]::CreateDirectory($destination) | Out-Null
    # File.Move не перезаписывает готовый файл, даже если его создали во время сборки.
    [IO.File]::Move($result, $target)
    Write-Host "Готово — $target"
}
finally {
    $env:TEMP = $previousTemp
    $env:TMP = $previousTmp
    Pop-Location
    if (Test-Path -LiteralPath $stage) {
        $resolved = (Resolve-Path -LiteralPath $stage).Path
        if ((Split-Path -Parent $resolved) -eq $work -and (Split-Path -Leaf $resolved) -match '^build-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}

