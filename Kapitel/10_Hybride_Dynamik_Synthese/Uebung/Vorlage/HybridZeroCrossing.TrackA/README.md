# Termin 10 – Track A: Pneumatischer Taktvorschub mit Bisektion & SPS-Abtasttakt

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling, B.Sc. Automatisierungstechnik, FH OÖ Campus Wels  
**Technologie:** C# 12 / .NET 8, WPF Canvas, ScottPlot 5, MSTest

Ein Pneumatikzylinder fährt im Takt gegen harte Anschläge und wird von einer SPS-Schrittkette gesteuert. Kolbenbewegung und Kammerdrücke laufen kontinuierlich. Die Anschlagstöße werden als Zero-Crossing per Bisektion exakt getroffen. Die SPS arbeitet in einem festen 10-ms-Takt und sieht nur die per Zero-Order Hold abgetasteten Endschalter.

**Kurzfassung**
* **Stufe 1:** Die Bisektion trifft den Boden mit 0,00 mm Penetration und $E^+/E^- = 0{,}6400 = e^2$. Der naive Festschritt penetriert 83,8 mm. Die Takt-Klemmung senkt den Taktfehler von 14,00 ms auf 0,00 ms.
* **Track A:** Jeder Anschlagstoß hat $E^+/E^- = 0{,}0900 = e^2$. Die Anschläge werden nie überschritten, auch nicht bei 5-fachem Druck mit über 20 m/s. Die SPS trifft jeden 10-ms-Takt mit 0,000 ms Fehler und schaltet nach genau 200 ms Verweilzeit.

---

## 1. Aufbau und Bedienung

```
Vorlage/
├── HybridZeroCrossing/                 Stufe 1 (Aufgaben 1.1–1.3)
├── HybridZeroCrossing.Tests/           Stufe 1 (Aufgabe 1.4)
├── HybridZeroCrossing.TrackA/          Track A
│   ├── Hybrid/      HybridSolver (RK4, Bisektion, Zeitschritt-Teilung)
│   ├── Models/      PneumaticCylinderModel, CylinderParameters
│   ├── Plc/         PlcStepChain
│   ├── Simulation/  CylinderSimulation (Takt-Klemmung, ZOH), SimulationRunner (eigener Thread)
│   └── docs/        aus der App gespeicherte Plots
└── HybridZeroCrossing.TrackA.Tests/    Track A
```

Start: `HybridZeroCrossing.TrackA` als Startprojekt (für Stufe 1 `HybridZeroCrossing`). Tests über den Test-Explorer oder `dotnet test` im Ordner `Vorlage`.

Bedienung von Track A:
* Links oben steht die Anlage im Canvas (Kammerfarbe nach Druck, Endschalter S0/S1) mit dem SPS-Zustand, darunter das Phasenportrait. Rechts sind Kolbenposition (kontinuierlich und ZOH) und Kammerdrücke zu sehen.
* *Zeitlupe* bremst die Anzeige, z. B. um das Prellen am Anschlag zu sehen.
* *Versorgungsdruck* 1× (6 bar) oder 5× (30 bar, Stresstest). Ein Wechsel startet die Simulation neu.
* *SPS-Takt klemmen* schaltet die Takt-Klemmung zum Vergleich ab. Das wirkt sofort.
* *PNG speichern* legt die drei Plots in `docs/` ab.

---

## 2. Stufe 1 – Basisaufgabe

| Aufgabe | Umsetzung |
|---|---|
| 1.1 | `BisectionRootFinder.FindRoot`: Vorzeichenwechsel-Bisektion auf $\alpha \in [0,1]$ bis $\alpha_\text{right} - \alpha_\text{left} \le$ `tol` oder $\lvert z \rvert < 10^{-12}$. `StepWithBisection` integriert danach den Restschritt $(1-\alpha^*)\,h$. |
| 1.2 | `StepWithDiscreteSampleTime`: `timeStep = Math.Min(dt, NextSampleTime - t)`, hybrider Teilschritt, bei Takttreffer `ZeroOrderHold`, `SampleCount++`, `NextSampleTime += SamplePeriod`, dann Restschritt `dt - timeStep`. |
| 1.3 | `UpdatePlot`: zusätzlich $10\cdot y(t)$ (DodgerBlue) und $10\cdot y_\text{ZOH}(t)$ (ForestGreen). |
| 1.4 | Assertions in den drei vorbereiteten Tests einkommentiert, 5/5 bestanden. |

