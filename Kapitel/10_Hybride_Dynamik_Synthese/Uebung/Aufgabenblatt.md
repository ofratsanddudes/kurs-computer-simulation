# Aufgabenblatt 10: Hybride Dynamik, Bisektion & Diskrete Taktkopplung

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling  
**Studiengang:** B.Sc. Automatisierungstechnik, 5. Semester  
**Institution:** Fachhochschule Oberösterreich – Campus Wels  
**Bearbeitungsform:** Zweistufige Hausübung im 2er-Team (1 Woche)

| Stufe | Richtwert | Thema / Inhalt |
| :--- | :--- | :--- |
| **Stufe 1 (Basisaufgabe)** | ca. 60 Min. | Bisektions-Wurzelsuche, Taktkopplung (`DiscreteSampleTime`/`ZeroOrderHold`) & Vergleich auf `HybridZeroCrossing.sln` |
| **Stufe 2 – Track A (Industrie)** | ca. 3–4 h *(Wahl)* | Virtuelle Inbetriebnahme (VIBN) eines pneumatischen Taktvorschubs mit SPS-Abtasttakt |
| **Stufe 2 – Track B (Simulation Game)** | ca. 3–4 h *(Wahl)* | Arcade Pinball Wizard mit 2 Bumpern, Bisektion & periodischem HUD-Abtasttakt |

> [!IMPORTANT]
> **Technische Rahmenbedingungen**
> - **Plattform & Projekt:** C# 12 / .NET 8 oder .NET 10, bereitgestellte WPF-Projektmappe (ohne zusätzliche NuGet-Pakete)
> - **Zugelassene APIs:** Gesamter Semester-Stack (`S-Functions`, Bisektion, `PriorityQueue`, TPL, `WPF Canvas`, `ScottPlot 5`)
> - **Abgrenzung:** Keine zusätzlichen NuGet-Pakete außerhalb der Projektmappe


## 1. Lernziele (Intended Learning Outcomes - ILOs)

Nach erfolgreicher Bearbeitung dieser Übungseinheit sind Sie in der Lage:
1. **Hybride Systeme modellieren:** Kontinuierliche DGL-Integration (Fluss-Phasen) und diskrete Schaltzustände (Events, Guards, Resets) in einem hybriden Automaten zu koppeln.
2. **Zero-Crossing-Funktionen aufstellen:** Mathematische Indikatorfunktionen $z(\mathbf{x}) = 0$ für geometrische Kontakte und Schaltpunkte zu formulieren und Vorzeichenwechsel ($z_k \cdot z_{k+1} \le 0$) im Integrationsschritt zuverlässig zu detektieren.
3. **Bisektions-Wurzelsuche & Zeitschritt-Teilung implementieren:** Das normierte Suchintervall $\alpha \in [0, 1]$ mittels Bisektion auf $|z| < 10^{-6}\,\text{m}$ einzugrenzen und den Zeitschritt exakt in $\Delta t_1 = \alpha^*\Delta t \to \text{Event} \to \Delta t_2 = (1-\alpha^*)\Delta t$ aufzuteilen.
4. **Diskrete Taktkopplung (`DiscreteSampleTime` & `ZeroOrderHold`) umsetzen:** Kontinuierliche DGL-Schritte über `Math.Min(dt, nextSampleTime - time)` exakt auf periodische Abtastzeitpunkte zu klemmen, sodass kein Takt übersprungen oder verjittert wird.
5. **Synthese des Digitalen Zwillings:** Mechatronische Aktoren, Schaltkontakte, diskrete Taktgeber und interaktive Visualisierungen nach der *Goldenen Regel der Simulationsarchitektur* zu einem Gesamtsystem zusammenzuführen.


## 2. Mathematische Grundlagen

### 2.1 Hybrider Automat & Zero-Crossing

Ein hybrides dynamisches System wechselt zwischen kontinuierlichen Zustandsräumen $\dot{\mathbf{x}} = \mathbf{f}_m(\mathbf{x}, \mathbf{u})$ über diskrete Umschaltbedingungen (Guards). Eine Schaltbedingung wird als Nullstelle einer stetigen **Zero-Crossing-Funktion** formuliert:

$$z(\mathbf{x}) = 0$$

Findet in einem Zeitschritt $[t_k, t_{k+1}]$ mit Schrittweite $\Delta t$ ein Vorzeichenwechsel statt:

$$\operatorname{sign}(z(\mathbf{x}_k)) \neq \operatorname{sign}(z(\mathbf{x}_{k+1})) \iff z(\mathbf{x}_k) \cdot z(\mathbf{x}_{k+1}) \le 0$$

