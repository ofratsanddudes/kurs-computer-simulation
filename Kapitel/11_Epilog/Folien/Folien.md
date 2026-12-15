---
marp: true
theme: fhooe
header: 'Kapitel 11: Epilog'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 11: Epilog

Dieses Kapitel umfasst die folgenden Abschnitte:

- 11.1: Die große Synthese: Modell- & Visualisierungstaxonomie
- 11.2: Leitfaden zur Modellauswahl in Industrieprojekten
- 11.3: Softwarearchitektur & Best Practices
- 11.4: Der Digitale Zwilling in der industriellen Praxis
- 11.5: Semesterrückblick, Portfolio-Synthese & Feedback

---

![bg](./Illustrationen/Abschnitt_1.jpg)

## 11.1: Die große Synthese: Modell- & Visualisierungstaxonomie

Dieser Abschnitt umfasst die folgenden Inhalte:

- Die 4 Simulationsmodellarten (Statisch, Kontinuierlich, Diskret, Hybrid)
- Die Modellierungsmatrix: Zeitverhalten vs. Zustandsraum
- Die 4 Visualisierungsarten und ihre optimale Paarung

---

### Die 4 Simulationsmodellarten im Überblick

Im Semesterverlauf haben wir vier grundlegende Paradigmen der mathematischen Modellierung erarbeitet:

<div class="columns top">
<div class="two">

**1. Statische Modelle (Kap. 7)**
- Zeitinvariantes Gleichgewicht: $\mathbf{A} \mathbf{x} = \mathbf{b}$
- Direkte Löser (Gauß, Cholesky, LU)
- Bsp.: Statisches Fachwerk, Widerstandsnetz

**2. Kontinuierliche Modelle (Kap. 8)**
- Stetige Zeit $t \in \mathbb{R}$, Zustand $\mathbf{x}(t) \in \mathbb{R}^n$
- Gewöhnliche DGL: $\dot{\mathbf{x}} = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$ (Euler, RK4)
- Bsp.: Federpendel, vertikaler Wurf

</div>
<div class="two">

**3. Diskrete Modelle (Kap. 9)**
- Getaktet ($t_k$) oder ereignisbasiert ($t_e$), $\mathbf{s} \in \mathcal{S}$
- Zustandsübergang: $\mathbf{s}_{k+1} = \boldsymbol{\delta}(\mathbf{s}_k, e)$
- Bsp.: Warteschlangen, Fördertechnik (DES)

**4. Hybride Modelle (Kap. 10)**
- Stetige Dynamik + diskrete Sprünge ($z(\mathbf{x}_c) = 0$)
- S-Function-Solver mit Zero-Crossing-Bisektion
- Bsp.: Bouncing Ball (Stoß), Thermostat

</div>
</div>

> **Merksatz:** Jedes physikalische oder logistische Problem fällt in eines dieser vier Grundparadigmen – oder deren hybride Kombination.

---

### Die Modellierungsmatrix: Zeitverhalten vs. Zustandsraum

Zeitachse und Zustandsraum spannen den vollständigen Raum aller Simulationsparadigmen auf ($\mathbf{A} \mathbf{x} = \mathbf{b}$, $d\mathbf{x}/dt = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$, $\mathbf{s}_{k+1} = \boldsymbol{\delta}(\mathbf{s}_k, e)$, $z(\mathbf{x}_c) = 0 \implies \mathbf{x}_c^+$):

![](./Diagramme/Modellierungsmatrix.svg)

---

### Vergleichende Taxonomie der Modellarten

| Kriterium | Statisch (Kap. 7) | Kontinuierlich (Kap. 8) | Diskret (Kap. 9) | Hybrid (Kap. 10) |
| :--- | :--- | :--- | :--- | :--- |
| **Zeitverhalten** | Zeitinvariant | Kontinuierlich ($t \in \mathbb{R}$) | Diskrete Events | Stetig + Events |
| **Zustandsraum** | Stetig ($\mathbf{x} \in \mathbb{R}^n$) | Stetig ($\mathbf{x}(t) \in \mathbb{R}^n$) | Abzählbar ($\mathbf{s} \in \mathcal{S}$) | Gemischt ($\mathbf{x}_c, m$) |
| **Lösungsverfahren** | Gauß, Cholesky, LU | Euler, Heun, RK4 | Next-Event-Advance | Integrator + Bisect |
| **C#-Werkzeug** | `Math.NET Numerics` | Eigene Integratoren | `PriorityQueue` | S-Function Solver |
| **Anwendung** | Tragwerke, Wärmefeld | Regelung, Mechanik | Fertigung, Logistik | Kontakt, Elektronik |

