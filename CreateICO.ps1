Add-Type -AssemblyName System.Drawing

$inputPath = ".\AppIcon.png"
$outputPng = ".\AppIcon_clean.png"
$outputIco = ".\AppIcon.ico"

# 1. Bild laden
$src = [System.Drawing.Bitmap]::FromFile((Resolve-Path $inputPath))

# 2. Inneres dunkles App-Quadrat erkennen (alles mit RGB < 45 gehört zur dunklen Kachel)
$minX = $src.Width; $minY = $src.Height; $maxX = 0; $maxY = 0
for ($y = 0; $y -lt $src.Height; $y += 2) {
    for ($x = 0; $x -lt $src.Width; $x += 2) {
        $c = $src.GetPixel($x, $y)
        if ($c.R -lt 45 -and $c.G -lt 45 -and $c.B -lt 45) {
            if ($x -lt $minX) { $minX = $x }
            if ($x -gt $maxX) { $maxX = $x }
            if ($y -lt $minY) { $minY = $y }
            if ($y -gt $maxY) { $maxY = $y }
        }
    }
}

# Leichter Sicherheits-Puffer (2px nach innen, damit keine hellen Randpixel übrig bleiben)
$cropRect = New-Object System.Drawing.Rectangle(($minX + 2), ($minY + 2), ($maxX - $minX - 4), ($maxY - $minY - 4))
$cropped = $src.Clone($cropRect, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)

# 3. Auf 256x256 skalieren und mit exakter abgerundeter Maske (Transparent-Ecken) zeichnen
$size = 256
$clean = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($clean)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.Clear([System.Drawing.Color]::Transparent)

# Abgerundetes Rechteck als Clip-Pfad (Radius ~ 22% der Breite, wie bei Windows/macOS Icons)
$radius = [int]($size * 0.22)
$d = $radius * 2
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$path.AddArc(0, 0, $d, $d, 180, 90)
$path.AddArc($size - $d, 0, $d, $d, 270, 90)
$path.AddArc($size - $d, $size - $d, $d, $d, 0, 90)
$path.AddArc(0, $size - $d, $d, $d, 90, 90)
$path.CloseFigure()

$g.SetClip($path)
$g.DrawImage($cropped, 0, 0, $size, $size)
$g.Dispose()

# Freigestelltes PNG zusätzlich sichern
$clean.Save($outputPng, [System.Drawing.Imaging.ImageFormat]::Png)

# 4. Als echte Windows-.ico Datei (256x256 PNG-komprimiertes Vista/Win11-Icon) speichern
$msPng = New-Object System.IO.MemoryStream
$clean.Save($msPng, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $msPng.ToArray()

$fs = New-Object System.IO.FileStream($outputIco, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)                 # Reserved
$bw.Write([uint16]1)                 # Type: 1 = ICO
$bw.Write([uint16]1)                 # Image count: 1
$bw.Write([byte]0)                   # Width (0 = 256px)
$bw.Write([byte]0)                   # Height (0 = 256px)
$bw.Write([byte]0)                   # Color palette
$bw.Write([byte]0)                   # Reserved
$bw.Write([uint16]1)                 # Color planes
$bw.Write([uint16]32)                # Bits per pixel (32-bit ARGB)
$bw.Write([uint32]$pngBytes.Length)  # Image size in bytes
$bw.Write([uint32]22)                # Offset to image data
$bw.Write($pngBytes)
$bw.Close(); $fs.Close(); $msPng.Close()

$src.Dispose(); $cropped.Dispose(); $clean.Dispose()
Write-Host "Fertig! 'AppIcon.ico' und 'AppIcon_clean.png' wurden mit transparenten Ecken erstellt." -ForegroundColor Green
