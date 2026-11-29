# Génère le logo de PEAK Trainer (PNG, ICO, BMP pour l'installateur) avec GDI+ (Windows PowerShell 5.1).
# Usage : powershell -ExecutionPolicy Bypass -File tools\Logo\make-logo.ps1
param([string]$Out = (Join-Path $PSScriptRoot '..\..\assets'), [string]$GlyphSheet = '')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

public static class PeakLogo
{
    static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static PointF P(float s, float x, float y) { return new PointF(x * s, y * s); }

    // Dessine l'icône dans un carré de côté "size" (géométrie pensée sur 256).
    public static void DrawIcon(Graphics g, float size, bool background)
    {
        float s = size / 256f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        if (background)
        {
            using (var bg = RoundRect(new RectangleF(0, 0, size, size), 56 * s))
            using (var br = new LinearGradientBrush(new PointF(0, 0), new PointF(0, size),
                       Color.FromArgb(255, 30, 34, 66), Color.FromArgb(255, 12, 13, 28)))
            {
                g.FillPath(br, bg);
            }
        }

        // Soleil couchant
        var sun = new RectangleF(60 * s, 34 * s, 136 * s, 136 * s);
        using (var sb = new LinearGradientBrush(new PointF(0, sun.Top), new PointF(0, sun.Bottom),
                   Color.FromArgb(255, 255, 196, 92), Color.FromArgb(255, 255, 84, 112)))
        {
            g.FillEllipse(sb, sun);
        }

        // Montagnes (arrière, plus sombre)
        using (var back = new GraphicsPath())
        {
            back.AddPolygon(new[] { P(s, 14, 214), P(s, 88, 118), P(s, 156, 214) });
            using (var b = new SolidBrush(Color.FromArgb(255, 74, 82, 150))) g.FillPath(b, back);
        }

        // Sommet principal
        using (var peak = new GraphicsPath())
        {
            peak.AddPolygon(new[] { P(s, 52, 214), P(s, 150, 74), P(s, 238, 214) });
            using (var pb = new LinearGradientBrush(new PointF(0, 74 * s), new PointF(0, 214 * s),
                       Color.FromArgb(255, 245, 247, 255), Color.FromArgb(255, 170, 182, 238)))
            {
                g.FillPath(pb, peak);
            }
        }
        // Ombre du versant droit
        using (var shade = new GraphicsPath())
        {
            shade.AddPolygon(new[] { P(s, 150, 74), P(s, 238, 214), P(s, 168, 214), P(s, 162, 150) });
            using (var b = new SolidBrush(Color.FromArgb(70, 40, 46, 110))) g.FillPath(b, shade);
        }

        // Drapeau au sommet
        using (var pole = new Pen(Color.FromArgb(255, 245, 247, 255), Math.Max(1f, 5 * s)))
        {
            pole.StartCap = LineCap.Round; pole.EndCap = LineCap.Round;
            g.DrawLine(pole, P(s, 150, 76), P(s, 150, 30));
        }
        using (var flag = new GraphicsPath())
        {
            flag.AddPolygon(new[] { P(s, 152, 30), P(s, 192, 41), P(s, 152, 54) });
            using (var b = new SolidBrush(Color.FromArgb(255, 255, 122, 69))) g.FillPath(b, flag);
        }

        // Sol
        if (background)
        {
            using (var ground = RoundRectBottom(new RectangleF(0, 206 * s, size, 50 * s), 56 * s))
            using (var b = new SolidBrush(Color.FromArgb(255, 18, 20, 40))) g.FillPath(b, ground);
        }
    }

    static GraphicsPath RoundRectBottom(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        p.AddLine(r.X, r.Y, r.Right, r.Y);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Bitmap Icon(int size, bool background)
    {
        // Rendu à 4x puis réduction : bords plus nets aux petites tailles.
        int big = Math.Max(size * 4, 256);
        using (var hi = new Bitmap(big, big, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(hi)) { g.Clear(Color.Transparent); DrawIcon(g, big, background); }
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                g.DrawImage(hi, new Rectangle(0, 0, size, size));
            }
            return bmp;
        }
    }

    public static void SavePng(int size, bool background, string path)
    {
        using (var b = Icon(size, background)) b.Save(path, ImageFormat.Png);
    }