---

### Die 4 Visualisierungsarten im Überblick

Simulation ohne verständliche Darstellung bleibt eine Black Box. Vier Grafikparadigmen decken alle Domänen ab:

<div class="columns top">
<div class="two">

1. **Pixelgrafik (Kap. 2):** `WriteableBitmap` für 2D-Felder (Temperatur, Finite-Differenzen-Methode).
2. **Vektorgrafik (Kap. 3):** `WPF Canvas` mit Matrixtransformationen für Mechanismen.
3. **Charts & Graphen (Kap. 4):** `ScottPlot` für Zeitreihen $y(t)$ und `MSAGL` für Topologien.
4. **3D-Szene (Kap. 5):** `SharpGL` / OpenGL für Roboterkinematik und Mehrkörpersysteme (MKS).

</div>
<div class="two">

![](./Diagramme/Visualisierungs_Paarung.svg)

</div>
</div>

---

### Die optimale Paarung von Modell und Visualisierung

Die Wahl der Visualisierung richtet sich konsequent nach der Struktur des mathematischen Modells:

| Anwendungsfall | Modellart | Geeignete Visualisierung |
| :--- | :--- | :--- |
| 2D-Wärmeleitung / Skalarfeld | Statisch (Kap. 7) / Diffusions-DGL | **WriteableBitmap** (Pixel-Farbkarte) |
| Räumliches Fachwerk | Statisch (Kap. 7) | **WPF Canvas** (2D) / **SharpGL** (3D) |
| Kontinuierliche Schwingung | Kontinuierlich (Kap. 8) | **ScottPlot** (Zeitreihe, Phasenporträt) |
| Fertigungs-Materialfluss | Diskret (Kap. 9) | **MSAGL** / **WPF Canvas** (Topologie) |
| Kontaktmechanik (Bouncing Ball) | Hybrid (Kap. 10) | **ScottPlot** + **Canvas-Animation** |

- **Kombination:** Komplexe Systeme verknüpfen Live-Animation (Mechanik) mit Zeitreihen-Plots (Regelgrößen).

> **Leitsatz:** Visualisierung maximiert den physikalischen Erkenntnisgewinn – sie ist kein bloßer Dekorationszweck!

---

![bg](./Illustrationen/Abschnitt_2.jpg)

## 11.2: Leitfaden zur Modellauswahl

Dieser Abschnitt umfasst die folgenden Inhalte:

- Die Kunst der ingenieurmäßigen Abstraktion
- Das Magische Viereck der Simulationsmodellierung
- Entscheidungsbaum für reale Industrieprojekte
- Multi-Fidelity-Modellierung im Produktlebenszyklus

---

### Die Kunst der Abstraktion & das Magische Viereck

<div class="columns top">
<div class="two">

> *"All models are wrong, but some are useful."* — George E. P. Box

**Zweckmodell statt 1:1-Kopie:**
- Zu viele Details sprengen Rechenzeit und Parametrierung.
- **Minimalprinzip:** Nur Effekte modellieren, die die Zielgröße spürbar beeinflussen.
- **Abstraktionsstufen:** Punktmasse $\to$ Starrer Körper $\to$ Elastisches Mehrkörpersystem $\to$ Finite-Elemente-Methode (FEM).

</div>
<div class="two">

**Vierdimensionale Abwägung in der Industrie:**
1. **Detailgrad:** Physikalische Wiedergabetreue vs. Modellgröße.
2. **Aufwand:** Herleitung und Parameteridentifikation.
3. **Rechenzeit:** Offline-Studie vs. Echtzeitschranke ($< 1\,\text{ms}$).
4. **Datenverfügbarkeit:** Ohne verlässliche Stoffwerte droht Scheingenauigkeit (*Garbage in, Garbage out*).

</div>
</div>

**Merksatz:** Das beste Simulationsmodell ist so einfach wie möglich und nur so detailliert wie für die Fragestellung nötig.

---

### Entscheidungsbaum: Welches Paradigma wählen?

