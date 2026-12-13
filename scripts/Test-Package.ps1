param([Parameter(Mandatory = $true)][string]$PackageDirectory)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
[xml]$props = Get-Content (Join-Path $root 'Directory.Build.props') -Raw
$version = [string]$props.Project.PropertyGroup.Version
$feed = (Resolve-Path $PackageDirectory).Path
$package = Join-Path $feed "Laveyana.Contracts.$version.nupkg"
$symbols = Join-Path $feed "Laveyana.Contracts.$version.snupkg"
if (!(Test-Path $package -PathType Leaf) -or !(Test-Path $symbols -PathType Leaf)) { throw 'Candidate artifacts missing.' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($package)
try {
    foreach ($entry in @('Laveyana.Contracts.nuspec', 'README.md', 'lib/net10.0/Laveyana.Contracts.dll')) {
        if ($null -eq $zip.GetEntry($entry)) { throw "Missing package entry: $entry" }
    }
    $reader = [IO.StreamReader]::new($zip.GetEntry('Laveyana.Contracts.nuspec').Open())
    try { [xml]$spec = $reader.ReadToEnd() } finally { $reader.Dispose() }
    $meta = $spec.package.metadata
    if ([string]$meta.id -cne 'Laveyana.Contracts' -or [string]$meta.version -cne $version -or
        $meta.license.type -cne 'expression' -or $meta.license.InnerText -cne 'MIT') {
        throw 'Package identity, version or license mismatch.'
    }
    if ($spec.SelectNodes("//*[local-name()='dependency']").Count -ne 0) { throw 'Unexpected package dependency.' }
} finally { $zip.Dispose() }
$zip = [IO.Compression.ZipFile]::OpenRead($symbols)
try {
    if ($null -eq $zip.GetEntry('lib/net10.0/Laveyana.Contracts.pdb')) { throw 'Missing symbol PDB.' }
} finally { $zip.Dispose() }
Get-FileHash $package -Algorithm SHA256 | Format-List
Get-FileHash $symbols -Algorithm SHA256 | Format-List

$work = Join-Path ([IO.Path]::GetTempPath()) ("contracts-consumer-" + [Guid]::NewGuid().ToString('N'))
$oldPackages = $env:NUGET_PACKAGES
try {
    New-Item -ItemType Directory -Path $work | Out-Null
    $env:NUGET_PACKAGES = Join-Path $work 'packages'
    $project = Join-Path $work 'Consumer.csproj'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <WarningsAsErrors>nullable</WarningsAsErrors>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Laveyana.Contracts" Version="[$version]" />
    <None Update="Fixtures/*.json" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
"@ | Set-Content $project
    Copy-Item (Join-Path $root 'tests/Laveyana.Contracts.Checks/Program.cs') $work
    Copy-Item (Join-Path $root 'tests/Laveyana.Contracts.Checks/Fixtures') $work -Recurse
    dotnet restore $project --source $feed --packages $env:NUGET_PACKAGES --no-http-cache
    if ($LASTEXITCODE -ne 0) { throw 'Isolated restore failed.' }
    dotnet build $project -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Isolated build failed.' }
    dotnet run --project $project -c Release --no-build --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Isolated checks failed.' }
} finally {
    $env:NUGET_PACKAGES = $oldPackages
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
}
