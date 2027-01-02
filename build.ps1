[CmdletBinding()]
param([switch]$Test, [switch]$Smoke, [switch]$Preview, [switch]$Package)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path "$framework\csc.exe")) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
function Invoke-Compiler {
    & "$framework\csc.exe" /nologo /codepage:65001 /utf8output /optimize+ /warnaserror+ "/lib:$framework\WPF" '/r:System.Drawing.dll,System.Windows.Forms.dll,WindowsBase.dll,UIAutomationClient.dll,UIAutomationTypes.dll' @args
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
}
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path build | Out-Null
    Invoke-Compiler '/out:build\Badge.exe' 'src\Cat.cs' 'src\Habits.cs' 'src\Routine.cs' 'src\WindowWalk.cs' 'src\Play.cs' 'src\Daily.cs' 'src\Attention.cs' 'src\Pair.cs' 'src\Care.cs' 'src\Art.cs' 'scripts\Badge.cs'
    & .\build\Badge.exe
    if ($LASTEXITCODE -ne 0) { throw 'Icon generation failed.' }
    $clips = @(foreach ($look in 'ginger','blue','ragdoll') {
        $sheets = @(Get-ChildItem -LiteralPath "assets\$look" -Filter '*.png' -File)
        if ($sheets.Count -ne 45) { throw "Expected 45 animation sheets for $look." }
        foreach ($sheet in $sheets) {
            "/resource:assets\$look\$($sheet.Name),SillCat.$look.$($sheet.Name)"
        }
    })
    Invoke-Compiler @clips /target:winexe '/win32icon:build\SillCat.ico' '/win32manifest:src\SillCat.manifest' '/out:build\SillCat.exe' 'src\*.cs'
    Write-Host "Built $PSScriptRoot\build\SillCat.exe"
    if ($Test -or $Smoke) {
        Invoke-Compiler @clips '/out:build\Checks.exe' '/main:SillCat.Checks' '/win32manifest:src\SillCat.manifest' 'src\*.cs' 'tests\Checks.cs'
        if ($Smoke) { & .\build\Checks.exe --shell } else { & .\build\Checks.exe }
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
    }
    if ($Preview) {
        Invoke-Compiler @clips '/out:build\Preview.exe' 'src\Cat.cs' 'src\Habits.cs' 'src\Routine.cs' 'src\WindowWalk.cs' 'src\Play.cs' 'src\Daily.cs' 'src\Attention.cs' 'src\Pair.cs' 'src\Care.cs' 'src\Art.cs' 'src\Longhair.cs' 'src\Props.cs' 'scripts\Preview.cs'
        & .\build\Preview.exe
        if ($LASTEXITCODE -ne 0) { throw 'Preview failed.' }
    }
    if ($Package) {
        Compress-Archive -LiteralPath 'build\SillCat.exe','LICENSE','START.txt' -DestinationPath 'build\SillCat-Windows.zip' -Force
        $sum = (Get-FileHash 'build\SillCat-Windows.zip' -Algorithm SHA256).Hash.ToLowerInvariant()
        "$sum  SillCat-Windows.zip" | Set-Content 'build\SHA256SUMS.txt' -Encoding Ascii
    }
} finally {
    Pop-Location
}
