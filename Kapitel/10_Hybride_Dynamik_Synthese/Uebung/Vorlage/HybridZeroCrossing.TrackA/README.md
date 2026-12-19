# Termin 10 – Track A: VIBN eines pneumatischen Taktvorschubs mit Bisektion, Zeno-Schutz und SPS-Takt

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling, B.Sc. Automatisierungstechnik, FH OÖ Campus Wels  
**Technologie:** C# 12 / .NET 8, WPF Canvas, ScottPlot 5, MSTest

Ein Pneumatikzylinder schiebt im Takt gegen einen harten Anschlag und fährt wieder zurück. Gesteuert wird er von einer SPS-Schrittkette. Der Zylinder ist ein hybrider Automat: Kammerdrücke und Kolbenbewegung laufen kontinuierlich, Anschlagstöße, Haften und Losbrechen sind diskrete Events. Diese Events werden per Bisektion exakt gefunden. Die SPS läuft in einem festen 10-ms-Takt und sieht nur die per Zero-Order Hold abgetasteten Endschalter.

**Kurzfassung**
* **Stufe 1:** Die Bisektion trifft den Boden mit Penetration 0,00 mm und $E^+/E^- = 0{,}640000$. Der naive Festschritt penetriert 83,8 mm. Mit der Takt-Klemmung sinkt der Taktfehler von 14,00 ms auf 0,00 ms. Ein zusätzlicher Zeno-Schutz legt den Ball bei $t = 8{,}98$ s ab (theoretisch $t_\infty = 8{,}995$ s), vorher zitterte er mit 1,1 mm Penetration ewig weiter.
* **Track A:** Alle 107 Stöße in 10 s haben $E^+/E^- = 0{,}090000 = e^2$, das Residuum ist $|z(t^*)| < 10^{-10}$ m, die Anschläge werden nie überschritten, auch nicht bei 5-fachem Druck (22,5 m/s). Nach 3–4 Stößen geht der Kolben in Haftung, pro Schritt gibt es höchstens 2 Events. Die SPS trifft alle 1001 Takte mit einem Fehler von $3{,}6\cdot10^{-14}$ s, die Zykluszeit ist konstant 680 ms.

---

## 1. Aufbau und Bedienung

```
Vorlage/
├── HybridZeroCrossing/                 Stufe 1 (Aufgaben 1.1–1.3 + Zeno-Schutz)
├── HybridZeroCrossing.Tests/           Stufe 1, 6 Tests (Aufgabe 1.4 + eigener Zeno-Test)
├── HybridZeroCrossing.TrackA/          Track A
│   ├── Hybrid/      IHybridModel, HybridSolver (RK4 + Bisektion + Zeitschritt-Teilung), Bisection, HybridEvent
│   ├── Models/      PneumaticCylinderModel (Automat), CylinderParameters
│   ├── Plc/         PlcStepChain (Schrittkette mit TON-Timern)
│   ├── Simulation/  CylinderSimulation (Takt-Klemmung, ZOH, Telemetrie), SimulationRunner (eigener Thread)
│   └── MainWindow   Anlage im Canvas, SPS-Anzeige, ScottPlot, Event-Protokoll, docs/ = Diagramme
└── HybridZeroCrossing.TrackA.Tests/    13 Tests
```

Start: `HybridZeroCrossing.TrackA` als Startprojekt. Tests: `dotnet test` im Ordner `Vorlage` (19 Tests).

In der Oberfläche lassen sich Zeitlupe, Versorgungsdruck (1×, 2×, 5×), Solver-Schritt (1 / 3 / 7 ms) und die Takt-Klemmung einstellen. Druck und Schritt gelten ab dem nächsten *Reset*, die Klemmung sofort. Die Physik läuft auf einem eigenen Thread (`SimulationRunner`) und rechnet der Anzeige etwa 50 ms voraus. Die Oberfläche hängt an `CompositionTarget.Rendering`, läuft also im Bildschirmtakt. Pro Frame schiebt sie die Anzeigezeit um die echte Frame-Dauer × Zeitlupe weiter und interpoliert den Zustand aus der Telemetrie. An die Plots werden nur neue Punkte angehängt, neu gezeichnet wird nur der sichtbare Tab mit 30 Hz. Das Event-Protokoll listet jeden Stoß mit $v^-$, $v^+$, $E^+/E^-$ und Residuum. *Plots als PNG speichern* legt die ScottPlot-Diagramme als `ui_*.png` in `docs/` ab.

---

## 2. Stufe 1 – Basisaufgabe

