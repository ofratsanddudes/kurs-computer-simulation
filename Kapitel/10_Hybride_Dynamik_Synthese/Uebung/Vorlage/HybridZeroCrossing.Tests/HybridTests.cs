using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using HybridZeroCrossing.Hybrid;
using HybridZeroCrossing.Models;
using HybridZeroCrossing.ZeroCrossing;

namespace HybridZeroCrossing.Tests
{
    [TestClass]
    public class HybridTests
    {
        [TestMethod]
        public void TestZeroCrossingIndicatorSignChange()
        {
            // Verifiziert z(y) = y - R vor und nach Bodenkontakt
            var model = new BouncingContactModel { Radius = 0.1 };

            double zAbove = model.ZeroCrossingIndicator(new double[] { 0.25, -1.0 });
            double zExact = model.ZeroCrossingIndicator(new double[] { 0.10, -1.0 });
            double zBelow = model.ZeroCrossingIndicator(new double[] { 0.05, -1.0 });

            Assert.IsTrue(zAbove > 0.0, "Über dem Boden muss z(y) > 0 gelten.");
            Assert.AreEqual(0.0, zExact, 1e-12, "Am exakten Kontakt muss z(y) = 0 gelten.");
            Assert.IsTrue(zBelow < 0.0, "Bei Bodenpenetration muss z(y) < 0 gelten.");
            Assert.IsTrue(zAbove * zBelow <= 0.0, "Vorzeichenwechsel muss detektiert werden.");
        }

        [TestMethod]
        public void TestIntegrateSubstepFreeFallExactness()
        {
            // Heun (RK2) integriert eine konstante Beschleunigung g analytisch exakt
            var model = new BouncingContactModel { Gravity = 9.81 };
            double[] x0 = new double[] { 5.0, 0.0 };
            double dt = 0.2;

            double[] x1 = BisectionRootFinder.IntegrateSubstep(model, 0.0, x0, dt);

            double expectedY = 5.0 - 0.5 * 9.81 * dt * dt;
            double expectedV = -9.81 * dt;

            Assert.AreEqual(expectedY, x1[0], 1e-12);
            Assert.AreEqual(expectedV, x1[1], 1e-12);
        }

        [TestMethod]
        public void TestBisectionImpactPrecision()
        {
            // Verifiziert Aufgabe 1.1: Bisektion trifft das Zero-Crossing z(y) = y - R auf < 1e-6 m genau
            var model = new BouncingContactModel { Radius = 0.1, Restitution = 0.8 };
            double[] x = new double[] { 2.0, 0.0 }; // Start bei 2 m, Fallgeschwindigkeit 0

            double dt = 0.05; // Relativ großer Zeitschritt 50 ms
            double t = 0.0;
            bool hitDetected = false;

            for (int step = 0; step < 100; step++)
            {
                double[] xNext = BisectionRootFinder.IntegrateSubstep(model, t, x, dt);
                double zStart = model.ZeroCrossingIndicator(x);
                double zNext = model.ZeroCrossingIndicator(xNext);

                if (zStart > 0 && zNext <= 0)
                {
                    var root = BisectionRootFinder.FindRoot(model, t, x, dt, epsilonZ: 1e-6);
                    hitDetected = true;

                    // [Stufe 1 - Aufgabe 1.4] Assertions nach Aufgabe 1.1 aktiviert:
                    Assert.IsTrue(Math.Abs(root.IndicatorResidual) < 1e-6,
                        $"Bisektionsgenauigkeit unzureichend: Residuum = {root.IndicatorResidual:E3}");
                    Assert.AreEqual(model.Radius, root.StateBeforeReset[0], 1e-6, "Kontaktposition y vor Reset ungenau!");
                    Assert.IsTrue(root.RemainingStep >= 0.0 && root.RemainingStep <= dt);
                    break;
                }

                x = xNext;
                t += dt;
            }

            Assert.IsTrue(hitDetected, "Es wurde kein Bodenaufprall detektiert!");
        }

