using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SFunctionSimulation.TrackA.Analysis;
using SFunctionSimulation.TrackA.Models;

namespace SFunctionSimulation.TrackA.Tests
{
    [TestClass]
    public class AntiWindupTests
    {
        [TestMethod]
        public void Clamping_UsesDeratedLimit()
        {
            // u_raw = 15 V: bei 24 V nicht gesättigt, bei gederateten 12 V schon -> Integrator muss stehen bleiben
            var pid = new PidController();
            Assert.AreEqual(1.0, pid.ComputeIntegratorDerivative(1.0, 15.0, -24.0, 24.0), 1e-12);
            Assert.AreEqual(0.0, pid.ComputeIntegratorDerivative(1.0, 15.0, -12.0, 12.0), 1e-12);
        }

        [TestMethod]
        public void Clamping_IsReversible_WhenErrorChangesSign()
        {
            // gesättigt, aber e * u_raw < 0 (Fehler führt aus der Sättigung heraus) -> normal integrieren
            var pid = new PidController();
            Assert.AreEqual(-0.5, pid.ComputeIntegratorDerivative(-0.5, 30.0, -24.0, 24.0), 1e-12);
        }

        [TestMethod]
        public void MultiStage_WithoutAntiWindup_IntegratorWindsUp()
        {
            var with = SimulationRunner.Run(new SimulationSettings { AntiWindup = true });
            var without = SimulationRunner.Run(new SimulationSettings { AntiWindup = false });

            Assert.IsTrue(with.MaxAbsIntegrator < 1.0, $"mit Clamping: {with.MaxAbsIntegrator:F2}");
            Assert.IsTrue(without.MaxAbsIntegrator > 10.0 * with.MaxAbsIntegrator,
                $"ohne Clamping: {without.MaxAbsIntegrator:F2}");

            // Folge des Windups: großes Überschwingen nach Lastende
            Assert.IsTrue(without.Theta.Max() > 5.0 * with.Theta.Max());
        }

        [TestMethod]
        public void MultiStage_IntegratorFreezesDuringSaturation_ThenResumes()
        {
            var tr = SimulationRunner.Run(new SimulationSettings());

            // Indizes, an denen der Aktor an der (gederateten) Grenze hängt und der Fehler weiter hineintreibt
            var frozen = Enumerable.Range(0, tr.Time.Count)
                .Where(i => Math.Abs(tr.RawVoltage[i]) > tr.VoltageLimit[i]
                            && (tr.Setpoint[i] - tr.Theta[i]) * tr.RawVoltage[i] > 0)
                .ToList();
            Assert.IsTrue(frozen.Count > 100, "Szenario sollte längere Sättigungsphasen enthalten.");

            // zusammenhängender Block um t = 3,8 s (Schwerzerspanung bei reduzierter Spannung)
            int i0 = tr.Time.FindIndex(t => t >= 3.7), i1 = tr.Time.FindIndex(t => t >= 3.9);
            Assert.IsTrue(Enumerable.Range(i0, i1 - i0).All(frozen.Contains), "erwartete Sättigung bei 3,7–3,9 s");
            double span = Enumerable.Range(i0, i1 - i0).Max(i => tr.Integrator[i]) - Enumerable.Range(i0, i1 - i0).Min(i => tr.Integrator[i]);
            Assert.IsTrue(span < 1e-9, $"x_i muss eingefroren sein, Schwankung {span:E2}");

            // nach der Last integriert der Regler wieder (Clamping reversibel)
            Assert.IsTrue(Math.Abs(tr.Integrator[^1] - tr.Integrator[i1]) > 1e-3);
        }
    }
}
