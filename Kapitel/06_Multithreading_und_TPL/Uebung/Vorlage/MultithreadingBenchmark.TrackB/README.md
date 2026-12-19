# Termin 06 – Track B: Zombie-Horde mit Parallel.For & striktem Double-Buffering

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling, B.Sc. Automatisierungstechnik, FH OÖ Campus Wels  
**Technologie:** C# 12 / .NET 8, WPF (`WriteableBitmap`), TPL (`Parallel.For`, `Task.Run`, `IProgress<T>`, `CancellationToken`), MSTest

Eine Horde von $N = 100\,000$ Agenten läuft auf einen per Mausklick gesetzten Zielpunkt zu, kreist in einem Wirbel um ihn, weicht Nachbarn und vier Kreishindernissen aus und zittert durch zufälliges Schwarm-Rauschen. Jeder Zeitschritt wird mit `Parallel.For` auf alle Kerne verteilt. Race Conditions verhindert ein striktes Double-Buffering (`StateCurrent` → `StateNext`, danach Referenztausch). Die Simulation läuft im Hintergrund, die Oberfläche bleibt dabei bedienbar.

**Kurzfassung**
* **Stufe 1:** Start und Skalierungsreihe laufen über `await Task.Run(...)`, der Fortschritt wird alle 5 Schritte über `IProgress<T>` gemeldet, der Not-Aus bricht über `CancellationTokenSource` ab. `TestCustomAmdahlReference` bestätigt $S(4) = 2{,}285714$ bei $s = 0{,}25$. Die Partikelsimulation der Vorlage erreicht $S(16) = 4{,}87$.
* **Track B:** Auf einem Ryzen 7 7735HS (8 Kerne / 16 Threads) sinkt die Schrittzeit von 183,4 ms ($p = 1$) auf 20,1 ms ($p = 16$), das ist ein Speedup von $S(16) = 9{,}12$. Der serielle Anteil nach Amdahl liegt bei 3–5 %, also fast genau beim gemessenen Zeitanteil des seriellen Spatial Grid (3,8 % bei $p = 1$). Sequentielles und paralleles Ergebnis sind bitgleich (ohne Rauschen).

---

## 1. Aufbau und Bedienung

```
Vorlage/
├── MultithreadingBenchmark/               Stufe 1 (Aufgaben 1.1–1.3)
├── MultithreadingBenchmark.Tests/         Stufe 1 (Aufgabe 1.4), 5 Tests
├── MultithreadingBenchmark.TrackB/        Track B
│   ├── Simulation/  Agent, CircleObstacle, TargetPoint, SwarmSimulation (Modell, Spatial Grid, Double-Buffering)
│   ├── Benchmarks/  SwarmBenchmark (Skalierungsreihe), Amdahl
│   ├── MainWindow   Echtzeit-Dashboard (Task.Run, IProgress<T>, CancellationToken)
│   └── docs/        aus der App gespeicherte Screenshots
└── MultithreadingBenchmark.TrackB.Tests/  Track B, 12 Tests
```

Start: `MultithreadingBenchmark.TrackB` als Startprojekt (für Stufe 1 `MultithreadingBenchmark`). Für Messungen in Release und ohne Debugger starten (Strg+F5). Tests über den Test-Explorer oder `dotnet test` im Ordner `Vorlage`.

Bedienung von Track B:
* *Echtzeit starten* startet die Endlosschleife im Hintergrund, *Not-Aus* bricht sie ab.
* Klick ins Bild setzt den Zielpunkt, auch während der Simulation.
* Die Checkbox *Parallel.For* und der Thread-Slider wirken sofort im laufenden Betrieb.
* *Amdahl-Skalierungsreihe* misst $p \in \{1, 2, 4, 8, 16\}$ und füllt die Tabelle. Während der Echtzeit-Simulation ist sie gesperrt, damit sich die beiden nicht um die Kerne streiten.
* *PNG speichern* legt einen Screenshot des Fensters in `docs/` ab.

---

## 2. Stufe 1 – Basisaufgabe

