param([Parameter(Mandatory)][string] $Destination)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression

function Draw-Mark([int] $Size) {
    $bmp = [Drawing.Bitmap]::new($Size, $Size, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $tile = [Drawing.Drawing2D.GraphicsPath]::new()
    $fill = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#142522'))
    $border = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#324C45'), 3)
    $shelf = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#91AC9E'), 17)
    $route = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#A5F5BC'), 19)
    $stream = [IO.MemoryStream]::new()
    try {
        $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.ScaleTransform($Size / 256.0, $Size / 256.0)
        foreach ($point in @(@(8, 8, 180), @(176, 8, 270), @(176, 176, 0), @(8, 176, 90))) {
            $tile.AddArc($point[0], $point[1], 72, 72, $point[2], 90)
        }
        $tile.CloseFigure()
        $g.FillPath($fill, $tile)
        $g.DrawPath($border, $tile)
        $shelf.StartCap = $shelf.EndCap = [Drawing.Drawing2D.LineCap]::Round
        $route.StartCap = $route.EndCap = [Drawing.Drawing2D.LineCap]::Round
        $route.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
        $g.DrawLine($shelf, 65, 80, 141, 80)
        $g.DrawLine($shelf, 65, 176, 141, 176)
        $g.DrawLine($route, 65, 128, 189, 128)
        $g.DrawLines($route, [Drawing.Point[]] @([Drawing.Point]::new(160, 101), [Drawing.Point]::new(189, 128), [Drawing.Point]::new(160, 155)))
        $bmp.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
        return ,($stream.ToArray())
    } finally {
        $stream.Dispose()
        $route.Dispose()
        $shelf.Dispose()
        $border.Dispose()
        $fill.Dispose()
        $tile.Dispose()
        $g.Dispose()
        $bmp.Dispose()
    }
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = foreach ($size in $sizes) { ,(Draw-Mark $size) }
[IO.File]::WriteAllBytes((Join-Path $Destination 'ShelfRelay.png'), $images[-1])
$stream = [IO.File]::Create((Join-Path $Destination 'ShelfRelay.ico'))
$writer = [IO.BinaryWriter]::new($stream)
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $size = [byte]($sizes[$i] % 256)
        $writer.Write($size)
        $writer.Write($size)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$images[$i].Length)
        $writer.Write([uint32]$offset)
        $offset += $images[$i].Length
    }
    foreach ($bytes in $images) { $writer.Write([byte[]]$bytes) }
} finally {
    $writer.Dispose()
}

