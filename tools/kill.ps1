# Close the copy of the game that launch.ps1 started (tools/.game_pid), and no other.
$f = Join-Path $PSScriptRoot ".game_pid"
$mine = if (Test-Path $f) { [int](Get-Content $f) } else { 0 }
foreach ($p in Get-Process "Slots and Daggers" -ErrorAction SilentlyContinue) {
    if ($p.Id -eq $mine) { Stop-Process -Id $p.Id -Force } else { Write-Output "NOT MINE: Slots and Daggers.exe $($p.Id) was not started by these scripts"; exit 3 }
}
exit 0
