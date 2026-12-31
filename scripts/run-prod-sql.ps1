<#
Runs SQL scripts on the live database (DefaultConnection in appsettings.json). By default it only rehearses: every file runs in one
transaction on the real data, which is then rolled back. With -Apply it also takes a verified backup and then runs the files for real.
  scripts\run-prod-sql.ps1 docs\a.sql, docs\b.sql           rehearse
  scripts\run-prod-sql.ps1 docs\a.sql, docs\b.sql -Apply    rehearse, back up, run
Stops at the first error. The password is never printed or put on a command line.
#>
param([Parameter(Mandatory)][string[]]$Files, [switch]$Apply)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$paths = @($Files | ForEach-Object { (Resolve-Path $_).Path })
# A script with its own ROLLBACK would end the rehearsal's transaction, and what follows would be saved.
foreach ($p in $paths) { if ((Get-Content $p -Raw) -match '(?im)^\s*(IF\b.*)?ROLLBACK\b') { throw "$p has its own ROLLBACK, so it can't be rehearsed." } }

$settings = Get-Content (Join-Path $root 'CloverleafTrack.Web\appsettings.json') -Raw | ConvertFrom-Json
$cs = [System.Data.Common.DbConnectionStringBuilder]::new()
$cs.set_ConnectionString($settings.ConnectionStrings.DefaultConnection)
$common = '-S', $cs['server'], '-d', $cs['database'], '-U', $cs['user id'], '-C', '-I', '-b', '-W', '-s', '|', '-f', '65001'
$oldPassword = $env:SQLCMDPASSWORD
$env:SQLCMDPASSWORD = $cs['password']
$temp = New-TemporaryFile
try {
    $counts = 'SELECT (SELECT COUNT(*) FROM Events) AS Events, (SELECT COUNT(*) FROM Athletes) AS Athletes, (SELECT COUNT(*) FROM Meets) AS Meets, (SELECT COUNT(*) FROM Performances) AS Performances, (SELECT COUNT(*) FROM MeetPlacings) AS Placings, (SELECT COUNT(*) FROM Leaderboards) AS Ranks;'
    $lines = @('SET NOCOUNT ON; SET XACT_ABORT ON; SET LOCK_TIMEOUT 20000;', 'GO', "PRINT '--- before';", $counts, 'BEGIN TRANSACTION;', 'GO')
    foreach ($p in $paths) { $lines += "PRINT '--- $(Split-Path $p -Leaf)';", 'GO', ":r `"$p`"", 'GO' }
    $lines += "IF @@TRANCOUNT <> 1 THROW 50099, 'The rehearsal transaction was closed by a script: check the live data now', 1;", "PRINT '--- after';", $counts, 'ROLLBACK;', 'GO', "PRINT '--- rolled back';", $counts, 'GO'
    Set-Content $temp $lines -Encoding utf8
    'REHEARSAL (rolled back at the end)'
    sqlcmd @common -i $temp
    if ($LASTEXITCODE) { throw 'The rehearsal failed; nothing was changed.' }
    if (-not $Apply) { 'Rehearsal passed. Nothing was changed.'; return }

    $backup = "/var/opt/mssql/data/$($cs['database'])-before-$([IO.Path]::GetFileNameWithoutExtension($paths[0]))-$(Get-Date -Format yyyyMMdd-HHmmss).bak"
    sqlcmd @common -Q "BACKUP DATABASE [$($cs['database'])] TO DISK = '$backup' WITH COPY_ONLY, CHECKSUM; RESTORE VERIFYONLY FROM DISK = '$backup' WITH CHECKSUM;"
    if ($LASTEXITCODE) { throw 'The backup failed; nothing was changed.' }
    foreach ($p in $paths) {
        "APPLYING $(Split-Path $p -Leaf)"
        sqlcmd @common -i $p
        if ($LASTEXITCODE) { throw "$(Split-Path $p -Leaf) failed. Files before it are applied. Backup: $backup" }
    }
    "Done. Backup: $backup"
}
finally { Remove-Item $temp; $env:SQLCMDPASSWORD = $oldPassword }
