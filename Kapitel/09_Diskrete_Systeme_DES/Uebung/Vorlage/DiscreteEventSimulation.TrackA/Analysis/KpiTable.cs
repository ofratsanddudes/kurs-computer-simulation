using System.Globalization;
using DiscreteEventSimulation.TrackA.Models;
using DiscreteEventSimulation.TrackA.Simulation;

namespace DiscreteEventSimulation.TrackA.Analysis
{
    /// <summary>Eine Zeile der Kennzahlentabelle in der Oberfläche (alle Werte schon als Text).</summary>
    public sealed record KpiRow(string Name, string Express, string Standard, string Total, string Analytic, string Note);

    /// <summary>Baut die Tabelle Simulation vs. Analytik und den Text für den Little-Nachweis.</summary>
    public static class KpiTable
    {
        private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-AT");

        private static string F(double v, int digits = 3) => double.IsFinite(v) ? v.ToString("F" + digits, De) : "–";
        private static string N(long v) => v.ToString("N0", De);
        private static string P(double v, int digits = 3) => double.IsFinite(v) ? (v * 100).ToString("F" + digits, De) + " %" : "–";

        public static List<KpiRow> Build(PaintShopResult r)
        {
            var cfg = r.Config;
            var ana = MmckAnalytics.Compute(cfg.ArrivalRate, cfg.ServiceRate, cfg.Cabins, cfg.BufferCapacity);
            var (cobE, cobS) = MmckAnalytics.PriorityWaitTimes(cfg.ArrivalRate, cfg.ServiceRate, cfg.Cabins, cfg.ExpressShare);
            var e = r.Express;
            var s = r.Standard;
            var t = r.Total;

            return new List<KpiRow>
            {
                new("Ankünfte N_total", N(e.Arrived), N(s.Arrived), N(t.Arrived), "", $"im Fenster T = {F(r.ObservedTime, 0)} h"),
                new("Abgewiesen N_rejected", N(e.Rejected), N(s.Rejected), N(t.Rejected), "", "Puffer voll → Notfallspur"),
                new("P_Block = N_rejected / N_total", P(e.BlockingProbability), P(s.BlockingProbability), P(t.BlockingProbability),
                    P(ana.BlockingProbability), "p_N mit N = c + K"),
                new("λ_eff = N_served / T [1/h]", F(e.EffectiveArrivalRate, 4), F(s.EffectiveArrivalRate, 4), F(t.EffectiveArrivalRate, 4),
                    F(ana.EffectiveArrivalRate, 4), $"λ(1 − P_Block) = {F(cfg.ArrivalRate * (1 - t.BlockingProbability), 4)}"),
                new("W̄ Verweilzeit [h]", F(e.MeanSystemTime), F(s.MeanSystemTime), F(t.MeanSystemTime), F(ana.MeanSystemTime), "t_out − t_in"),
                new("W̄_q Wartezeit [h]", F(e.MeanWaitTime), F(s.MeanWaitTime), F(t.MeanWaitTime), F(ana.MeanWaitTime),
                    $"Cobham (K = ∞): E {F(cobE)} / S {F(cobS)}"),
                new("max. W_q [h]", F(e.MaxWaitTime, 2), F(s.MaxWaitTime, 2), F(t.MaxWaitTime, 2), "", ""),
                new("L̄ = (1/T)∫L(t)dt", F(e.MeanInSystem), F(s.MeanInSystem), F(t.MeanInSystem), F(ana.MeanInSystem), "zeitgewichtet"),
                new("L̄_q = (1/T)∫L_q(t)dt", F(e.MeanInQueue), F(s.MeanInQueue), F(t.MeanInQueue), F(ana.MeanInQueue), "zeitgewichtet"),
                new("λ_eff · W̄", F(e.EffectiveArrivalRate * e.MeanSystemTime), F(s.EffectiveArrivalRate * s.MeanSystemTime),
                    F(t.EffectiveArrivalRate * t.MeanSystemTime), "", "muss L̄ ergeben"),
                new("Fehler |L̄ − λ_eff·W̄| / L̄", P(e.LittleErrorSystem, 5), P(s.LittleErrorSystem, 5), P(t.LittleErrorSystem, 5), "", "Anforderung < 1 %"),
                new("Fehler |L̄_q − λ_eff·W̄_q| / L̄_q", P(e.LittleErrorQueue, 5), P(s.LittleErrorQueue, 5), P(t.LittleErrorQueue, 5), "", ""),
                new("Fehler naiv |L̄ − λ·W̄| / L̄", "", "", P(r.LittleErrorNaive), P(ana.BlockingProbability / (1 - ana.BlockingProbability)),
                    "≈ P_Block / (1 − P_Block)"),
                new("Kabinenauslastung", "", "", string.Join(" / ", r.CabinUtilization.Select(u => (u * 100).ToString("F1", De))) + " %",
                    (ana.CabinUtilization * 100).ToString("F1", De) + " %", "Kabine 1 / 2 / 3")
            };
        }

