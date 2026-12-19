# Termin 09 – Track A: Automobil-Lackierstraße M/M/3/25 mit Priorität & Little's Gesetz

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling, B.Sc. Automatisierungstechnik, FH OÖ Campus Wels  
**Technologie:** C# 12 / .NET 8, WPF, `PriorityQueue`, TPL `Parallel.For`, ScottPlot 5, MSTest

Eine Lackierstraße mit drei Roboterkabinen wird als diskrete Ereignissimulation modelliert. Karosserien kommen als Poisson-Strom an (λ = 4/h), jede Kabine lackiert exponentialverteilt (μ = 1,5/h). Vor den Kabinen liegt ein Puffer für höchstens K = 25 Karosserien, ist er voll, wird abgewiesen. 20 % der Aufträge sind Express und überholen im Puffer die Standard-Aufträge, laufende Lackierungen werden aber nicht unterbrochen.

**Kurzfassung**
* **Stufe 1:** Little stimmt mit $\lambda_\text{eff}$ exakt, mit dem naiven λ liegt es um etwa $P_\text{Block}$ daneben (1,9 % bei K = 10, 23 % bei Überlast). Log-normale Bedienzeiten erhöhen $\bar L_q$ bei gleicher Auslastung von 3,2 auf 7,4.
* **Track A:** $\bar L = 8{,}0620$ und $\lambda_\text{eff}\bar W = 8{,}0620$ (Fehler $3\cdot10^{-6}$). Express wartet 0,21 h, Standard 1,64 h. 100 Replikationen à 5000 h ergeben $\bar W = 1{,}991 \pm 0{,}024$ h, der analytische Wert 2,001 h liegt im Intervall.

---

## 1. Aufbau und Bedienung

```
Vorlage/
├── DiscreteEventSimulation/                Stufe 1 (Aufgaben 1.1–1.3)
├── DiscreteEventSimulation.Tests/          Stufe 1, 5 Tests (Aufgabe 1.4)
├── DiscreteEventSimulation.TrackA/         Track A
│   ├── Engine/        FutureEventList (PriorityQueue), SimEvent, ExponentialSampler (Inversion)
│   ├── Models/        CarBody, PriorityBuffer (Express vor Standard), PaintShopConfig
│   ├── Simulation/    PaintShopSimulation (Ereignisschleife), PaintShopResult
│   ├── Analysis/      MmckAnalytics (M/M/c/K-Formeln), MonteCarlo (Parallel.For), Tabelle/Plotdaten
│   └── MainWindow     Oberfläche mit ScottPlot, docs/ = Diagramme für diesen Bericht
└── DiscreteEventSimulation.TrackA.Tests/   25 Tests
```

Start: `DiscreteEventSimulation.TrackA` als Startprojekt. Tests: `dotnet test` im Ordner `Vorlage` (30 Tests).

In der Oberfläche sind λ, μ, c, K, Express-Anteil, Simulationsdauer und die Monte-Carlo-Einstellungen änderbar. *Einzellauf simulieren* rechnet 50 000 h (Seed 42) und füllt die Kennzahlentabelle, den Little-Nachweis, das Histogramm und den Pufferverlauf. *Monte-Carlo* rechnet 100 Replikationen mit den Seeds $42 + r\cdot104729$. *Plots als PNG speichern* legt die Diagramme in `docs/` ab.

---

## 2. Stufe 1 – Basisaufgabe

| Aufgabe | Umsetzung |
|---|---|
| 1.1 | `QueueSystem.cs`: `waitingQueue.Count >= Capacity`. K begrenzt jetzt nur den Wartepuffer, im System sind höchstens $c + K$ |
| 1.2 | `LogNormalDistribution.cs`: Box-Muller $Z = \sqrt{-2\ln U_1}\cos(2\pi U_2)$, $X = e^{\mu_\ln + \sigma_\ln Z}$ |
| 1.3 | `MainWindow.xaml.cs`: 100 Replikationen mit `Parallel.For`. Jeder Lauf schreibt nur in seinen Index r, daher ist kein Lock nötig |
| 1.4 | eigener Test `TestLogNormalBoxMullerPositiveAndMean` (alle Werte > 0, Mittelwert < 5 % Abweichung). 5/5 bestanden |

Die Ergebnisse gelten für λ = 4/min, μ = 5/min, $T_\text{max}$ = 20 000 min:

| Fall | $\bar L_q$ | $P_\text{Block}$ | Little mit $\lambda_\text{eff}$ | Little naiv |
|---|---:|---:|---:|---:|
| M/M/1, K = ∞ (analytisch 3,20) | 3,173 | – | 0,000 % | 0,09 % |
| M/M/1, K = 10 | 2,314 | 1,75 % | 0,000 % | 1,87 % |
| K = 10, λ = 6/min (Überlast) | 6,548 | 18,75 % | 0,000 % | 23,03 % |
| M/D/1 (analytisch 1,60) | 1,605 | – | | |
| log-normal, σ = 0,40 min | 7,351 | – | | |

