[CmdletBinding()]
param(
  [string]$PngPath,
  [string]$IcoPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Get-ScriptDir {
  if ($PSScriptRoot -and $PSScriptRoot.Trim().Length -gt 0) { return $PSScriptRoot }
  if ($MyInvocation.MyCommand.Path) { return Split-Path -Parent $MyInvocation.MyCommand.Path }
  return (Get-Location).Path
}

$scriptDir = Get-ScriptDir

if ([string]::IsNullOrWhiteSpace($PngPath)) {
  $PngPath = Join-Path $scriptDir "..\\assets\\AppIcon.png"
}
if ([string]::IsNullOrWhiteSpace($IcoPath)) {
  $IcoPath = Join-Path $scriptDir "..\\assets\\AppIcon.ico"
}

if (!(Test-Path $PngPath)) {
  throw "Missing input PNG: $PngPath (save your icon image as AppIcon.png in PhotoCardImporter\\assets)"
}

Add-Type -AssemblyName System.Drawing

function New-IcoFromPng {
  param(
    [Parameter(Mandatory = $true)][string]$InputPng,
    [Parameter(Mandatory = $true)][string]$OutputIco,
    [int[]]$Sizes = @(16, 24, 32, 48, 64, 128, 256)
  )

  $img = [System.Drawing.Image]::FromFile($InputPng)
  try {
    $pngBytesList = New-Object System.Collections.Generic.List[byte[]]

    foreach ($size in $Sizes) {
      $bmp = New-Object System.Drawing.Bitmap $size, $size
      try {
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
          $g.Clear([System.Drawing.Color]::Transparent)
          $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
          $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
          $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
          $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
          $g.DrawImage($img, 0, 0, $size, $size)
        } finally {
          $g.Dispose()
        }

        $ms = New-Object System.IO.MemoryStream
        try {
          $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
          $pngBytesList.Add($ms.ToArray())
        } finally {
          $ms.Dispose()
        }
      } finally {
        $bmp.Dispose()
      }
    }

    $count = $pngBytesList.Count
    $headerSize = 6
    $entrySize = 16
    $offset = $headerSize + ($entrySize * $count)

    $fs = New-Object System.IO.FileStream($OutputIco, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
    try {
      $bw = New-Object System.IO.BinaryWriter($fs)
      try {
        # ICONDIR
        $bw.Write([UInt16]0)   # reserved
        $bw.Write([UInt16]1)   # type (1=icon)
        $bw.Write([UInt16]$count)

        # ICONDIRENTRY list
        for ($i = 0; $i -lt $count; $i++) {
          $size = $Sizes[$i]
          $pngBytes = $pngBytesList[$i]

          $w = if ($size -ge 256) { 0 } else { $size }
          $h = if ($size -ge 256) { 0 } else { $size }

          $bw.Write([Byte]$w)           # width
          $bw.Write([Byte]$h)           # height
          $bw.Write([Byte]0)            # color count
          $bw.Write([Byte]0)            # reserved
          $bw.Write([UInt16]1)          # planes
          $bw.Write([UInt16]32)         # bitcount
          $bw.Write([UInt32]$pngBytes.Length) # bytes in resource
          $bw.Write([UInt32]$offset)    # image offset

          $offset += $pngBytes.Length
        }

        # PNG image data blocks
        for ($i = 0; $i -lt $count; $i++) {
          $bw.Write($pngBytesList[$i])
        }
      } finally {
        $bw.Dispose()
      }
    } finally {
      $fs.Dispose()
    }
  } finally {
    $img.Dispose()
  }
}

New-IcoFromPng -InputPng $PngPath -OutputIco $IcoPath
Write-Host "Wrote icon: $IcoPath"