| Aufgabe | Umsetzung |
|---|---|
| 1.1 | `BisectionRootFinder.FindRoot`: Bisektion auf $\alpha \in [0,1]$ mit `alphaLeft`, `alphaRight`, `zLeft`. Abbruch bei $\|z\| < 10^{-12}$ oder Intervallbreite $\le$ `tol` |
| 1.2 | `StepWithDiscreteSampleTime`: `timeStep = Math.Min(dt, NextSampleTime - t)`, hybrider Teilschritt, ZOH bei Takttreffer, dann Restschritt. Als Schleife geschrieben, damit es auch bei $dt > T_s$ funktioniert. Liegt der Soll-Takt nach dem Umschalten aus dem ungeklemmten Modus schon in der Vergangenheit, wird er vorgerückt (sonst Endlosschleife) |
| 1.3 | `UpdatePlot`: $10\cdot y(t)$ in DodgerBlue und $10\cdot y_\text{ZOH}(t)$ in ForestGreen als Treppenkurve (`ConnectStyle.StepHorizontal`). Außerdem: Echtzeit-Takt über `CompositionTarget.Rendering` statt `DispatcherTimer`, Plot mit 20 Hz, der funktionslose Bumper-Balken der Vorlage ist entfernt |
| 1.4 | Assertions einkommentiert, dazu der eigene Test `TestZenoRestWithoutPenetrationAndKickWakeup`. 6/6 bestanden |

| Vergleich | Bisektion + Klemmung | ohne Klemmung | naiver Festschritt (48 ms) |
|---|---:|---:|---:|
| erster Stoß | exakt bei $y = R$ | exakt bei $y = R$ | 83,8 mm unter dem Boden |
| $E^+/E^-$ (Soll $e^2 = 0{,}64$) | 0,640000 | 0,640000 | 0,6509 / 0,6889 / 0,6665 … |
| Max. Penetration | 0,00 mm | 0,00 mm | 237,5 mm |
| ZOH-Takte bis 0,16 s / Taktfehler | 3 / 0,00 ms | 3 / 14,00 ms | – |

$E_0 = m g (h_0 - R) = 48{,}07$ J, nach dem ersten Stoß $E_1 = 30{,}76$ J.

![Stufe 1](docs/stufe1_vergleich.png)

**Zusätzlicher Zeno-Schutz.** Nach Aufgabe 1.1 sprang `Max. Penetr.` bei $t \approx 9{,}09$ s plötzlich auf 1,1 mm, und der Ball zitterte danach endlos am Boden. Das passiert genau an der Zeno-Grenzzeit

$$t_\infty = t_0\,\frac{1+e}{1-e} = 0{,}9995\ \text{s}\cdot 9 = 8{,}995\ \text{s}.$$

Dort dauert ein Rückprallbogen ($2v^+/g$) kürzer als ein Schritt von 16 ms. Ball rauf und wieder runter im selben Schritt erzeugt keinen Vorzeichenwechsel zwischen Schrittanfang und Schrittende, den die Bisektion finden könnte. Außerdem startete die Vorlage die Suche nur bei $v \le 0$ am Schrittanfang. Ein Ball, der zu Schrittbeginn noch steigt, war also unsichtbar. Behoben in `BouncingContactModel`:
* Die Suche entscheidet nach $z$, nicht nach $v$: Ist $z_k > 0$ und $z_{k+1} \le 0$, wird gesucht.
* Liegt der Ball auf $z = 0$, steigt, und ist nach dem (Rest-)Schritt schon wieder unter dem Boden, wechselt er in `RestingOnGround`. Ebenso bei $|v^-| < \varepsilon_v = 0{,}01$ m/s.
* Der vorhandene Kick-Button holt ihn zurück. Die Kickhöhe $R + v^2/(2g) = 1{,}935$ m wird genau erreicht.

---

## 3. Track A – Modell

### A.1 Kontinuierlicher Fluss

Zustand $\mathbf x = [x,\ v,\ p_1,\ p_2]^\top$, Parameter wie im Aufgabenblatt ($m = 2{,}5$ kg, $A_1 = 2\cdot10^{-3}$ m², $A_2 = 1{,}8\cdot10^{-3}$ m², $L = 0{,}3$ m, $p_0 = 6$ bar, $\tau = 50$ ms, $d = 20$ Ns/m, $F_C = 40$ N, $F_\text{Haft} = 80$ N, $e = 0{,}3$).

$$\dot p_i = \frac{p_{\text{soll},i} - p_i}{\tau}, \qquad m\ddot x = p_1 A_1 - p_2 A_2 - d\,\dot x - F_C\,\operatorname{sign}(\dot x)$$

