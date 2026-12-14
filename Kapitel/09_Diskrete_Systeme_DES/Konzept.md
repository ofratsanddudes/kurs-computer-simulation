# Termin-Steckbrief T09: Diskrete Dynamische Systeme: Ereignissimulation (DES) & Monte-Carlo

**Dokument-ID:** `Kapitel/09_Diskrete_Systeme_DES/Konzept.md`  
**Rahmendokumente:** [`01_Didaktik_und_Lernziele.md`](../../Konzept/01_Didaktik_und_Lernziele.md) | [`02_Semestermatrix_und_Abhaengigkeiten.md`](../../Konzept/02_Semestermatrix_und_Abhaengigkeiten.md) | [`03_Beurteilung_und_Pruefungen.md`](../../Konzept/03_Beurteilung_und_Pruefungen.md)

---

## 1. Artefakte, Abgrenzung, Vorgreif-Sperre & Kapitel-Schnittstellen
- **Foliensätze & Abgrenzung Hauptdeck vs. Anhänge:**
  - **Hauptfoliensatz (Pflichtstoff für Vorlesung & Live-Autarkie):** [`Folien/Folien.md`](./Folien/Folien.md) — fokussierter 3-Abschnitts-Durchlauf in **115 Min. Nettozeit** (ohne Quiz):
    - *9.1: Diskrete Ereignissimulation (DES) & Next-Event Time Advance* (Ereignistypen `EventType`/`SimEvent`, Zustandsvariablen `isBusy`/`waitingQueue`/`clock`/`fel`, vollständige `if/else`-Zustandsübergänge in C#, durchgerechnetes Beispiel + Hand-Trace-Aktivität)
    - *9.2: Programmatische Zufallszahlenerzeugung & Inversionsmethode* (Gleichverteilung `NextDouble()`, Inversionsmethode mit Numerik-Schutz `1.0 - rng.NextDouble()`, stochastische Kausalität $T > 0$ & Box-Muller/Log-Normal in C#)
    - *9.3: Monte-Carlo-Methoden, Konfidenz & TPL-Parallelisierung* (`Parallel.For`, deterministische Seeds `42 + r * 104729`, C#-Auswertung von Mittelwert, Streuung und $95\,\%$-Konfidenzintervall)
  - **Vertiefungs- & HÜ-Referenz-Anhänge:**
    - [`Folien/Folien_Anhang_A_DES_Formalismus_und_Implementierung.md`](./Folien/Folien_Anhang_A_DES_Formalismus_und_Implementierung.md) (Domänenbeispiele Produktion/Netze, abstrakter DES-Formalismus $(\vec{z}, f, g, L)$, vollständige C#-Klassen `State`/`Event`/`ArrivalEvent`/`DepartureEvent`, Mehrkanal-Erweiterung $c > 1$ & `ScottPlot`-Plots)
    - [`Folien/Folien_Anhang_B_Verteilungen_und_Herleitungen.md`](./Folien/Folien_Anhang_B_Verteilungen_und_Herleitungen.md) (Exponential-/Normal-PDF/CDF, analytische Herleitung von Inversionsmethode & Box-Muller-Polarkoordinaten sowie Log-Normal-Parameterumrechnung)
    - [`Folien/Folien_Anhang_C_Welford_Chan_und_Parallele_Reduktion.md`](./Folien/Folien_Anhang_C_Welford_Chan_und_Parallele_Reduktion.md) (2-Pass-Varianzfalle, katastrophale Auslöschung, Welford-Algorithmus (1962), Chan-Merge (1979) & `ParallelWelfordAccumulator`)
    - [`Folien/Folien_Anhang_D_Warteschlangentheorie_und_Littles_Gesetz.md`](./Folien/Folien_Anhang_D_Warteschlangentheorie_und_Littles_Gesetz.md) (Vollständige Referenz für HÜ 09 & Selbststudium: zeitgewichtetes Flächenintegral `areaUnderL`, Exponentialverteilung $\lambda/\mu$, Kendall-Notation $A/S/c/K$, Auslastung $\rho$, Puffer $K$ mit Blocking $P_{\text{Block}}$ / $\lambda_{\text{eff}}$, Little's Gesetz, Kontrollwerte $M/M/1$, Prioritäten & Selbsttest)
- **Übungsblatt & Vorlage:** [`Aufgabenblatt.md`](./Uebung/Aufgabenblatt.md) | **Moodle-Text:** [`Text.md`](./Moodle/Text.md) | [`DiscreteEventSimulation.sln`](./Uebung/Vorlage/DiscreteEventSimulation.sln)
- **Vorgreif-Sperre (Technologie-Stand T09):** `PriorityQueue<TEvent, double>`, Next-Event-Time-Advance, Inversionsmethode, Box-Muller, Little's Gesetz. *Strikte Tabus:* Noch keine hybride Zero-Crossing-Bisektion (erst T10).
- **Kapitel-Brücken & Quiz-Zuordnung:**
  - **Rückwärts ($\leftarrow$):** [`T04`](../04_Telemetrie_und_ScottPlot/Konzept.md) (Welford-Online-Varianz für Konfidenzintervalle, `MSAGL` & `ScottPlot 5`) sowie [`T06`](../06_Multithreading_und_TPL/Konzept.md) (`Parallel.For` für parallele Monte-Carlo-Replikationen).
  - **Vorwärts ($\to$):** [`T10`](../10_Hybride_Dynamik_Synthese/Konzept.md) (Diskrete Zustandsübergänge / Events verschmelzen mit den kontinuierlichen ODEs aus [`T08`](../08_DGL_und_SFunctions/Konzept.md)).
  - **Geprüft in:** **Quiz 04** (zu Beginn von [`T10`](../10_Hybride_Dynamik_Synthese/Konzept.md), prüft Kap. 08–09).

## 2. Lernziele der Vorlesung (Bloom-Kaskade)
1. **Verstehen:** Ereignisgesteuerter Zeitsprung ($t \leftarrow t_{\text{next}}$) statt Festschritt-Polling, Kendall-Notation ($M/M/c/K$), zeitgewichtetes Flächenintegral $\frac{1}{T}\int_0^T N(t)\,\mathrm{d}t$ und Little's Gesetz ($\bar{L} = \lambda_{\text{eff}}\bar{W}$ mit $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$).
2. **Anwenden:** Zufallszahlenerzeugung via Inversionsmethode ($-\frac{1}{\lambda}\ln(1-U)$) und Box-Muller (Log-Normal) sowie parallele Monte-Carlo-Replikationen mit 95 %-Konfidenzintervallen (optional Welford/Chan in Anhang C) implementieren.
3. **Erschaffen & Evaluieren:** Eine industrielle Lackierstraße ($M/M/c/K$) bzw. einen Freizeitpark mit VIP-Fastpass-Prioritäten zur Engpass- und Pufferdimensionierung simulieren.

## 3. Zweistufige Hausübung (`Einheit 09`) & Showcase-Fokus
- **Stufe 1 – Basisaufgabe (`1.1`–`1.4`):**
  - `1.1`: Endliche Wartepuffer-Kapazität `waitingQueue.Count >= Capacity` ($K$), Abweisungsrate $P_{\text{Block}}$ und effektiven Durchsatz $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$ in `QueueSystem.cs` (mit zeitgewichtetem Flächenintegral `areaQueueLength`/`areaSystemCount`) umsetzen.
  - `1.2`: Log-Normal-Bedienzeiten via Box-Muller-Transformation (`1.0 - _random.NextDouble()`) in `LogNormalDistribution.cs` implementieren und den $M/G/1$-Effekt analysieren.
  - `1.3`: Parallele Monte-Carlo-Replikationen ($R = 100$) mit `Parallel.For` und deterministischem Prime-Stride-Seed (`42 + r * 104729`) sowie $95\,\%$-Konfidenzintervall in `MainWindow.xaml.cs` aktivieren.
  - `1.4`: Little's Gesetz ($\bar{L} = \lambda_{\text{eff}}\bar{W}$), $M/M/1$-Grenzfall ($\bar{L}_q = 3{,}20$, $\bar{W} = 1{,}00\,\text{min}$) und Log-Normal-Kausalität via `DesTests.cs` (`dotnet test`) verifizieren.
- **Stufe 2 – Wahlmodell (10 Pkt.):**
  - **Track A (`A.1`–`A.4` – Automobil-Lackierstraße $M/M/c/K$):** Mehrkanal-Abfertigung ($c$ Kabinen, Puffer $K$), Auslegungsstudie für $P_{\text{Block}} < 1\,\%$ und $\bar{W}_q < 6\,\text{min}$ inklusive Nachweis von Little's Gesetz.
  - **Track B (`B.1`–`B.4` – Theme Park Rush / Rollercoaster Queue):** Freizeitpark-Station mit Non-Preemptive Priority Queuing (VIP-Fastpass vs. Normal-Ticket), getrennter Wartezeitstatistik und Monte-Carlo-Sensitivitätsstudie über den VIP-Anteil.
- **Showcase- & Code-Defense-Fokus (zu Beginn von T10):** Warum liefert das ungewichtete Mittel über die Event-Zeitpunkte ein falsches $\bar{L}$? Was passiert im Live-Stresstest, wenn $\lambda \to c\mu$ ($\rho \to 1$) gesetzt wird?