so liegt der exakte Schaltzeitpunkt $t^* = t_k + \alpha^*\Delta t$ mit $\alpha^* \in [0, 1]$ im Intervall.

```
┌────────────────────────────────────────────────────────────────────────┐
│ ZERO-CROSSING BISEKTIONS-ALGORITHMUS (alpha* in [0, 1])                │
│                                                                        │
│   z(alpha)                                                             │
│    ▲                                                                   │
│    │     z(0) > 0                                                      │
│    │       \                                                           │
│    │────────\───────*──────────────────────────────────────> alpha     │
│    │         \   alpha* (Exakte Nullstelle z(alpha*)=0)                │
│    │          \                                                        │
│    │           \___ z(1) < 0  (Vorzeichenwechsel detektiert!)          │
│    ▼                                                                   │
│                                                                        │
│   Intervallhalbierung: alpha_mid = 0.5 * (alpha_left + alpha_right)    │
│   1. Teil-Integration: dt_1 = alpha* * dt bis Zustand x(t*)            │
│   2. Diskreten Reset ausführen: v^+ = -e * v^-                         │
│   3. Restschritt integrieren: dt_2 = (1 - alpha*) * dt ab t*           │
└────────────────────────────────────────────────────────────────────────┘
```

### 2.2 Bisektionsverfahren auf $\alpha \in [0, 1]$

1. Setze $\alpha_{\text{left}} = 0$, $\alpha_{\text{right}} = 1$, $z_{\text{left}} = z(\mathbf{x}(t_k))$.
2. Berechne $\alpha_{\text{mid}} = \frac{1}{2}(\alpha_{\text{left}} + \alpha_{\text{right}})$.
3. Integriere den Zustand von $t_k$ um $\alpha_{\text{mid}}\Delta t$ und bewerte $z_{\text{mid}} = z(\mathbf{x}(t_k + \alpha_{\text{mid}}\Delta t))$.
4. Ist $|z_{\text{mid}}| < 10^{-12}$ oder $(\alpha_{\text{right}} - \alpha_{\text{left}}) \le \text{tol}$ bzw. die maximale Iterationszahl (z. B. $60$) erreicht: Abbruch mit $\alpha^* = \alpha_{\text{mid}}$.
5. Andernfalls: Gilt $z_{\text{left}} \cdot z_{\text{mid}} \le 0$, setze $\alpha_{\text{right}} = \alpha_{\text{mid}}$, andernfalls $\alpha_{\text{left}} = \alpha_{\text{mid}}$ und $z_{\text{left}} = z_{\text{mid}}$. Wiederhole ab Schritt 2.

### 2.3 Diskrete Taktkopplung (`DiscreteSampleTime` & `ZeroOrderHold`)

Neben zustandsgesteuerten Zero-Crossings benötigen digitale Regler, SPS-Steuerungen und Telemetrie-Anzeigen eine **exakte periodische Abtastung** im festen Zeitraster $T_s$ (`nextHit = k * T_s`):

1. **Takt-Klemmung:** Bevor der kontinuierliche Solver einen Schritt $\Delta t$ ausführt, klemmt er die Schrittweite auf den nächsten Soll-Takt:
   $$\Delta t_{\text{step}} = \min(\Delta t,\; t_{\text{nextHit}} - t), \quad \Delta t_{\text{rest}} = \Delta t - \Delta t_{\text{step}}$$
2. **Hybride Integration:** Auf $\Delta t_{\text{step}}$ wird normal integriert (inkl. eventueller Zero-Crossings).
3. **Zero-Order Hold (ZOH):** Ist $|(t + \Delta t_{\text{step}}) - t_{\text{nextHit}}| < 10^{-9}$, werden die aktuellen Messwerte über `ZeroOrderHold` in den diskreten Speicher übernommen und $t_{\text{nextHit}} \mathrel{+}= T_s$ gesetzt.
4. **Restschritt:** Falls $\Delta t_{\text{rest}} > 10^{-9}$, wird die verbleibende Zeit bis zum Ende von $\Delta t$ weiterintegriert, sodass die globale Zeitschrittweite $\Delta t$ exakt erhalten bleibt.


## 3. Stufe 1: Basisaufgabe (Gemeinsames Fundament auf der C#-Vorlage, Richtwert ca. 60 Min.)

### Thema: „Bouncing Ball: Bisektions-Wurzelsuche, Taktkopplung (`DiscreteSampleTime`) & Vergleich im Plot (`HybridZeroCrossing.sln`)“

