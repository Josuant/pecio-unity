// Pecio — la cámara del diorama sin Unity (main.js: updateCamera, toggleView, rueda y giros Z/X).
// Ortográfica, a 120 m del centro, mirando al bloque de 34 m que sigue a la barca (o al punto medio entre la barca
// y el buzo). El centro baja con el fondo, se abre al bucear y en aguas hondas, y se corta por el buzo en el Pozo Azul.
// Las coordenadas son las del prototipo (three.js, mano derecha); la vista de Unity invierte z.
using System;
using Pecio.World.Logic;
using static Pecio.World.Logic.PMath;

namespace Pecio.Camera.Logic
{
    /// <summary>A quién sigue la cámara este fotograma.</summary>
    public struct CameraFocus
    {
        public double BoatX, BoatZ, BoatAng, BoatV, BoatBoost;
        public bool DiverInWater;
        public double DiverX, DiverZ;
    }

    public sealed class CameraSim
    {
        public const double Distance = 120, Near = 20, Far = 260;
        public const double ElevationDiorama = 0.74, ElevationChart = 1.45, ElevationMin = 0.42;
        public const double ZoomMin = 0.7, ZoomMax = 1.9;

        // camS
        public double Az = Math.PI / 4, AzT = Math.PI / 4, El = ElevationDiorama, ElT = ElevationDiorama;
        public double Zoom = 1, ZoomT = 1, Cut, Dz = 1, Deep = 1;
        /// <summary>Vista cenital (la carta náutica) y modo foto.</summary>
        public bool Cen, Photo;

        /// <summary>Centro del bloque del diorama (CEN) y altura de su base (baseY, hacia la que va baseT).</summary>
        public double CenX, CenZ, BaseY = -7, BaseT = -7;

        /// <summary>Lo más hondo de otro diorama que se ve al lado (la guarida del kraken): la base baja hasta él. 0: nada.</summary>
        public double FloorHint;
        double baseClock;

        public CameraSim(double cenX, double cenZ) { CenX = cenX; CenZ = cenZ; }

        // ---------- lo que pide el jugador ----------

        /// <summary>Z (−1) y X (+1): un cuarto de vuelta.</summary>
        public void Rotate(int dir) => AzT += dir * Math.PI / 2;

        /// <summary>C: alterna diorama y vista cenital.</summary>
        public void ToggleView() { Cen = !Cen; ElT = Cen ? ElevationChart : ElevationDiorama; }

        /// <summary>En el modo foto la cámara baja hasta aquí (más rasante que al orbitar jugando).</summary>
        public const double PhotoElevationMin = 0.25;

        /// <summary>
        /// P: entra o sale del modo foto (main.js: togglePhoto). Al salir, el giro vuelve al cuarto más cercano y la
        /// altura a la de la vista en curso.
        /// </summary>
        public void TogglePhoto()
        {
            Photo = !Photo;
            if (Photo) return;
            AzT = Math.Floor((AzT - Math.PI / 4) / (Math.PI / 2) + 0.5) * (Math.PI / 2) + Math.PI / 4; // Math.round de JS
            ElT = Cen ? ElevationChart : ElevationDiorama;
        }

        /// <summary>Arrastre en el modo foto (cualquier botón): dx, dy en píxeles desde donde empezó.</summary>
        public void PhotoDrag(double startAz, double startEl, double dxPixels, double dyPixels)
        {
            AzT = startAz - dxPixels * 0.006;
            ElT = Clamp(startEl + dyPixels * 0.004, PhotoElevationMin, ElevationChart);
        }

        /// <summary>Rueda del ratón: deltaY &gt; 0 aleja.</summary>
        public void Wheel(double deltaY) => ZoomT = Clamp(ZoomT * (deltaY > 0 ? 0.9 : 1.1), ZoomMin, ZoomMax);

        /// <summary>Arrastre con el botón derecho: dx, dy en píxeles desde donde empezó (azimut y elevación de partida).</summary>
        public void Orbit(double startAz, double startEl, double dxPixels, double dyPixels)
        {
            AzT = startAz - dxPixels * 0.006;
            ElT = Clamp(startEl + dyPixels * 0.004, ElevationMin, ElevationChart);
            Cen = ElT > 1.2;
        }

        /// <summary>Hacia dónde mira la cámara en el suelo (f) y su derecha (r): el stick del buzo va con esto.</summary>
        public (double Fx, double Fz, double Rx, double Rz) Basis
        {
            get { double fx = -Math.Sin(Az), fz = -Math.Cos(Az); return (fx, fz, -fz, fx); }
        }

        // ---------- cada fotograma ----------

