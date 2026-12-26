param([Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location $PSScriptRoot
$publish = "artifacts/$Version"
if ((Test-Path $publish) -or (Test-Path Releases)) { throw 'Package from a fresh checkout.' }
$info = 'Properties/AssemblyInfo.cs'
$original = Get-Content $info -Raw
try {
    $original -replace '(Assembly(?:File|Informational)?Version\(")\d+\.\d+\.\d+', ('${1}' + $Version) | Set-Content $info -Encoding utf8
    dotnet tool install vpk --version 1.2.161 --tool-path .tools
    dotnet publish MixerCore.csproj -c Release -p:Platform=x86 -p:Version=$Version -p:SatelliteResourceLanguages=fr-FR --self-contained true -r win-x86 -o $publish
    if ((Get-Item "$publish/BetterAudio.exe").VersionInfo.ProductVersion -ne $Version) { throw 'Version mismatch' }
    .\.tools\vpk.exe pack -u BetterAudioDesktop -v $Version -p $publish -e BetterAudio.exe --packAuthors smehk --packTitle "Better Audio" --icon Assets/BetterAudio.ico --noPortable -o Releases
    $asset = (Get-Content Releases/releases.win.json -Raw | ConvertFrom-Json).Assets[0]
    if ($asset.Version -ne $Version -or (Get-FileHash "Releases/$($asset.FileName)").Hash -ne $asset.SHA256) { throw 'Invalid release' }
} finally {
    [IO.File]::WriteAllText((Resolve-Path $info).Path,$original)
}
