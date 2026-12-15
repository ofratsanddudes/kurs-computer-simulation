# Termin-Steckbrief T10: Hybride Dynamische Systeme, Virtuelle Inbetriebnahme (VIBN) & Synthese

**Dokument-ID:** `Kapitel/10_Hybride_Dynamik_Synthese/Konzept.md`  
**Rahmendokumente:** [`01_Didaktik_und_Lernziele.md`](../../Konzept/01_Didaktik_und_Lernziele.md) | [`02_Semestermatrix_und_Abhaengigkeiten.md`](../../Konzept/02_Semestermatrix_und_Abhaengigkeiten.md) | [`03_Beurteilung_und_Pruefungen.md`](../../Konzept/03_Beurteilung_und_Pruefungen.md)

---

## 1. Artefakte, Technologie-Status & Kapitel-Schnittstellen
- **Foliensätze:** [`Folien/Folien.md`](./Folien/Folien.md) *(Hauptdeck, 4 Abschnitte `10.1`–`10.4`)*, [`Folien_Anhang_A_Formalismus_und_SFunction.md`](./Folien/Folien_Anhang_A_Formalismus_und_SFunction.md) *(5-Funktionen-Formalismus & `Block`/`SampleTime`-Architektur)*, [`Folien_Anhang_B_Abtastzeiten_und_Framework.md`](./Folien/Folien_Anhang_B_Abtastzeiten_und_Framework.md) *(Diskrete & variable Abtastzeiten im Framework)*, [`Folien_Anhang_C_Zeno_und_Sticking.md`](./Folien/Folien_Anhang_C_Zeno_und_Sticking.md) *(Zeno-Phänomen & Sticking-Schutz)* & [`11_Epilog/Folien/Folien.md`](../11_Epilog/Folien/Folien.md)
- **Übungsblatt & Vorlage:** [`Aufgabenblatt.md`](./Uebung/Aufgabenblatt.md) | **Moodle-Text:** [`Text.md`](./Moodle/Text.md) | [`HybridZeroCrossing.sln`](./Uebung/Vorlage/HybridZeroCrossing.sln)
- **Assessment zu Terminbeginn:** **Moodle-Test 4** ([`Quiz/Quiz_04.md`](./Quiz/Quiz_04.md), 15 Min., prüft ausschließlich Kap. 08–09).
- **Technologie-Status T10:** Vollständiger Kurs-Stack (Kap. 01–11).
- **Kapitel-Brücken (Synthese des Gesamtkurses):**
  - **Rückwärts ($\leftarrow$):** [`T01`](../01_Kinematik_und_Euler/Konzept.md) & [`T08`](../08_DGL_und_SFunctions/Konzept.md) (Kontinuierliche ODE-Solver), [`T09`](../09_Diskrete_Systeme_DES/Konzept.md) (Diskrete Events), [`T04`](../04_Telemetrie_und_ScottPlot/Konzept.md) (`MSAGL`-Statecharts & `ScottPlot`) und [`T05`](../05_3D_OpenGL_Szenengraph/Konzept.md) (3D-Anlagenvisualisierung).

## 2. Lernziele der Vorlesung (Bloom-Kaskade)
1. **Verstehen:** Warum feste Zeitschritte bei Stößen/Schwellen zu Eindringfehlern (*Tunneling*) und künstlichem Energieverlust führen, wie die Vorzeichenwechsel-Bisektion auf $z(\mathbf{x}) = 0$ den exakten Schaltzeitpunkt $t^* = t_k + \alpha^*\Delta t$ lokalisiert und warum periodische Takte (`DiscreteSampleTime`) ohne Takt-Klemmung driften.
2. **Anwenden:** Hybride Zeitschritt-Teilung ($\Delta t_1 = \alpha^*\Delta t \to \text{Event} \to \Delta t_2 = (1-\alpha^*)\Delta t$) und periodische Takt-Klemmung (`Math.Min(dt, nextSampleTime - t)` + `ZeroOrderHold`) implementieren.
3. **Synthetisieren:** Co-Simulation nach dem FMI/FMU-Standard, SPS-Kopplung für die Virtuelle Inbetriebnahme (VIBN) und die Goldene Architektur-Regel in der 10. und finalen Hausübung zusammenführen.

## 3. Zweistufige Hausübung (`Einheit 10` – Finale Hausübung) & Showcase-Fokus
- **Stufe 1 – Basisaufgabe (`1.1`–`1.4`):**
  - `1.1`: `BisectionRootFinder.FindRoot` ($\alpha^* \in [0, 1]$) in `BisectionRootFinder.cs` implementieren.
  - `1.2`: Hybride Zeitschritt-Teilung und periodische Takt-Klemmung (`Math.Min(dt, NextSampleTime - t)` + `ZeroOrderHold` mit $T_s = 0{,}05\,\text{s}$) in `StepWithDiscreteSampleTime` (`BouncingContactModel.cs`) umsetzen.
  - `1.3`: Quantitativer Vergleich Festschritt vs. Bisektion (Penetration & Energieverhältnis) sowie ungeklemmter vs. taktgeklemmter Abtastung inkl. `10 * y(t)` und ZOH-Kurve in `ScottPlot.WPF` (`MainWindow.xaml.cs`).
  - `1.4`: Bisektions-Präzision ($< 10^{-6}\,\text{m}$), Energieverhältnis ($e^2 = 0{,}64$) und exakte Taktlandung (`TestDiscreteSampleTimeExactHit`) via `dotnet test` in `HybridTests.cs` bestätigen.
- **Stufe 2 – Wahlmodell (10 Pkt.):**
  - **Track A (`A.1`–`A.4` – VIBN Pneumatikzylinder mit SPS-Abtasttakt):** Doppeltwirkender Zylinder mit 2 Anschlag-Indikatorfunktionen ($z_{\text{links}} = x - x_{\min}$, $z_{\text{rechts}} = x_{\max} - x$), Bisektion bis $|z| < 10^{-6}\,\text{m}$, Endlagensensoren (`S0`, `S1`) und periodischem SPS-Abtasttakt (`DiscreteSampleTime`, $T_{\text{SPS}} = 10\,\text{ms}$) für die Schrittkette (`200 ms` Verweilzeit).
  - **Track B (`B.1`–`B.4` – Arcade Pinball Wizard):** 2D-Kugeldynamik auf geneigtem Flippertisch ($\alpha = 6{,}5^\circ$) mit 4 rechteckigen Begrenzungswänden ($e_{\text{Wand}} = 0{,}75$) und 2 kreisförmigen aktiven Bumpern ($e_{\text{Bumper}} = 1{,}20$), vektorieller Normalenreflexion nach Bisektions-Trefferortung ohne Tunneling, periodischer ZOH-/HUD-Abtastung ($T_{\text{HUD}} = 20\,\text{ms}$) und automatischem Abschuss.
- **Showcase- & Code-Defense-Fokus:** Warum vernichtet das naive Hochsetzen bzw. ein Festschritt beim Aufprall potenzielle Energie? Warum ist sowohl der Restschritt $(1-\alpha^*)\Delta t$ nach der Bisektion als auch `Math.Min(dt, nextSampleTime - t)` bei der Taktkopplung unverzichtbar?