Die Struktur von Zeitachse und Zustandsübergängen bestimmt das passende Simulationsparadigma:

<div class="columns top">
<div class="two">

Vier Leitfragen führen zum passenden Paradigma über $t$:

1. Ändert sich das System über $t$? (*Nein* $\implies$ **Statisch**, $\mathbf{A}\mathbf{x}=\mathbf{b}$)
2. Nur diskrete Ereignisse? (*Ja* $\implies$ **Diskret**, Event-Queue)
3. Stöße oder Schaltbedingungen? (*Nein* $\implies$ **Kontinuierlich**, RK4; *Ja* $\implies$ **Hybrid**, Zero-Crossing)

> **Tipp:** Erst einfach starten, bei Lücken verfeinern.

</div>
<div class="two">

![](./Diagramme/Entscheidungsbaum_Modellarten.svg)

</div>
</div>

---

### Multi-Fidelity-Modellierung im Lebenszyklus (1/2)

In realen Industrieprojekten wächst und wandelt sich das Modell entlang der Entwicklungsphasen:

<div class="columns top">
<div class="two">

**1. Konzeptphase (Low-Fidelity)**
- 1D-Systemsimulation mit konzentrierten Massen.
- Grobe Antriebs- und Maßauslegung.
- Laufzeit in ms für Variantenstudien.

**2. Detailentwurf (High-Fidelity)**
- 3D-FEM und Numerische Strömungsmechanik (CFD).
- Stunden bis Tage zur Bauteilabsicherung.

</div>
<div class="two">

**3. Betrieb & Inbetriebnahme (Real-Time)**
- Reduktion auf echtzeitfähige Zustandsraum- oder Surrogatmodelle (Reduced Order Models, ROM).
- Kopplung via Functional Mock-up Interface (FMI) im $1\,\text{ms}$-SPS-Takt.
- Einsatz für modellprädiktive Regelung und Diagnose.

> **Kernprinzip:** Das Modell passt sich stets an Fragestellung und Echtzeitanforderung an!

</div>
</div>

---

### Multi-Fidelity-Modellierung im Lebenszyklus (2/2)

Der typische Verlauf von physikalischem Detailgrad und Ausführungsgeschwindigkeit über die drei Projektphasen:

![](./Diagramme/Detailgrad_Projektfortschritt.svg)

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## 11.3: Softwarearchitektur & Best Practices

Dieser Abschnitt umfasst die folgenden Inhalte:

- Trennung von Modell, Solver und Benutzeroberfläche (UI)
- Numerische Fallstricke bei Gleitkommaarithmetik
- Steifigkeit (Stiffness) & Stabilitätsgrenzen
- Multithreading & allokationsfreie Simulationsschleifen

---

### Die goldene Regel: Trennung von Modell, Solver und UI

Saubere Schnittstellen garantieren austauschbare Lösungsverfahren und deterministische Unit-Tests:

<div class="columns top">
<div class="two">

- **Modell (`ISFunction`):** Definiert rein deklarativ `StateDimension` und `ComputeDerivatives(t, x, u)` – ohne jede WPF- oder Grafikabhängigkeit.
- **Solver (`RungeKutta4Solver`):** Kapselt das Lösungsverfahren über `Step(system, t, x, u, h)` (austauschbar mit Euler oder Heun).
- **UI / Renderer:** Liest Zustände nur passiv aus und darf die Physikschleife niemals blockieren.

</div>
<div class="two">

```csharp
public interface ISFunction {
    int StateDimension { get; }
    double[] ComputeDerivatives(
        double t, double[] x, double[] u);
}

public static class RungeKutta4Solver {
    public static double[] Step(
        ISFunction system, double t,
        double[] x, double[] u, double h)
        => /* k1..k4 unabhängig vom Modell */;
}
```

</div>
</div>

> **Merksatz:** Das Modell kennt weder Zeitschritt noch Fenster – so bleibt der Rechenkern 100 % testbar und portabel.

---

### Numerische Fallstricke: IEEE-754 Gleitkomma-Präzision

Numerische Simulationen basieren auf Gleitkommaarithmetik nach Institute of Electrical and Electronics Engineers (IEEE) 754:

<div class="columns top">
<div class="two">

