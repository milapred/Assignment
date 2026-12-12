<#
.SYNOPSIS
    Build-uje solution i pokrece testove iz komandne linije, po kategoriji.

.EXAMPLE
    .\run-tests.ps1                      # Unit, zatim Integration, zatim UI
    .\run-tests.ps1 -Category Unit
    .\run-tests.ps1 -Category UI -NoBuild
    .\run-tests.ps1 -Category Integration -Repeat 20   # provera stabilnosti
    .\run-tests.ps1 -Coverage                          # code coverage izvestaj (Unit + Integration)

.NOTES
    MSBuild i vstest.console se pronalaze preko vswhere (Visual Studio 2022 ili noviji, ukljucujuci Preview/Insiders).
    Rezultati (.trx) i screenshot-ovi palih UI testova idu u TestResults\<kategorija>.
    UI testovi stvarno klikcu po aplikaciji: dok traju, ne dirati mis i tastaturu.
    -Coverage meri pokrivenost aplikacije unit i integracionim testovima (CodeCoverage.runsettings)
    i pravi HTML izvestaj u TestResults\Coverage\Report pomocu ReportGenerator-a (.config\dotnet-tools.json).
#>
param(
    [ValidateSet('All', 'Unit', 'Integration', 'UI')]
    [string] $Category = 'All',

    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Debug',

    [switch] $NoBuild,

    [ValidateRange(1, 1000)]
    [int] $Repeat = 1,

    [switch] $Coverage
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

function Find-VisualStudio {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (-not (Test-Path $vswhere)) { throw "vswhere.exe not found. Install Visual Studio 2022 or newer." }

    $path = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -property installationPath
    if (-not $path) { throw 'No Visual Studio installation with MSBuild found.' }
    return $path
}

$vs = Find-VisualStudio
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\MSBuild.exe'
$vstest = Join-Path $vs 'Common7\IDE\Extensions\TestPlatform\vstest.console.exe'

if (-not $NoBuild) {
    Write-Host "== Build ($Configuration)" -ForegroundColor Cyan
    & $msbuild (Join-Path $root 'Assignment.sln') /restore /p:RestorePackagesConfig=true `
        /p:Configuration=$Configuration /verbosity:minimal /nologo
    if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
}

# Unit i integracioni testovi su u istom projektu i razdvojeni kategorijom; UI testovi su poseban projekat.
$suites = [ordered]@{
    Unit        = @{ Assembly = "Assignment.Tests\bin\$Configuration\Assignment.Tests.dll";           Filter = 'TestCategory=Unit' }
    Integration = @{ Assembly = "Assignment.Tests\bin\$Configuration\Assignment.Tests.dll";           Filter = 'TestCategory=Integration' }
    UI          = @{ Assembly = "Assignment.UITests\bin\$Configuration\net48\Assignment.UITests.dll"; Filter = 'TestCategory=UI' }
}

if ($Coverage) {
    # Pokrivenost se meri unit i integracionim testovima, koji izvrsavaju kod aplikacije u test procesu.
    # UI testovi pokrecu aplikaciju kao zaseban proces i ovde se ne ukljucuju.
    $coverageDir = Join-Path $root 'TestResults\Coverage'
    if (Test-Path $coverageDir) { Remove-Item $coverageDir -Recurse -Force }

    $assembly = Join-Path $root $suites.Unit.Assembly
    if (-not (Test-Path $assembly)) { throw "$assembly not found. Run without -NoBuild." }

    Write-Host '== Unit + Integration with code coverage' -ForegroundColor Cyan
    & $vstest $assembly '/TestCaseFilter:TestCategory=Unit|TestCategory=Integration' `
        /EnableCodeCoverage "/Settings:$(Join-Path $root 'CodeCoverage.runsettings')" /logger:trx `
        "/ResultsDirectory:$coverageDir"
    $testExitCode = $LASTEXITCODE

    $cobertura = Get-ChildItem $coverageDir -Recurse -Filter '*.cobertura.xml' |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $cobertura) { throw "No Cobertura coverage file found in $coverageDir." }
    Write-Host "Coverage data: $($cobertura.FullName)"

    if (Get-Command dotnet -ErrorAction SilentlyContinue) {
        Push-Location $root
        try {
            dotnet tool restore | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

            $reportDir = Join-Path $coverageDir 'Report'
            dotnet tool run reportgenerator "-reports:$($cobertura.FullName)" "-targetdir:$reportDir" `
                '-reporttypes:Html;TextSummary' "-sourcedirs:$root"
            if ($LASTEXITCODE -ne 0) { throw 'ReportGenerator failed.' }

            Get-Content (Join-Path $reportDir 'Summary.txt') | Write-Host
            Write-Host "HTML report: $(Join-Path $reportDir 'index.html')" -ForegroundColor Green
        }
        finally {
            Pop-Location
        }
    }
    else {
        Write-Warning '.NET SDK (dotnet) not found: HTML report skipped. The Cobertura file above can be opened in Visual Studio.'
    }

    if ($testExitCode -ne 0) {
        Write-Host 'Some tests failed; coverage reflects the tests that ran.' -ForegroundColor Red
        exit 1
    }
    exit 0
}

$selected = if ($Category -eq 'All') { $suites.Keys } else { @($Category) }

$failed = @()
foreach ($name in $selected) {
    $suite = $suites[$name]
    $assembly = Join-Path $root $suite.Assembly
    if (-not (Test-Path $assembly)) { throw "$assembly not found. Run without -NoBuild." }

    for ($run = 1; $run -le $Repeat; $run++) {
        $label = if ($Repeat -gt 1) { "$name (run $run/$Repeat)" } else { $name }
        Write-Host "== $label" -ForegroundColor Cyan

        & $vstest $assembly "/TestCaseFilter:$($suite.Filter)" /logger:trx `
            "/ResultsDirectory:$(Join-Path $root "TestResults\$name")"
        if ($LASTEXITCODE -ne 0) { $failed += $label }
    }
}

if ($failed.Count -gt 0) {
    Write-Host "FAILED: $($failed -join ', ')" -ForegroundColor Red
    exit 1
}
Write-Host "All selected test suites passed." -ForegroundColor Green
