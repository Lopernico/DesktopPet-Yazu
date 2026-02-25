param(
    [string]$BasePath = "Assets\Sprites"
)

function Create-SimplePNG {
    param(
        [string]$FilePath,
        [int]$Width = 128,
        [int]$Height = 128,
        [string]$Color = "000000",
        [string]$Label = ""
    )

    $Dir = Split-Path -Parent $FilePath
    if (-not (Test-Path $Dir)) {
        New-Item -ItemType Directory -Path $Dir -Force | Out-Null
    }

    [Reflection.Assembly]::LoadWithPartialName("System.Drawing") | Out-Null

    $bitmap = New-Object System.Drawing.Bitmap($Width, $Height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)

    $R = [convert]::ToInt32($Color.Substring(0, 2), 16)
    $G = [convert]::ToInt32($Color.Substring(2, 2), 16)
    $B = [convert]::ToInt32($Color.Substring(4, 2), 16)
    $brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($R, $G, $B))

    $graphics.Clear([System.Drawing.Color]::Transparent)
    $graphics.FillEllipse($brush, 20, 20, 88, 88)

    if ($Label) {
        $font = New-Object System.Drawing.Font("Arial", 9, [System.Drawing.FontStyle]::Bold)
        $textBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
        $graphics.DrawString($Label, $font, $textBrush, 25, 50)
    }

    $bitmap.Save($FilePath, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()

    $filename = Split-Path -Leaf $FilePath
    Write-Host "  + $filename"
}

Write-Host "`nGenerating Desktop Companion sprites..." -ForegroundColor Cyan

Write-Host "`nIDLE (standing still):" -ForegroundColor Green
$idlePath = Join-Path $BasePath "idle"
Create-SimplePNG -FilePath "$idlePath\idle_01.png" -Color "4CAF50" -Label "IDLE"
Create-SimplePNG -FilePath "$idlePath\idle_02.png" -Color "66BB6A" -Label "IDLE"

Write-Host "`nWALKING (movement cycle):" -ForegroundColor Blue
$walkPath = Join-Path $BasePath "walking"
Create-SimplePNG -FilePath "$walkPath\walk_01.png" -Color "2196F3" -Label "W01"
Create-SimplePNG -FilePath "$walkPath\walk_02.png" -Color "1976D2" -Label "W02"
Create-SimplePNG -FilePath "$walkPath\walk_03.png" -Color "2196F3" -Label "W03"
Create-SimplePNG -FilePath "$walkPath\walk_04.png" -Color "1976D2" -Label "W04"

Write-Host "`nTALKING - MOUTH CLOSED:" -ForegroundColor Magenta
$talkClosedPath = Join-Path $BasePath "talking_mouth_closed"
Create-SimplePNG -FilePath "$talkClosedPath\closed_01.png" -Color "9C27B0" -Label "C1"
Create-SimplePNG -FilePath "$talkClosedPath\closed_02.png" -Color "AB47BC" -Label "C2"

Write-Host "`nTALKING - MOUTH OPEN (bop bop bop):" -ForegroundColor Red
$talkOpenPath = Join-Path $BasePath "talking_mouth_open"
Create-SimplePNG -FilePath "$talkOpenPath\open_01.png" -Color "F44336" -Label "O1"
Create-SimplePNG -FilePath "$talkOpenPath\open_02.png" -Color "EF5350" -Label "O2"

Write-Host "`nSLEEPING:" -ForegroundColor Yellow
$sleepPath = Join-Path $BasePath "sleeping"
Create-SimplePNG -FilePath "$sleepPath\sleep_01.png" -Color "FFC107" -Label "Z"
Create-SimplePNG -FilePath "$sleepPath\sleep_02.png" -Color "FFB300" -Label "Z"
Create-SimplePNG -FilePath "$sleepPath\sleep_03.png" -Color "FFC107" -Label "Z"

Write-Host "`nDONE! Sprite generation complete.`n" -ForegroundColor Green