In der bereitgestellten WPF-Starter-Vorlage (`Vorlage/HybridZeroCrossing.sln`) sind das hybride Kontaktmodell (`BouncingContactModel`), der Heun-Integrator (`BisectionRootFinder.IntegrateSubstep`) sowie die gekoppelte `WPF Canvas`- und `ScottPlot.WPF`-Ansicht (`MainWindow.xaml`) vorbereitet. Starten Sie die Anwendung und bearbeiten Sie als ersten Schritt Ihrer Hausübung (Stufe 1) die folgenden **4 Basisaufgaben**:

```
┌────────────────────────────────────────────────────────────────────────┐
│ STUFE 1: BOUNCING BALL EXPERIMENT (BISEKTION + TAKTKOPPLUNG)           │
│                                                                        │
│   Start: y_0 = 5.0 m, v_0 = 0 m/s, Ballradius R = 0.1 m, e = 0.80      │
│   Zero-Crossing: z(y) = y - R = 0   |   Abtastperiode: Ts = 0.05 s     │
│                                                                        │
│   1.1 BisectionRootFinder.FindRoot(evalZ, zStart) -> alpha* in [0, 1]  │
│   1.2 StepWithDiscreteSampleTime -> Math.Min + ZeroOrderHold           │
│   1.3 ScottPlot: Vergleich Festschritt vs. Bisektion & ZOH-Kurve       │
│   1.4 HybridTests.cs: 5/5 Unit-Tests via `dotnet test` auf Grün        │
└────────────────────────────────────────────────────────────────────────┘
```

### Aufgabenstellung (auf Basis von `Vorlage/HybridZeroCrossing.sln`):
**Vorbereitung – Starter-Kit untersuchen (`Vorlage/HybridZeroCrossing.sln`):**
- Öffnen Sie die Solution `Vorlage/HybridZeroCrossing.sln` und untersuchen Sie `ZeroCrossing/BisectionRootFinder.cs`, `Models/BouncingContactModel.cs`, `MainWindow.xaml.cs` sowie die Unit-Tests in `HybridZeroCrossing.Tests/HybridTests.cs`.

1. **Aufgabe 1.1 – Bisektions-Wurzelsuche `BisectionRootFinder.FindRoot` implementieren (`BisectionRootFinder.cs`):**
   - Im Starter-Kit liefert `BisectionRootFinder.FindRoot(Func<double, double> evalZ, double zStart, ...)` nur den Platzhalter `0.5`, wodurch Stöße nicht exakt bei $z(y) = y - R = 0$ getroffen werden.
   - Öffnen Sie `ZeroCrossing/BisectionRootFinder.cs` bei `// TODO [Stufe 1 - Aufgabe 1.1]` und implementieren Sie die Vorzeichenwechsel-Bisektion auf $\alpha \in [0, 1]$ (`alphaLeft = 0.0`, `alphaRight = 1.0`, `zLeft = zStart`, Schleife über `maxIterations` bis `alphaRight - alphaLeft <= tol` oder `Math.Abs(zMid) < 1e-12`).
   - Verifizieren Sie in `BouncingContactModel.StepWithBisection`, dass nach `FindRoot` der Restschritt `(1.0 - alphaStar) * h` über `root.RemainingStep` sauber weiterintegriert wird.
   - **Selbsttest-Tipp (Golden Reference Numbers):** Bei den Standardwerten ($h_0 = 5{,}0\,\text{m}$, $R = 0{,}1\,\text{m}$, $g = 9{,}81\,\text{m/s}^2$, $e = 0{,}80$) beträgt die Anfangsenergie $E_0 = m \cdot g \cdot (h_0 - R) = 48{,}07\,\text{J}$. Nach Implementierung von `FindRoot` erreicht der erste Aufprall nach $t_0 = \sqrt{2 \cdot 4{,}9 / 9{,}81} \approx 0{,}9995\,\text{s}$ exakt $\frac{E^+}{E^-} = e^2 = 0{,}6400$ ($E_1 = 30{,}76\,\text{J}$) bei `Max. Penetr.: 0.00 mm`.
