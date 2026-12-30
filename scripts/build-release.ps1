<#
.SYNOPSIS
Builds the package that is deployed: the API with the client inside, a zip, and the hash of every file.

.DESCRIPTION
Uses only the versions in the lock files. Building the same commit again gives the same hashes, so
a package can be checked against the one that CI tested. It does not deploy anything.

.EXAMPLE
pwsh scripts/build-release.ps1 -Output C:\releases
#>
param([Parameter(Mandatory)][string]$Output)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Split-Path $PSScriptRoot)

if (git status --porcelain) { throw 'There are uncommitted changes: a release is always a commit.' }
$name = "fulbouy-$(git rev-parse --short=7 HEAD)"
New-Item -ItemType Directory -Force $Output | Out-Null
$folder = Join-Path (Resolve-Path $Output) $name
if ((Test-Path $folder) -or (Test-Path "$folder.zip")) { throw "$folder already exists: use another folder." }

npm --prefix client ci --no-fund
npm --prefix client run build
dotnet restore src/FulboUY.API --locked-mode
# Leaves out the folder of this machine, which would change the hashes
dotnet publish src/FulboUY.API --no-restore -c Release -o $folder -p:ContinuousIntegrationBuild=true -p:DebugType=none -p:UseAppHost=false
Copy-Item client/dist (Join-Path $folder wwwroot) -Recurse

$private = Get-ChildItem $folder -Recurse -File |
    Where-Object { $_.Name -like 'appsettings.*.json' -or $_.Name -like '*.env*' -or $_.Name -like '*.map' -or $_.Name -like '*.pfx' }
if ($private) { throw "These files must not be published: $($private.Name -join ', ')" }

$hashes = Get-ChildItem $folder -Recurse -File | ForEach-Object {
    '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower(), [IO.Path]::GetRelativePath($folder, $_.FullName).Replace('\', '/')
} | Sort-Object { $_.Substring(66) } -CaseSensitive
$hashes | Set-Content "$folder.sha256"
Compress-Archive -Path "$folder/*" -DestinationPath "$folder.zip"
Write-Output "Package: $folder.zip"
Write-Output "Hash of all the files: $((Get-FileHash "$folder.sha256" -Algorithm SHA256).Hash.ToLower())"