**1. `float` vs. `double` (64-Bit)**
- `float` bietet nur ca. 7 Dezimalstellen Präzision $\implies$ stets `double` verwenden!
- `double` (15–17 Stellen) verhindert schleichende Rundungsfehler.

**2. Zeitdrift durch Akkumulation**
- Statt $t = t + \Delta t$ einen ganzzahligen Zähler nutzen:
$$ t_k = t_0 + k \cdot \Delta t \quad (k \in \mathbb{N}_0) $$

</div>
<div class="two">

**3. Auslöschung (Catastrophic Cancellation)**
- Subtraktion fast gleicher Zahlen ($x - y$ mit $x \approx y$) vernichtet Mantissenstellen $\implies$ Formeln vorab umformen.

**4. Division durch Null bei Kontakten**
- Kräfte wie $F \propto 1/r^2$ mit $\epsilon \ll r_{\text{char}}$ regularisieren:
$$ r_{\text{reg}} = \sqrt{r^2 + \epsilon^2} $$

</div>
</div>

---

### Steifigkeit (Stiffness) & Stabilitätsgrenzen

<div class="columns top">
<div class="two">

Ein DGL-System heißt **steif**, wenn extrem schnelle und langsame Zeitskalen koppeln:

- Explizite Solver (Euler, RK4) werden durch die schnellste Eigenkreisfrequenz $\omega_{\max}$ begrenzt ($\Delta t < 2 / \omega_{\max}$).
- **Faustregel:** $\Delta t \le T_{\min} / 10$ bezogen auf die kleinste Zeitkonstante $T_{\min}$.
- **Industrie-Lösung:** Implizite Verfahren wie die Backward Differentiation Formula (BDF).

</div>
<div class="three">

![](./Diagramme/Numerische_Divergenz_vs_Stabil.svg)

</div>
</div>

---

### Multithreading: Trennung von Physik & Rendering

<div class="columns top">
<div class="two">

- **Physik-Thread ($1000\,\text{Hz}$, $\Delta t = 1\,\text{ms}$):** Führt `Solver.Step()` mit festem Zeitschritt aus und nutzt `Parallel.For` für große Vektoren.
- **Snapshot / Double-Buffer:** Übergibt den Zustand $\mathbf{x}_k$ thread-sicher ohne Sperren der Integrationsschleife.
- **UI-Thread (WPF Dispatcher, $60\,\text{FPS}$):** Zeichnet auf `Canvas` / Plot mit Frame Skipping – die GUI friert nie ein.
- **Entkopplung:** UI bleibt stets flüssig.

</div>
<div class="two">

![](./Diagramme/Thread_Architektur_Simulation.svg)

</div>
</div>

> **Merksatz:** Physik- und UI-Thread kommunizieren ausschließlich über sperrfreie Zustandskopien.

---

### Profiling: Messen statt Raten & GC-Vermeidung

<div class="columns top">
<div class="two">

- Laufzeiten exakt mit `Stopwatch` (`sw`) und Profiler messen statt raten.
- **Garbage Collector (GC) entlasten:** Vektor-Arrays wie `k1` und `k2` der Größe `dim` **vor** der Schleife allokieren.
- Jede `new double[dim]`-Allokation im Loop verursacht Stop-the-World-Pausen und zerstört die Echtzeitfähigkeit.
- Für kleine temporäre Puffer `Span<double>` oder `stackalloc` nutzen.

</div>
<div class="two">

```csharp
// Schlecht: GC-Stress in jeder Iteration
while (simulating) {
    var k1 = new double[dim];
    FillDerivatives(t, x, u, k1);
}

// Exzellent: 0 Allokationen im Loop
var sw = Stopwatch.StartNew();
var k1 = new double[dim];
var k2 = new double[dim];
while (simulating) {
    FillDerivatives(t, x, u, k1);
    // k1, k2 direkt wiederverwenden
}
```

</div>
</div>

> **Merksatz:** Im heißen Simulations-Loop sind Speicherallokationen tabu – alle Arbeitsvektoren vorab anlegen!

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## 11.4: Digitaler Zwilling in der Praxis *(Ausblick Master & Industrie)*

Dieser Abschnitt umfasst die folgenden Inhalte:

- Vom Digitalen Modell zum Digitalen Zwilling
- Co-Simulation mit dem Standard FMI / FMU
- Virtuelle Inbetriebnahme (VIBN) & Hardware-in-the-Loop (HiL)
- Surrogatmodelle & Physics-Informed Neural Networks (PINNs)

