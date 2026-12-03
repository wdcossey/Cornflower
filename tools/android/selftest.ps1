# Checks run.ps1's pure helpers (helpers.ps1) on known answers, with no phone, so it runs on any OS, as CI's tools job runs
# it:
#   pwsh -NoProfile -File tools/android/selftest.ps1
# Exits 1 if a check fails.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'helpers.ps1')

$script:failures = 0
$script:checks = 0

function Check($name, [bool]$ok, $detail = '') {
    $script:checks++
    if ($ok) { "  ok    $name" } else { $script:failures++; "  FAIL  $name $detail" }
}

'== the refresh rate'
# The emulator's (pixel_api35) first line, and the Pixel 8's at 120 Hz.
Check 'RefreshHzOf reads 16666666 ns as 60 Hz' ((RefreshHzOf "16666666`n") -eq 60.0) (RefreshHzOf "16666666`n")
Check 'RefreshHzOf reads 8333333 ns as 120 Hz' ((RefreshHzOf "8333333`r`n") -eq 120.0) (RefreshHzOf "8333333`r`n")
Check 'RefreshHzOf reads 11111111 ns as 90 Hz' ((RefreshHzOf '11111111') -eq 90.0) (RefreshHzOf '11111111')
Check 'RefreshHzOf reads only the first line, after blank ones' ((RefreshHzOf "`n 8333333 `n0`t0`t0`n") -eq 120.0)
Check 'RefreshHzOf skips a notice before the period' ((RefreshHzOf "WARNING: linker: something`n8333333") -eq 120.0)
Check 'RefreshHzOf is null for no period' ($null -eq (RefreshHzOf ''))
Check 'RefreshHzOf is null for no line that is only a number' ($null -eq (RefreshHzOf "Unknown option 8333333`n0`t0`t0"))
Check 'RefreshHzOf is null, not an error, for a number too long to be a period' ($null -eq (RefreshHzOf ('9' * 30)))
Check 'RefreshHzOf is null for a period of 0' ($null -eq (RefreshHzOf '0'))

'== the settings'
Check 'SettingOf is null where it is unset' ($null -eq (SettingOf "null`n"))
Check 'SettingOf is null for nothing' ($null -eq (SettingOf ''))
Check 'SettingOf keeps the value as Android stores it' ((SettingOf "120.0`r`n") -ceq '120.0') (SettingOf "120.0`r`n")
Check 'SettingOf keeps Infinity as a word' ((SettingOf 'Infinity') -ceq 'Infinity')
Check 'SettingOf skips a notice before the value' ((SettingOf "WARNING: linker: something`n120.0") -ceq '120.0')

"$($script:checks - $script:failures) of $($script:checks) checks passed"
if ($script:failures -gt 0) { exit 1 }