2. **Aufgabe 1.2 – Hybride Zeitschritt-Teilung & periodische Takt-Klemmung (`BouncingContactModel.cs`):**
   - Im Modus **„Bisektion + Taktkopplung (Ts = 0.05 s)“** ruft die Anwendung `StepWithDiscreteSampleTime(...)` auf. Im Starter-Kit delegiert diese Methode noch ungeklemmt auf `StepUnclampedSampling(...)`, sodass bei $\Delta t = 0{,}016\,\text{s}$ und $T_s = 0{,}05\,\text{s}$ ein Taktfehler (`Taktfehler: 14.00 ms`) auftritt.
   - Öffnen Sie `Models/BouncingContactModel.cs` bei `// TODO [Stufe 1 - Aufgabe 1.2]` in `StepWithDiscreteSampleTime(...)` und implementieren Sie:
     - Takt-Klemmung `double timeStep = Math.Min(dt, NextSampleTime - t);` (auf `>= 0.0` begrenzt) und `double dtRemaining = dt - timeStep;`,
     - Hybriden Integrationsschritt `StepWithBisection(t, x, timeStep, out bounced)`,
     - Exakte Takt-Auslösung bei `Math.Abs((t + timeStep) - NextSampleTime) < 1e-9` mit `ZeroOrderHold(DiscreteStates, xNext)`, `SampleCount++` und `NextSampleTime += SamplePeriod`,
     - Rest-Integration `if (dtRemaining > 1e-9)` ab `t + timeStep` über `StepWithBisection(...)`, damit das globale Zeitraster `dt` erhalten bleibt.
   - **Selbsttest-Tipp (Golden Reference Numbers):** Bei $\Delta t = 0{,}016\,\text{s}$ und $T_s = 0{,}05\,\text{s}$ werden innerhalb von $10$ Schritten ($t = 0{,}16\,\text{s}$) exakt `ZOH-Takte: 3` (bei $0{,}05\,\text{s}$, $0{,}10\,\text{s}$, $0{,}15\,\text{s}$) mit `Taktfehler: 0.00 ms` (`< 1e-9 s`) getroffen.
3. **Aufgabe 1.3 – Quantitativer Vergleich & ZOH-Trajektorie in `ScottPlot.WPF` (`MainWindow.xaml.cs`):**
   - Öffnen Sie `MainWindow.xaml.cs` in der Methode `UpdatePlot()` bei `// TODO [Stufe 1 - Aufgabe 1.3]`.
   - Ergänzen Sie neben der roten Energiekurve $E_{\text{tot}}(t)$ (`Colors.Crimson`) zwei weitere `Scatter`-Kurven:
     - Kontinuierliche Ballhöhe $10 \cdot y(t)$ aus `_heightLog` (`Colors.DodgerBlue`),
     - Taktgekoppelte ZOH-Abtastkurve $10 \cdot y_{\text{ZOH}}(t)$ aus `_zohHeightLog` (`Colors.ForestGreen`).
   - Führen Sie über die ComboBox einen quantitativen Vergleich durch und notieren Sie für Ihren Bericht:
     1. **Festschritt ($h = 0{,}048\,\text{s}$) vs. Bisektion:** Vergleichen Sie `Max. Penetr.` ($> 30\,\text{mm}$ vs. $0{,}00\,\text{mm}$) und das Energieverhältnis $E^+/E^-$ (verfälscht vs. exakt $0{,}6400$).
     2. **Ungeklemmte vs. taktgeklemmte Abtastung:** Vergleichen Sie `Taktfehler` ($14{,}00\,\text{ms}$ Jitter vs. $0{,}00\,\text{ms}$) und die Stufentreue der grünen ZOH-Kurve.
4. **Aufgabe 1.4 – Unit-Tests & Verifikation via `dotnet test` (`HybridZeroCrossing.Tests/HybridTests.cs`):**
   - Öffnen Sie `HybridZeroCrossing.Tests/HybridTests.cs` und prüfen Sie die beiden Basis-Tests (`TestZeroCrossingIndicatorSignChange`, `TestIntegrateSubstepFreeFallExactness`).
   - Kommentieren Sie bei `// TODO [Stufe 1 - Aufgabe 1.4]` in den drei vorbereiteten Tests (`TestBisectionImpactPrecision`, `TestEnergyRestitutionRatio`, `TestDiscreteSampleTimeExactHit`) die auskommentierten Assertions ein.
   - Führen Sie im Verzeichnis `Vorlage/` den Befehl `dotnet test` aus und verifizieren Sie, dass **alle 5 Tests** (Bisektionspräzision $< 10^{-6}\,\text{m}$, Energieverhältnis $e^2 = 0{,}6400$ und exakte Taktlandung bei $0{,}05 / 0{,}10 / 0{,}15\,\text{s}$) grün durchlaufen.