Kontrollwerte ($h_0 = 5$ m, $R = 0{,}1$ m, $g = 9{,}81$ m/s², $e = 0{,}8$):

$$E_0 = m g (h_0 - R) = 48{,}07\ \text{J}, \qquad t_0 = \sqrt{\frac{2 (h_0 - R)}{g}} \approx 0{,}9995\ \text{s}, \qquad \frac{E^+}{E^-} = e^2 = 0{,}64$$

Quantitativer Vergleich (Werte aus der Statusleiste):

| | Bisektion + Taktkopplung | Bisektion ohne Klemmung | Naiver Festschritt ($h = 0{,}048$ s) |
|---|---:|---:|---:|
| Max. Penetration | 0,00 mm | 0,00 mm | 83,8 mm (1. Stoß) |
| $E^+/E^-$ | 0,6400 | 0,6400 | 0,6509 (1. Stoß) |
| ZOH-Takte bis 0,16 s | 3 | 3 | – |
| Taktfehler | 0,00 ms | 14,00 ms | – |

* **Festschritt gegen Bisektion.** Der naive Festschritt erkennt den Kontakt erst, wenn der Ball schon im Boden steckt, und kehrt die Geschwindigkeit dort um. Deshalb stimmen Kontaktort und Energieverhältnis nicht. Die Bisektion setzt den Stoß genau auf $y = R$.
* **Ungeklemmt gegen geklemmt.** Ohne Klemmung wird erst am Ende des 16-ms-Schritts abgetastet, also bis zu 14 ms zu spät. Die grüne ZOH-Kurve springt dann unregelmäßig nach 48 oder 64 ms. Mit `Math.Min` endet ein Teilschritt genau auf $k \cdot 50$ ms, und die Stufen sind gleichmäßig.

---

## 3. Track A – Umsetzung

**Pneumatik-Modell (A.1).** Zustand $\mathbf x = [x,\ v,\ p_1,\ p_2]^\top$ mit $m = 2{,}5$ kg, $A_1 = 2\cdot10^{-3}$ m², $A_2 = 1{,}8\cdot10^{-3}$ m², $L = 0{,}3$ m, $p_0 = 6$ bar, $p_\text{amb} = 1$ bar, $\tau = 0{,}05$ s, $d = 20$ Ns/m, $F_\text{Coulomb} = 40$ N:

$$\dot p_i = \frac{p_{\text{soll},i} - p_i}{\tau}, \qquad m\ddot x = p_1 A_1 - p_2 A_2 - d\,\dot x - F_\text{Coulomb}\operatorname{sign}(\dot x)$$

Ventil *Ausfahren*: $p_{\text{soll},1} = p_0$, $p_{\text{soll},2} = p_\text{amb}$. Ventil *Einfahren*: umgekehrt. Integriert wird mit RK4.

**Anschläge und Bisektion (A.2).** Zero-Crossing-Funktionen:

$$z_\text{links}(x) = x - x_\min, \qquad z_\text{rechts}(x) = x_\max - x$$

`HybridSolver.Step` macht zuerst einen Probeschritt. Bei $z_k > 0,\ z_{k+1} \le 0$ sucht die Bisektion $\alpha^* \in [0,1]$ bis $\lvert z \rvert < 10^{-6}$ m. Dann wird der Schritt geteilt:

$$\alpha^*\Delta t \;\rightarrow\; v^+ = -e\,v^- \ (e = 0{,}30) \;\rightarrow\; (1-\alpha^*)\,\Delta t$$

Wird ein Rückprall kürzer als ein Schritt oder gilt $\lvert v^- \rvert < 0{,}015$ m/s, geht der Kolben in Haftung. Sonst bleibt die Simulation in endlosen Mikrostößen hängen. Er löst sich wieder, wenn die Druckkraft vom Anschlag weg $F_\text{Haft} = 80$ N erreicht. Auch das ist eine Zero-Crossing-Funktion mit Bisektion.

**SPS-Abtasttakt (A.3).** Jeder Solver-Schritt ($dt = 3$ ms) wird mit `Math.Min(dt, NextSampleTime - t)` auf den SPS-Takt $T_\text{SPS} = 10$ ms geklemmt. Am Takt übernimmt der Zero-Order Hold $S_0 = (x \le 1\ \text{mm})$, $S_1 = (x \ge L - 1\ \text{mm})$ und $x_\text{ZOH}$.