        public void Step(double dt, CameraFocus f)
        {
            double k = 1 - Math.Exp(-4 * dt);
            Az = Lerp(Az, AzT, k); El = Lerp(El, ElT, k); Zoom = Lerp(Zoom, ZoomT, k);

            double tx = f.BoatX + Math.Sin(f.BoatAng) * f.BoatV * 0.35, tz = f.BoatZ + Math.Cos(f.BoatAng) * f.BoatV * 0.35;
            if (f.DiverInWater) { tx = (f.BoatX + f.DiverX) / 2; tz = (f.BoatZ + f.DiverZ) / 2; }

            // en el pozo, la vitrina se corta justo por el buzo: se ve la pared con sus repisas
            Cut = Lerp(Cut, f.DiverInWater && !Cen && Geography.HoleR(f.DiverX, f.DiverZ) < 10 ? 1 : 0, 1 - Math.Exp(-1.5 * dt));
            if (Cut > 0.001)
            {
                double off = Geography.Half - 0.5;
                tx = Lerp(tx, f.DiverX - Sign(Math.Sin(Az)) * off, Cut);
                tz = Lerp(tz, f.DiverZ - Sign(Math.Cos(Az)) * off, Cut);
            }
            CenX = Lerp(CenX, tx, 1 - Math.Exp(-3 * dt)); CenZ = Lerp(CenZ, tz, 1 - Math.Exp(-3 * dt));
            double lim = Geography.Edge - 3 - Geography.Half + 1.8;
            CenX = Clamp(CenX, -lim, lim); CenZ = Clamp(CenZ, -lim, lim);

            Dz = Lerp(Dz, f.DiverInWater && !Photo ? 1.4 : 1, 1 - Math.Exp(-2.2 * dt));

            baseClock -= dt;
            if (baseClock <= 0)
            {
                baseClock = 0.2;
                double mn = 0;
                for (int i = 0; i <= 16; i++)
                    for (int j = 0; j <= 16; j++)
                        mn = Math.Min(mn, Seabed.HeightAt(CenX - Geography.Half - 3 + (i / 16.0) * (Geography.Win + 6),
                                                          CenZ - Geography.Half - 3 + (j / 16.0) * (Geography.Win + 6)));
                BaseT = Math.Min(Math.Min(mn, FloorHint) - 1.8, -4.8);
            }
            Deep = Lerp(Deep, 1 + Math.Max(0, -BaseY - 14) / 26, 1 - Math.Exp(-2 * dt));
            BaseY = Lerp(BaseY, BaseT, 1 - Math.Exp(-(BaseT < BaseY ? 12 : 1.5) * Math.Max(dt, 0.05)));
            boost = f.BoatBoost;
        }

        double boost;

        /// <summary>Altura del punto al que mira (baja con el fondo; en vista cenital, casi a ras de agua).</summary>
        public double FocusY => Lerp(BaseY * (0.45 + 0.1 * Cut), -1.5, Smooth(0.9, 1.45, El));

        /// <summary>Punto al que mira.</summary>
        public (double X, double Y, double Z) Target => (CenX, FocusY, CenZ);

        /// <summary>Dirección desde el centro hacia la cámara (unitaria).</summary>
        public (double X, double Y, double Z) Direction => (Math.Sin(Az) * Math.Cos(El), Math.Sin(El), Math.Cos(Az) * Math.Cos(El));

        public (double X, double Y, double Z) Position
        {
            get { var d = Direction; var t = Target; return (t.X + d.X * Distance, t.Y + d.Y * Distance, t.Z + d.Z * Distance); }
        }

        /// <summary>
        /// Desenfoque tilt-shift (main.js: post.blur uMax): radio máximo en píxeles de pantalla a densidad 1; mucho en
        /// diorama, poco mirando desde arriba, y un 30 % más en el modo foto.
        /// </summary>
        public double TiltBlur => Lerp(8, 2, Smooth(1.0, 1.45, El)) * (Photo ? 1.3 : 1);

        /// <summary>Media altura de la franja nítida, en fracción de la pantalla (main.js: post.blur uBand).</summary>
        public double TiltBand => Lerp(0.12, 0.3, Smooth(1.0, 1.45, El));

        /// <summary>Exposición del pase final según el brillo de la hora (main.js: uExposure = lerp(0,75, 0,95, br)).</summary>
        public static double Exposure(double bright) => Lerp(0.75, 0.95, bright);

        /// <summary>Media altura del encuadre ortográfico (orthographicSize en Unity) para esta proporción de pantalla.</summary>
        public double HalfHeight(double aspect)
        {
            double b = Cen ? 19 : 22.5;
            return Math.Max(b, 27 / aspect) / (Zoom * Dz) * Deep * (1 + 0.09 * boost);
        }
    }
}
