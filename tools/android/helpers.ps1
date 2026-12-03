# run.ps1's pure helpers: no adb and no phone, so selftest.ps1 checks them on any OS. run.ps1 dot-sources this file.

# The display's refresh rate in Hz, to a tenth, from `dumpsys SurfaceFlinger --latency` with no layer, whose first line
# is the vsync period in nanoseconds (16666666 at 60 Hz, 8333333 at 120 Hz); null if it doesn't start with one.
function RefreshHzOf([string]$latency) {
    $first = @(($latency ?? '') -split "`r?`n" | Where-Object { $_.Trim() } | Select-Object -First 1)
    if ($first.Count -eq 0 -or $first[0].Trim() -notmatch '^\d+$') { return $null }
    $period = [long]$first[0].Trim()
    if ($period -le 0) { return $null }
    return [Math]::Round(1e9 / $period, 1)
}

# A system setting as `settings get` prints it, or null where it isn't set (printed as "null").
function SettingOf([string]$text) {
    $value = ($text ?? '').Trim()
    if (-not $value -or $value -eq 'null') { return $null }
    return $value
}

# A check's line, counted in the script that dot-sources this, as tools/real-window's.
function Check($name, [bool]$ok, $detail = '') {
    $script:checks++
    if ($ok) { "  ok    $name" } else { $script:failures++; "  FAIL  $name $detail" }
}