Nach Pollaczek-Khinchine gilt $L_q = \frac{\rho^2(1+C_s^2)}{2(1-\rho)}$. Mit $C_s = 0$ / 1 / 2 ergibt das 1,6 / 3,2 / 8,0. Die Auslastung ist in allen Fällen dieselbe, nur die Streuung der Bedienzeit ändert sich.

Bei der Monte-Carlo-Rechnung schrumpft das 95%-CI von ±0,040 min (R = 5) auf ±0,008 min (R = 100), also etwa um $\sqrt{20}$. Mit den 100 Seeds der Vorlage liegt $W = 1{,}00$ knapp außerhalb des Intervalls (0,987 ± 0,008). Mit anderen Seed-Sätzen liegt es innerhalb. Das ist also Zufall: Ein 95%-Intervall verfehlt den wahren Wert in 5 % der Fälle. Dazu kommt eine kleine Verzerrung nach unten, weil jeder Lauf mit leerem System startet.

---

## 3. Track A – Umsetzung

**Ereignisschleife (A.1).** Die Uhr springt immer auf das nächste Ereignis der Future Event List: $t \leftarrow t_\text{event}$. Ein fester Zeitschritt kommt nicht vor.
* *Arrival:* Die nächste Ankunft wird bei $t + \tau$ eingeplant, mit $\tau = -\ln(1-U)/\lambda$. Ist eine Kabine frei, startet die Lackierung sofort und ein Departure wird eingeplant. Sonst kommt die Karosserie in den Puffer, und wenn auch der voll ist, wird sie abgewiesen.
* *Departure:* Die Kabine wird frei und holt sich sofort den Auftrag mit der höchsten Priorität aus dem Puffer.

**Priorität (A.2).** Der Puffer ist eine `PriorityQueue<CarBody, (int Priority, long Sequence)>`. Express (0) steht damit vor Standard (1). Die laufende Nummer sorgt für FIFO innerhalb einer Klasse, weil die .NET-`PriorityQueue` bei gleicher Priorität keine Reihenfolge garantiert. Unterbrochen wird nie: Eine Ankunft nimmt nur eine *freie* Kabine.

**Statistik (A.3).** Jede Karosserie speichert $t_\text{in}$, $t_\text{start}$ und $t_\text{out}$. Zwischen zwei Ereignissen ist der Zustand konstant, deshalb sind die Zeitintegrale exakte Rechtecksummen:

$$\bar L = \frac{1}{T}\sum_i L(t_i)\,(t_{i+1}-t_i), \qquad \lambda_\text{eff} = \frac{N_\text{served}}{T}, \qquad P_\text{Block} = \frac{N_\text{rejected}}{N_\text{total}}$$

Das wird getrennt für Express und Standard berechnet. Als unabhängige Referenz dient die geschlossene M/M/c/K-Lösung mit $N = c + K$ Plätzen:

$$p_n = p_{n-1}\cdot\frac{\lambda}{\min(n, c)\,\mu}, \qquad P_\text{Block} = p_N$$

**Monte-Carlo (A.4).** `Parallel.For` über 100 Läufe. Jeder Lauf hat eigene `Random`-Instanzen, das Ergebnis ist bitgleich mit einer sequenziellen Schleife. Das Konfidenzintervall ist $\bar W \pm 1{,}96\,s_W/\sqrt{R}$.

---

## 4. Ergebnisse

**Einzellauf** (Seed 42, 50 000 h, knapp 400 000 Ereignisse, Rechenzeit etwa 0,1 s):

| Größe | Express | Standard | Gesamt | analytisch M/M/3/25 |
|---|---:|---:|---:|---:|
| $P_\text{Block}$ | 0,495 % | 0,535 % | 0,527 % | 0,484 % |
| $\lambda_\text{eff}$ [1/h] | 0,791 | 3,193 | 3,985 | 3,981 |
| $\bar W$ [h] | 0,876 | 2,308 | 2,023 | 2,001 |
| $\bar W_q$ [h] | 0,211 | 1,638 | 1,355 | 1,334 |
| $\bar L$ | 0,693 | 7,369 | 8,062 | 7,964 |
| $\bar L_q$ | 0,167 | 5,231 | 5,398 | 5,310 |

**Little's Gesetz:**

$$\lambda_\text{eff} = \frac{199\,230}{50\,000\ \text{h}} = 3{,}9846\ \text{h}^{-1}, \qquad \lambda_\text{eff}\,\bar W = 3{,}9846\cdot 2{,}0233 = 8{,}0620 = \bar L \quad (\text{Fehler } 3\cdot10^{-6})$$

Für $\bar L_q$ und für beide Klassen einzeln stimmt es ebenso. Mit dem naiven λ = 4/h kommt $\lambda\bar W = 8{,}093$ heraus, ein Fehler von 0,39 %.