**Erwartetes Ergebnis nach Stufe 1:**  
- Im naiven Modus ($h = 0{,}048\,\text{s}$) zeigt die Statusleiste $> 30\,\text{mm}$ Bodenpenetration und ein verfälschtes Energieverhältnis, während die Bisektion $0{,}00\,\text{mm}$ Fehler und $\frac{E^+}{E^-} = 0{,}6400$ garantiert.  
- Die periodische Taktkopplung (`DiscreteSampleTime` + `ZeroOrderHold`) reduziert den `Taktfehler` von $14{,}00\,\text{ms}$ auf $0{,}00\,\text{ms}$, und `dotnet test` meldet 5/5 bestandene Tests.


## 4. Stufe 2: Vertiefungsaufgabe / Track-Ausbau (Wahlmodell: Track A ODER Track B)

> [!IMPORTANT]
> **Pick your Track (Wahlmodell – KEINE Doppelbelastung!):**  
> Wählen Sie als 2er-Team für die Hausübung **GENAU EINEN** der beiden Tracks:
> - **Track A (Industrie):** Virtuelle Inbetriebnahme (VIBN) eines pneumatischen Taktvorschubs mit SPS-Abtasttakt
> - **Track B (Simulation Game):** Arcade Pinball Wizard mit 2 aktiven Bumpern, Rechteckwänden & periodischem HUD-Abtasttakt
> 
> Beide Aufgaben basieren auf der hybriden Simulation mit Zero-Crossing-Bisektion und diskreter Taktkopplung (`DiscreteSampleTime` / `ZeroOrderHold`). Bearbeiten Sie **NUR EINEN** Track!


### Track A (Industrie): Virtuelle Inbetriebnahme (VIBN) eines pneumatischen Taktvorschubs mit SPS-Abtasttakt

#### Industrieller Kontext:
In automatisierten Fertigungslinien schieben pneumatische Zylinder Werkstücke getaktet gegen feste Anschläge. Bei der virtuellen Inbetriebnahme (VIBN) muss das Zusammenspiel aus nichtlinearer Zylinderkammer-Thermodynamik, harter metallischer Anschlagskollision und periodisch abgetasteten SPS-Endschaltern realitätsgetreu vorab validiert werden.

```
┌────────────────────────────────────────────────────────────────────────┐
│ TRACK A: PNEUMATISCHER ZYLINDER MIT ANSCHLAG & SPS-TAKTAUFGABE         │
│                                                                        │
│   Ventil A/B ──> Druckkammer 1 [ p1 ]      Druckkammer 2 [ p2 ]        │
│                  ───────────────[ KOLBEN m ]──────────────────         │
│                                       │                                │
│   Endschalter S0 (x = 0)              └───> fährt gegen Anschlag x_max │
│                                             Zero-Crossing z(x)=x_max-x │
│   SPS-Abtasttakt (DiscreteSampleTime, Ts = 10 ms):                     │
│     ZOH liest S0/S1 -> bei S1: Warte 200 ms, schalte 5/2-Ventil um     │
└────────────────────────────────────────────────────────────────────────┘
```

#### Aufgabenstellung Track A:

1. **Arbeitspaket A.1 – Pneumatik-Modell (Kontinuierlicher Fluss):**
   - Kolbenmasse $m = 2{,}5\,\text{kg}$, Kolbenfläche $A_1 = 2 \times 10^{-3}\,\text{m}^2$, $A_2 = 1{,}8 \times 10^{-3}\,\text{m}^2$, Hub $L = 0{,}3\,\text{m}$ ($x \in [0, L]$).
   - Druckaufbau in den Kammern (Füllmodell mit Versorgungsdruck $p_0 = 6 \times 10^5\,\text{Pa}$, Umgebungsdruck $p_{\text{amb}} = 10^5\,\text{Pa}$ und Zeitkonstante $\tau = 0{,}05\,\text{s}$):
     $$\dot{p}_1 = \frac{p_{\text{soll}, 1} - p_1}{\tau}, \quad \dot{p}_2 = \frac{p_{\text{soll}, 2} - p_2}{\tau}$$
   - Bewegungsgleichung bei freier Fahrt (viskose Dämpfung $d = 20\,\text{N}\cdot\text{s/m}$, Gleitreibung $F_{\text{Coulomb}} = 40\,\text{N}$):
     $$m \ddot{x} = p_1 A_1 - p_2 A_2 - d \cdot \dot{x} - F_{\text{Coulomb}} \cdot \operatorname{sign}(\dot{x})$$
2. **Arbeitspaket A.2 – Hybride Anschlagmechanik & Bisektion:**
   - Mechanische Anschläge bei $x_{\min} = 0$ und $x_{\max} = 0{,}3\,\text{m}$.
   - Zero-Crossing-Funktionen:
     $$z_{\text{links}}(x) = x - x_{\min}, \quad z_{\text{rechts}}(x) = x_{\max} - x$$
   - Bei Vorzeichenwechsel: Bisektionssuche nach $\alpha^* \in [0, 1]$ bis $|z| < 10^{-6}\,\text{m}$ und saubere Zeitschritt-Teilung ($\alpha^*\Delta t \to \text{Stoß} \to (1-\alpha^*)\Delta t$).
   - Anschlagstoß mit Restitutionskoeffizient $e = 0{,}30$.
