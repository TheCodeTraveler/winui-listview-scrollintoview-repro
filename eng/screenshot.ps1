# Starts the app the way a developer does, lets it scroll once, and takes a picture of the screen.
param([Parameter(Mandatory)] [string] $Variant)
$ErrorActionPreference = 'Stop'
$env:REPRO_VARIANT = $Variant
$env:REPRO_SCROLL_AT_LAUNCH = 'true'
dotnet build -c Release
if ($LASTEXITCODE -ne 0) { throw 'The build failed.' }
$run = Start-Process -FilePath dotnet -ArgumentList 'run', '-c', 'Release', '--no-build' -PassThru
Start-Sleep -Seconds 20
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$picture = [System.Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
[System.Drawing.Graphics]::FromImage($picture).CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
$picture.Save((Join-Path (Get-Location) "$Variant.png"))
"app running: $(-not $run.HasExited)"
