# Termin-Steckbrief T08: Kontinuierliche Dynamische Systeme: ODE-Solver, S-Functions & Anti-Windup

**Dokument-ID:** `Kapitel/08_DGL_und_SFunctions/Konzept.md`  
**Rahmendokumente:** [`01_Didaktik_und_Lernziele.md`](../../Konzept/01_Didaktik_und_Lernziele.md) | [`02_Semestermatrix_und_Abhaengigkeiten.md`](../../Konzept/02_Semestermatrix_und_Abhaengigkeiten.md) | [`03_Beurteilung_und_Pruefungen.md`](../../Konzept/03_Beurteilung_und_Pruefungen.md)

---

## 1. Artefakte, Abgrenzung, Vorgreif-Sperre & Kapitel-Schnittstellen
- **Foliensätze & Abgrenzung Hauptdeck vs. Anhänge:**
  - **Hauptfoliensatz (Pflichtstoff für Vorlesung, Übung & Quiz 04):** [`Folien/Folien.md`](./Folien/Folien.md) — 40-Folien-Einführung in 5 Abschnitten (~95 Min.) zu Zustandsraumdarstellung ($\dot{\mathbf{x}}=\mathbf{f}$), Euler-Verfahren (explizit, implizit, Euler-Cromer-Reihenfolge & Federpendel-Zeitverlauf), kompaktem `Block`-/`ISFunction`-Vertrag & algebraischen Schleifen ($D \neq 0$ vs. $1/s$), Heun (RK2) / klassischem RK4 (`xTemp`) sowie dem **1D-Linearschlitten-Leitbeispiel** ($m\ddot{x} + d\dot{x} = u$, $u_{\max} = 3{,}0\,\mathrm{N}$, 3 Zustände $x, v, x_I$, Anti-Windup Clamping: $+42{,}0\,\%$ $\to$ $+7{,}6\,\%$).
  - **Optionale Vertiefungs-Anhänge (freiwillig fürs Selbststudium, nicht prüfungsrelevant für Stufe 1 / Quiz 04):**
    - [`Folien/Folien_Anhang_A_Euler_Analyse_und_Oszillator.md`](./Folien/Folien_Anhang_A_Euler_Analyse_und_Oszillator.md) (Analytische Wurf-Herleitung, Vorlesungs-Tafelbilder, allgemeine LTI-Form $\mathbf{A}$–$\mathbf{D}$, Euler-Cromer-Symplektizität $\det(\mathbf{J})\equiv 1$ & Federpendel-Energiebilanz inkl. Solver-Vergleich)
    - [`Folien/Folien_Anhang_B_SFunction_Framework_und_Schleifen.md`](./Folien/Folien_Anhang_B_SFunction_Framework_und_Schleifen.md) (Vollständige Basisklasse `Block`, konkrete Blockklassen `ConstantBlock`–`IntegrateBlock`, Shockley-Diode, hydrodynamische Zusatzmasse, Tiefensuche (DFS) & `EulerExplicitLoopSolver`/`EulerImplicitLoopSolver`)
    - [`Folien/Folien_Anhang_C_RK4_Stabilitaet_und_Reglerdetails.md`](./Folien/Folien_Anhang_C_RK4_Stabilitaet_und_Reglerdetails.md) (Butcher-Tableaus, Simpson-Quadratur, Dahlquist-$R(z)$ & Architektur-Brücke zum 4-Zustands-Motormodell `ClosedLoopMotorBlock` $\leftrightarrow$ `ISFunction`)
- **Übungsblatt & Vorlage:** [`Aufgabenblatt.md`](./Uebung/Aufgabenblatt.md) | **Moodle-Text:** [`Text.md`](./Moodle/Text.md) | [`SFunctionSimulation.sln`](./Uebung/Vorlage/SFunctionSimulation.sln)
- **Assessment zu Terminbeginn:** **Moodle-Test 3** ([`Quiz/README.md`](./Quiz/README.md), 15 Min., prüft ausschließlich Kap. 05–07).
- **Vorgreif-Sperre (Technologie-Stand T08):** `ISFunction`, Butcher-Tableaus (Euler, Heun, RK4), Steifigkeit, algebraische Schleifen, PID mit Anti-Windup. *Strikte Tabus:* Noch keine DES-Warteschlangen (T09) oder Zero-Crossing-Bisektion (T10).
- **Kapitel-Brücken & Quiz-Zuordnung:**
  - **Rückwärts ($\leftarrow$):** [`T01`](../01_Kinematik_und_Euler/Konzept.md) (Expliziter Euler & Heun), [`T02`](../02_Pixelgrafik_und_FDM/Konzept.md) (Stabilitätsgrenze expliziter Zeitintegration) und [`T04`](../04_Telemetrie_und_ScottPlot/Konzept.md) (`ScottPlot 5` für Zeit- und Phasenplots).
  - **Vorwärts ($\to$):** [`T10`](../10_Hybride_Dynamik_Synthese/Konzept.md) (Kontinuierliche ODE-Integration $\dot{\mathbf{x}} = \mathbf{f}$ bildet die stetige Bewegungsphase zwischen diskreten Zero-Crossing-Ereignissen).
  - **Geprüft in:** **Quiz 04** (zu Beginn von [`T10`](../10_Hybride_Dynamik_Synthese/Konzept.md), prüft Kap. 08–09).