3. **Arbeitspaket A.3 – Periodischer SPS-Abtasttakt (`DiscreteSampleTime` & `ZeroOrderHold`):**
   - Koppeln Sie den kontinuierlichen Solver über `Math.Min(dt, nextSampleTime - t)` exakt an einen periodischen SPS-Zyklus mit $T_{\text{SPS}} = 10\,\text{ms}$ (`0.01 s`).
   - Übernehmen Sie zu jedem SPS-Takt die Endschaltersignale $S_0$ ($x \le 0{,}001\,\text{m}$) und $S_1$ ($x \ge x_{\max} - 0{,}001\,\text{m}$) sowie die gemessene Position $x_{\text{ZOH}}$ über `ZeroOrderHold`.
4. **Arbeitspaket A.4 – SPS-Schrittkette & Visualisierung:**
   - Modellieren Sie die SPS-Schrittkette rein auf Basis der ZOH-abgetasteten Signale:
     - Sobald $S_1$ aktiv ist, startet der SPS-Timer ($200\,\text{ms}$ Verweilzeit, d. h. $20$ SPS-Takte) und schaltet danach das 5/2-Wegeventil um (Kammer 2 belüften, Kammer 1 entlüften).
     - Nach Rückkehr zu $S_0$ verweilt die SPS erneut $200\,\text{ms}$ und startet den nächsten Zyklus.
   - Visualisieren Sie Kolbenposition, Kammerdrücke ($p_1, p_2$) und die ZOH-getakteten SPS-Zustände in `WPF Canvas` und `ScottPlot 5`.


### Track B (Simulation Game): Arcade Pinball Wizard mit 2 Bumpern, Bisektion & periodischem HUD-Abtasttakt

#### Game-Kontext:
Ein klassischer Flipperautomat lebt von rasanter Kugelmechanik. Trifft die Metallkugel mit hoher Geschwindigkeit auf federnde Bumper, erhält sie einen energetischen Kick. Ohne exakte Bisektion durchdringt die Kugel bei hohen Geschwindigkeiten die Wände oder Bumper (Tunneling), und ohne saubere Taktkopplung springen Punktezähler und Telemetrie unregelmäßig.

```
┌────────────────────────────────────────────────────────────────────────┐
│ TRACK B: PINBALL ARCHITEKTUR (2 BUMPER, WÄNDE & HUD-TAKTKOPPLUNG)      │
│                                                                        │
│   Geneigtes Spielfeld (alpha = 6.5°, g_eff = g * sin(alpha))           │
│                                                                        │
│   ┌──────────────────────────────────────────────────────────────┐     │
│   │                                                              │     │
│   │       ( BUMPER 1 )                   ( BUMPER 2 )            │     │
│   │       Radius R_B                     Radius R_B              │     │
│   │       Kick: e = 1.20                 Kick: e = 1.20          │     │
│   │                                                              │     │
│   │                   O  Kugel (m, R)                            │     │
│   │                    \                                         │     │
│   │                     v                                        │     │
│   │                                                              │     │
│   │   ───────────[ Unterer Rand + Auto-Launch + HUD-ZOH ]────────│     │
│   └──────────────────────────────────────────────────────────────┘     │
└────────────────────────────────────────────────────────────────────────┘
```

#### Aufgabenstellung Track B:

1. **Arbeitspaket B.1 – Spielfeld-Dynamik & Kugelbewegung:**
   - Spielfeldgröße $W = 0{,}60\,\text{m}$, $H = 1{,}00\,\text{m}$ mit Neigung $\alpha = 6{,}5^\circ \implies g_{\text{eff}} = 9{,}81 \cdot \sin(6{,}5^\circ) \approx 1{,}11\,\text{m/s}^2$ entlang der negativen $y$-Achse.
   - Kugelzustand $\mathbf{x} = \begin{bmatrix} x & y & v_x & v_y \end{bmatrix}^\top$ mit Radius $R = 0{,}015\,\text{m}$ ($15\,\text{mm}$) und Masse $m = 0{,}08\,\text{kg}$.