---

### Der Weg zum Digitalen Zwilling

<div class="columns top">
<div class="two">

Drei Reifegrade verbinden Simulation und reale Anlage:

1. **Digitales Modell:** Reine Offline-Simulation ohne automatisierten Datenfluss.
2. **Digitaler Schatten:** Einweg-Datenfluss von realen Messgrößen $y_{\text{real}}(t)$ in das Modell (Monitoring).
3. **Digitaler Zwilling:** Bidirektionaler Regelkreis (*Closed Loop*) – das kalibrierte Modell optimiert Sollwerte $u_{\text{opt}}(t)$ und steuert die Anlage aktiv nach.

</div>
<div class="two">

![](./Diagramme/Kopplung_Realsystem_DigitalerZwilling.svg)

</div>
</div>

> **Merksatz:** Erst die automatisierte Rückführung optimierter Stellgrößen macht aus dem Schatten einen echten Zwilling.

---

### Co-Simulation mit FMI / FMU *(Deep Dive / Ausblick)*

<div class="columns top">
<div class="two">

- **FMI (Functional Mock-up Interface)** koppelt CAD, Modelica, Simulink und C# werkzeugunabhängig.
- Eine **Functional Mock-up Unit (FMU)** bündelt C-Binaries und XML-Metadaten im Archiv (ZIP).
- **Model Exchange (ME):** Master integriert zentral.
- **Co-Simulation (CS):** Jede FMU nutzt ihren eigenen Solver (z. B. RK4 vs. BDF) und tauscht Ein-/Ausgänge ($u_1, y_1, u_2, y_2, u_3, y_3$) im Takt $H_{\text{comm}}$ über `doStep(t_k, H_comm)` aus.

</div>
<div class="three">

![](./Diagramme/FMI_CoSimulation_Architektur.svg)

</div>
</div>

---

### Virtuelle Inbetriebnahme (VIBN) & HiL *(Deep Dive / Ausblick)*

Steuerungssoftware wird schrittweise gegen das virtuelle Anlagenmodell abgesichert:

<div class="columns top">
<div class="two">

- **Model-in-the-Loop (MiL):** Regler und Anlage gemeinsam in der Simulation.
- **Software-in-the-Loop (SiL):** Kompilierter SPS-Code auf einer Soft-SPS (z. B. Siemens Totally Integrated Automation (TIA) Portal).
- **Hardware-in-the-Loop (HiL):** Reale SPS über Feldbus (EtherCAT / PROFINET) im $1\,\text{ms}$-Takt am Echtzeitrechner – gefahrlose Abnahme inkl. Not-Aus-Tests von $u(t)$ und $y(t)$.

</div>
<div class="two">

![](./Diagramme/VIBN_Systemarchitektur.svg)

</div>
</div>

> **Merksatz:** Fehler werden im Labor per Simulation entdeckt, bevor sie reale Hardware beschädigen oder Anlagen stilllegen.

---

### KI-Surrogatmodelle & PINNs *(Deep Dive / Ausblick)*

Wenn 3D-FEM oder CFD Stunden dauern, schließen Methoden der Künstlichen Intelligenz (KI) die Echtzeitlücke:

<div class="columns top">
<div class="two">

**Surrogatmodelle (ROM)**
- Ein neuronales Netz – z. B. ein Multilayer Perceptron (MLP) oder Long Short-Term Memory (LSTM) – lernt aus Offline-Simulationen.
- Berechnet Antworten in **Mikrosekunden** und ermöglicht Model Predictive Control (MPC) auf Edge-Controllern.
- **Grenze:** Riskant außerhalb der Trainingsdaten.

</div>
<div class="two">

**Physics-Informed Neural Networks (PINNs)**
- Klassische KI-Modelle ignorieren als Black Box oft physikalische Grenzen.
- PINNs betten Differentialgleichungen direkt in die Verlustfunktion ein und wahren so Energie-, Impuls- und Massenerhaltung.
- **Dateneffizienz:** Weniger Trainingsdaten nötig, da bekannte Naturgesetze vorgegeben sind.

</div>
</div>

> **Merksatz:** KI ersetzt die Physik nicht – sie beschleunigt teure Solver für den Echtzeiteinsatz.

