<#
.SYNOPSIS
    Generates custom Muse Desktop application icons (appicon.png and multi-size icon.ico)
    in GitHub Dark visual style featuring the Muse wave monogram inside a dual-arc
    multi-account ring, without external image assets.
#>
param(
    [string]$OutputDir = (Join-Path $PSScriptRoot '..\src\MuseDesktop.App\Assets'),
    [string]$RootAssetsDir = (Join-Path $PSScriptRoot '..\Assets')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath {
    param(
        [float]$X,
        [float]$Y,
        [float]$Width,
        [float]$Height,
        [float]$Radius
    )
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [float]($Radius * 2.0)
    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc([float]($X + $Width - $d), $Y, $d, $d, 270, 90)
    $path.AddArc([float]($X + $Width - $d), [float]($Y + $Height - $d), $d, $d, 0, 90)
    $path.AddArc($X, [float]($Y + $Height - $d), $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-MuseWavePath {
    param(
        [float]$BoxX,
        [float]$BoxY,
        [float]$BoxSize
    )
    $pts = @(
        @([float]1.7,  [float]10.8),
        @([float]3.1,  [float]8.5),  @([float]5.0,  [float]5.3),  @([float]6.0,  [float]5.3),
        @([float]6.9,  [float]5.3),  @([float]4.0,  [float]18.7), @([float]4.7,  [float]18.7),
        @([float]5.6,  [float]18.7), @([float]10.8, [float]6.5),  @([float]12.2, [float]6.5),
        @([float]13.2, [float]6.5),  @([float]10.6, [float]18.7), @([float]11.5, [float]18.7),
        @([float]12.4, [float]18.7), @([float]16.8, [float]8.9),  @([float]18.0, [float]8.9),
        @([float]18.9, [float]8.9),  @([float]17.0, [float]18.8), @([float]18.0, [float]18.8),
        @([float]19.1, [float]18.8), @([float]21.0, [float]15.4), @([float]22.3, [float]13.2)
    )

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    for ($i = 0; $i -lt ($pts.Count - 1); $i += 3) {
        $p0 = New-Object System.Drawing.PointF([float]($BoxX + ($pts[$i][0] / 24.0) * $BoxSize),     [float]($BoxY + ($pts[$i][1] / 24.0) * $BoxSize))
        $p1 = New-Object System.Drawing.PointF([float]($BoxX + ($pts[$i + 1][0] / 24.0) * $BoxSize), [float]($BoxY + ($pts[$i + 1][1] / 24.0) * $BoxSize))
        $p2 = New-Object System.Drawing.PointF([float]($BoxX + ($pts[$i + 2][0] / 24.0) * $BoxSize), [float]($BoxY + ($pts[$i + 2][1] / 24.0) * $BoxSize))
        $p3 = New-Object System.Drawing.PointF([float]($BoxX + ($pts[$i + 3][0] / 24.0) * $BoxSize), [float]($BoxY + ($pts[$i + 3][1] / 24.0) * $BoxSize))
        $path.AddBezier($p0, $p1, $p2, $p3)
    }
    return $path
}

function New-MuseDesktopBitmap {
    param([int]$Size)

    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [float]$Size
    $pad = [float]([Math]::Max(1.0, $s * 0.045))
    $rectSize = [float]($s - ($pad * 2.0))
    $radius = [float]($s * 0.22)

    $pt1 = New-Object System.Drawing.PointF($pad, $pad)
    $pt2 = New-Object System.Drawing.PointF([float]($pad + $rectSize), [float]($pad + $rectSize))
    # GitHub Dark background gradient (#161b22 -> #0d1117)
    $cTop = [System.Drawing.Color]::FromArgb(255, 22, 27, 34)
    $cBot = [System.Drawing.Color]::FromArgb(255, 13, 17, 23)

    $bgPath = New-RoundedRectPath -X $pad -Y $pad -Width $rectSize -Height $rectSize -Radius $radius
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($pt1, $pt2, $cTop, $cBot)
    $g.FillPath($bgBrush, $bgPath)

    # Subtle radial ambient glow (#58a6ff top-left, #39c5cf bottom-right)
    $g.SetClip($bgPath)

    $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $glowPath.AddEllipse([float]($s * 0.02), [float]($s * 0.02), [float]($s * 0.88), [float]($s * 0.88))
    $glowBrush = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
    $glowBrush.CenterColor = [System.Drawing.Color]::FromArgb(58, 88, 166, 255)
    $glowBrush.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 88, 166, 255))
    $g.FillPath($glowBrush, $glowPath)

    $cyanGlowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $cyanGlowPath.AddEllipse([float]($s * 0.28), [float]($s * 0.28), [float]($s * 0.82), [float]($s * 0.82))
    $cyanGlowBrush = New-Object System.Drawing.Drawing2D.PathGradientBrush($cyanGlowPath)
    $cyanGlowBrush.CenterColor = [System.Drawing.Color]::FromArgb(46, 57, 197, 207)
    $cyanGlowBrush.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 57, 197, 207))
    $g.FillPath($cyanGlowBrush, $cyanGlowPath)

    $g.ResetClip()

    # Border (#30363d)
    $borderWidth = [float]([Math]::Max(1.0, $s * 0.032))
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 48, 54, 61), $borderWidth)
    $g.DrawPath($borderPen, $bgPath)

    # Outer concentric multi-account ring: dual circular arcs (#58a6ff blue & #39c5cf cyan)
    $ringStroke = [float]([Math]::Max(1.4, $s * 0.048))
    $ringDiameter = [float]($s * 0.66)
    $ringX = [float](($s - $ringDiameter) / 2.0)
    $ringY = [float](($s - $ringDiameter) / 2.0)
    $ringRect = New-Object System.Drawing.RectangleF($ringX, $ringY, $ringDiameter, $ringDiameter)

    $arcBluePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 88, 166, 255), $ringStroke)
    $arcBluePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $arcBluePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    $arcCyanPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 57, 197, 207), $ringStroke)
    $arcCyanPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $arcCyanPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    $g.DrawArc($arcBluePen, $ringRect, [float]110.0, [float]145.0)
    $g.DrawArc($arcCyanPen, $ringRect, [float]290.0, [float]145.0)

    # Subtle inner subtle circle backdrop for depth
    $innerRingD = [float]($s * 0.54)
    $innerRingX = [float](($s - $innerRingD) / 2.0)
    $innerRingY = [float](($s - $innerRingD) / 2.0)
    $innerRingBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(55, 88, 166, 255))
    $g.FillEllipse($innerRingBrush, $innerRingX, $innerRingY, $innerRingD, $innerRingD)

    # Muse wave monogram (exact Bezier path from Assets/Icons/muse.svg)
    $waveBoxSize = [float]($s * 0.44)
    $waveBoxX = [float](($s - $waveBoxSize) / 2.0)
    $waveBoxY = [float](($s - $waveBoxSize) / 2.0)
    $wavePath = New-MuseWavePath -BoxX $waveBoxX -BoxY $waveBoxY -BoxSize $waveBoxSize

    # Soft blue glow behind wave
    $glowStroke = [float]([Math]::Max(2.2, $waveBoxSize * (4.6 / 24.0)))
    $waveGlowPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(95, 88, 166, 255), $glowStroke)
    $waveGlowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $waveGlowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $waveGlowPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($waveGlowPen, $wavePath)

    # Crisp primary Muse gradient stroke (#79c0ff -> #39c5cf)
    $waveStroke = [float]([Math]::Max(1.4, $waveBoxSize * (2.85 / 24.0)))
    $waveGradStart = New-Object System.Drawing.PointF($waveBoxX, $waveBoxY)
    $waveGradEnd = New-Object System.Drawing.PointF([float]($waveBoxX + $waveBoxSize), [float]($waveBoxY + $waveBoxSize))
    $waveBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $waveGradStart,
        $waveGradEnd,
        [System.Drawing.Color]::FromArgb(255, 121, 192, 255),
        [System.Drawing.Color]::FromArgb(255, 57, 197, 207))
    $wavePen = New-Object System.Drawing.Pen($waveBrush, $waveStroke)
    $wavePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $wavePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $wavePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($wavePen, $wavePath)

    # Crisp center highlight sheen (#e6edf3)
    if ($Size -ge 32) {
        $highlightStroke = [float]([Math]::Max(0.8, $waveBoxSize * (0.9 / 24.0)))
        $highlightPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(145, 230, 237, 243), $highlightStroke)
        $highlightPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $highlightPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $highlightPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $g.DrawPath($highlightPen, $wavePath)
        $highlightPen.Dispose()
    }

    $wavePen.Dispose()
    $waveBrush.Dispose()
    $waveGlowPen.Dispose()
    $wavePath.Dispose()
    $innerRingBrush.Dispose()
    $arcCyanPen.Dispose()
    $arcBluePen.Dispose()
    $borderPen.Dispose()
    $cyanGlowBrush.Dispose()
    $cyanGlowPath.Dispose()
    $glowBrush.Dispose()
    $glowPath.Dispose()
    $bgBrush.Dispose()
    $bgPath.Dispose()
    $g.Dispose()

    return $bmp
}