## 2. Lernziele der Vorlesung (Bloom-Kaskade)
1. **Verstehen:** Zustandsraumdarstellung $\dot{\mathbf{x}} = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$, Konsistenz-/Konvergenzordnung $\mathcal{O}(\Delta t^4)$ von RK4, Stabilitätsgebiete bei steifen/gedämpften Systemen und Ursache von Integrator-Windup bei Aktor-Sättigung.
2. **Anwenden:** Seiteneffektfreie ODE-Solver (`EulerExplicitSolver`, `RungeKutta4Solver`), modulare S-Function-Blöcke und bedingte Integration (*Anti-Windup Clamping*) am 1D-Linearschlitten implementieren.
3. **Erschaffen & Evaluieren:** Einen geregelten 1D-Linearschlitten unter Lastprofil bzw. eine 1D-Drohne/Lander-Höhenregelung mit Schubbegrenzung und Windböe simulieren sowie Euler, Heun, RK4 und Mit vs. Ohne Anti-Windup quantitativ vergleichen.

## 3. Zweistufige Hausübung (`Einheit 08`) & Showcase-Fokus
- **Stufe 1 – Basisaufgabe (`1.1`–`1.4` auf `SFunctionSimulation.sln`):**
  - `1.1`: Expliziten Euler-Solver (`EulerExplicitSolver.Step`) implementieren und Dahlquist-Stabilitätsgrenze am offenen 1D-Linearschlitten ($h_{\max,\text{Euler}} = 1{,}0\,\mathrm{s}$, Divergenz bei $h = 1{,}1\,\mathrm{s}$) sowie Energieanstieg am Federpendel gegen `RungeKutta4Solver` testen.
  - `1.2`: Eigenständige Klasse `PidController` mit Stellkraftbegrenzung $\operatorname{clamp}(u, u_{\min}, u_{\max})$ aus `LinearSledWithAntiWindup` extrahieren.
  - `1.3`: Direktvergleich MIT vs. OHNE Anti-Windup Clamping ($\dot{x}_i = 0$ bei Sättigung und $e \cdot u_{\text{raw}} > 0$) im `ScottPlot`-Diagramm (`MainWindow.xaml.cs`).
  - `1.4`: Unit-Test-Verifikation in `SFunctionSimulation.Tests/SFunctionTests.cs` (`TestHarmonicOscillatorEnergyConservationRK4` $< 10^{-4}$, `TestLinearSledTerminalVelocityStage1Verification` $v_\infty = 1{,}5\,\mathrm{m/s}$, `TestAntiWindupClampingHaltsIntegrator`) plus eigener Euler-Stabilitätstest via `dotnet test`.
- **Stufe 2 – Wahlmodell (10 Pkt.):**
  - **Track A (`A.1`–`A.4` – 1D-Linearschlitten & Lastprofil):** Verfahrensvergleich (`EulerExplicitSolver`, `HeunSolver`, `RungeKutta4Solver`) im WPF-UI, 3-Zustands-Modell ($x, v, x_i$) mit mehrstufigem Lastprofil (Sollwertsprünge $0 \to 1{,}0\,\mathrm{m} \to 0{,}4\,\mathrm{m}$ & externe Störkraft $F_{\text{stör}} = +2{,}0\,\mathrm{N}$), experimentelle Konvergenzordnung $p \in \{1, 2, 4\}$ sowie Unit-Tests in `SFunctionSimulation.Tests`.
  - **Track B (`B.1`–`B.4` – 1D-Drohnen-/Lander-Höhenregelung):** Vertikale Flugdynamik ($m\ddot{z} = F_{\text{Schub}} - mg - d\dot{z} + F_{\text{wind}}$, 3 Zustände $z, v_z, x_i$), asymmetrische Schubbegrenzung $F_{\text{Schub}} \in [0, F_{\max}]$, Höhen-PID mit Anti-Windup Clamping ($F_{\text{hover}} = mg$) und vertikale Windböe ($F_{\text{wind}} = -8{,}0\,\mathrm{N}$) vor Touchdown.
- **Showcase- & Code-Defense-Fokus (zu Beginn von T09):** Live-Deaktivierung von Anti-Windup am 1D-Linearschlitten bzw. an der 1D-Drohne; warum muss der Integrator sofort wieder freigegeben werden, sobald $e \cdot u_{\text{raw}} < 0$ gilt? Wie unterscheiden sich die 4 RK4-Stufen und die Konvergenzordnung $p \in \{1, 2, 4\}$?
