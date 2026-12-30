param(
    [switch]$Graphics,
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$artifacts = Join-Path $PSScriptRoot 'obj/verify'
$output = Join-Path $artifacts $Configuration
$oldSave = $env:SKY_SAVE_DIR

function Invoke-DynWheelDotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $args failed ($LASTEXITCODE)" }
}

function Publish-DynWheelHost([string]$Project, [string]$Name) {
    $folder = Join-Path $output $Name
    Invoke-DynWheelDotnet publish $Project -c $Configuration --artifacts-path $artifacts -o $folder -warnaserror --verbosity quiet
}

Push-Location $PSScriptRoot
try {
    Publish-DynWheelHost tests/DynWheel.Checks Checks
    Invoke-DynWheelDotnet "$output/Checks/DynWheel.Checks.dll"

    Publish-DynWheelHost samples/Standalone Standalone
    $reference = Invoke-DynWheelDotnet "$output/Standalone/Standalone.dll" --check
    if ($reference -notmatch '^COMET tick=360 .*score=5 ') { throw "Unexpected replay result $reference" }
    Write-Output $reference

    if ($Graphics) {
        Publish-DynWheelHost samples/MonoGame Client
        $client = Invoke-DynWheelDotnet "$output/Client/MonoGame.dll" --smoke "$output/comet.png"
        Write-Output $client
        if ($client -cnotcontains $reference -or !($client -match '^MONOGAME OK ')) {
            throw 'The rendered replay did not match the standalone replay'
        }
    }

    Publish-DynWheelHost DynamicModuleDemo/Host Demo
    $env:SKY_SAVE_DIR = Join-Path $output 'TestSave'
    foreach ($mode in 'base', '--check3d', '--check-sky') {
        $log = Join-Path $output "$mode.log"
        $parameters = @("$output/Demo/Host.dll")
        if ($mode -ne 'base') { $parameters += $mode }
        & dotnet @parameters *> $log
        if ($LASTEXITCODE -ne 0 -or !(Select-String -LiteralPath $log -Pattern '^ALL .*CHECKS PASSED$' -Quiet)) {
            Get-Content -LiteralPath $log -Tail 30
            throw "Demo failed ($mode), see $log"
        }
        Get-Content -LiteralPath $log -Tail 1
    }
    Write-Output "Verified $Configuration in $output"
}
finally {
    $env:SKY_SAVE_DIR = $oldSave
    Pop-Location
}