---

![bg](./Illustrationen/Abschnitt_5.jpg)

## 11.5: Semesterrückblick, Portfolio-Synthese & Feedback

Dieser Abschnitt umfasst die folgenden Inhalte:

- Qualitätsmaßstäbe für Simulationsprojekte
- Validierungsstufen & Vermeidung des Teufelskreises
- Ihr 10-teiliges C#-Simulations-Portfolio
- Transparente Leistungsbeurteilung & industrieller Ausblick

---

### Qualitätsmaßstäbe für Ihr Code-Portfolio

Für Ihr Semester-Portfolio, F&E-Projekte und Ihre Bachelorarbeit gelten vier zentrale Maßstäbe:

<div class="columns top">
<div class="two">

**1. Mathematische Herleitung**
- Systemgrenzen, Zustandsvektor $\mathbf{x}$ und Eingänge $\mathbf{u}(t)$ zuerst auf Papier klären.
- Einheiten- und Dimensionskonsistenz aller Gleichungen vorab prüfen.

**2. Software-Architektur**
- Strikte Trennung von `Model`, `Solver` und `UI` ohne globale Zustandsvariablen.

</div>
<div class="two">

**3. Numerische Robustheit**
- Konvergenzprüfung über kleineres $\Delta t$, Zero-Crossing bei Kontakten und Regularisierung.
- Deterministische Ergebnisse durch feste Zeitschritte und Unit-Tests absichern.

**4. Visuelle Aussagekraft**
- Kombination aus Animation (`Canvas` / `SharpGL`) und `ScottPlot`-Zeitverläufen mit Einheiten.

</div>
</div>

> **Merksatz:** Saubere Architektur und physikalische Plausibilität sind wichtiger als reine Feature-Fülle.

---

### Validierung & der Teufelskreis der Instabilität

<div class="columns top">
<div class="two">

**Drei Validierungsstufen:**
1. **Erhaltungssätze:** Bleibt $E_{\text{ges}} = E_{\text{kin}} + E_{\text{pot}}$ konstant?
2. **Grenzfallanalyse:** Plausibilität für $m \to 0$ oder $\mu = 0$.
3. **Analytischer Abgleich:** $\|x_{\text{num}}(t) - x_{\text{analytisch}}(t)\|$ gegen exakte Lösung prüfen.

**Ausweg:** $\Delta t \le T_{\min}/10$ halten, 0 Loop-Allokationen und Threads sauber trennen!

</div>
<div class="two">

![](./Diagramme/Teufelskreis_Numerische_Instabilitaet.svg)

</div>
</div>

> **Merksatz:** Numerische Instabilität ist kein Hardware-Problem – sie erfordert Konvergenzprüfung und Zeitschritt-Reserve.

---

### Ihr C#-Simulations-Portfolio: 10 Meilensteine

Über das Semester hinweg haben Sie eine vollständige mechatronische Simulations-Toolbox aufgebaut:

<div class="columns top">
<div class="two">

**Grundlagen & Visualisierung:**
- **T01:** Kinematik, DGL & Expliziter Euler
- **T02:** 2D-Wärmeleitung (`WriteableBitmap`)
- **T03:** 2D-Vektorgrafik (`WPF Canvas`)
- **T04:** High-Speed Telemetrie (`ScottPlot 5`)
- **T05:** 3D-Computergrafik (`SharpGL`)

</div>
<div class="two">

**Numerik, Statik & Dynamik:**
- **T06:** Multithreading & Speedup (`Parallel.For`)
- **T07:** FEM-Fachwerke & Cholesky (`Math.NET`)
- **T08:** S-Functions, RK4 & PID Anti-Windup
- **T09:** Diskrete Simulation (DES) & Little's Gesetz
- **T10:** Hybride Systeme & Zero-Crossing Bisektion

</div>
</div>

- **Durchgängige Architektur:** Alle 10 Projekte folgen demselben Prinzip aus Modell, Solver und Visualisierung.

> **Portfolio-Fazit:** Sie beherrschen die gesamte Kette vom mathematischen Modell über die numerische Lösung bis zur echtzeitfähigen Visualisierung!

---

### Semesterabschluss & Leistungsbeurteilung

<div class="columns top">
<div class="two">