        public static string LittleProof(PaintShopResult r)
        {
            var t = r.Total;
            double lambda = r.Config.ArrivalRate;
            return
                $"T = {F(r.ObservedTime, 0)} h,  N_total = {N(t.Arrived)},  N_rejected = {N(t.Rejected)}\n" +
                $"P_Block = {N(t.Rejected)} / {N(t.Arrived)} = {P(t.BlockingProbability)}\n" +
                $"λ_eff   = {N(t.Served)} / {F(r.ObservedTime, 0)} h = {F(t.EffectiveArrivalRate, 4)} /h\n\n" +
                $"L̄       = {F(t.MeanInSystem, 4)}   (Zeitintegral)\n" +
                $"λ_eff·W̄ = {F(t.EffectiveArrivalRate, 4)} · {F(t.MeanSystemTime, 4)} = {F(t.EffectiveArrivalRate * t.MeanSystemTime, 4)}\n" +
                $"Fehler  = {P(t.LittleErrorSystem, 5)}   {(t.LittleErrorSystem < 0.01 ? "✓ < 1 %" : "✗")}\n\n" +
                $"L̄_q       = {F(t.MeanInQueue, 4)}\n" +
                $"λ_eff·W̄_q = {F(t.EffectiveArrivalRate * t.MeanWaitTime, 4)}   Fehler {P(t.LittleErrorQueue, 5)}\n\n" +
                $"naiv mit λ = {F(lambda, 2)}:\n" +
                $"λ·W̄ = {F(lambda * t.MeanSystemTime, 4)}   Fehler {P(r.LittleErrorNaive)}";
        }

        public static string MonteCarloSummary(MonteCarloResult mc, PaintShopConfig cfg, int replications)
        {
            var ana = MmckAnalytics.Compute(cfg.ArrivalRate, cfg.ServiceRate, cfg.Cabins, cfg.BufferCapacity);
            var w = mc.W;
            string Ci(ConfidenceInterval ci, int d = 4) => $"{F(ci.Mean, d)} ± {F(ci.HalfWidth, d)}";
            return
                $"R = {replications} Läufe à {F(cfg.Duration - cfg.WarmUp, 0)} h (Aufwärmphase {F(cfg.WarmUp, 0)} h)\n" +
                $"Rechenzeit Parallel.For: {F(mc.ElapsedMs, 0)} ms\n\n" +
                $"W̄        = {F(w.Mean, 4)} h\n" +
                $"s_W      = {F(w.StdDev, 4)} h\n" +
                $"SE       = s_W/√R = {F(w.StandardError, 4)} h\n" +
                $"CI95     = [{F(w.Lower, 4)}, {F(w.Upper, 4)}] h\n" +
                $"W_ana    = {F(ana.MeanSystemTime, 4)} h  {(w.Contains(ana.MeanSystemTime) ? "liegt im CI ✓" : "liegt NICHT im CI")}\n\n" +
                $"W̄_Express  = {Ci(mc.WExpress)} h\n" +
                $"W̄_Standard = {Ci(mc.WStandard)} h\n" +
                $"P_Block    = {F(mc.PBlock.Mean * 100, 3)} ± {F(mc.PBlock.HalfWidth * 100, 3)} %\n" +
                $"max. Little-Fehler je Lauf: {P(mc.LittleError.Max())}";
        }
    }
}
