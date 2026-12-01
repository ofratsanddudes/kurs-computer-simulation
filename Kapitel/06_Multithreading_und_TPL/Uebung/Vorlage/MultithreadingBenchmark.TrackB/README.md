# Termin 06 – Track B: Schwarm- & Zombie-Horden-Simulation in WPF

Stufe 2 (Track B) der Hausübung „Multithreading, TPL & reaktive WPF-Entkopplung“.
Eine Horde von $N = 50\,000 \dots 200\,000$ Agenten verfolgt einen per Mausklick gesetzten Zielpunkt, weicht Nachbarn und Kreishindernissen aus und wird mit `Parallel.For` und striktem Double-Buffering integriert.

## Projektstruktur

```
Vorlage/
├── MultithreadingBenchmark/               Stufe 1 (Vorlage)
├── MultithreadingBenchmark.Tests/
├── MultithreadingBenchmark.TrackB/        Track B (dieses Projekt)
│   ├── Simulation/Agent.cs                Agent, Hindernis, Zielpunkt
│   ├── Simulation/SwarmSimulation.cs      Modell, Spatial Grid, Double-Buffering
│   ├── Benchmarks/SwarmBenchmark.cs       Skalierungsreihe, Amdahl
│   └── MainWindow.xaml(.cs)               Echtzeit-Dashboard
└── MultithreadingBenchmark.TrackB.Tests/  10 Unit-Tests (MSTest)
```

Start: `MultithreadingBenchmark.TrackB` als Startprojekt (Release-Konfiguration für aussagekräftige Messungen).
Tests: `dotnet test MultithreadingBenchmark.TrackB.Tests`

## B.1 – Agentenmodell

Jeder Agent $i$ hat Position $\mathbf{x}_i$, Geschwindigkeit $\mathbf{v}_i$ und einen Typ (**Walker**: langsam, **Runner**: schnell, ca. 20 %).
Mit $\mathbf{d} = \mathbf{P}_\text{Target} - \mathbf{x}_i$, $d = \|\mathbf{d}\|$, $\mathbf{e}_r = \mathbf{d}/d$ und $\mathbf{e}_t = (-e_{r,y},\, e_{r,x})$ wirkt:

| Anteil | Beschleunigung |
|---|---|
| Zielverfolgung | $\mathbf{a}_\text{att} = k_\text{att}\,\mathbf{e}_r$ (Runner: $\times 1{,}8$) |
| Wirbel | $\mathbf{a}_\text{sw} = k_\text{sw}\,\dfrac{R_\text{sw}}{R_\text{sw} + d}\,\mathbf{e}_t$ |
| Abstoßung | $\mathbf{a}_\text{rep} = \sum_{j:\, d_{ij} < R} k_\text{rep}\left(1 - \dfrac{d_{ij}}{R}\right)\dfrac{\mathbf{x}_i - \mathbf{x}_j}{d_{ij}}$ |

Integration (Euler-Cromer) mit Dämpfung und Begrenzung:

$$\mathbf{v}^{n+1} = (\mathbf{v}^n + \Delta t\,\mathbf{a})(1 - c\,\Delta t), \qquad \|\mathbf{v}^{n+1}\| \le v_\text{max}(\text{Typ}), \qquad \mathbf{x}^{n+1} = \mathbf{x}^n + \Delta t\,\mathbf{v}^{n+1}$$

An den Kartenrändern wird reflektiert. Dringt ein Agent in ein Kreishindernis ein, wird er auf die Oberfläche zurückgeschoben und die Normalkomponente der Geschwindigkeit gespiegelt.

**Spatial Grid:** Die Nachbarsuche nutzt ein Gitter mit Zellgröße $R = 3$ m. Es wird pro Schritt per Counting Sort aufgebaut (Zählen, Präfixsumme, Einsortieren). Pro Agent werden die eigene Zelle und die 8 Nachbarzellen durchsucht, gedeckelt auf 24 Kandidaten. Der Startpunkt im Zellring rotiert mit dem Agentenindex. Ohne diese Rotation bevorzugt die gedeckelte Stichprobe immer dieselbe Seite, und die ganze Horde driftet systematisch in eine Richtung.

## B.2 – Thread-Sicherheit durch Double-Buffering

```
Step(dt, p):
  BuildGrid()                       // seriell, liest StateCurrent
  Parallel.For(0, N, i =>           // liest NUR StateCurrent, schreibt NUR StateNext[i]
      UpdateAgent(i, current, next))
  Swap(StateCurrent, StateNext)     // Referenztausch, kein Kopieren
```

- Kein Agent schreibt in den Lesepuffer, deshalb gibt es kein Tearing. Jeder Index $i$ wird von genau einem Thread geschrieben, Locks oder `Interlocked` sind daher unnötig.
- Das Ergebnis ist unabhängig von $p$ und bitgleich zur sequentiellen Schleife (Test `SequentialAndParallel_ProduceIdenticalStates`).
- Bei einem Abbruch mitten im Schritt wird nicht getauscht. `StateCurrent` bleibt damit ein konsistenter Zustand.
- Der Zielpunkt ist ein unveränderliches `record`. Der UI-Thread tauscht nur die Referenz aus (atomar), der Worker liest sie einmal pro Schritt. So kann der Worker nie ein „halbes“ Ziel lesen, bei dem X schon neu ist und Y noch alt.

## B.3 – Reaktives Dashboard