Das 5/2-Ventil legt die Sollwerte fest: *Ausfahren* heißt $p_{\text{soll},1} = p_0$, $p_{\text{soll},2} = p_\text{amb}$, *Einfahren* umgekehrt. Bei $v = 0$ wirkt die Reibung gegen die Druckkraft und ist auf $F_C$ begrenzt. Integriert wird mit RK4.

### A.2 Hybrider Automat und Bisektion

| Modus | aktive Zero-Crossing-Funktionen | Event |
|---|---|---|
| `Moving` | $z_\text{links} = x - x_\min$, $z_\text{rechts} = x_\max - x$ | Anschlagstoß $v^+ = -e\,v^-$ |
| `AtStopLeft` / `AtStopRight` | $z_\text{los} = F_\text{Haft} - F_\text{weg}$ | Losbrechen nach `Moving` |

$F_\text{weg}$ ist die Druckkraft, die vom Anschlag wegzeigt. Damit ist auch das Losbrechen ein Zero-Crossing und wird per Bisektion exakt getroffen, nicht erst am Schrittende. Inaktive Funktionen liefern konstant $+1$.

`HybridSolver.Step` macht pro (Teil-)Schritt:
1. Probeschritt mit RK4, $z$ am Anfang und am Ende auswerten.
2. Für jedes $i$ mit $z_{i,k} > 0$ und $z_{i,k+1} \le 0$ per Bisektion $\alpha_i^*$ suchen. Das kleinste $\alpha^*$ gewinnt.
3. Bis $\alpha^*\Delta t$ integrieren, Event ausführen (Kolben genau auf die Anschlagfläche setzen), mit $(1-\alpha^*)\Delta t$ weitermachen. Der Restschritt darf weitere Events enthalten.

Die Bisektion liefert die rechte Intervallgrenze. So liegt das Event sicher im Teilschritt und geht nicht verloren. Im Mittel braucht sie 32 Iterationen.

### A.3 Zeno-Schutz

Mit $e = 0{,}3$ und etwa 400 m/s² Druckbeschleunigung werden die Prellbögen schnell kürzer: $10{,}75 \to 3{,}01 \to 0{,}86 \to 0{,}25$ m/s. Zwei Kriterien führen in die Haftung:
* $|v^-| < \varepsilon_v = 0{,}015$ m/s (Aufgabenblatt)
* Der Kolben liegt auf $z = 0$, prallt ab, und ist nach dem Restschritt schon wieder hinter dem Anschlag. Der ganze Bogen ist dann kürzer als ein Schritt, und es gibt keinen Vorzeichenwechsel mehr (`HandleBoundaryStart`).

Bei dt = 3 ms greift immer das zweite Kriterium, und zwar bei etwa 0,07–0,25 m/s. Bis $\varepsilon_v$ käme man erst nach zwei bis drei weiteren Stößen, die zusammen unter 2 ms dauern und weniger als 0,1 mm hoch sind. Für S1 (Fenster 1 mm) und die Energiebilanz ist das bedeutungslos. Ohne Zeno-Schutz bleibt die Simulation bei $t = 0{,}330$ s in einer Event-Kaskade hängen. Die Notbremse `MaxEventsPerStep = 50` bricht dann mit einer Meldung ab, statt den CPU-Kern endlos zu belegen.

### A.4 SPS-Takt und Schrittkette

```
Solver-Schritt dt (3 ms):  |---|---|---|---|---|---|---|
SPS-Takt 10 ms:            ^          ^          ^
                           Math.Min klemmt den Schritt auf den Takt, danach Restschritt
```

`CylinderSimulation.Step` teilt jeden Solver-Schritt mit `Math.Min(dt, t_next - t)`. Am Takt passiert der ZOH ($x_\text{ZOH}$, $S_0 = x \le 1$ mm, $S_1 = x \ge L - 1$ mm), dann läuft ein SPS-Zyklus, und der Ventilausgang wirkt bis zum nächsten Takt. Der Soll-Takt ist $k \cdot T_\text{SPS}$ mit ganzzahligem $k$, damit sich keine Rundungsfehler aufsummieren.

Schrittkette (`PlcStepChain`):

| Schritt | Aktion | Weiterschaltung |
|---|---|---|
| 0 Grundstellung | Ventil *Einfahren* | $S_0$ |
| 1 Verweilen hinten | TON auf $S_0$ | 200 ms abgelaufen → Ventil *Ausfahren* |
| 2 Ausfahren | – | $S_1$ |
| 3 Verweilen vorne | TON auf $S_1$ | 200 ms abgelaufen → Ventil *Einfahren* |
| 4 Einfahren | – | $S_0$ → Zyklus + 1 |

