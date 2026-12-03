using System;

namespace TrussFemSolver.TrackA.Analysis
{
    /// <summary>
    /// Kreisrohr-Querschnitt (Außendurchmesser D, Wandstärke t) in [m].
    /// </summary>
    public sealed record TubeSection(double OuterDiameter, double WallThickness)
    {
        /// <summary>Standardprofil laut Aufgabenblatt: Rohr 80 x 5 mm.</summary>
        public static TubeSection Tube80x5 { get; } = new(0.080, 0.005);

        public double InnerDiameter => OuterDiameter - 2.0 * WallThickness;

        /// <summary>A = pi/4 (D^2 - d^2)</summary>
        public double Area => Math.PI / 4.0 * (OuterDiameter * OuterDiameter - InnerDiameter * InnerDiameter);

        /// <summary>I = pi/64 (D^4 - d^4)</summary>
        public double MomentOfInertia => Math.PI / 64.0 * (Math.Pow(OuterDiameter, 4) - Math.Pow(InnerDiameter, 4));

        /// <summary>Trägheitsradius i = sqrt(I / A)</summary>
        public double RadiusOfGyration => Math.Sqrt(MomentOfInertia / Area);
    }
}
