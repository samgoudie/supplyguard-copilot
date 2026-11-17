Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$output = $PSScriptRoot
$red = [System.Drawing.ColorTranslator]::FromHtml('#C8102E')
$invariant = [System.Globalization.CultureInfo]::InvariantCulture

function ConvertTo-SvgPath([System.Drawing.Drawing2D.GraphicsPath]$Path) {
    $parts = [System.Collections.Generic.List[string]]::new()
    $points = $Path.PathPoints
    $types = $Path.PathTypes
    for ($i = 0; $i -lt $points.Length; $i++) {
        $x = $points[$i].X.ToString('0.###', $invariant)
        $y = $points[$i].Y.ToString('0.###', $invariant)
        switch ($types[$i] -band 7) {
            0 { $parts.Add("M$x $y") }
            1 { $parts.Add("L$x $y") }
            3 {
                $x2 = $points[$i + 1].X.ToString('0.###', $invariant)
                $y2 = $points[$i + 1].Y.ToString('0.###', $invariant)
                $x3 = $points[$i + 2].X.ToString('0.###', $invariant)
                $y3 = $points[$i + 2].Y.ToString('0.###', $invariant)
                $parts.Add("C$x $y $x2 $y2 $x3 $y3")
                $i += 2
            }
            default { throw "Unsupported path type: $($types[$i])" }
        }
        if ($types[$i] -band 128) { $parts.Add('Z') }
    }
    return $parts -join ' '
}

$shield = [System.Drawing.Drawing2D.GraphicsPath]::new()
$shield.AddLine(86, 91, 208, 56)
$shield.AddLine(208, 56, 330, 91)
$shield.AddLine(330, 91, 330, 199)
$shield.AddBezier(330, 199, 330, 278, 279, 331, 208, 364)
$shield.AddBezier(208, 364, 137, 331, 86, 278, 86, 199)
$shield.CloseFigure()

$wordmark = [System.Drawing.Drawing2D.GraphicsPath]::new()
$font = [System.Drawing.FontFamily]::new('Segoe UI')
$format = [System.Drawing.StringFormat]::GenericTypographic
$wordmark.AddString('SupplyGuard', $font, [int][System.Drawing.FontStyle]::Bold, 138, [System.Drawing.PointF]::new(0, 0), $format)
$bounds = $wordmark.GetBounds()
$matrix = [System.Drawing.Drawing2D.Matrix]::new()
$matrix.Translate(390 - $bounds.X, 185 - ($bounds.Y + $bounds.Height / 2))
$wordmark.Transform($matrix)
if ($wordmark.GetBounds().Right -gt 1360) { throw 'Wordmark exceeds the logo safe area.' }

$tagline = [System.Drawing.Drawing2D.GraphicsPath]::new()
$tagline.AddString('Powered by Copilot', $font, [int][System.Drawing.FontStyle]::Regular, 64, [System.Drawing.PointF]::new(0, 0), $format)
$taglineBounds = $tagline.GetBounds()
$taglineMatrix = [System.Drawing.Drawing2D.Matrix]::new()
$taglineMatrix.Translate(390 - $taglineBounds.X, 282 - $taglineBounds.Y)
$tagline.Transform($taglineMatrix)
if ($tagline.GetBounds().Right -gt 1360 -or $tagline.GetBounds().Bottom -gt 364) { throw 'Tagline exceeds the logo safe area.' }

$shieldData = ConvertTo-SvgPath $shield
$wordmarkData = ConvertTo-SvgPath $wordmark
$taglineData = ConvertTo-SvgPath $tagline
$svg = @"
<svg xmlns="http://www.w3.org/2000/svg" width="1440" height="420" viewBox="0 0 1440 420" role="img" aria-labelledby="title description">
  <title id="title">SupplyGuard</title>
  <desc id="description">SupplyGuard wordmark in Danish red beside a red shield containing a white Nordic cross, with Powered by Copilot in smaller text underneath.</desc>
  <defs>
    <clipPath id="shield-clip"><path d="$shieldData"/></clipPath>
  </defs>
  <path fill="#C8102E" d="$shieldData"/>
  <g fill="#FFFFFF" clip-path="url(#shield-clip)">
    <path d="M155 45h32v330h-32z"/>
    <path d="M76 157h264v32H76z"/>
  </g>
  <path fill="#C8102E" fill-rule="evenodd" d="$wordmarkData"/>
  <path fill="#C8102E" fill-rule="evenodd" d="$taglineData"/>
</svg>
"@
[System.IO.File]::WriteAllText((Join-Path $output 'supplyguard-logo.svg'), $svg, [System.Text.UTF8Encoding]::new($false))

foreach ($variant in @('transparent', 'preview')) {
    $bitmap = [System.Drawing.Bitmap]::new(2880, 840, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear($(if ($variant -eq 'preview') { [System.Drawing.Color]::White } else { [System.Drawing.Color]::Transparent }))
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.ScaleTransform(2, 2)
    $brush = [System.Drawing.SolidBrush]::new($red)
    $graphics.FillPath($brush, $shield)
    $graphics.SetClip($shield)
    $graphics.FillRectangle([System.Drawing.Brushes]::White, 155, 45, 32, 330)
    $graphics.FillRectangle([System.Drawing.Brushes]::White, 76, 157, 264, 32)
    $graphics.ResetClip()
    $graphics.FillPath($brush, $wordmark)
    $graphics.FillPath($brush, $tagline)
    $name = if ($variant -eq 'preview') { 'supplyguard-logo-preview.png' } else { 'supplyguard-logo.png' }
    $bitmap.Save((Join-Path $output $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $brush.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
}

[xml]$validatedSvg = Get-Content -LiteralPath (Join-Path $output 'supplyguard-logo.svg') -Raw
if ($validatedSvg.svg.viewBox -ne '0 0 1440 420') { throw 'Unexpected SVG dimensions.' }
$matrix.Dispose()
$taglineMatrix.Dispose()
$tagline.Dispose()
$wordmark.Dispose()
$shield.Dispose()
$format.Dispose()
$font.Dispose()
Get-Item (Join-Path $output 'supplyguard-logo.svg'), (Join-Path $output 'supplyguard-logo.png'), (Join-Path $output 'supplyguard-logo-preview.png') |
    Select-Object Name, Length