Die Timer sind Einschaltverzögerungen. Fällt der Endschalter beim Prellen ab, beginnen die 200 ms neu.

---

## 4. Ergebnisse

![Zyklus](docs/trackA_zyklus.png)

Ablauf des ersten Zyklus (dt = 3 ms):

| t [s] | Ereignis |
|---:|---|
| 0,200 | SPS: 20 Takte S0 → Ventil *Ausfahren* |
| 0,2352 | Losbrechen bei $F_\text{weg} = 80$ N (35 ms Druckaufbau) |
| 0,3048 | Stoß vorne mit 10,75 m/s |
| 0,3236 / 0,3287 / 0,3301 | weitere Stöße mit 3,01 / 0,86 / 0,25 m/s |
| 0,3301 | Haftung vorne (Zeno-Schutz) |
| 0,330 | erster SPS-Takt mit S1 = 1 |
| 0,530 | 200 ms später: Ventil *Einfahren* |
| 0,5732 | Losbrechen vorne |
| 0,6469 | Stoß hinten mit 10,03 m/s, dann 2 Stöße und Haftung |
| 0,880 | nächster Zyklus |

Zykluszeit: 680 ms, über 14 Zyklen identisch auf $10^{-9}$ s.

![Anschlag](docs/trackA_anschlag.png)

Der Zoom zeigt das Prellen am vorderen Anschlag. Der erste Rückprall erreicht 15 mm, der zweite nur noch etwa 1 mm, danach bleibt er unter 0,1 mm. Die SPS erfasst das Prellen nur grob: Beim Takt 0,31 s ist der Kolben schon 12 mm zurück, S1 meldet erst ab 0,33 s. Dass der erste Kontakt bei 0,3048 s gar nicht gesehen wird, ist für die Schrittkette egal, weil der TON ohnehin auf ein stabiles S1 wartet. Im unteren Teil springt $E_\text{kin}$ bei jedem Stoß genau um den Faktor $e^2 = 0{,}09$. Dazwischen beschleunigt die Druckkraft den Kolben wieder.

![Phasenportrait](docs/trackA_phasenportrait.png)

**Energieanalyse.** Bei allen 107 Stößen in 10 s liegt $E^+/E^-$ zwischen 0,090000000000 und 0,090000000000, die Abweichung ist $< 3\cdot10^{-17}$. Das ist die Maschinengenauigkeit, weil $v^+ = -e v^-$ am exakten Kontaktpunkt gesetzt wird. Im Phasenportrait sieht man das als senkrechten Sprung von $v^-$ (orange) auf $v^+$ (türkis) bei $x = 0$ bzw. 300 mm. Die Bögen dazwischen sind die Rückprall-Parabeln unter der Druckkraft. Beim ersten Stoß hat der Kolben $\tfrac12 m v^2 = 144{,}5$ J, davon gehen $1 - e^2 = 91\,\%$ (131 J) im Stoß verloren. Die Pneumatik liefert die Energie bei jedem Hub neu.

*Die Diagramme in `docs/` habe ich aus denselben Modellklassen erzeugt, über einen Konsolenlauf (Daten als CSV) und matplotlib. Den Zoom habe ich mit dt = 0,2 ms gerechnet, damit die Bögen glatt sind. Die Stoßzeiten weichen von dt = 3 ms um höchstens 0,1 ms ab. Die Oberfläche zeigt dieselben Verläufe live in ScottPlot.*

---

## 5. Leitfragen

**1. Tunneling bei 5-fachem Druck.** Mit 30 bar trifft der Kolben mit 22,5 m/s statt 10,75 m/s auf. Pro Schritt legt er dann bis zu 67 mm zurück, die Anschläge werden trotzdem nie überschritten ($\text{MaxOvershoot} = 0$, Residuum $< 3\cdot10^{-10}$ m). Die Zykluszeit sinkt auf 580 ms. Bisektion auf $\alpha$ hängt nicht von der Geschwindigkeit ab, sie braucht nur einen Vorzeichenwechsel zwischen Schrittanfang und Schrittende. Ohne Bisektion (Gegenprobe, Event am Schrittende) überschreitet der Kolben schon bei 6 bar den Anschlag um 11,2 mm.

So sieht der Stresstest live in der App aus (5×, dt = 3 ms, exportiert mit *Plots als PNG speichern*):

![Position Stresstest](docs/ui_position.png)

![Drücke Stresstest](docs/ui_druecke.png)

![Phasenportrait Stresstest](docs/ui_phasenportrait.png)