function Write-MultiSizeIco {
    param(
        [string]$IcoPath,
        [int[]]$Sizes
    )

    $pngBuffers = New-Object System.Collections.ArrayList
    foreach ($sz in $Sizes) {
        $bmp = New-MuseDesktopBitmap -Size $sz
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        [void]$pngBuffers.Add(@($sz, $ms.ToArray()))
        $ms.Dispose()
        $bmp.Dispose()
    }

    $fs = [System.IO.File]::Open($IcoPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
    $bw = New-Object System.IO.BinaryWriter($fs)

    $bw.Write([UInt16]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]$pngBuffers.Count)

    $offset = 6 + (16 * $pngBuffers.Count)
    foreach ($entry in $pngBuffers) {
        $sz = [int]$entry[0]
        $bytes = [byte[]]$entry[1]
        $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
        $bw.Write($dim)
        $bw.Write($dim)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([UInt16]1)
        $bw.Write([UInt16]32)
        $bw.Write([UInt32]$bytes.Length)
        $bw.Write([UInt32]$offset)
        $offset += $bytes.Length
    }

    foreach ($entry in $pngBuffers) {
        $bytes = [byte[]]$entry[1]
        $bw.Write($bytes)
    }

    $bw.Flush()
    $bw.Dispose()
    $fs.Dispose()
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
New-Item -ItemType Directory -Force -Path $RootAssetsDir | Out-Null

$resolvedOut = (Resolve-Path $OutputDir).Path
$resolvedRoot = (Resolve-Path $RootAssetsDir).Path

$pngPath = Join-Path $resolvedOut 'appicon.png'
$icoPath = Join-Path $resolvedOut 'icon.ico'
$rootPngPath = Join-Path $resolvedRoot 'appicon.png'

$mainBmp = New-MuseDesktopBitmap -Size 256
$mainBmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$mainBmp.Save($rootPngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$mainBmp.Dispose()

Write-MultiSizeIco -IcoPath $icoPath -Sizes @(16, 24, 32, 48, 64, 128, 256)

Write-Host "Generated PNG: $pngPath"
Write-Host "Generated PNG: $rootPngPath"
Write-Host "Generated ICO: $icoPath"
