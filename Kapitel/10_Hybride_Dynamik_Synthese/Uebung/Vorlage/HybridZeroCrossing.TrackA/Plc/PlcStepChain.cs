using HybridZeroCrossing.TrackA.Models;

namespace HybridZeroCrossing.TrackA.Plc
{
    public enum PlcStep
    {
        Grundstellung = 0,
        VerweilenHinten = 1,
        Ausfahren = 2,
        VerweilenVorne = 3,
        Einfahren = 4
    }

    /// <summary>
    /// SPS-Schrittkette des Taktvorschubs. Wird nur im SPS-Takt (T_SPS = 10 ms) aufgerufen und kennt ausschließlich
    /// die per Zero-Order Hold abgetasteten Endschalter S0/S1, nie den kontinuierlichen Zustand.
    ///
    ///   S0 ──► Verweilen hinten (TON 200 ms) ──► Ventil "Ausfahren" ──► S1 ──► Verweilen vorne (TON 200 ms)
    ///    ▲                                                                              │
    ///    └──────────────────────── Ventil "Einfahren" ◄───────────────────────────────┘
    ///
    /// Die Verweil-Timer sind Einschaltverzögerungen (TON) auf S0 bzw. S1: Fällt der Endschalter
    /// während des Prellens kurz ab, startet der Timer neu.
    /// </summary>
    public sealed class PlcStepChain
    {
        public int DwellTicks { get; set; } = 20;   // 200 ms / 10 ms

        public PlcStep Step { get; private set; } = PlcStep.Grundstellung;
        public ValvePosition Valve { get; private set; } = ValvePosition.Einfahren;
        /// <summary>Anzahl aufeinanderfolgender Takte mit aktivem Endschalter (inkl. des ersten).</summary>
        public int TimerTicks { get; private set; }

        /// <summary>Abgelaufene Verweilzeit seit dem ersten Takt mit aktivem Endschalter [Takte].</summary>
        public int ElapsedTicks => Math.Max(0, TimerTicks - 1);
        public int CycleCount { get; private set; }

        /// <summary>Ein SPS-Zyklus: Eingänge lesen, Schrittkette fortschalten, Ausgang setzen.</summary>
        public void Cycle(bool s0, bool s1)
        {
            switch (Step)
            {
                case PlcStep.Grundstellung:
                    Valve = ValvePosition.Einfahren;
                    if (s0) Enter(PlcStep.VerweilenHinten);
                    break;

                case PlcStep.VerweilenHinten:
                    TimerTicks = s0 ? TimerTicks + 1 : 0;
                    if (ElapsedTicks >= DwellTicks)
                    {
                        Valve = ValvePosition.Ausfahren;
                        Enter(PlcStep.Ausfahren);
                    }
                    break;

                case PlcStep.Ausfahren:
                    if (s1) Enter(PlcStep.VerweilenVorne);
                    break;

                case PlcStep.VerweilenVorne:
                    TimerTicks = s1 ? TimerTicks + 1 : 0;
                    if (ElapsedTicks >= DwellTicks)
                    {
                        Valve = ValvePosition.Einfahren;
                        Enter(PlcStep.Einfahren);
                    }
                    break;

                case PlcStep.Einfahren:
                    if (s0)
                    {
                        CycleCount++;
                        Enter(PlcStep.VerweilenHinten);
                    }
                    break;
            }
        }

        /// <summary>Schrittwechsel. Der Eintritt passiert immer mit aktivem Endschalter -> erster Timer-Takt.</summary>
        private void Enter(PlcStep next)
        {
            Step = next;
            TimerTicks = 1;
        }
    }
}
