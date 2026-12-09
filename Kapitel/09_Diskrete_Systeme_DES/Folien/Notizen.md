# Notizen zu Kapitel 9: Diskrete Dynamische Modelle (DES & Monte-Carlo)

## Didaktische Leitlinien & Pacing-Lehren aus Termin 08

### 1. Konsequenz aus Termin 08 (Pacing-Kalibrierung)
- **Befund aus Termin 08:** Bei 38 Hauptfolien (inkl. Quiz 03 + Showcase) wurde im Hörsaal nur bis **Folie 19** (Einstieg Abschnitt 8.3) geschafft — reale Taktung lag bei ca. 4,5–5,5 Min. pro Inhaltsfolie inkl. Rückfragen, Live-Demo und Mitmach-Phasen.
- **Umsetzung für Termin 09:** Termin 09 hat **kein** Moodle-Quiz (Quiz 04 folgt erst zu Beginn von T10). Das Hauptdeck wurde gezielt von 71 Altfolien (7 Abschnitte, ~215 Min.) auf **29 straffe Hauptfolien in 4 ausgewogenen Abschnitten** verdichtet (~70 Min. Linter-Basis = ~100 Min. reale Hörsaalzeit inkl. Live-Demo & Diskussion).
- **Zeit-Checkpoints (150 Min. gesamt):**
  - `00–15 Min.`: Live-Showcase & Code-Defense Termin 08 (Folie 2)
  - `15–45 Min.`: Brücke + Abschnitt 9.1 (DES, Kontrast $\Delta t$ vs. FEL, Live-Blick in `DynamischWarteschlange`, Activity 1 Hand-Trace)
  - `45–75 Min.`: Abschnitt 9.2 (Flächenintegral `areaUnderL`, `QueueSystem.cs`, $M/M/c/K$ & Little's Gesetz, Activity 2 Rechnen)
  - `75–90 Min.`: **15 Min. Pause**
  - `90–110 Min.`: Abschnitt 9.3 (Exponential-Inversionsmethode `1.0 - NextDouble()`, Kausalität Normal vs. Log-Normal & Box-Muller)
  - `110–138 Min.`: Abschnitt 9.4 (Monte-Carlo $\mathcal{O}(1/\sqrt{R})$, `Parallel.For` + Prime-Stride-Seeds, Activity 3 Code-Defense)
  - `138–150 Min.`: Zusammenfassung, Hinweis auf Anhänge A–C, Ausblick T10 & Hausübungs-Briefing (inkl. 5–10 Min. Fragepuffer)

### 2. Prüfungs- & Übungsabdeckung (Quiz 04 & Aufgabenblatt 09)
- **Quiz 04 (T10):** Alle 4 Kapitel-09-Fragen sind direkt im Hauptdeck verankert:
  - `Q4.1`: $M/M/c/K$ & Little's Gesetz mit Blocking ($\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$) $\to$ Abschnitt 9.2 + Activity 2.
  - `Q4.3`: Zeitgewichtetes Flächenintegral `areaUnderL` vor Zustandsänderung $\to$ Abschnitt 9.2 (`Flaechenintegral_Kontrast.svg`, `QueueSystem.cs`, Activity 2).
  - `Q4.6`: Inversionsmethode & `1.0 - rng.NextDouble()` gegen `Math.Log(0.0)` $\to$ Abschnitt 9.3 + Activity 3.
  - `Q4.8`: `PriorityQueue<SimEvent, double>` ($\mathcal{O}(\log n)$), Next-Event-Time-Advance & Kendall-Stabilität ($\rho < 1$) $\to$ Abschnitte 9.1 & 9.2.
- **Hausübung Stufe 1 (`1.1`–`1.4`):**
  - `1.1`: `waitingQueue.Count >= Capacity` in `QueueSystem.cs` (Folie 12) + Golden Reference Numbers ($\bar{L}_q = 3{,}20$, $\bar{W} = 1{,}00\,\mathrm{min}$ bei $\lambda=4, \mu=5$, Folie 14).
  - `1.2`: Box-Muller & Log-Normal in `LogNormalDistribution.cs` (Folie 20).
  - `1.3`: `Parallel.For` mit `seed = 42 + r * 104729` und $R = 100$ in `MainWindow.xaml.cs` (Folie 23).
  - `1.4`: `DesTests.cs` (`dotnet test`) & Verifikation gegen Little's Gesetz.

### 3. Auslagerung in Anhänge A–C (Selbststudium)
- **Anhang A:** Domänenbeispiele (Produktion, Netze), abstrakter Formalismus $(f, g, L)$, vollständige Einzelklassen (`State`, `Event`, `Simulation`, `ArrivalEvent`, `DepartureEvent`) und `ScottPlot`-Auswertungsplots.
- **Anhang B:** Ausführliche PDF/CDF-Kurven, Herleitung der Inversionsmethode, 3-stufiger Polarkoordinaten-Beweis von Box-Muller und Log-Normal-Parameterumrechnung.
- **Anhang C:** 2-Pass-Varianzfalle, katastrophale Auslöschung, Welford-Algorithmus (1962), Chan-Golub-LeVeque-Merge (1979) und `ParallelWelfordAccumulator`.