**Schrittkette (A.4).** Die SPS arbeitet nur mit den ZOH-Werten:

| Schritt | Aktion | Weiter bei |
|---|---|---|
| 0 Grundstellung | Ventil *Einfahren* | $S_0$ |
| 1 Verweilen hinten | Timer | 200 ms (20 Takte) → Ventil *Ausfahren* |
| 2 Ausfahren | – | $S_1$ |
| 3 Verweilen vorne | Timer | 200 ms (20 Takte) → Ventil *Einfahren* |
| 4 Einfahren | – | $S_0$ → Schritt 1 |

---

## 4. Ergebnisse

![Position](docs/ui_position.png)

Der Kolben fährt in etwa 0,1 s aus, prellt am Anschlag und bleibt dann in Haftung. Die ZOH-Kurve (grün) ändert sich nur im 10-ms-Raster.

![Kammerdrücke](docs/ui_druecke.png)

Nach jedem Ventilwechsel laufen $p_1$ und $p_2$ mit $\tau = 50$ ms gegenläufig zwischen 1 und 6 bar.

![Phasenportrait](docs/ui_phasenportrait.png)

**Phasenportrait und Energieanalyse.** Die großen Bögen sind die Fahrten mit etwa ±10 m/s. An den Anschlägen ($x = 0$ und $x = 300$ mm) springt die Geschwindigkeit von $v^-$ (orange) auf $v^+ = -e\,v^-$ (türkis). Für die kinetische Energie beim Stoß gilt:

$$\frac{E^+}{E^-} = \frac{\tfrac12 m (v^+)^2}{\tfrac12 m (v^-)^2} = e^2 = 0{,}09$$

Die Statusleiste zeigt bei jedem Stoß $E^+/E^- = 0{,}0900$. Pro Stoß gehen also 91 % der kinetischen Energie verloren, die Pneumatik liefert sie beim nächsten Hub nach.

---

## 5. Diskussion

**Tunneling.** Bei 5-fachem Druck (30 bar) trifft der Kolben mit über 20 m/s auf. Trotzdem bleibt die Anschlag-Überschreitung bei 0 mm. Die Bisektion braucht nur einen Vorzeichenwechsel von $z$ zwischen Schrittanfang und Schrittende, die Geschwindigkeit spielt keine Rolle.

**Takt-Synchronität.** $dt = 3$ ms ist kein Teiler von $T_\text{SPS} = 10$ ms. Mit Klemmung ist der Taktfehler 0,000 ms ($< 10^{-9}$ s). Schaltet man sie ab, wird der Takt erst am nächsten Schrittende ausgeführt, und der Fehler steigt auf bis zu 2 ms. Die SPS-Logik würde dann zu Zeiten schalten, die eine echte SPS nie hätte.

**Energie.** $E^+/E^- = e^2$ gilt bei jedem Stoß, in Stufe 1 mit 0,64 und in Track A mit 0,09. Das funktioniert nur, weil der Stoß genau am Kontaktpunkt mit der dort gültigen Geschwindigkeit ausgeführt wird.

**Physik und UI.** Solver, Bisektion, Takt-Klemmung und SPS laufen im Modellcode auf einem eigenen Thread (`SimulationRunner`). Die Oberfläche liest nur die Telemetrie und zeichnet sie im Bildschirmtakt. Sie bleibt also auch bei vielen Kontakten flüssig.

---

## 6. Tests

Alle 9 Unit-Tests (5 in Stufe 1, 4 in Track A) sind in Ordnung. Die Track-A-Tests prüfen:
* die Bisektion an den Anschlägen ($\lvert z \rvert < 10^{-6}$ m, keine Überschreitung)
* $E^+/E^- = e^2$
* die exakte Takt-Klemmung bei $dt = 3$ ms
* Reihenfolge und Verweilzeit der Schrittkette

---

## 7. Vorgreif-Sperre und Modellgrenzen

* Für Termin 10 gibt es laut Aufgabenblatt keine Vorgreif-Sperre. Verwendet werden DGL-Integration, Bisektion, ein eigener Thread, WPF Canvas und ScottPlot 5.
* Mit rund 10 m/s fährt der Kolben deutlich schneller als ein realer Zylinder dieser Größe. Echte Anlagen bremsen mit Abluftdrosseln und Endlagendämpfung, die das einfache Füllmodell mit konstantem $\tau$ nicht abbildet.