| Aufgabe | Umsetzung |
|---|---|
| 1.1 | `BtnStart_Click` ist `async void`. Die 200 Schritte laufen in `await Task.Run(...)`, alle 5 Schritte meldet `progress.Report(...)` an `UpdateUiProgress`. `Progress<T>` wird auf dem UI-Thread erzeugt und ruft den Handler deshalb dort auf. |
| 1.2 | Neue `CancellationTokenSource` pro Lauf, Token an `Task.Run`, `StepParallel` und `StepSequential`. `BtnCancel_Click` ruft `_cts?.Cancel()`. `OperationCanceledException` wird abgefangen, `finally` setzt die Buttons zurück. |
| 1.3 | `BtnRunScaling_Click` ist `async void`, `ParallelRunner.RunScalingSeries(...)` läuft in `await Task.Run(...)`. |
| 1.4 | `TestCustomAmdahlReference`: $S(4) = \frac{1}{0{,}25 + 0{,}75/4} = 2{,}285714$ und die Umkehrung $s = 0{,}25$, beide auf $\pm 10^{-6}$. 5/5 bestanden. |

**Warum `WritePixels` nicht aus `Task.Run`?** WPF-Objekte haben Thread-Affinität: `WriteableBitmap`, `ProgressBar` und alle anderen Steuerelemente dürfen nur von dem Thread angefasst werden, der sie erzeugt hat. Ein Aufruf aus dem Hintergrund-Thread wirft eine `InvalidOperationException`. `IProgress<T>` reicht die Meldung über den `SynchronizationContext` an den UI-Thread weiter.

**Messung Stufe 1** ($N = 100\,000$ Partikel, 15 Schritte je $p$, Werte aus der Tabelle im Dashboard, $s$ daraus nachgerechnet):

| $p$ | Dauer [ms] | $S(p)$ | $E(p)$ | $s$ (Amdahl) |
|---:|---:|---:|---:|---:|
| 1 | 147,62 | 1,00 | 100,0 % | – |
| 2 | 96,02 | 1,54 | 76,9 % | 29,9 % |
| 4 | 48,79 | 3,03 | 75,6 % | 10,7 % |
| 8 | 34,64 | 4,26 | 53,3 % | 12,5 % |
| 16 | 30,28 | 4,87 | 30,5 % | 15,2 % |

Während der 200 Schritte mit `Parallel.For` bleibt das Fenster verschiebbar, die ProgressBar läuft flüssig mit, und der Not-Aus bricht sofort ab. Mit $p = 32$ zeigt die Telemetrie 1,13 ms pro Schritt (884 Schritte/s).

Die Partikelsimulation der Vorlage skaliert deutlich schlechter als Track B ($S(16) = 4{,}87$ gegen $9{,}12$). Pro Partikel wird nur die Kraft zum Attraktor gerechnet, das sind wenige Rechenoperationen gegen ein Laden und Speichern von 32 Byte. Ein Schritt dauert sequentiell nur etwa 10 ms. Damit fallen der Aufwand von `Parallel.For` (Verteilen, Delegate-Aufrufe, Warten auf den letzten Thread) und die Speicherbandbreite stärker ins Gewicht. Der zurückgerechnete serielle Anteil steigt deshalb mit $p$ an, statt konstant zu bleiben. Der Ausreißer bei $p = 2$ kommt aus einer einzelnen kurzen Messung über 15 Schritte und ist nicht aussagekräftig. Den Live-Speedup von 9,6 rechnet die Vorlage gegen eine einzelne Schritt-Messung beim Programmstart. Er ist daher nur grob.

---

## 3. Track B – Umsetzung

**Agentenmodell (B.1).** Jeder Agent hat Position $\mathbf x_i$, Geschwindigkeit $\mathbf v_i$ und einen Typ. 80 % sind langsame *Walker* ($v_\max = 40$ m/s), 20 % schnelle *Runner* ($v_\max = 110$ m/s). Mit $\mathbf d = \mathbf P_\text{Target} - \mathbf x_i$, $d = \lVert\mathbf d\rVert$, $\mathbf e_r = \mathbf d / d$ und $\mathbf e_t = (-e_{r,y},\ e_{r,x})$ wirkt pro Zeitschritt:

| Anteil | Beschleunigung bzw. Änderung | Parameter |
|---|---|---|
| Zielverfolgung | $\mathbf a_\text{att} = k_\text{att}\,\mathbf e_r$ | $k_\text{att} = 160$ m/s², Runner × 1,8 |
| Wirbel | $\mathbf a_\text{sw} = k_\text{sw}\,\dfrac{R_\text{sw}}{R_\text{sw} + d}\,\mathbf e_t$ | $k_\text{sw} = 120$ m/s², $R_\text{sw} = 120$ m |
| Abstoßung | $\mathbf a_\text{rep} = \sum_{d_{ij} < R} k_\text{rep}\left(1 - \dfrac{d_{ij}}{R}\right)\dfrac{\mathbf x_i - \mathbf x_j}{d_{ij}}$ | $k_\text{rep} = 2500$ m/s², $R = 3$ m |
| Schwarm-Rauschen | $a_{x,\text{rand}},\ a_{y,\text{rand}} \in [-a_\text{jitter}, +a_\text{jitter}]$ über `Random.Shared` | $a_\text{jitter} = 50$ m/s² |
| Nachbar-Kopplung | $\mathbf v_i \leftarrow \mathbf v_i + 0{,}05\,(\mathbf v_{(i+1) \bmod N} - \mathbf v_i)$ | 5 % |

Integration nach Euler-Cromer mit Dämpfung $c = 0{,}6$ 1/s und $\Delta t = 0{,}016$ s:

$$\mathbf v^{n+1} = (\mathbf v^n + \Delta t\,\mathbf a)(1 - c\,\Delta t), \qquad \lVert\mathbf v^{n+1}\rVert \le v_\max, \qquad \mathbf x^{n+1} = \mathbf x^n + \Delta t\,\mathbf v^{n+1}$$

An den Kartenrändern wird reflektiert. Dringt ein Agent in ein Kreishindernis ein, wird er auf die Oberfläche zurückgeschoben und die Normalkomponente seiner Geschwindigkeit gespiegelt.

Für die Abstoßung werden die Nachbarn über ein **Spatial Grid** mit Zellgröße $R = 3$ m gesucht. Es wird pro Schritt per Counting Sort aufgebaut: zählen, Präfixsumme, einsortieren. Pro Agent werden die eigene Zelle und die 8 Nachbarzellen durchsucht, gedeckelt auf 24 Kandidaten. Der Startpunkt im Zellring rotiert mit dem Agentenindex. Ohne diese Rotation bevorzugt die gedeckelte Stichprobe immer dieselbe Seite, und die ganze Horde driftet in eine Richtung.

**Double-Buffering (B.2).**

```
Step(dt, p):
  BuildGrid()                       // seriell, liest StateCurrent
  Parallel.For(0, N, i =>           // liest NUR StateCurrent, schreibt NUR StateNext[i]
      UpdateAgent(i, current, next))
  Swap(StateCurrent, StateNext)     // Referenztausch in O(1), keine Kopie
```

* Kein Thread schreibt in den Lesepuffer. Jeder Index $i$ wird von genau einem Thread geschrieben. Locks oder `Interlocked` braucht es deshalb nicht.
* Auch die Kopplung liest $\mathbf v_{(i+1) \bmod N}$ aus `StateCurrent`. Agent $i$ sieht also immer den alten Wert seines Nachbarn, egal ob dieser schon aktualisiert wurde.
* Ohne Rauschen ist das Ergebnis unabhängig von $p$ und bitgleich zur sequentiellen Schleife.
* `Random.Shared` ist thread-sicher: Jeder Thread hat intern einen eigenen Generator, es gibt keinen Lock. Eine gemeinsame `new Random()`-Instanz würde ihren internen Zustand unter Parallelzugriff zerstören.
* Bei einem Abbruch mitten im Schritt wird nicht getauscht. `StateCurrent` bleibt ein konsistenter Zustand.
* Der Zielpunkt ist ein unveränderliches `record`. Der UI-Thread tauscht nur die Referenz (atomar), der Worker liest sie einmal pro Schritt. So kann nie ein halbes Ziel gelesen werden, bei dem $x$ schon neu ist und $y$ noch alt.

**Reaktives Dashboard (B.3).**

