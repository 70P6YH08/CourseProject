# Run daily from Task Scheduler or cron with a protected MySQL client option file.
param(
    [Parameter(Mandatory)][string]$ClientConfig,
    [Parameter(Mandatory)][string]$Directory,
    [string]$Database = 'replica_db',
    [string]$Dump = 'mysqldump'
)
$ErrorActionPreference = 'Stop'
$config = (Resolve-Path $ClientConfig).Path
[void][IO.Directory]::CreateDirectory($Directory)
$name = 'replica-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N')
$temp = Join-Path $Directory ($name + '.partial')
try {
    & $Dump "--defaults-extra-file=$config" --single-transaction --quick --hex-blob --no-tablespaces "--result-file=$temp" --databases $Database
    if ($LASTEXITCODE -ne 0 -or (Get-Item $temp).Length -eq 0) { throw 'MySQL backup failed' }
    Move-Item -LiteralPath $temp -Destination (Join-Path $Directory ($name + '.sql'))
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