- **Säule 1 – Theorie (40 %):** 4 summative Moodle-Quizzes à 10 % (`Q1` in T03, `Q2` in T05, `Q3` in T08, `Q4` in T10).
- **Säule 2 – Praxis (60 %):** 10 Hausübungen à 4 % (Stufe 1 + 2, MSTests) plus 20 % Live-Showcase & Code-Defense.
- **Bestehenskriterium:** Gesamtnote $\ge 50\,\%$ sowie $\ge 50\,\%$ in Quiz, Hausübungen und Showcase!
- **Notenschlüssel:** Ab $50{,}0\,\%$ Bestanden, ab $90{,}0\,\%$ Sehr Gut (1) – transparente Bewertung ab Tag 1.

</div>
<div class="two">

![](./Diagramme/Leistungsbeurteilung_Saeulen.svg)

</div>
</div>

> **Merksatz:** Kontinuierliche wöchentliche Praxis ersetzt den klassischen Prüfungsstress am Semesterende.

---

### Feedback, Reflexion & Industrieller Ausblick

Mit dem Kursabschluss beginnt der Transfer Ihrer Simulationskompetenz in Forschung und Industrie:

<div class="columns top">
<div class="two">

**Reflexion & Peer-Feedback**
- **Konstruktive Kritik:** Stärken und Ausbaupotenziale der eigenen Architektur reflektieren.
- **Fehlerkultur:** Aus numerischer Divergenz und Unit-Tests systematisch lernen.
- **Evaluation:** Rückmeldung zur Weiterentwicklung der Lehrveranstaltung.

</div>
<div class="two">

**Ausblick auf Praxis & Forschung**
- **Virtuelle Inbetriebnahme:** HiL & SPS-Kopplung vor dem realen Anlagenbau.
- **Industrie 4.0:** Echtzeit-Zwillinge über Open Platform Communications (OPC) Unified Architecture (UA).
- **Abschlussarbeiten:** Angewandte F&E-Themen am Campus Wels.

</div>
</div>

> **Ihr Wettbewerbsvorteil:** Sie verbinden Mechatronik, Physik, numerische Mathematik und performantes C# (.NET 8)!

---

<!-- _class: summary -->

### Zusammenfassung: Ihr Werkzeugkasten als Ingenieur (1/2)

Der durchgängige, iterative Weg von der physikalischen Problemstellung bis zum validierten Digitalen Zwilling:

![](./Diagramme/Simulationsprozess_Synthese.svg)

- **Systemsimulation ist die Schlüsseltechnologie** moderner Mechatronik und Automatisierungstechnik – für gefahrloses Testen, frühe Optimierung und fehlerfreie Inbetriebnahme!

---

<!-- _class: summary -->

### Zusammenfassung: Ihr Werkzeugkasten als Ingenieur (2/2)

Sie beherrschen nun das vollständige Handwerkszeug moderner Systemsimulation:

<div class="columns top">
<div class="two">

**1. Modelle verstehen & formulieren**
- Übersetzung realer Problemstellungen in statische, kontinuierliche, diskrete oder hybride Formalismen.
- Zweckmäßige Abstraktion ohne Over-Engineering.

**2. Algorithmen & Numerik beherrschen**
- Treffsichere Wahl von Lösern (Cholesky, RK4, DES, Zero-Crossing) inkl. Stabilitätskontrolle.

</div>
<div class="two">

**3. Professionelle Software bauen**
- Strikte Entkopplung von `Model`, `Solver` und `UI` bei allokationsfreien Schleifen.
- Getrennte Zyklen: Physik ($1000\,\text{Hz}$) und Rendering ($60\,\text{FPS}$).
- Aussagekräftige 2D/3D-Visualisierung sowie Standards für Co-Simulation (FMI) und Digitale Zwillinge.
- Verifikation durch Unit-Tests und Energie-Checks.

</div>
</div>

> **Merksatz:** Ihr Werkzeugkasten reicht von der DGL bis zum Digitalen Zwilling!

---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Viel Erfolg!

> *"Die Simulation ist die Kunst, die Konsequenzen von Entscheidungen zu erforschen, bevor diese in der Realität teure oder fatale Fehler verursachen."*

Viel Erfolg bei Ihren zukünftigen Simulations- und Automatisierungsprojekten sowie Ihrer Bachelorarbeit!
