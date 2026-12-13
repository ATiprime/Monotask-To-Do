Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$size, [System.Drawing.Color]$accent, [string]$kind = "check") {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $margin = [Math]::Max(1, [int]($size * 0.055))
    $rect = New-Object System.Drawing.RectangleF $margin, $margin, ($size - 2 * $margin), ($size - 2 * $margin)
    $radius = $size * 0.22
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radius * 2
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $bg = [System.Drawing.Color]::FromArgb(24, 26, 31)
    $border = [System.Drawing.Color]::FromArgb(55, 59, 69)
    $bgBrush = New-Object System.Drawing.SolidBrush -ArgumentList $bg
    $borderPen = New-Object System.Drawing.Pen -ArgumentList $border, ([Math]::Max(1, $size * 0.018))
    $g.FillPath($bgBrush, $path)
    $g.DrawPath($borderPen, $path)

    $pen = New-Object System.Drawing.Pen -ArgumentList $accent, ([Math]::Max(2, $size * 0.095))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    if ($kind -eq "clock") {
        $radius = $size * 0.235
        $cx = $size / 2
        $cy = $size / 2
        $facePen = New-Object System.Drawing.Pen -ArgumentList $accent, ([Math]::Max(1.6, $size * 0.045))
        $facePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $facePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawEllipse($facePen, $cx - $radius, $cy - $radius, $radius * 2, $radius * 2)
        $g.DrawLine($pen, $cx, $cy, $cx, $cy - $radius * 0.58)
        $g.DrawLine($pen, $cx, $cy, $cx + $radius * 0.42, $cy)
        $facePen.Dispose()
    }
    else {
        $points = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF -ArgumentList ($size * 0.26), ($size * 0.53)),
            (New-Object System.Drawing.PointF -ArgumentList ($size * 0.43), ($size * 0.69)),
            (New-Object System.Drawing.PointF -ArgumentList ($size * 0.75), ($size * 0.33))
        )
        $g.DrawLines($pen, $points)
    }

    $pen.Dispose()
    $borderPen.Dispose()
    $bgBrush.Dispose()
    $path.Dispose()
    $g.Dispose()
    return $bmp
}

# Builds one icon image as an uncompressed 32-bit DIB (BITMAPINFOHEADER + BGRA
# rows + AND mask). Windows shell only reliably decodes PNG frames at 256 px;
# smaller frames must be DIBs or the taskbar shows a broken/garbage icon.
function Get-DibFrame([System.Drawing.Bitmap]$bmp) {
    $w = $bmp.Width
    $h = $bmp.Height
    $stride = $w * 4
    $maskStride = [int]([Math]::Ceiling($w / 32.0) * 4)

    $data = $bmp.LockBits(
        (New-Object System.Drawing.Rectangle 0, 0, $w, $h),
        [System.Drawing.Imaging.ImageLockMode]::ReadOnly,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $raw = New-Object byte[] ($stride * $h)
    try {
        for ($y = 0; $y -lt $h; $y++) {
            $src = [IntPtr]::Add($data.Scan0, $y * $data.Stride)
            [System.Runtime.InteropServices.Marshal]::Copy($src, $raw, $y * $stride, $stride)
        }
    }
    finally {
        $bmp.UnlockBits($data)
    }

    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $stream
    try {
        $writer.Write([UInt32]40)             # biSize
        $writer.Write([Int32]$w)              # biWidth
        $writer.Write([Int32]($h * 2))        # biHeight (XOR + AND)
        $writer.Write([UInt16]1)              # biPlanes
        $writer.Write([UInt16]32)             # biBitCount
        $writer.Write([UInt32]0)              # biCompression = BI_RGB
        $writer.Write([UInt32]($stride * $h)) # biSizeImage
        $writer.Write([Int32]0)               # biXPelsPerMeter
        $writer.Write([Int32]0)               # biYPelsPerMeter
        $writer.Write([UInt32]0)              # biClrUsed
        $writer.Write([UInt32]0)              # biClrImportant

        # XOR bitmap is stored bottom-up.
        for ($y = $h - 1; $y -ge 0; $y--) {
            $writer.Write($raw, $y * $stride, $stride)
        }

        # AND mask: fully transparent everywhere (alpha channel rules).
        $writer.Write((New-Object byte[] ($maskStride * $h)))
        $writer.Flush()
        $bytes = $stream.ToArray()
        return ,$bytes
    }
    finally {
        $writer.Dispose()
        $stream.Dispose()
    }
}

function Save-Icon([string]$file, [System.Drawing.Color]$accent, [string]$kind = "check") {
    # 256 px stays PNG (standard); every smaller size is a DIB frame.
    $sizes = @(256, 128, 64, 48, 40, 32, 24, 20, 16)
    $frames = New-Object 'System.Collections.Generic.List[byte[]]'
    foreach ($size in $sizes) {
        $bmp = New-IconBitmap $size $accent $kind
        try {
            if ($size -ge 256) {
                $ms = New-Object System.IO.MemoryStream
                $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
                $frames.Add([byte[]]$ms.ToArray())
                $ms.Dispose()
            }
            else {
                $frames.Add([byte[]](Get-DibFrame $bmp))
            }
        }
        finally {
            $bmp.Dispose()
        }
    }

    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $stream
    $writer.Write([UInt16]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]$frames.Count)

    $offset = 6 + 16 * $frames.Count
    for ($i = 0; $i -lt $frames.Count; $i++) {
        $size = $sizes[$i]
        $dim = if ($size -ge 256) { 0 } else { $size }
        $writer.Write([Byte]$dim)
        $writer.Write([Byte]$dim)
        $writer.Write([Byte]0)
        $writer.Write([Byte]0)
        $writer.Write([UInt16]1)
        $writer.Write([UInt16]32)
        $writer.Write([UInt32]$frames[$i].Length)
        $writer.Write([UInt32]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) {
        $writer.Write([byte[]]$frame)
    }
    $writer.Flush()
    [System.IO.File]::WriteAllBytes($file, $stream.ToArray())
    $writer.Dispose()
    $stream.Dispose()
}

$root = $PSScriptRoot
Save-Icon (Join-Path $root "quick-icon.ico") ([System.Drawing.Color]::FromArgb(231, 168, 92))
Save-Icon (Join-Path $root "weeder-icon.ico") ([System.Drawing.Color]::FromArgb(116, 192, 142))
Save-Icon (Join-Path $root "focus-icon.ico") ([System.Drawing.Color]::FromArgb(118, 196, 152)) "clock"
Write-Host "Icons generated"