    // ICO avec entrées PNG (Vista+).
    public static void SaveIco(int[] sizes, string path)
    {
        var pngs = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
            using (var b = Icon(sizes[i], true))
            using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); pngs[i] = ms.ToArray(); }

        using (var fs = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(pngs[i].Length); w.Write(offset);
                offset += pngs[i].Length;
            }
            foreach (var p in pngs) w.Write(p);
        }
    }

    // Images de l'assistant d'installation (Inno Setup) : fond dégradé + logo + titre.
    public static void SaveWizard(int width, int height, bool title, string path)
    {
        using (var bmp = new Bitmap(width, height, PixelFormat.Format24bppRgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var br = new LinearGradientBrush(new Point(0, 0), new Point(0, height),
                       Color.FromArgb(30, 34, 66), Color.FromArgb(12, 13, 28)))
                g.FillRectangle(br, 0, 0, width, height);

            int iconSize = title ? (int)(width * 0.72) : (int)(Math.Min(width, height) * 0.86);
            using (var icon = Icon(iconSize, !title ? true : false))
            {
                int x = (width - iconSize) / 2;
                int y = title ? (int)(height * 0.16) : (height - iconSize) / 2;
                g.DrawImage(icon, x, y, iconSize, iconSize);
            }
            if (title)
            {
                using (var f1 = new Font("Segoe UI Semibold", width * 0.13f, GraphicsUnit.Pixel))
                using (var f2 = new Font("Segoe UI", width * 0.075f, GraphicsUnit.Pixel))
                using (var white = new SolidBrush(Color.FromArgb(245, 247, 255)))
                using (var accent = new SolidBrush(Color.FromArgb(255, 150, 90)))
                {
                    var fmt = new StringFormat { Alignment = StringAlignment.Center };
                    g.DrawString("PEAK", f1, white, new RectangleF(0, height * 0.58f, width, width * 0.2f), fmt);
                    g.DrawString("TRAINER", f1, accent, new RectangleF(0, height * 0.58f + width * 0.15f, width, width * 0.2f), fmt);
                    g.DrawString("Menu de mods pour PEAK", f2, white, new RectangleF(0, height * 0.86f, width, width * 0.2f), fmt);
                }
            }
            bmp.Save(path, ImageFormat.Bmp);
        }
    }

    // Planche de glyphes (pour choisir les icônes du menu).
    public static void SaveGlyphSheet(string fontName, int[] codes, string[] names, string path)
    {
        int cols = 8, cell = 120, rows = (codes.Length + cols - 1) / cols;
        using (var bmp = new Bitmap(cols * cell, rows * cell))
        using (var g = Graphics.FromImage(bmp))
        using (var f = new Font(fontName, 44, GraphicsUnit.Pixel))
        using (var small = new Font("Segoe UI", 13, GraphicsUnit.Pixel))
        {
            g.Clear(Color.White);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            for (int i = 0; i < codes.Length; i++)
            {
                int x = (i % cols) * cell, y = (i / cols) * cell;
                g.DrawString(char.ConvertFromUtf32(codes[i]), f, Brushes.Black, x + 30, y + 14);
                g.DrawString(names[i] + " " + codes[i].ToString("X4"), small, Brushes.DarkRed, x + 4, y + 96);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
'@

[PeakLogo]::SavePng(1024, $true, (Join-Path $Out 'logo-1024.png'))
[PeakLogo]::SavePng(256, $true, (Join-Path $Out 'icon.png'))
[PeakLogo]::SavePng(128, $true, (Join-Path $Out 'logo-128.png'))
[PeakLogo]::SavePng(128, $false, (Join-Path $Out 'logo-mark-128.png'))
[PeakLogo]::SaveIco(@(16, 24, 32, 48, 64, 128, 256), (Join-Path $Out 'icon.ico'))
[PeakLogo]::SaveWizard(164, 314, $true, (Join-Path $Out 'wizard.bmp'))
[PeakLogo]::SaveWizard(55, 55, $false, (Join-Path $Out 'wizard-small.bmp'))
Write-Output "Logo généré dans $Out"

if ($GlyphSheet) {
    $codes = @(0xE80F,0xEB51,0xEB52,0xE95E,0xE805,0xE913,0xE709,0xE719,0xE7BF,0xE909,0xE774,0xE716,0xE902,0xE890,0xE7B3,0xE713,
               0xE721,0xE711,0xE8BB,0xEA80,0xE706,0xE708,0xE7C1,0xE7FC,0xE76E,0xE899,0xE734,0xE735,0xE8FB,0xE72C,0xE768,0xE722,
               0xE707,0xE81D,0xE7B8,0xEA18,0xE945,0xEC4A,0xE916,0xE917,0xE765,0xE790,0xE895,0xE74A,0xE76C,0xE946,0xE7BA,0xE785,
               0xE77B,0xE8FA,0xECAD,0xE9C8,0xEB42,0xEBE8,0xE99A,0xE7EE,0xE80A,0xE7E8,0xF133,0xE8B8,0xEDA2,0xE7F4,0xE9D9,0xEC05)
    $names = $codes | ForEach-Object { '' }
    [PeakLogo]::SaveGlyphSheet('Segoe Fluent Icons', [int[]]$codes, [string[]]$names, $GlyphSheet)
    Write-Output "Planche : $GlyphSheet"
}