* `BtnStart_Click` startet die Endlosschleife mit `await Task.Run(...)`. Sie endet nur über das `CancellationToken`. Das Token geht an `Task.Run`, an `Parallel.For` (über `ParallelOptions`) und an die serielle Schleife (Prüfung alle 4096 Agenten).
* Gedrosselte Rückmeldung: Der Worker meldet höchstens etwa alle 33 ms über `IProgress<FrameTelemetry>`, und nur wenn die UI den letzten Frame abgeholt hat (`Interlocked.CompareExchange`). Die Message-Queue des UI-Threads läuft so nicht voll.
* Pixel-Double-Buffering: Der Worker zeichnet in einen Hinterpuffer und tauscht ihn unter einem kurzen `lock` mit dem Vorderpuffer. Nur der UI-Thread ruft `WritePixels` auf.
* Checkbox und Thread-Slider schreiben `volatile`-Felder, die der Worker vor jedem Schritt liest.
* Live-Speedup: Für jede Thread-Anzahl wird die Schrittzeit gleitend gemittelt, $S(p) = \bar T_1 / \bar T_p$. $\bar T_1$ kommt aus 3 sequentiellen Schritten beim Start und wird aktualisiert, sobald man auf sequentiell umschaltet.

**Skalierungsreihe (B.4).** Für jedes $p$ entsteht eine frische Horde mit Seed 42. Nach einem JIT-Warmup und 3 unvermessenen Schritten werden 20 Schritte mit `Stopwatch` gemessen. Zusätzlich wird die Zeit des seriellen Grid-Aufbaus mitgemessen.

$$S(p) = \frac{T_1}{T_p}, \qquad E(p) = \frac{S(p)}{p}, \qquad s = \frac{1/S(p) - 1/p}{1 - 1/p}$$

---

## 4. Ergebnisse

Hardware: AMD Ryzen 7 7735HS (8 Kerne / 16 Threads), Windows, Release-Build ohne Debugger, $N = 100\,000$.

**Live-Betrieb:**

![Dashboard parallel](docs/dashboard_parallel.png)

Mit `Parallel.For` und $p = 16$ dauert ein Schritt 21,8 ms (42,7 Schritte/s), davon 6,3 ms im seriellen Grid. Die Horde kreist im Wirbel um das Ziel in der Mitte, hinter den Hindernissen entstehen Schatten.

![Dashboard sequentiell](docs/dashboard_sequentiell.png)

Nach dem Umschalten auf die sequentielle Schleife steigt die Schrittzeit auf 224,7 ms (4,4 Schritte/s). Die Bewegung wird sichtbar ruckelig, das Fenster bleibt aber bedienbar. Live ergibt das $S(16) = 9{,}4$.

**Skalierungsreihe:**

| $p$ | ms/Schritt | $S(p)$ | $E(p)$ | $s$ (Amdahl) | Grid-Anteil |
|---:|---:|---:|---:|---:|---:|
| 1 | 183,39 | 1,00 | 100,0 % | – | 3,8 % |
| 2 | 91,60 | 2,00 | 100,1 % | 0,0 % | 7,9 % |
| 4 | 50,46 | 3,63 | 90,9 % | 3,4 % | 14,1 % |
| 8 | 27,95 | 6,56 | 82,0 % | 3,1 % | 22,9 % |
| 16 | 20,11 | 9,12 | 57,0 % | 5,0 % | 33,1 % |

![Skalierungsreihe](docs/skalierung.png)

---

## 5. Diskussion

**Der serielle Anteil ist das Spatial Grid.** Der Grid-Aufbau dauert bei jedem $p$ etwa 7 ms. Das sind bei $p = 1$ genau 3,8 % der Schrittzeit. Aus dem gemessenen Speedup zurückgerechnet ergibt sich $s = 3{,}1 \dots 3{,}4$ % für $p = 4$ und $8$, also praktisch derselbe Wert. Mit $s = 0{,}038$ sagt Amdahl voraus:

$$S(8) = \frac{1}{0{,}038 + \frac{0{,}962}{8}} = 6{,}32 \quad (\text{gemessen } 6{,}56), \qquad S_\max = \frac{1}{s} \approx 26$$

Weil nur die Kraftberechnung schneller wird, wächst der Grid-Anteil an der Schrittzeit von 3,8 % auf 33,1 % bei $p = 16$.

