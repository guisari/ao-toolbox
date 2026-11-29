using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AOToolbox.Modules.RoutePlanner
{
    /// <summary>
    /// Generates and caches a painted Albion-style cartographic terrain map image of the Royal Continent
    /// aligned pixel-for-pixel with the official worldmapposition cluster coordinates.
    /// </summary>
    public static class RoyalTerrainRenderer
    {
        private const string CacheFileName = "royal_continent_terrain_v14b.png";
        private static BitmapSource _cachedMemoryBitmap;
        private static readonly object _lock = new object();

        private struct SeedCluster
        {
            public double X;
            public double Y;
            public double RadiusSq;
            public int BiomeIdx; // 0=SW, 1=MN, 2=FR, 3=ST, 4=HL
            public bool IsRed;
            public bool IsMistsIsland;
        }

        public static BitmapSource GetOrCreateTerrainImage(string baseDir, RoyalContinentGraph graph)
        {
            lock (_lock)
            {
                if (_cachedMemoryBitmap != null) return _cachedMemoryBitmap;

                string cachePath = null;
                if (!string.IsNullOrEmpty(baseDir))
                {
                    string dir = Path.Combine(baseDir, "cache");
                    if (!Directory.Exists(dir))
                    {
                        try { Directory.CreateDirectory(dir); } catch { }
                    }
                    cachePath = Path.Combine(dir, CacheFileName);
                    if (File.Exists(cachePath))
                    {
                        try
                        {
                            BitmapImage diskImg = new BitmapImage();
                            diskImg.BeginInit();
                            diskImg.CacheOption = BitmapCacheOption.OnLoad;
                            diskImg.UriSource = new Uri(cachePath, UriKind.Absolute);
                            diskImg.EndInit();
                            diskImg.Freeze();
                            _cachedMemoryBitmap = diskImg;
                            return _cachedMemoryBitmap;
                        }
                        catch
                        {
                        }
                    }
                }

                BitmapSource generated = RenderProceduralContinent(graph);
                if (!string.IsNullOrEmpty(cachePath))
                {
                    try
                    {
                        using (FileStream fs = new FileStream(cachePath, FileMode.Create, FileAccess.Write))
                        {
                            PngBitmapEncoder enc = new PngBitmapEncoder();
                            enc.Frames.Add(BitmapFrame.Create(generated));
                            enc.Save(fs);
                        }
                    }
                    catch
                    {
                    }
                }

                _cachedMemoryBitmap = generated;
                return _cachedMemoryBitmap;
            }
        }

        private static BitmapSource RenderProceduralContinent(RoyalContinentGraph graph)
        {
            int w = 820;
            int h = 710;
            double scaleX = RoyalContinentGraph.MapWidth / w;
            double scaleY = RoyalContinentGraph.MapHeight / h;

            List<SeedCluster> seedsList = new List<SeedCluster>();
            IList<RoyalZoneNode> all = graph.AllNodes;
            for (int i = 0; i < all.Count; i++)
            {
                RoyalZoneNode n = all[i];
                if (string.Equals(n.Id, "CenterCity-DNG-01", StringComparison.OrdinalIgnoreCase)) continue;

                int bIdx = 4;
                if (n.BiomeCode == "SW") bIdx = 0;
                else if (n.BiomeCode == "MN") bIdx = 1;
                else if (n.BiomeCode == "FR") bIdx = 2;
                else if (n.BiomeCode == "ST") bIdx = 3;

                bool isMists = string.Equals(n.Id, "5000", StringComparison.OrdinalIgnoreCase);
                double rad = isMists ? 68.0 : (n.IsStarterCross ? 92.0 : (n.IsMajorDestination ? 128.0 : 114.0));

                seedsList.Add(new SeedCluster
                {
                    X = n.X,
                    Y = n.Y,
                    RadiusSq = rad * rad,
                    BiomeIdx = bIdx,
                    IsRed = n.IsLethal || string.Equals(n.Name, "Caerleon", StringComparison.OrdinalIgnoreCase),
                    IsMistsIsland = isMists
                });
            }

            SeedCluster[] seeds = seedsList.ToArray();
            byte[] pixels = new byte[w * h * 4]; // BGRA32

            // Precompute elevation grid for crisp coastline & hillshading normals
            float[] elevGrid = new float[w * h];

            Parallel.For(0, h, py =>
            {
                double wy = (py + 0.5) * scaleY;
                int rowOffset = py * w;

                for (int px = 0; px < w; px++)
                {
                    double wx = (px + 0.5) * scaleX;
                    double coastNoise = Fbm(wx * 0.0085, wy * 0.0085, 4) * 0.42 +
                                        Fbm(wx * 0.028 + 19.3, wy * 0.028 + 7.1, 3) * 0.16;

                    double landSum = 0.0;
                    double mistsSum = 0.0;
                    for (int s = 0; s < seeds.Length; s++)
                    {
                        double dx = wx - seeds[s].X;
                        double dy = wy - seeds[s].Y;
                        double d2 = dx * dx + dy * dy;
                        if (d2 >= seeds[s].RadiusSq) continue;

                        // Smooth C2 compact kernel: (1 - d2/R2)^3 -> zero value AND zero slope at boundary!
                        double u = 1.0 - (d2 / seeds[s].RadiusSq);
                        double contrib = u * u * u;
                        if (seeds[s].IsMistsIsland) mistsSum += contrib * 1.35;
                        else landSum += contrib;
                    }

                    double rawMass = Math.Max(landSum, mistsSum);
                    double elev = rawMass + coastNoise * 0.58 - 0.42;
                    elevGrid[rowOffset + px] = (float)elev;
                }
            });

            Parallel.For(0, h, py =>
            {
                double wy = (py + 0.5) * scaleY;
                int rowIdx = py * w;

                for (int px = 0; px < w; px++)
                {
                    double wx = (px + 0.5) * scaleX;
                    float elev = elevGrid[rowIdx + px];

                    double r, g, b;

                    if (elev < 0.0f)
                    {
                        // Painted Charted Ocean + Shallow Reefs + Bathymetric Contour Lines
                        double depth = Math.Min(1.0, -elev * 2.2);
                        double seaTex = Fbm(wx * 0.015, wy * 0.015, 3);

                        // Deep ocean (#112436) to shallow coastal shelf (#2B5768)
                        r = Lerp(45.0, 16.0, depth) + seaTex * 7.0;
                        g = Lerp(89.0, 35.0, depth) + seaTex * 9.0;
                        b = Lerp(106.0, 53.0, depth) + seaTex * 11.0;

                        // Subtle medieval sea-chart contour rings near coast
                        double ring1 = Math.Abs(elev + 0.055);
                        double ring2 = Math.Abs(elev + 0.135);
                        if (ring1 < 0.0045 || ring2 < 0.0045)
                        {
                            r = r * 0.84 + 14.0;
                            g = g * 0.86 + 22.0;
                            b = b * 0.88 + 28.0;
                        }

                        // Subtle foam right at shoreline
                        if (elev > -0.014f)
                        {
                            double foam = (elev + 0.014) / 0.014;
                            r = Lerp(r, 148.0, foam * 0.45);
                            g = Lerp(g, 168.0, foam * 0.45);
                            b = Lerp(b, 164.0, foam * 0.45);
                        }
                    }
                    else if (elev < 0.022f)
                    {
                        // Cartographic Dark Ink Coastline & Sandy Shore
                        double t = elev / 0.022;
                        if (t < 0.42)
                        {
                            r = 22.0; g = 21.0; b = 19.0;
                        }
                        else
                        {
                            r = 142.0; g = 124.0; b = 92.0;
                        }
                    }
                    else
                    {
                        // Landmass: Compute smooth biome weights
                        double wSw = 0.0001, wMn = 0.0001, wFr = 0.0001, wSt = 0.0001, wHl = 0.0001;
                        double wRed = 0.0, wNonRed = 0.0001, wMists = 0.0;

                        // Warp coordinates slightly for organic biome borders
                        double bx = wx + (Fbm(wx * 0.018, wy * 0.018, 2) - 0.5) * 48.0;
                        double by = wy + (Fbm(wx * 0.018 + 31.0, wy * 0.018 + 11.0, 2) - 0.5) * 48.0;

                        for (int s = 0; s < seeds.Length; s++)
                        {
                            double dx = bx - seeds[s].X;
                            double dy = by - seeds[s].Y;
                            double d2 = dx * dx + dy * dy;
                            const double maxBiomeR2 = 64000.0;
                            if (d2 >= maxBiomeR2) continue;

                            double bu = 1.0 - (d2 / maxBiomeR2);
                            double wgt = bu * bu * bu;
                            if (seeds[s].IsMistsIsland)
                            {
                                wMists += wgt * 4.0;
                                continue;
                            }

                            switch (seeds[s].BiomeIdx)
                            {
                                case 0: wSw += wgt; break;
                                case 1: wMn += wgt; break;
                                case 2: wFr += wgt; break;
                                case 3: wSt += wgt; break;
                                default: wHl += wgt; break;
                            }

                            if (seeds[s].IsRed) wRed += wgt;
                            else wNonRed += wgt;
                        }

                        double detail = Fbm(wx * 0.042, wy * 0.042, 4);
                        double micro = Fbm(wx * 0.11, wy * 0.11, 2);

                        if (wMists > 0.25)
                        {
                            // Brecilien Mystical Violet Island
                            r = Lerp(56.0, 98.0, detail);
                            g = Lerp(42.0, 74.0, detail);
                            b = Lerp(92.0, 146.0, detail);
                        }
                        else
                        {
                            double sumB = wSw + wMn + wFr + wSt + wHl;
                            wSw /= sumB; wMn /= sumB; wFr /= sumB; wSt /= sumB; wHl /= sumB;

                            // 0. Swamp (Thetford): Murky olive-moss + glistening bog pools
                            double swR = detail < 0.36 ? 32.0 : Lerp(54.0, 78.0, detail);
                            double swG = detail < 0.36 ? 62.0 : Lerp(84.0, 106.0, detail);
                            double swB = detail < 0.36 ? 66.0 : Lerp(60.0, 72.0, detail);

                            // 1. Mountain (Fort Sterling): Alpine snow peaks & icy slate rock
                            double snow = Math.Max(0.0, Math.Min(1.0, (detail - 0.32) * 2.1));
                            double mnR = Lerp(88.0, 214.0, snow);
                            double mnG = Lerp(104.0, 226.0, snow);
                            double mnB = Lerp(122.0, 238.0, snow);

                            // 2. Forest (Lymhurst): Deep lush woodland canopy & glades
                            double frR = Lerp(38.0, 76.0, detail);
                            double frG = Lerp(78.0, 118.0, detail);
                            double frB = Lerp(44.0, 62.0, detail);

                            // 3. Steppe (Bridgewatch): Sun-baked terracotta & golden desert sand
                            double stR = Lerp(138.0, 194.0, detail);
                            double stG = Lerp(92.0, 146.0, detail);
                            double stB = Lerp(52.0, 88.0, detail);

                            // 4. Highland (Martlock): Moorland olive-gold & granite hills
                            double hlR = Lerp(96.0, 134.0, detail);
                            double hlG = Lerp(102.0, 126.0, detail);
                            double hlB = Lerp(68.0, 86.0, detail);

                            r = wSw * swR + wMn * mnR + wFr * frR + wSt * stR + wHl * hlR;
                            g = wSw * swG + wMn * mnG + wFr * frG + wSt * stG + wHl * hlG;
                            b = wSw * swB + wMn * mnB + wFr * frB + wSt * stB + wHl * hlB;

                            // Subtle scorched crimson-ash earth blend in the central Red Zone ring around Caerleon
                            double redRatio = wRed / (wRed + wNonRed);
                            if (redRatio > 0.15)
                            {
                                double rTint = Math.Min(0.46, (redRatio - 0.15) * 0.62);
                                r = Lerp(r, 98.0 + detail * 28.0, rTint);
                                g = Lerp(g, 48.0 + detail * 16.0, rTint);
                                b = Lerp(b, 46.0 + detail * 16.0, rTint);
                            }
                        }

                        // Pure organic fractal relief hillshading (zero cluster-ring artifacts!)
                        double reliefScale = 0.045;
                        double hL = Fbm((wx - 3.0) * reliefScale, wy * reliefScale, 4);
                        double hR = Fbm((wx + 3.0) * reliefScale, wy * reliefScale, 4);
                        double hU = Fbm(wx * reliefScale, (wy - 3.0) * reliefScale, 4);
                        double hD = Fbm(wx * reliefScale, (wy + 3.0) * reliefScale, 4);

                        double reliefStrength = 1.55 + wMn * 1.35 + wHl * 0.45;
                        double shade = 1.0 + ((hL - hR) * reliefStrength + (hU - hD) * reliefStrength) + (micro - 0.5) * 0.08;
                        if (elev < 0.09f) shade *= (0.90 + (elev / 0.09) * 0.10);
                        shade = Math.Max(0.74, Math.Min(1.26, shade));

                        r *= shade;
                        g *= shade;
                        b *= shade;
                    }

                    // Soft cartographic edge vignette
                    double vx = (wx / RoyalContinentGraph.MapWidth) - 0.5;
                    double vy = (wy / RoyalContinentGraph.MapHeight) - 0.5;
                    double vig = 1.0 - Math.Max(0.0, (vx * vx + vy * vy) - 0.16) * 0.65;
                    r *= vig;
                    g *= vig;
                    b *= vig;

                    int pIdx = (rowIdx + px) * 4;
                    pixels[pIdx + 0] = ClampByte(b);
                    pixels[pIdx + 1] = ClampByte(g);
                    pixels[pIdx + 2] = ClampByte(r);
                    pixels[pIdx + 3] = 255;
                }
            });

            BitmapSource bmp = BitmapSource.Create(
                w, h, 96, 96, PixelFormats.Bgra32, null, pixels, w * 4);
            bmp.Freeze();
            return bmp;
        }

        private static byte ClampByte(double v)
        {
            if (v <= 0.0) return 0;
            if (v >= 255.0) return 255;
            return (byte)(int)(v + 0.5);
        }

        private static double Lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }

        private static double Fbm(double x, double y, int octaves)
        {
            double sum = 0.0;
            double amp = 0.5;
            double freq = 1.0;
            double norm = 0.0;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * ValueNoise(x * freq, y * freq);
                norm += amp;
                freq *= 2.03;
                amp *= 0.5;
            }
            return sum / norm;
        }

        private static double ValueNoise(double x, double y)
        {
            int xi = (int)Math.Floor(x);
            int yi = (int)Math.Floor(y);
            double xf = x - xi;
            double yf = y - yi;

            double u = xf * xf * (3.0 - 2.0 * xf);
            double v = yf * yf * (3.0 - 2.0 * yf);

            double n00 = Hash2D(xi, yi);
            double n10 = Hash2D(xi + 1, yi);
            double n01 = Hash2D(xi, yi + 1);
            double n11 = Hash2D(xi + 1, yi + 1);

            double nx0 = n00 + u * (n10 - n00);
            double nx1 = n01 + u * (n11 - n01);
            return nx0 + v * (nx1 - nx0);
        }

        private static double Hash2D(int x, int y)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                n = n ^ (n >> 16);
                return (n & 0x7fffffff) / (double)0x7fffffff;
            }
        }
    }
}