        [TestMethod]
        public void TestEnergyRestitutionRatio()
        {
            // Verifiziert Aufgabe 1.1: Beim Stoß muss das kinetische Energieverhältnis exakt e^2 = 0.64 betragen
            var model = new BouncingContactModel { Radius = 0.1, Restitution = 0.8 };
            double[] x = new double[] { 3.0, 0.0 };
            double dt = 0.02;
            double t = 0.0;

            for (int step = 0; step < 100; step++)
            {
                double[] xNext = BisectionRootFinder.IntegrateSubstep(model, t, x, dt);
                if (model.ZeroCrossingIndicator(x) > 0 && model.ZeroCrossingIndicator(xNext) <= 0)
                {
                    var root = BisectionRootFinder.FindRoot(model, t, x, dt);

                    double vBefore = root.StateBeforeReset[1];
                    double vAfter = root.StateAfterReset[1];

                    double eKinBefore = 0.5 * model.Mass * vBefore * vBefore;
                    double eKinAfter = 0.5 * model.Mass * vAfter * vAfter;

                    double ratio = eKinAfter / eKinBefore;
                    double expectedRatio = model.Restitution * model.Restitution; // 0.8^2 = 0.64

                    // [Stufe 1 - Aufgabe 1.4] Assertion nach Aufgabe 1.1 aktiviert:
                    Assert.AreEqual(expectedRatio, ratio, 1e-5,
                        $"Kinetisches Energieverhältnis {ratio} weicht von e^2 = {expectedRatio} ab!");
                    Assert.IsTrue(eKinBefore > 0.0 && ratio >= 0.0);
                    return;
                }
                x = xNext;
                t += dt;
            }

            Assert.Fail("Aufprall wurde nicht erreicht.");
        }

        [TestMethod]
        public void TestDiscreteSampleTimeExactHit()
        {
            // Verifiziert Aufgabe 1.2: Mit dt = 0.016 s und Ts = 0.05 s dürfen Takte (0.05, 0.10, 0.15 s)
            // durch Math.Min(dt, NextSampleTime - t) nicht übersprungen oder verjittert werden.
            var model = new BouncingContactModel
            {
                Radius = 0.1,
                Restitution = 0.8,
                SamplePeriod = 0.05
            };
            model.Reset(initialHeight: 5.0, initialVelocity: 0.0);

            double[] x = new double[] { 5.0, 0.0 };
            double dt = 0.016;
            double t = 0.0;

            for (int step = 0; step < 10; step++)
            {
                x = model.StepWithDiscreteSampleTime(t, x, dt, out _, out _);
                t += dt;
            }

            Assert.IsTrue(model.SampleCount >= 1, "Es muss mindestens ein Abtasttakt ausgelöst worden sein.");

            // [Stufe 1 - Aufgabe 1.4] Assertions nach Aufgabe 1.2 aktiviert:
            Assert.AreEqual(3, model.SampleCount, "In 0.16 s müssen exakt 3 Takte (0.05, 0.10, 0.15 s) getroffen werden.");
            Assert.IsTrue(model.MaxSampleTimeError < 1e-9,
                $"Taktfehler zu groß: {model.MaxSampleTimeError:E3} s (erwartet < 1e-9 s durch Math.Min-Klemmung).");
        }

        [TestMethod]
        public void TestZenoRestWithoutPenetrationAndKickWakeup()
        {
            // Eigener Test (Zeno-Schutz): Der Ball darf nach t_inf weder durch den Boden "zittern" noch einsinken.
            // Er muss in RestingOnGround übergehen, und ein Kick (+6 m/s) muss ihn wieder in den Freiflug bringen.
            var model = new BouncingContactModel { Radius = 0.1, Restitution = 0.8, SamplePeriod = 0.05 };
            model.Reset(initialHeight: 5.0, initialVelocity: 0.0);
            double[] x = new double[] { 5.0, 0.0 };
            double dt = 0.016, t = 0.0;
            double tInf = BouncingContactModel.TheoreticalZenoLimitTime(5.0, 0.1, 9.81, 0.8); // 8.995 s

            while (t < tInf + 1.0)
            {
                x = model.StepWithDiscreteSampleTime(t, x, dt, out _, out _);
                t += dt;
                Assert.IsTrue(x[0] >= model.Radius - 1e-6, $"Bodenpenetration bei t = {t:F3} s: y = {x[0]:F6} m");
            }

            Assert.AreEqual(ContactState.RestingOnGround, model.State, "Zeno-Schutz hat nicht in den Ruhezustand geschaltet.");
            Assert.IsTrue(model.MaxPenetration < 1e-6, $"Max. Penetration {model.MaxPenetration * 1000:F3} mm");
            Assert.IsTrue(model.BounceCount < 100, $"Zu viele Stöße ({model.BounceCount}) -> Chattering");

            model.ApplyVerticalImpulse(ref x, 6.0);
            Assert.AreEqual(ContactState.FreeFlight, model.State);

            double yMax = x[0];
            for (int k = 0; k < 100; k++)
            {
                x = model.StepWithDiscreteSampleTime(t, x, dt, out _, out _);
                t += dt;
                yMax = Math.Max(yMax, x[0]);
            }
            double yMaxTheory = 0.1 + 6.0 * 6.0 / (2.0 * 9.81); // R + v^2 / (2g) = 1.935 m
            Assert.AreEqual(yMaxTheory, yMax, 1e-3, "Kick-Höhe stimmt nicht mit v²/(2g) überein.");
        }
    }
}