**Ab 8 Threads flacht die Kurve ab.** Der Prozessor hat 8 physische Kerne. Bei $p = 16$ laufen je zwei Threads per Hyperthreading auf einem Kern und teilen sich Rechenwerke und Caches. Die Kraftberechnung wird von $p = 8$ auf $p = 16$ nur noch um den Faktor 1,6 schneller (21,5 ms → 13,5 ms) statt um 2. Dazu bleibt das serielle Grid gleich lang. Deshalb liegt $S(16) = 9{,}12$ deutlich unter Amdahls 10,2, und die Effizienz fällt auf 57 %. Ein Teil des verbleibenden Gewinns kommt daher, dass die Nachbarsuche zufällig auf `StateCurrent[j]` zugreift und oft auf den Speicher wartet. In diesen Wartezeiten kann der zweite Hyperthread rechnen.

**$E(2) > 100$ %** ist Messrauschen. Turbo-Boost, Hintergrundprozesse und Energiesparmodus des Laptops streuen die Zeiten um einige Prozent.

**Live gegen Skalierungsreihe.** Live dauert der sequentielle Schritt 224,7 ms statt 183,4 ms. Die Skalierungsreihe startet immer mit der gleichmäßig verteilten Horde (Seed 42), live ist die Horde schon um das Ziel verdichtet. Dort sind mehr Nachbarn in Reichweite, und es gibt mehr Speicherzugriffe. Der Live-Speedup von 9,4 passt trotzdem zur Messreihe.

**Rauschen und Reproduzierbarkeit.** Mit `Random.Shared` ist jeder Lauf verschieden, weil die Zufallszahlen davon abhängen, welcher Thread welchen Agenten rechnet. Für den Nachweis, dass Double-Buffering keine Race Conditions hat, schalten die Tests das Rauschen ab und vergleichen sequentiell gegen parallel bitgenau.

---

## 6. Tests

Alle 17 Unit-Tests sind in Ordnung, 5 in Stufe 1 und 12 in Track B. Die Track-B-Tests prüfen:
* sequentiell und parallel ($p = 4$) bitgleich nach 30 Schritten
* Referenztausch der Puffer, der Lesepuffer bleibt während des Schritts unverändert
* Kopplung mit den alten Nachbarwerten: $v_0' = 0{,}5$, $v_1' = 9{,}5$
* Rauschen begrenzt auf $\lvert\Delta v\rvert \le a_\text{jitter}\,\Delta t$ und tatsächlich zufällig
* $\lVert\mathbf v\rVert \le v_\max$, Agenten bleiben in der Karte und außerhalb der Hindernisse
* Spatial Grid enthält jeden Agenten genau einmal, Agent bewegt sich zum Ziel
* Abbruch wirft `OperationCanceledException` und lässt den Zustand unverändert
* Amdahl-Referenz, Skalierungsreihe beginnt mit $S(1) = E(1) = 1$, Thread-Stufen $\{1, 2, 4, \dots, P_\max\}$

---

## 7. Technische Rahmenbedingungen und Modellgrenzen

* Verwendet werden nur TPL (`Parallel.For`, `ParallelOptions`), `Task.Run`, `IProgress<T>`, `CancellationTokenSource`, `Interlocked`, `Random.Shared` und `Stopwatch`. Es gibt keine Cholesky-Zerlegung, keine kontinuierlichen S-Functions und keine Event-Queues.
* Track B wurde nach der Fassung des Aufgabenblatts vom November als eigenes Projekt mit Spatial Grid und Hindernissen umgesetzt. Die Überarbeitung vom 14.12. verlangt zusätzlich Schwarm-Rauschen über `Random.Shared` und die 5-%-Kopplung an `StateCurrent[(i + 1) % N]`. Beides ist ergänzt.
* Statt eines einheitlichen $v_\max = 80$ m/s hat jeder Agententyp ein eigenes Limit (40 bzw. 110 m/s).
* Die Nachbarsuche ist auf 24 Kandidaten gedeckelt. In sehr dichten Bereichen werden also nicht alle Nachbarn berücksichtigt, die Horde lässt sich dort etwas stärker zusammendrücken als bei voller Abstoßung.