- `BtnStart_Click` ist `async void` und startet die Endlosschleife mit `await Task.Run(...)`. Der UI-Thread bleibt frei.
- **Not-Aus:** Die `CancellationTokenSource` wird an `Task.Run`, `Parallel.For` (über `ParallelOptions`) und an die serielle Schleife übergeben (Prüfung alle 4096 Agenten). Die `OperationCanceledException` wird im `try/catch/finally` abgefangen.
- **Gedrosselte Rückmeldung:** Der Worker meldet höchstens etwa alle 33 ms (ca. 30 Hz) über `IProgress<FrameTelemetry>`, und nur wenn die UI den letzten Frame abgeholt hat (`Interlocked.CompareExchange`). Damit läuft die Message-Queue nicht voll.
- **Pixel-Double-Buffering:** Der Worker zeichnet in `_backBuffer` und tauscht dann unter einem kurzen `lock` mit `_frontBuffer`. Nur der UI-Thread ruft `WritePixels` auf, weil `WriteableBitmap` Thread-Affinität hat und ein Aufruf aus dem Worker eine `InvalidOperationException` werfen würde.
- **Live-Umschaltung:** Checkbox (sequentiell oder `Parallel.For`) und Thread-Slider schreiben `volatile`-Felder, die der Worker vor jedem Schritt liest. Die Wirkung ist ohne Neustart sofort in Bild und Telemetrie sichtbar.
- **Live-Speedup:** Der gleitende Mittelwert der Schrittzeit wird je Thread-Anzahl geführt. Die Referenz $T_1$ kommt aus 3 sequentiellen Schritten beim Start und wird aktualisiert, sobald man auf „sequentiell“ umschaltet.

<!-- TODO Screenshot: Dashboard im Parallel-Modus (Horde + Telemetrie) -->
<!-- TODO Screenshot: gleiche Szene sequentiell (FPS-Einbruch) -->

## B.4 – Skalierungsreihe & Amdahl

Für jedes $p \in \{1, 2, 4, \dots, P_\max\}$ wird eine frische Simulation mit Seed 42 erzeugt. Nach 3 unvermessenen Schritten (JIT-Warmup) folgen 20 vermessene Schritte. Die Arbeit ist dadurch für jedes $p$ identisch.

$$S(p) = \frac{T_1}{T_p}, \qquad E(p) = \frac{S(p)}{p}, \qquad s = \frac{1/S(p) - 1/p}{1 - 1/p}$$

Zusätzlich wird der **Grid-Anteil** gemessen, also die Zeit des seriellen Counting Sort relativ zur Gesamtzeit. Er ist eine direkt gemessene Untergrenze für den seriellen Anteil und lässt sich mit dem aus $S(p)$ zurückgerechneten $s$ vergleichen.

**Messung** (Hardware: `TODO CPU, Kerne/Threads`, Release-Build, $N = 100\,000$):

| $p$ | ms/Schritt | $S(p)$ | $E(p)$ | $s$ (Amdahl) | Grid-Anteil |
|---:|---:|---:|---:|---:|---:|
| 1 | TODO | 1,00 | 100 % | – | TODO |
| 2 | TODO | TODO | TODO | TODO | TODO |
| 4 | TODO | TODO | TODO | TODO | TODO |
| 8 | TODO | TODO | TODO | TODO | TODO |
| … | | | | | |

<!-- TODO Screenshot: DataGrid nach der Skalierungsreihe -->

### Diskussion

<!-- TODO an die eigenen Messwerte anpassen -->

- **Serieller Anteil:** Der Grid-Aufbau ist bewusst seriell. Mit wachsendem $p$ schrumpft nur die Kraftberechnung, der Grid-Anteil an der Schrittzeit steigt und begrenzt nach Amdahl den Speedup auf $S_\max = 1/s$.
- **Abflachen ab der Zahl physischer Kerne:** Hyperthreads teilen sich Rechenwerke und Caches. Zusätzlich ist die Nachbarsuche speicherlastig, weil sie zufällig auf `StateCurrent[j]` zugreift. Ab einer gewissen Thread-Zahl begrenzt die Speicherbandbreite, nicht mehr die Rechenleistung.
- **Overhead von `Parallel.For`:** Die Arbeit pro Agent ist klein (wenige µs), deshalb fallen Delegate-Aufrufe und Partitionierung ins Gewicht. Bei kleinem $N$ (z. B. 2000) lohnt sich die Parallelisierung kaum.
- **Messunsicherheit:** Turbo-Boost (hohe Taktrate bei wenigen aktiven Kernen) begünstigt $T_1$ und drückt damit $S(p)$. Hintergrundprozesse, Energiesparmodus und thermisches Drosseln streuen die Werte. Am besten mehrfach messen und mit Netzteil.

## Unit-Tests

| Test | prüft |
|---|---|
| `SequentialAndParallel_ProduceIdenticalStates` | bitgleiches Ergebnis für 1 vs. 4 Threads (keine Race Conditions) |
| `Step_SwapsBuffersAndLeavesReadBufferUntouched` | Referenztausch, Lesepuffer bleibt während des Schritts unverändert |
| `SpeedLimit_IsRespectedForAllAgents` | $\lVert\mathbf{v}\rVert \le v_\max$ |
| `Agents_StayInsideWorldAndOutsideObstacles` | Ränder und Kreishindernisse |
| `SpatialGrid_ContainsEveryAgentExactlyOnce` | Counting Sort ist eine Permutation |
| `Agent_MovesTowardsTarget` | Zielverfolgung |
| `CancelledToken_ThrowsAndKeepsState` | Abbruch wirft `OperationCanceledException`, Zustand bleibt konsistent |
| `Amdahl_GoldenReference` | $S(4) = 2{,}285714$ bei $s = 0{,}25$ und Umkehrung |
| `ScalingSeries_StartsWithSequentialBaseline` | $S(1) = E(1) = 1$ |
| `DefaultThreadCounts_ArePowersOfTwoPlusMax` | $p \in \{1, 2, 4, \dots, P_\max\}$ |