Im Phasenportrait der App sind die Stöße als gerade Linien zu sehen, weil die Telemetrie nur am Ende jedes 3-ms-Schritts einen Punkt speichert. Die exakten Werte $v^-$ und $v^+$ stehen als Punkte darüber.

**2. Takt-Synchronität.** Ist dt kein Teiler von $T_\text{SPS}$, verschiebt sich ohne Klemmung jeder Takt auf das nächste Schrittende:

| dt | Taktfehler mit Klemmung | ohne Klemmung | Zykluszeit ohne Klemmung |
|---:|---:|---:|---:|
| 1 ms | 0,000 ms | 0,000 ms (Teiler) | 680 ms |
| 3 ms | 0,000 ms | 2,000 ms | 669–672 ms |
| 7 ms | 0,000 ms | 6,000 ms | 672–679 ms |

Mit Klemmung liegt jeder Takt auf $k\cdot 10$ ms (Fehler $3{,}6\cdot10^{-14}$ s). Ohne Klemmung schwankt die Zykluszeit, und das Ventil schaltet zu Zeiten, die eine echte SPS nie hätte.

**3. Energieverhältnis.** Siehe Energieanalyse: $E^+/E^- = e^2$ bei jedem Stoß. In Stufe 1 ist es $0{,}640000$, beim naiven Festschritt 0,65–0,69, weil dort am falschen Ort und mit der falschen Geschwindigkeit gestoßen wird.

**4. Physik und UI getrennt.** Bisektion, Zeno-Schutz, Takt-Klemmung und SPS stecken komplett in `CylinderSimulation` und `HybridSolver` und laufen auf dem Thread des `SimulationRunner`. Die Oberfläche gibt nur eine Zielzeit vor und liest unter einem Lock die neue Telemetrie (unter 0,4 ms pro Frame). Eine Sekunde Simulation kostet 3–5 ms Rechenzeit. Die Anzeige läuft also flüssig, und auch bei vielen Kontakten blockiert die UI nicht.

---

## 6. Tests

19 Tests, alle bestanden (6 Stufe 1, 13 Track A). Die Track-A-Tests prüfen:
* PT1-Druckaufbau gegen die analytische Lösung, Bewegungsgleichung beim Losbrechen
* Bisektion: alle Residuen $< 10^{-6}$ m, Kolben nie außerhalb $[0, L]$, auch nicht bei 5-fachem Druck
* $E^+/E^- = e^2$ für jeden Stoß, Losbrechen genau bei $F_\text{Haft}$ (gegen die analytische Druckkraft)
* Zeno: höchstens 8 Stöße vor der Haftung, höchstens 5 Events pro Schritt, langsamer Aufprall haftet sofort
* SPS-Takt: 201 Takte in 2 s genau auf $k\cdot 10$ ms, ohne Klemmung messbarer Jitter, Ventil schaltet nur im Raster
* Schrittkette in der richtigen Reihenfolge, Verweilzeit genau 200 ms ab stabilem S1, Zyklen wiederholbar

Gegenprobe: Ohne Bisektion schlagen 2 Tests fehl (11,2 mm Überschreitung, 15 N Fehler beim Losbrechen), ohne Zeno-Schutz 10 Tests (Event-Kaskade bei $t = 0{,}330$ s).

---

## 7. Modellgrenzen

* **Geschwindigkeit.** 10,75 m/s ist für einen Zylinder dieser Größe unrealistisch. Echte Anlagen fahren mit Abluftdrosseln und Endlagendämpfung auf etwa 0,5–1 m/s. Das Füllmodell mit konstantem $\tau$ kennt keinen Volumenstrom und keine Drossel.
* **Coulomb-Reibung.** Der Vorzeichenwechsel von $\operatorname{sign}(v)$ am Umkehrpunkt eines Rückpralls ist kein Event. Bei dt = 7 ms schwankt deshalb auch *mit* Klemmung die Zykluszeit zwischen 670 und 680 ms. Der letzte Rückprall ist etwa so hoch wie das S1-Fenster (1 mm), und der kleine RK4-Fehler an der Unstetigkeit entscheidet, ob S1 einen Takt früher oder später kommt. Bei 1 und 3 ms ist sie konstant. Sauber wäre eine weitere Zero-Crossing-Funktion $z = v$ im Modus `Moving`.
* **Zeno-Kriterium.** Das Kriterium „Rückprall kürzer als ein Schritt“ hängt von dt ab (bei 0,2 ms wird 6-mal statt 4-mal gestoßen). Die Unterschiede liegen unter 1 ms und unter 0,1 mm.