2. **Arbeitspaket B.2 – Bumper- & Wand-Kollision mit Bisektion:**
   - Platzieren Sie **2 kreisförmige aktive Bumper** ($R_B = 0{,}040\,\text{m}$, Stoßzahl $e_{\text{Bumper}} = 1{,}20$) sowie die **4 rechteckigen Begrenzungswände** ($x \in [R, W-R]$, $y \in [R, H-R]$, Wand-Stoßzahl $e_{\text{Wand}} = 0{,}75$).
   - Zero-Crossing-Funktionen:
     $$z_{\text{Bumper}, i}(\mathbf{x}) = \|\mathbf{p}_{\text{Kugel}} - \mathbf{p}_{B, i}\| - (R + R_B), \quad z_{\text{Wand}}(\mathbf{x}) \ge 0$$
   - Bei Vorzeichenwechsel ($z_k > 0$ und $z_{k+1} \le 0$): Bisektion nach $\alpha^* \in [0, 1]$ auf $|z| < 10^{-6}\,\text{m}$ und Zeitschritt-Teilung ($\alpha^*\Delta t \to \text{Stoß} \to (1-\alpha^*)\Delta t$).
   - **Aktiver Bumper-Impuls ($e_{\text{Bumper}} = 1{,}20$, Kugel gewinnt Energie!):**
     $$\vec{n} = \frac{\mathbf{p}_{\text{Kugel}} - \mathbf{p}_B}{\|\mathbf{p}_{\text{Kugel}} - \mathbf{p}_B\|}, \quad v_n^- = \mathbf{v}^- \cdot \vec{n}, \quad \mathbf{v}^+ = \mathbf{v}^- - (1 + e_{\text{Bumper}}) v_n^- \vec{n}$$
3. **Arbeitspaket B.3 – Periodische ZOH-/HUD-Abtastung (`DiscreteSampleTime` & `ZeroOrderHold`):**
   - Koppeln Sie den kontinuierlichen Kugel-Solver über `Math.Min(dt, nextSampleTime - t)` exakt an einen periodischen HUD-/Telemetrie-Abtasttakt mit $T_{\text{HUD}} = 20\,\text{ms}$ (`0.02 s`).
   - Übernehmen Sie zu jedem HUD-Takt Geschwindigkeit $\|\mathbf{v}\|$, Energie $E_{\text{tot}}$ und aktuellen Punktestand über `ZeroOrderHold` in die diskrete Anzeige, sodass die Telemetrie phasenrein im festen $50\,\text{Hz}$-Takt aktualisiert wird.
4. **Arbeitspaket B.4 – Automatischer Abschuss, Punktezähler & Visualisierung:**
   - Erhöhen Sie bei jedem Bumper-Treffer den Punktestand ($+100$ Punkte).
   - Verliert die Kugel am unteren Rand ($y = R$) ihre Aufwärtsbewegung ($|v_y| < 0{,}25\,\text{m/s}$ nach dem Wandstoß), lösen Sie einen automatischen Re-Launch (bzw. manuellen Abschuss per Button/Leertaste mit leicht variiertem Abschusswinkel) aus, sodass ein kontinuierlicher Spielfluss entsteht.
   - Visualisieren Sie Spielfeld, Bumper-Treffer, Kugelbewegung in `WPF Canvas` sowie Geschwindigkeit/Energie (kontinuierlich vs. ZOH) in `ScottPlot 5`.


## 5. Akzeptanzkriterien & Bewertungsrubrik (10 Punkte)

Für die volle Punktzahl (10 Punkte) müssen folgende Kriterien erfüllt sein:

| Kriterium | Punkte | Beschreibung |
| :--- | :---: | :--- |
| **Zero-Crossing Bisektion** | 3 P. | Mathematisch exakte Formulierung von $z(\mathbf{x})$; robuste Bisektion auf $\alpha^* \in [0, 1]$ mit $|z| < 10^{-6}\,\text{m}$ und Zeitschritt-Teilung; absolutes Verhindern von Tunneling. |
| **Hybride Taktkopplung (`SampleTime`)** | 3 P. | Exakte Takt-Klemmung via `Math.Min(dt, nextSampleTime - t)` ohne übersprungene Takte (`MaxSampleTimeError < 1e-9 s`) und sauberes `ZeroOrderHold`-Update. |
| **Szenario-Funktionalität** | 2 P. | **Track A:** Vollständige SPS-Schrittkette ($T_{\text{SPS}} = 10\,\text{ms}$) mit Pneumatik-Kopplung.<br>**Track B:** 2 aktive Bumper ($e = 1{,}20$), 4 Rechteckwände ($e = 0{,}75$), automatischer Abschuss & ZOH-Punktezähler ($T_{\text{HUD}} = 20\,\text{ms}$). |
| **Visualisierung & Dokumentation** | 2 P. | Flüssiges Canvas-Rendering; ScottPlot-Telemetrie (inkl. ZOH-Kurve); sauberer Markdown-Bericht mit Phasenportrait, Energieanalyse und grüner `dotnet test`-Ausgabe. |
| **Gesamt** | **10 P.** | **100 % der Übungseinheit** |


