param([switch]$SelfTest)
$ErrorActionPreference = 'Stop'
try {
    Add-Type -AssemblyName System.Drawing,System.Windows.Forms
    $refs = @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll')
    Add-Type -Path (Join-Path $PSScriptRoot 'Overlay.cs') -ReferencedAssemblies $refs -ErrorAction Stop
    [BazaarReader]::Start($PSScriptRoot, $SelfTest.IsPresent)
} catch {
    Write-Error $_ -ErrorAction Continue
    if (-not $SelfTest) {
        Add-Type -AssemblyName System.Windows.Forms
        [void][System.Windows.Forms.MessageBox]::Show($_.Exception.Message + " Run overlay-debug.bat to see details.",'Bazaar Navigator')
    }
    exit 1
}