![Verweilzeiten](docs/verweilzeiten.png)

Express-Aufträge sind fast nur so lange im System, wie die Lackierung dauert ($1/\mu = 0{,}67$ h). Standard-Aufträge haben einen langen Ausläufer bis über 8 h.

![Pufferverlauf](docs/pufferverlauf.png)

**Monte-Carlo** (100 × 5000 h):

| | Mittelwert ± 95%-CI | analytisch |
|---|---:|---:|
| $\bar W$ [h] | 1,991 ± 0,024 | 2,001 ✓ |
| $\bar W_\text{Express}$ / $\bar W_\text{Standard}$ [h] | 0,878 ± 0,003 / 2,269 ± 0,030 | |
| $P_\text{Block}$ | 0,503 ± 0,033 % | 0,484 % ✓ |

![Monte-Carlo](docs/montecarlo.png)

---

## 5. Diskussion

**λ_eff vs. λ.** Bei K = 25 ist $P_\text{Block}$ nur 0,5 %. Deshalb ist auch der naive Fehler klein und liegt sogar unter der 1-%-Grenze. Systematisch falsch ist er trotzdem: Bei K = 5 beträgt er 9 %, bei Überlast (λ = 6/h, $P_\text{Block}$ = 25 %) schon 34 %. Der Code verwendet deshalb immer $\lambda_\text{eff}$.

**Little gilt pfadweise.** Der Fehler von $3\cdot10^{-6}$ ist kein Zufall. $\int L\,\mathrm dt$ und $\sum W$ zählen dieselben Karosserie-Stunden, nur in anderer Reihenfolge. Abweichungen entstehen allein durch die Karosserien, die bei $T_\text{max}$ noch in der Kabine sind. Ob das *Modell* stimmt, zeigt daher erst der Vergleich mit der M/M/3/25-Lösung.

**Priorität verschiebt nur die Wartezeit.** Am Gesamtbestand ändert die Priorität nichts, weil alle Aufträge gleich lange lackiert werden. Der gewichtete Mittelwert der Wartezeiten bleibt gleich (Erhaltungssatz nach Kleinrock):

$$0{,}2\cdot 0{,}211 + 0{,}8\cdot 1{,}638 = 1{,}353 \approx \bar W_q = 1{,}355\ \text{h}$$

Ein Express spart gegenüber FIFO etwa 1,1 h, jeder Standard-Auftrag zahlt dafür etwa 0,3 h. Die Cobham-Formel für unbegrenzten Puffer passt für Express (0,216 h), überschätzt aber Standard (1,94 h). Der Grund: Abgewiesen werden genau die Standard-Aufträge, die am längsten warten würden.

**Einschwingen.** Jeder Lauf startet leer, der stationäre Bestand liegt aber bei 8. Die ersten Stunden liefern deshalb zu kurze Wartezeiten. Optional lässt sich eine Aufwärmphase einstellen: Mit 500 h kommt $\bar W = 1{,}994$ statt 1,991 h heraus. Standardmäßig steht sie wie im Aufgabenblatt auf 0.

---

## 6. Tests

25 Tests für Track A, zusammen mit Stufe 1 sind es 30. Sie prüfen unter anderem:
* FEL chronologisch, Inversionsmethode (Handrechnung, Mittelwert und Varianz)
* Puffer: Express vor Standard, FIFO je Klasse, voller Puffer weist auch Express ab
* Analytik gegen geschlossene Formeln (M/M/1/K, Erlang-B, Erlang-C)
* Simulation gegen M/M/3/25, Little < 1 % für alle Klassen, naiver Fehler bei Überlast
* Keine Lackierung wird unterbrochen, keine Kabine doppelt belegt, kein Standard startet, während ein Express wartet
* `Parallel.For` reproduzierbar und gleich der sequenziellen Schleife, 95%-CI enthält den analytischen Wert

Als Gegenprobe habe ich die Priorität testweise abgeschaltet. Dann schlagen drei Tests fehl.

---

## 7. Vorgreif-Sperre und Modellgrenzen

* Reine DES über `PriorityQueue`: kein Timer, kein `Thread.Sleep`, kein festes Δt, keine DGL und kein Zero-Crossing.
* Exponentielle Lackierzeiten und Poisson-Ankünfte wurden gewählt, damit die M/M/c/K-Formeln als Referenz dienen. Eine echte Lackierstraße läuft eher getaktet und hätte deutlich kürzere Wartezeiten.
* Abgewiesene Karosserien kommen nicht zurück. Rüstzeiten (Farbwechsel) und Roboterausfälle sind nicht modelliert.
* Eine neue Karosserie nimmt immer die freie Kabine mit der kleinsten Nummer. Deshalb ist Kabine 1 stärker ausgelastet (92 %) als Kabine 3 (85 %).
