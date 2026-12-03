# run.ps1's pure helpers: no adb and no phone, so selftest.ps1 checks them on any OS. run.ps1 dot-sources this file.
# Each reads adb's output as run.ps1's Adb gives it, stderr included, so a notice adb or the phone prints is skipped.

# The display's refresh rate in Hz, to a tenth, from `dumpsys SurfaceFlinger --latency` with no layer, which prints the
# vsync period in nanoseconds (16666666 at 60 Hz, 8333333 at 120 Hz): the first line that is only a number. Null if
# there is none.
function RefreshHzOf([string]$latency) {
    foreach ($line in (($latency ?? '') -split "`r?`n")) {
        $period = 0L
        if ($line.Trim() -match '^\d+$') {
            if ([long]::TryParse($line.Trim(), [ref]$period) -and $period -gt 0) { return [Math]::Round(1e9 / $period, 1) }
            return $null
        }
    }
    return $null
}

# A system setting as `settings get` prints it, its last line, or null where it isn't set (printed as "null").
function SettingOf([string]$text) {
    $value = @(($text ?? '') -split "`r?`n" | Where-Object { $_.Trim() } | Select-Object -Last 1)
    if ($value.Count -eq 0 -or $value[0].Trim() -eq 'null') { return $null }
    return $value[0].Trim()
}