## 6. Online-Recherche-Box

Nutzen Sie zur Vorbereitung und Vertiefung folgende Quellen:

- **Offizielle Dokumentation:**
  - [Modelica Association: Hybrid Modeling & Event Handling](https://modelica.org/specifications/)
  - [Functional Mock-up Interface (FMI) Standard (Event Handling)](https://fmi-standard.org/)
  - [MathWorks Simulink: Zero-Crossing Detection & Sample Times](https://www.mathworks.com/help/simulink/ug/types-of-sample-time.html)
- **Gezielte englische Suchbegriffe:**
  - `hybrid system simulation zero crossing bisection C#`
  - `discrete sample time zero order hold hybrid solver`
  - `elastic collision vector reflection normal impulse formula`
  - `pneumatic cylinder state space differential equation model`


## 7. Vibe-Coding Prompting-Tipps

Falls Sie KI-Assistenten verwenden, beachten Sie folgende Vorgaben zur Vermeidung typischer KI-Fehler:

> [!TIP]
> **Prompt-Vorlage 1: Bisektions-Nullstellensuche auf $\alpha \in [0, 1]$ mit Restschritt**  
> *„Schreibe eine C#-Methode `FindRoot(Func<double, double> evalZ, double zStart, double tol = 1e-10)` zur Nullstellensuche eines Zero-Crossing-Events $z(\alpha) = 0$ für $\alpha \in [0, 1]$. Verwende Vorzeichenwechsel-Bisektion mit maximal 60 Schritten. Wichtig: Der kontinuierliche Solver muss nach Lokalisierung von $\alpha^*$ den Zustand über $\alpha^*\Delta t$ integrieren, das diskrete Event (Stoß) ausführen und mit dem Restschritt $(1 - \alpha^*)\Delta t$ bis zum Ende von $\Delta t$ weiterintegrieren.“*

> [!WARNING]
> **Prompt-Vorlage 2: Takt-Klemmung (`DiscreteSampleTime`) ohne Jitter**  
> *„Implementiere in einem hybriden Solver die periodische Takt-Klemmung für eine feste Abtastperiode $T_s$. Klemme dazu die Schrittweite mit `timeStep = Math.Min(dt, nextSampleTime - t)`, führe den hybriden Schritt auf `timeStep` aus, prüfe `Math.Abs((t + timeStep) - nextSampleTime) < 1e-9` für `ZeroOrderHold` und `nextSampleTime += SamplePeriod`, und integriere anschließend den verbleibenden Restschritt `dt - timeStep`, damit das globale Zeitraster exakt synchron bleibt.“*


## 8. 🔍 Leitfragen für den Live-Showcase & Code-Defense (Säule 2b)

Beim Live-Showcase am Beamer bzw. bei der finalen Abnahme prüfen wir die vorgeführten Lösungen anhand folgender Kernfragen:

1. **Tunneling-Stresstest bei Höchstgeschwindigkeit:** Was passiert, wenn die Geschwindigkeit der Kugel bzw. der Pneumatikdruck verfünffacht wird? Schlägt die Kugel durch die Wand hindurch (Tunneling), oder fängt die Zero-Crossing-Bisektion das Event stets absolut zuverlässig ab?
2. **Takt-Synchronität unter Last:** Was passiert, wenn die Integrationsschrittweite $\Delta t$ kein ganzzahliges Vielfaches der Abtastperiode $T_s$ ist (z. B. $\Delta t = 16\,\text{ms}$, $T_s = 50\,\text{ms}$)? Driftet der SPS-/HUD-Takt, oder trifft `Math.Min(dt, nextSampleTime - t)` jeden Soll-Takt exakt auf $< 10^{-9}\,\text{s}$?
3. **Energieerhaltung beim Stoß:** Zeigt das Phasenportrait bzw. die Telemetrie vor und nach dem Stoß das exakte theoretische Verhältnis der kinetischen Energien ($\frac{E^+}{E^-} = e^2$)?
4. **Trennung von Physik und UI:** Laufen Bisektionsschleife und Taktkopplung unabhängig vom UI-Thread im Modellcode, sodass die Benutzeroberfläche auch bei vielen Kontakten flüssig bedienbar bleibt?
