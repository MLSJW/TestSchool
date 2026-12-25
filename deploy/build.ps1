param(
    [ValidateSet('linux-x64', 'linux-arm64')]
    [string] $Runtime = 'linux-x64'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'TestSchool/TestSchool.csproj'
$output = Join-Path $root '.schooltest-local/deploy'
$stage = Join-Path $output (
    [guid]::NewGuid().
        ToString('N')
)
$archive = Join-Path $output "schooltest-$Runtime.tar.gz"
New-Item -ItemType Directory -Path $stage -Force | Out-Null

function Assert-DeployCommand([string] $Name) {
    if ($LASTEXITCODE -ne 0) { throw "$Name failed with exit code $LASTEXITCODE." }
}

Push-Location (Join-Path $root 'frontend')
try {
    if (-not (Test-Path -LiteralPath 'node_modules/.bin/vite.cmd')) {
        npm.cmd ci
        Assert-DeployCommand 'npm ci'
    }
    npm.cmd run build
    Assert-DeployCommand 'Frontend build'
} finally {
    Pop-Location
}

dotnet build $project -c Release -p:UseSharedCompilation=false --disable-build-servers
Assert-DeployCommand 'Backend build'
dotnet ef migrations script --idempotent --project $project --configuration Release --no-build --output (Join-Path $stage 'migrations.sql')
Assert-DeployCommand 'Migration script'
dotnet publish $project -c Release -r $Runtime --self-contained true -p:UseSharedCompilation=false --disable-build-servers -o (Join-Path $stage 'backend')
Assert-DeployCommand 'Linux publish'

Copy-Item -LiteralPath (Join-Path $root 'frontend/dist') -Destination (Join-Path $stage 'frontend') -Recurse
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install.sh') -Destination $stage
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'update.sh') -Destination $stage
$localConfig = Get-ChildItem -LiteralPath $stage -Recurse -Force -File |
    Where-Object { $_.Name -like 'appsettings*.json' -or $_.Name -like '.env*' }
if ($localConfig) { throw 'Local configuration found in the release. No archive was created.' }

tar.exe -czf $archive -C $stage backend frontend migrations.sql install.sh update.sh
Assert-DeployCommand 'Release archive'
Write-Output "Archive: $archive"
