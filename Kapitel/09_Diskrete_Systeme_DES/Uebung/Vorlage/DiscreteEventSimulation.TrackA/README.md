# Termin 09 – Track A: Automobil-Lackierstraße M/M/3/25 mit Priorität & Little's Gesetz

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling  
**Studiengang:** B.Sc. Automatisierungstechnik, 5. Semester, FH OÖ Campus Wels  
**Technologie:** C# 12 / .NET 8, WPF, `PriorityQueue<TElement, TPriority>`, TPL `Parallel.For`, ScottPlot 5.0.55, MSTest  
**Basis:** Vorlage `DiscreteEventSimulation` (Stufe 1) des Termins 09

Eine Lackierstraße mit drei parallelen Roboterkabinen wird als diskrete Ereignissimulation (DES) modelliert. Karosserien kommen als Poisson-Strom an (λ = 4/h), jede Kabine lackiert exponentialverteilt (μ = 1,5/h). Davor liegt ein Puffer für höchstens K = 25 Karosserien. Ist er voll, wird die Karosserie auf eine Notfallspur abgeleitet. 20 % der Aufträge sind Eilaufträge (Express), sie überholen im Puffer alle wartenden Standard-Aufträge. Eine Kabine, die schon lackiert, wird dabei aber nicht unterbrochen. Die Simulation springt über eine Future Event List von Ereignis zu Ereignis. Sie weist Little's Gesetz mit der effektiven Ankunftsrate nach, vergleicht alles mit der geschlossenen M/M/c/K-Lösung und rechnet 100 Replikationen parallel für ein 95%-Konfidenzintervall.

**Kurzfassung**
* **Stufe 1:** $K$ begrenzt jetzt nur den Wartepuffer. Little stimmt mit $\lambda_\text{eff}$ exakt, mit dem naiven λ weicht es um etwa $P_\text{Block}$ ab (1,9 % bei K = 10, 23 % im Überlastfall). Log-normale Bedienzeiten blähen $\bar L_q$ bei gleicher Auslastung von 3,2 auf 7,4 auf.
* **Track A, Little:** Bei $T_\text{max}$ = 50 000 h ist $\bar L = 8{,}0620$ und $\lambda_\text{eff}\bar W = 8{,}0620$, der relative Fehler liegt bei $3\cdot10^{-6}$. Mit K = 25 ist $P_\text{Block}$ aber nur 0,5 %, daher ist auch der naive Fehler klein (0,4 %). Erst bei Überlast (λ = 6/h) wird er mit 34 % deutlich.
* **Track A, Priorität:** Express wartet im Mittel 0,21 h, Standard 1,64 h (FIFO für alle wäre 1,33 h). Der Gesamtbestand ändert sich durch die Priorität nicht.
* **Track A, Monte-Carlo:** Bei 100 × 5000 h ist $\bar W = 1{,}991 \pm 0{,}024$ h. Der analytische Wert 2,001 h liegt im Intervall. Alle 100 Läufe brauchen zusammen etwa eine halbe Sekunde.

---

## 1. Bedienung

| Element | Funktion |
| :--- | :--- |
| *λ, μ, c, K* | Ankunftsrate [1/h], Bedienrate je Kabine [1/h], Anzahl Kabinen, Pufferplätze (Standard 4 / 1,5 / 3 / 25) |
| *Express-Anteil* | Anteil der Eilaufträge in % (Standard 20) |
| *T_max Einzellauf* | Simulationsdauer des Einzellaufs in h (Standard 50 000) |
| *Pufferverlauf bis* | bis zu dieser Zeit wird der Zustand nach jedem Ereignis für das Diagramm mitgeschrieben (Standard 300 h) |
| *Replikationen R* / *Dauer je Replikation* | Monte-Carlo-Einstellungen (Standard 100 × 5000 h) |
| *Aufwärmphase* | wird vor jede Replikation gehängt und nicht ausgewertet (Standard 0 h wie im Aufgabenblatt, siehe Abschnitt 7) |
| *Einzellauf simulieren* | ein Lauf mit Seed 42, füllt Tabelle, Little-Nachweis, Histogramm und Pufferverlauf |
| *Monte-Carlo (Parallel.For)* | R Replikationen mit Seeds $42 + r\cdot104729$, Konfidenzintervall und Streudiagramm |
| *Plots als PNG speichern* | speichert die drei Diagramme in `docs/` (1200 × 600 px) für diesen Bericht |
| Tab *Kennzahlen & Little's Gesetz* | Tabelle Express / Standard / Gesamt / analytisch, rechts der Rechenweg für Little und die Monte-Carlo-Auswertung |
| Tab *Verweilzeiten* | Histogramm von $W = t_\text{out} - t_\text{in}$ je Klasse (relative Häufigkeit), Mittelwerte als Linien |
| Tab *Monte-Carlo* | $\bar W_r$ jeder Replikation, Gesamtmittel, 95%-CI und analytischer Wert |
| Tab *Pufferverlauf* | wartende Karosserien $L_q(t)$ und belegte Kabinen als Treppenkurve, Puffergrenze K |
| Statuszeile | ρ, $P_\text{Block}$, $\lambda_\text{eff}$, Anzahl Ereignisse, Rechenzeit |

Beide Simulationen laufen über `Task.Run` im Hintergrund, die Oberfläche bleibt währenddessen bedienbar. Beim Start werden Einzellauf und Monte-Carlo automatisch einmal gerechnet.

---

## 2. Aufbau

```
Vorlage/
├── DiscreteEventSimulation/                Stufe 1 (Vorlage, Aufgaben 1.1–1.3)
├── DiscreteEventSimulation.Tests/          Stufe 1, 5 Unit-Tests (Aufgabe 1.4)
├── DiscreteEventSimulation.TrackA/         Track A (dieses Projekt)
│   ├── Engine/SimEvent.cs                  Ereignis (Arrival / Departure) mit Zeitstempel, Karosserie, Kabine
│   ├── Engine/FutureEventList.cs           FEL: PriorityQueue<SimEvent, double>
│   ├── Engine/ExponentialSampler.cs        Inversionsmethode τ = −ln(1 − U)/λ
│   ├── Models/CarBody.cs                   Karosserie mit t_in, t_start, t_out, Klasse, Kabine
│   ├── Models/PriorityBuffer.cs            Puffer mit Kapazität K, Express vor Standard, FIFO je Klasse
│   ├── Models/PaintShopConfig.cs           Parameter (λ, μ, c, K, Express-Anteil, T_max, Aufwärmphase)
│   ├── Simulation/PaintShopSimulation.cs   Ereignisschleife, Zeitintegrale, Statistik
│   ├── Simulation/PaintShopResult.cs       Kennzahlen je Klasse, Little-Fehler, Kabinenauslastung
│   ├── Analysis/MmckAnalytics.cs           geschlossene M/M/c/K-Lösung, Erlang-C, Cobham-Näherung
│   ├── Analysis/MonteCarlo.cs              Parallel.For-Replikationen, Konfidenzintervall
│   ├── Analysis/KpiTable.cs                Tabelle und Texte für die Oberfläche
│   ├── Analysis/PlotData.cs                Histogrammklassen, Quantil, Treppenkurve
│   ├── Themes/DarkTheme.xaml               Dark Mode (wie Termin 08)
│   ├── MainWindow.xaml(.cs)                Oberfläche, drei ScottPlot-Diagramme, PNG-Export
│   └── docs/                               Diagramme für diesen Bericht
└── DiscreteEventSimulation.TrackA.Tests/   25 Unit-Tests (MSTest)
```

| Klasse | Aufgabe |
|---|---|
| `FutureEventList` | min-Heap über die Ereigniszeit. `Schedule` und `Next` in $O(\log n)$ |
| `ExponentialSampler` | `Inverse(u, λ)` als reine Funktion (testbar), `Sample(rnd, λ)` mit eigener `Random`-Instanz je Lauf |
| `PriorityBuffer` | `PriorityQueue<CarBody, (int Priority, long Sequence)>`. Die laufende Nummer macht die Reihenfolge innerhalb einer Klasse FIFO, weil die .NET-`PriorityQueue` bei gleicher Priorität keine Reihenfolge garantiert |
| `PaintShopSimulation` | Ereignisschleife: Arrival und Departure getrennt behandelt, alle Zeitintegrale und Zähler |
| `MmckAnalytics` | Geburts-Todes-Prozess für M/M/c/K als unabhängige Referenz zur Simulation |
| `MonteCarlo` | R Läufe mit `Parallel.For`, jeder Lauf schreibt nur in seinen Index r |

Track A ist ein eigenes Projekt in der gemeinsamen Projektmappe `DiscreteEventSimulation.sln` und hängt nicht von Stufe 1 ab. Stufe 1 bleibt im Projekt `DiscreteEventSimulation` und kann unverändert abgegeben werden.

Start: `DiscreteEventSimulation.TrackA` als Startprojekt.  
Tests: `dotnet test` im Ordner `Vorlage` (alle 30 Tests) bzw. `dotnet test DiscreteEventSimulation.TrackA.Tests`

---

## 3. Stufe 1 – Basisaufgabe

| Aufgabe | Umsetzung |
|---|---|
| 1.1 Puffergrenze | `Models/QueueSystem.cs`: Abfrage `waitingQueue.Count >= Capacity` statt `totalInSystem >= Capacity`. $K$ zählt jetzt nur die Wartenden, im System sind höchstens $c + K$ Einheiten |
| 1.2 Box-Muller | `Random/LogNormalDistribution.cs`: $Z = \sqrt{-2\ln U_1}\cos(2\pi U_2)$, $X = e^{\mu_\ln + \sigma_\ln Z}$. $U_1, U_2 \in (0, 1]$, damit $\ln U_1$ endlich bleibt |
| 1.3 Monte-Carlo | `MainWindow.xaml.cs`: `replications = 100`, Schleife als `Parallel.For(0, replications, r => …)` mit Seed $42 + r\cdot104729$. Jede Replikation erzeugt ihr eigenes `QueueSystem` und schreibt nur in `meanWPerRun[r]`, deshalb ist kein Lock nötig |
| 1.4 Tests | eigener Test `TestLogNormalBoxMullerPositiveAndMean`: 10 000 Stichproben alle $> 0$, Mittelwert auf < 5 % bei `Mean`, Streuung größer als die Hälfte der Soll-Standardabweichung (der Platzhalter `return Mean` würde daran scheitern). `dotnet test`: 5/5 bestanden |

**Ergebnisse** (GUI-Standardwerte λ = 4/min, μ = 5/min, c = 1, $T_\text{max}$ = 20 000 min, Seed 42):

| Fall | $\bar L_q$ | $\bar L$ | $\bar W$ [min] | $P_\text{Block}$ | Little mit $\lambda_\text{eff}$ | Little naiv mit λ |
|---|---:|---:|---:|---:|---:|---:|
| M/M/1, K = ∞ (analytisch 3,20 / 4,00 / 1,00) | 3,173 | 3,975 | 0,995 | – | 0,000 % | 0,09 % |
| M/M/1, K = 10 (analytisch $P_\text{Block}$ = 1,84 %) | 2,314 | 3,101 | 0,790 | 1,75 % | 0,000 % | 1,87 % |
| M/M/1, K = 10, λ = 6/min (Überlast) | 6,548 | 7,524 | 1,543 | 18,75 % | 0,000 % | 23,03 % |
| M/D/1 (Platzhalter vor 1.2, analytisch $\bar L_q$ = 1,60) | 1,605 | 2,404 | 0,602 | – | | |
| M/G/1 log-normal, σ = 0,40 min | 7,351 | 8,147 | 2,039 | – | | |

Bei Blockierung weicht das naive $\lambda\bar W$ um $\lambda/\lambda_\text{eff} - 1 \approx P_\text{Block}/(1 - P_\text{Block})$ ab. Im Überlastfall sind das 23 %.

Der **Pollaczek-Khinchine-Effekt** folgt aus

$$L_q = \frac{\rho^2\,(1 + C_s^2)}{2\,(1-\rho)}, \qquad C_s = \frac{\sigma_\text{service}}{1/\mu}$$

* Deterministisch ($C_s = 0$): $L_q = 0{,}64/0{,}4 = 1{,}60$
* Exponentiell ($C_s = 1$): $L_q = 3{,}20$
* Log-normal mit $\sigma = 0{,}40$ min bei Mittelwert 0,20 min ($C_s = 2$): $L_q = 0{,}64 \cdot 5 / 0{,}4 = 8{,}0$

Die Auslastung ist in allen drei Fällen dieselbe (ρ = 80 %). Die Simulation liefert 7,35, also etwas weniger als 8,0. Das liegt an der starken Rechtsschiefe: Die seltenen sehr langen Bedienzeiten, die den Mittelwert hochziehen, kommen auch in 20 000 min nur selten vor, deshalb konvergiert der Mittelwert langsam.

**Monte-Carlo:**

| R | $\bar W$ [min] | $s_W$ [min] | SE [min] | 95%-CI |
|---:|---:|---:|---:|---:|
| 5 | 0,9683 | 0,0459 | 0,0205 | ± 0,0403 |
| 100 | 0,9866 | 0,0396 | 0,0040 | ± 0,0078 |

Das Intervall wird um den Faktor $\sqrt{20} \approx 4{,}5$ schmäler (0,0403 → 0,0078, gemessen Faktor 5,2, weil auch $s_W$ zufällig schwankt). Es ist schmäler als die ±0,015 min aus dem Aufgabenblatt.

**Ehrlicher Hinweis:** Mit genau diesen 100 Seeds liegt $W = 1{,}00$ *nicht* im Intervall [0,979; 0,994]. Ich habe nachgeprüft, ob das ein Programmfehler ist, und andere Seed-Sätze bei sonst gleichen Einstellungen gerechnet:

| Seeds | $\bar W$ | CI | Abstand zu 1,00 in SE |
|---|---:|---:|---:|
| $42 + r\cdot104729$ (Vorlage) | 0,9866 | ± 0,0078 | −3,4 |
| $43 + r\cdot104729$ | 0,9926 | ± 0,0086 | −1,7 |
| $1000 + r\cdot7919$ | 0,9954 | ± 0,0084 | −1,1 |
| zufällige Seeds (2 Sätze) | 0,9973 / 1,0033 | ± 0,008 | −0,7 / +0,8 |

Mit anderen Seeds liegt 1,00 im Intervall. Es ist also kein Fehler, sondern zum Teil Zufall: Ein 95%-Intervall verfehlt den wahren Wert per Definition in 5 % der Fälle. Dazu kommt eine kleine Verzerrung nach unten, weil jeder Lauf mit leerem System startet und die Anfangsphase zu kurze Wartezeiten liefert. Für Track A habe ich deshalb eine optionale Aufwärmphase eingebaut (Abschnitt 7).

---

## 4. Grundlagen: Ereignisdiskrete Simulation und Little's Gesetz

Zwischen zwei Ereignissen ändert sich in einem Wartesystem nichts. Statt die Zeit in festen Schritten $\Delta t$ fortzuschreiben, springt die Uhr deshalb direkt zum nächsten Ereignis:

$$t \leftarrow t_\text{event} = \min_{e \in \text{FEL}} t_e$$

Die Future Event List ist ein min-Heap (`PriorityQueue<SimEvent, double>` mit der Ereigniszeit als Priorität). Ein Ereignis plant seine Folgeereignisse selbst ein:

* **Arrival** bei $t$: nächste Ankunft bei $t + \tau$, $\tau \sim \text{Exp}(\lambda)$. Ist eine Kabine frei, startet die Lackierung sofort und ein Departure bei $t + \tau_s$, $\tau_s \sim \text{Exp}(\mu)$, wird eingeplant. Sonst kommt die Karosserie in den Puffer, oder sie wird abgewiesen, wenn dort schon $K$ warten.
* **Departure** bei $t$: Die Kabine wird frei und holt sich sofort den Auftrag mit der höchsten Priorität aus dem Puffer.

**Inversionsmethode:** Aus $F(\tau) = 1 - e^{-\lambda\tau} = U$ folgt $\tau = -\ln(1 - U)/\lambda$. `Random.NextDouble()` liefert $U \in [0, 1)$, damit ist $1 - U \in (0, 1]$ und $\ln(0)$ kann nicht auftreten.

**Zeitgewichtete Mittelwerte:** Weil der Zustand zwischen zwei Ereignissen konstant ist, ist das Integral eine exakte Summe von Rechtecken:

$$\bar L = \frac{1}{T}\int_0^T L(t)\,\mathrm dt = \frac{1}{T}\sum_i L(t_i)\,(t_{i+1} - t_i)$$

**Little's Gesetz** $\bar L = \lambda_\text{eff}\,\bar W$ verknüpft diesen Zeitmittelwert mit dem Mittelwert über die Karosserien. Wichtig ist, welche Rate eingesetzt wird: Abgewiesene Karosserien sind nie im System und tragen weder zu $\bar L$ noch zu $\bar W$ bei. Richtig ist deshalb

$$\lambda_\text{eff} = \frac{N_\text{served}}{T} = \lambda\,(1 - P_\text{Block}), \qquad P_\text{Block} = \frac{N_\text{rejected}}{N_\text{total}}$$

**Analytische Referenz M/M/c/K:** Mit $N = c + K$ Plätzen und $a = \lambda/\mu$ ist

$$p_n = p_0 \cdot \begin{cases} \dfrac{a^n}{n!} & n \le c \\[2mm] \dfrac{a^c}{c!}\left(\dfrac{a}{c}\right)^{n-c} & c < n \le N \end{cases}, \qquad P_\text{Block} = p_N$$

(Poisson-Ankünfte sehen das System im Zeitmittel, PASTA). Daraus folgen $\bar L = \sum n\,p_n$ und $\bar L_q = \sum_{n>c}(n-c)\,p_n$, $\bar W$ und $\bar W_q$ ergeben sich über Little. `MmckAnalytics` rechnet die $p_n$ rekursiv ($p_n = p_{n-1}\cdot a/\min(n, c)$), damit keine Fakultäten überlaufen. Für Track A:

| $P_\text{Block}$ | $\lambda_\text{eff}$ [1/h] | $\bar L$ | $\bar L_q$ | $\bar W$ [h] | $\bar W_q$ [h] | Kabinenauslastung |
|---:|---:|---:|---:|---:|---:|---:|
| 0,484 % | 3,9806 | 7,964 | 5,310 | 2,001 | 1,334 | 88,5 % |

Die Priorität ändert an diesen Gesamtwerten nichts. Alle Karosserien haben dieselbe Bedienzeitverteilung, und eine Kabine bleibt nie leer, solange jemand wartet. Die Anzahl im System verläuft daher genau wie bei FIFO, nur die Reihenfolge ist eine andere.

---

## 5. Track A – Umsetzung

* **A.1 Multi-Server-Logik:** `CarBody?[] cabin` mit $c = 3$ Plätzen. Bei einer Ankunft nimmt `Array.IndexOf(cabin, null)` die erste freie Kabine. Pro Kabine ist höchstens ein Departure in der FEL. Drei getrennte Zufallsströme (Ankunftszeit, Auftragsklasse, Bedienzeit), jeweils aus dem Lauf-Seed abgeleitet. Die Puffergrenze wird nur geprüft, wenn alle Kabinen belegt sind:

  ```csharp
  int free = Array.IndexOf(cabin, null);
  if (free >= 0)                    StartService(body, free, t);   // sofort lackieren
  else if (!buffer.TryEnqueue(body)) rejected[(int)cls]++;         // Puffer voll -> Notfallspur
  ```

* **A.2 Nicht-unterbrechende Priorität:** Der Puffer sortiert nach dem Tupel (Priorität, laufende Nummer). Eine Express-Karosserie (0, n) steht damit vor jeder Standard-Karosserie (1, m), innerhalb einer Klasse gilt FIFO. „Nicht unterbrechend“ ergibt sich aus dem Ablauf: Eine Ankunft schaut nur, ob eine Kabine *frei* ist, und verdrängt nie einen laufenden Auftrag. Eine Kabine holt sich erst beim eigenen Departure den nächsten Auftrag. Der volle Puffer weist auch Express-Aufträge ab. Die Priorität gilt nur für die Reihenfolge, nicht für den Platz.

* **A.3 Statistik und Little:** Jede Karosserie trägt $t_\text{in}$, $t_\text{start}$, $t_\text{out}$, Bedienzeit und Kabine. Vor jedem Ereignis wird der alte Zustand über $[t_\text{last}, t]$ aufintegriert, getrennt nach Klasse:

  $$\int L_{q,k}\,\mathrm dt \mathrel{+}= n_{q,k}\,\Delta t, \qquad \int L_k\,\mathrm dt \mathrel{+}= (n_{q,k} + n_{\text{Kabine},k})\,\Delta t, \qquad k \in \{\text{Express}, \text{Standard}\}$$

  Daraus ergeben sich $\bar L$ und $\bar L_q$ je Klasse und gesamt. Little wird für Gesamtsystem, Warteschlange *und* beide Klassen einzeln geprüft (jeweils mit dem $\lambda_\text{eff}$ der Klasse). Das Ergebnis enthält zusätzlich den Fehler mit naivem λ.

* **A.4 Monte-Carlo:** `MonteCarlo.Run` startet `Parallel.For(0, R, r => …)` mit Seed $42 + r\cdot104729$. Jeder Lauf hat eigene `Random`-Instanzen und schreibt nur in seinen Array-Index. Das Ergebnis ist deshalb bitgleich mit einer sequenziellen Schleife, egal welcher Thread welchen Lauf rechnet (Test `ParallelRun_IsReproducible_AndEqualsSequential`). Für $\bar W$, $\bar W_\text{Express}$, $\bar W_\text{Standard}$, $\bar L$ und $P_\text{Block}$ wird

  $$\text{CI}_{95\%} = \bar W \pm 1{,}96\cdot\frac{s_W}{\sqrt{R}}, \qquad s_W = \sqrt{\frac{1}{R-1}\sum_{r}\bigl(\bar W_r - \bar W\bigr)^2}$$

  berechnet. Das Verweilzeit-Histogramm zeigt beide Klassen als relative Häufigkeit nebeneinander, sonst würde man die Express-Balken neben den viermal so vielen Standard-Aufträgen kaum sehen.

---

## 6. Ergebnisse

### Einzellauf (Seed 42, $T_\text{max}$ = 50 000 h, 399 518 Ereignisse)

| Größe | Express | Standard | Gesamt | analytisch |
|---|---:|---:|---:|---:|
| $N_\text{total}$ | 39 766 | 160 522 | 200 288 | |
| $N_\text{rejected}$ | 197 | 858 | 1 055 | |
| $P_\text{Block}$ | 0,495 % | 0,535 % | 0,527 % | 0,484 % |
| $\lambda_\text{eff}$ [1/h] | 0,7914 | 3,1932 | 3,9846 | 3,9806 |
| $\bar W$ [h] | 0,876 | 2,308 | 2,023 | 2,001 |
| $\bar W_q$ [h] | 0,211 | 1,638 | 1,355 | 1,334 |
| max. $W_q$ [h] | 2,25 | 13,84 | 13,84 | |
| $\bar L$ | 0,693 | 7,369 | 8,062 | 7,964 |
| $\bar L_q$ | 0,167 | 5,231 | 5,398 | 5,310 |
| Kabinenauslastung | | | 92,0 / 89,0 / 85,3 % | 88,5 % |

**Nachweis Little's Gesetz:**

$$P_\text{Block} = \frac{1\,055}{200\,288} = 0{,}527\,\%, \qquad \lambda_\text{eff} = \frac{199\,230}{50\,000\ \text{h}} = 3{,}9846\ \text{h}^{-1}$$

$$\bar L = 8{,}0620 \qquad\text{vs.}\qquad \lambda_\text{eff}\,\bar W = 3{,}9846 \cdot 2{,}0233 = 8{,}0620 \qquad\Rightarrow\qquad \text{Fehler } 2{,}9\cdot10^{-6} \ll 1\,\%$$

$$\bar L_q = 5{,}3984 \qquad\text{vs.}\qquad \lambda_\text{eff}\,\bar W_q = 5{,}3984 \qquad\Rightarrow\qquad \text{Fehler } 2\cdot10^{-14}$$

Je Klasse: Express $0{,}6932 = 0{,}7914 \cdot 0{,}876$ (Fehler 0), Standard $7{,}3689$ vs. $7{,}3688$ (Fehler $3\cdot10^{-6}$).

Mit naiv eingesetztem λ = 4/h: $\lambda\,\bar W = 8{,}0931$, Fehler 0,39 %. Das ist kleiner als $P_\text{Block}/(1-P_\text{Block}) = 0{,}53\,\%$, weil im Lauf zufällig etwas mehr als 4 Karosserien pro Stunde ankamen ($N_\text{total}/T = 4{,}006$/h).

Express-Aufträge überholen die Schlange und warten im Mittel nur 0,21 h, gut eine Viertelstunde. Ihre Verweilzeit von 0,88 h besteht also fast nur aus der Lackierzeit $1/\mu = 0{,}67$ h. Standard-Aufträge warten dafür 1,64 h statt 1,33 h bei FIFO. Interessant: Der Anteil der Aufträge, die überhaupt warten müssen, ist für beide Klassen gleich (je etwa 79,5 %). Ob man wartet, hängt nur davon ab, ob alle drei Kabinen belegt sind. Die Priorität entscheidet nur, *wie lange*.

![Verweilzeiten](docs/verweilzeiten.png)

Express (gelb) hat eine schmale Verteilung knapp über der Lackierzeit. Standard (blau) hat einen langen Ausläufer bis etwa 8 h. Die letzte Klasse sammelt alle Werte über dem 99,5%-Quantil (bis 14 h).

![Pufferverlauf](docs/pufferverlauf.png)

Der Pufferverlauf zeigt, wie unregelmäßig die Last ist. In den ersten 30 h baut sich durch eine zufällige Häufung von Ankünften eine Schlange bis zur Grenze K = 25 auf, in dieser Zeit werden Karosserien abgewiesen. Danach schwankt der Puffer meist zwischen 0 und 15. Die Kabinen (türkis) sind fast immer alle drei belegt.

### Monte-Carlo (A.4): 100 Replikationen à 5000 h, Seeds 42 + r·104729

| Größe | Mittelwert | 95%-CI | analytisch |
|---|---:|---:|---:|
| $\bar W$ [h] | 1,9913 | ± 0,0241 → [1,967; 2,015] | 2,0006 ✓ |
| $\bar W_\text{Express}$ [h] | 0,8783 | ± 0,0028 | (Cobham, K = ∞: 0,882) |
| $\bar W_\text{Standard}$ [h] | 2,2693 | ± 0,0296 | |
| $P_\text{Block}$ | 0,503 % | ± 0,033 % | 0,484 % ✓ |
| max. Little-Fehler über alle 100 Läufe | 0,34 % | | < 1 % ✓ |

$s_W = 0{,}1227$ h, $\text{SE} = 0{,}0123$ h. Rechenzeit für alle 100 Läufe zusammen etwa 0,5 s.

![Monte-Carlo](docs/montecarlo.png)

Mit 500 h Aufwärmphase vor jedem Lauf: $\bar W = 1{,}9940 \pm 0{,}0234$ h. Der Mittelwert rückt etwas näher an 2,001 h, das Intervall enthält den analytischen Wert in beiden Fällen.

### Puffergröße und Überlast (Einzellauf 50 000 h)

| K | $P_\text{Block}$ analytisch | $P_\text{Block}$ sim. | $\bar W$ [h] analytisch / sim. | $\bar W_{q,E}$ [h] | $\bar W_{q,S}$ [h] | max. $W_{q,S}$ [h] | Little naiv |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 30,44 % | 30,45 % | 0,667 / 0,668 | 0 | 0 | 0 | 43,6 % |
| 5 | 8,11 % | 8,30 % | 1,058 / 1,065 | 0,163 | 0,453 | 4,7 | 8,9 % |
| 10 | 3,49 % | 3,60 % | 1,406 / 1,416 | 0,192 | 0,884 | 6,6 | 3,6 % |
| **25** | **0,48 %** | **0,53 %** | **2,001 / 2,023** | **0,211** | **1,638** | **13,8** | **0,4 %** |
| 50 | 0,03 % | 0,03 % | 2,236 / 2,316 | 0,216 | 2,002 | 18,2 | 0,1 % |

| λ [1/h] | ρ | $P_\text{Block}$ ana. / sim. | $\lambda_\text{eff}$ | $\bar L$ | $\bar W$ [h] | Little mit $\lambda_\text{eff}$ | Little naiv |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 4,0 | 0,889 | 0,48 / 0,53 % | 3,985 | 8,06 | 2,02 | 0,0003 % | 0,39 % |
| 4,5 | 1,000 | 3,59 / 3,77 % | 4,335 | 14,80 | 3,41 | 0,013 % | 3,8 % |
| 6,0 | 1,333 | 25,01 / 25,27 % | 4,487 | 25,11 | 5,60 | 0,006 % | **33,7 %** |

K = 0 ist das reine Verlustsystem (Erlang-B, 30,4 %). Bei λ = 6/h ist das System überlastet ($\rho > 1$). Ohne Puffergrenze würde es instabil werden, mit $K = 25$ stellt sich ein Gleichgewicht ein: $\lambda_\text{eff}$ ist auf knapp unter $c\mu = 4{,}5$/h begrenzt, der Puffer ist praktisch immer voll, und jede vierte Karosserie wird abgewiesen.

---

## 7. Diskussion

**Little's Gesetz ist kein statistischer Näherungssatz.** Der Fehler von $3\cdot10^{-6}$ ist kein Zufall. Auf jedem einzelnen Simulationspfad gilt

$$\int_0^T L(t)\,\mathrm dt = \sum_{\text{Karosserien}} (\text{Zeit im System innerhalb } [0, T])$$

denn beide Seiten zählen dieselben Karosserie-Stunden, einmal über die Zeit summiert, einmal über die Karosserien. Abweichen kann nur der Rand: Karosserien, die bei $T_\text{max}$ noch lackiert werden, stecken im Integral, aber nicht in $\bar W$. Bei $\bar L_q$ ist der Fehler sogar $10^{-14}$, weil bei $T_\text{max}$ zufällig niemand im Puffer stand. Der Nachweis „< 1 %“ prüft deshalb vor allem, ob die Buchführung stimmt: zeitgewichtetes Integral, richtiges $\lambda_\text{eff}$, abgewiesene Einheiten nicht mitgezählt. Ob das *Modell* stimmt, zeigt erst der Vergleich mit der unabhängigen M/M/3/25-Lösung: $P_\text{Block}$, $\bar L$, $\bar W$ liegen in der Einzelsimulation 1–9 % daneben, im Monte-Carlo-Mittel innerhalb des Konfidenzintervalls.

**λ_eff vs. λ bei K = 25.** Laut Leitfrage 1 führt das naive λ „bei K = 25 zu einem eklatanten Rechenfehler“. Bei den Track-A-Parametern stimmt das nicht ganz: $P_\text{Block}$ ist nur 0,48 %, der naive Fehler also ebenfalls etwa 0,5 % und liegt sogar *unter* der 1-%-Grenze aus A.3. Ein Lauf mit naivem λ würde den Nachweis zufällig bestehen. Der Fehler ist trotzdem systematisch: Er wächst mit $P_\text{Block}$, und in der Tabelle oben erreicht er bei K = 5 schon 9 %, bei Überlast 34 %. Deshalb verwendet der Code immer $\lambda_\text{eff} = N_\text{served}/T$. Im Bericht und in der Oberfläche wird der naive Wert nur zum Vergleich angezeigt.

**Priorität verschiebt nur die Wartezeit.** Für nicht-unterbrechende Priorität gilt der Erhaltungssatz von Kleinrock: Bei gleicher Bedienzeitverteilung ist der mit $\lambda_k$ gewichtete Mittelwert der Wartezeiten unabhängig von der Reihenfolge. Geprüft:

$$\frac{39\,569 \cdot 0{,}211 + 159\,661 \cdot 1{,}638}{199\,230} = 1{,}355\ \text{h} = \bar W_q \text{ gesamt}$$

Das liegt nahe am FIFO-Wert 1,334 h der M/M/3/25-Lösung. Ein Express-Auftrag spart gegenüber FIFO im Mittel $1{,}355 - 0{,}211 = 1{,}14$ h Wartezeit. Bezahlt wird das von den vier Standard-Aufträgen, die auf jeden Express kommen, mit je $1{,}638 - 1{,}355 = 0{,}28$ h mehr ($0{,}2 \cdot 1{,}14 \approx 0{,}8 \cdot 0{,}28$). Je größer der Express-Anteil, desto kleiner wird der Vorteil, weil sich die Eilaufträge dann gegenseitig im Weg stehen.

**Cobham-Näherung und Pufferbegrenzung.** Für unbegrenzten Puffer gibt es die geschlossene Lösung

$$W_{q,k} = \frac{C(c, a)/(c\mu)}{(1-\sigma_{k-1})(1-\sigma_k)}, \qquad \sigma_k = \sum_{i \le k}\frac{\lambda_i}{c\mu}$$

mit der Erlang-C-Wahrscheinlichkeit $C(3;\ 2{,}67) = 0{,}7975$. Sie liefert Express 0,216 h (Simulation 0,211 h, passt) und Standard 1,940 h (Simulation 1,638 h, passt *nicht*). Der Grund: Die Puffergrenze schneidet gezielt die längsten Wartezeiten ab. Abgewiesen wird nur, wer bei 25 Wartenden ankommt, und das sind fast immer Standard-Aufträge, die ganz hinten stehen würden. Express-Aufträge betrifft das kaum, sie überholen die volle Schlange ohnehin. Mit wachsendem K nähert sich $\bar W_{q,S}$ dem Cobham-Wert, bei K = 50 liegt der Einzellauf mit 2,00 h schon im Bereich von 1,94 h.

**Ungleiche Kabinenauslastung.** Kabine 1 ist zu 92 % belegt, Kabine 3 nur zu 85 %. Das liegt an `Array.IndexOf(cabin, null)`: Ist mehr als eine Kabine frei, nimmt eine neue Karosserie immer die mit der kleinsten Nummer. Für die Kennzahlen ist das egal (alle Kabinen sind gleich schnell), in einer echten Lackierstraße würde man die Aufträge aber reihum verteilen, damit sich der Verschleiß der Roboter gleichmäßig verteilt.

**Einschwingen und Aufwärmphase.** Jeder Lauf startet mit leerem Puffer und freien Kabinen, der stationäre Mittelwert liegt aber bei 8 Karosserien im System. Die ersten Stunden liefern deshalb zu kurze Wartezeiten. Bei 50 000 h fällt das nicht ins Gewicht. Bei 5000 h je Replikation verschiebt es den Mittelwert leicht nach unten (Stufe 1: z = −3,4 bei R = 100, Track A: 1,991 statt 2,001 h). Mit 500 h Aufwärmphase rückt der Mittelwert auf 1,994 h. Das Aufgabenblatt fordert keine Aufwärmphase, deshalb steht sie standardmäßig auf 0. Statistisch ist der Unterschied bei Track A nicht signifikant (beide Intervalle enthalten 2,001 h).

**Breite des Konfidenzintervalls.** Ein Lauf von 5000 h enthält etwa 20 000 Karosserien, die Verweilzeiten aufeinanderfolgender Karosserien sind aber stark korreliert (wer hinter einer langen Schlange ankommt, wartet lange, und der nächste auch). Die Replikationsmittel streuen deshalb mit $s_W = 0{,}12$ h viel stärker, als man bei 20 000 unabhängigen Werten erwarten würde. Genau deshalb rechnet man unabhängige Replikationen statt einen einzigen langen Lauf in Stücke zu schneiden: Die $\bar W_r$ sind unabhängig, die Formel $s_W/\sqrt R$ ist gültig.

**Rechenzeit.** 50 000 h mit knapp 400 000 Ereignissen dauern etwa 0,1 s, die 100 Replikationen zusammen etwa 0,5 s. Eine Zeitschritt-Simulation mit $\Delta t = 1$ s bräuchte für denselben Zeitraum 180 Millionen Schritte, und in den allermeisten davon würde nichts passieren.

---

## 8. Unit-Tests

| Test | prüft |
|---|---|
| `FutureEventList_DequeuesInChronologicalOrder` | 10 000 zufällige Ereignisse kommen streng nach Zeit sortiert heraus |
| `Inversion_MatchesHandCalculation` | $U = 0 \to 0$, $U = 0{,}5 \to \ln 2/\lambda$, $U = 0{,}9 \to \ln 10/\mu$, kein `-Infinity` für $U \to 1$ |
| `Inversion_HasExponentialMeanAndVariance` | 200 000 Stichproben: $E = 1/\mu$ und $\text{Var} = 1/\mu^2$ auf 1 % bzw. 3 % |
| `PriorityBuffer_ExpressOvertakesStandard_FifoWithinClass` | S1, S2, E1, S3, E2 rein → E1, E2, S1, S2, S3 raus |
| `PriorityBuffer_RejectsWhenFull_EvenForExpress` | voller Puffer weist auch Express ab, kein Verdrängen |
| `Mm1K_MatchesClosedForm` | $P_\text{Block} = (1-\rho)\rho^N/(1-\rho^{N+1}) = 1{,}845\,\%$ (Stufe-1-Fall K = 10) |
| `ZeroBuffer_GivesErlangB` | K = 0: Erlang-B 30,44 %, $W = 1/\mu$ |
| `LargeBuffer_ApproachesMmcErlangC` | K = 2000: $L_q = C\rho/(1-\rho)$, $C = 0{,}7975$ |
| `TrackAReferenceValues` | $P_\text{Block}$ = 0,4844 %, $L$ = 7,9635, $L_q$ = 5,3098, $W$ = 2,0006 h |
| `MatchesMmckAnalytics` | Simulation 50 000 h vs. M/M/3/25 ($P_\text{Block}$ ± 0,25 %-Punkte, $L$ und $W$ ± 5 %) |
| `LittlesLaw_HoldsWithEffectiveRate_Below1Percent` | $L = \lambda_\text{eff}W$ und $L_q = \lambda_\text{eff}W_q$ < 1 % für Gesamt, Express, Standard |
| `NaiveGrossRate_ErrsByBlockingRatio_InOverload` | λ = 6: mit $\lambda_\text{eff}$ < 1 %, naiv ≈ $P_\text{Block}/(1-P_\text{Block})$ > 25 % |
| `BufferNeverExceedsK_AndIsReached` | maximale Pufferbelegung genau 25 |
| `ZeroBuffer_SimulationReproducesErlangB` | Simulation K = 0 ≈ Erlang-B, niemand wartet |
| `NonPreemptive_ServiceIsNeverInterrupted_AndCabinsNeverOverbooked` | $t_\text{out} - t_\text{start}$ = gezogene Bedienzeit für alle 199 230 Karosserien, keine Kabine doppelt belegt |
| `Priority_FifoWithinClass_AndExpressNeverWaitsBehindStandard` | FIFO je Klasse, und kein Standard-Auftrag startet, während ein Express wartet |
| `Priority_ExpressWaitsMuchLess_ConservationLawHolds` | $W_{q,E} < 0{,}2\,W_{q,S}$, Express ≈ Cobham, Erhaltungssatz |
| `SameSeed_GivesIdenticalRun` | gleicher Seed → gleiches Ergebnis, anderer Seed → anderes |
| `EventLoop_OnlyJumpsBetweenEvents` | Anzahl Schleifendurchläufe = Ankünfte + Abgänge (keine festen Zeitschritte) |
| `ConfidenceInterval_MatchesHandCalculation` | Werte 1…5: $\bar x = 3$, $s = \sqrt{2{,}5}$, Halbbreite $1{,}96\sqrt{0{,}5}$ |
| `ParallelRun_IsReproducible_AndEqualsSequential` | `Parallel.For` bitgleich mit sequenzieller Schleife und mit sich selbst |
| `HundredReplications_ConfidenceIntervalCoversAnalyticW` | 100 × 5000 h: CI enthält 2,0006 h, Halbbreite < 0,05 h, Express-CI klar unter Standard-CI |
| `Histogram_SumsTo100Percent_AndClampsOutliers` | Klasseneinteilung, Ausreißer in letzter Klasse, Summe 100 % |
| `Steps_BuildsStaircase` | Treppenkurve für den Pufferverlauf |
| `KpiTable_HasAllRows_AndLittleProofMentionsBothRates` | Tabelle vollständig, Trace bleibt in den Grenzen |

Als Gegenprobe habe ich die Priorität im Puffer testweise abgeschaltet (alle Aufträge mit Priorität 0). Dann schlagen drei Tests fehl: `PriorityBuffer_ExpressOvertakesStandard_FifoWithinClass`, `Priority_FifoWithinClass_AndExpressNeverWaitsBehindStandard` und `Priority_ExpressWaitsMuchLess_ConservationLawHolds`. Die Tests erkennen also einen Fehler in der Prioritätslogik.

`dotnet test`: 25/25 bestanden (zusammen mit Stufe 1: 30/30).

---

## 9. Didaktische Vorgreif-Sperre

Gemäß den Vorgaben für Termin 09:
* Reine ereignisdiskrete Simulation über `PriorityQueue`: kein `DispatcherTimer`, kein `Thread.Sleep`, kein `Task.Delay`, keine Schleife mit festem $\Delta t$.
* Keine kontinuierlichen DGL und keine Zero-Crossing-Wurzelsuche. Die Ereigniszeiten werden direkt aus den Verteilungen gezogen, es muss kein Schaltzeitpunkt gesucht werden. Die Kopplung von kontinuierlichen und diskreten Modellen kommt in Termin 10.
* Keine zusätzlichen NuGet-Pakete außer ScottPlot.WPF (wie in der Vorlage) und MSTest für die Tests.

---

## 10. Modellannahmen und Grenzen

* **Exponentielle Lackierzeiten:** In einer echten Lackierstraße ist die Zykluszeit eher fast konstant (Taktzeit des Roboterprogramms) und streut nur durch Nacharbeit. Nach Pollaczek-Khinchine (Stufe 1) wären die Wartezeiten dann deutlich kürzer. Die Exponentialverteilung ist hier gewählt, weil es dafür die geschlossene M/M/c/K-Lösung als Referenz gibt.
* **Poisson-Ankünfte:** Karosserien kommen in der Praxis aus einer getakteten Rohbaulinie, also viel gleichmäßiger. Die zufällige Häufung im Pufferverlauf (erste 30 h) wäre real seltener.
* **Abgewiesen = verloren:** Eine Karosserie auf der Notfallspur kommt im Modell nicht wieder. Real würde sie später eingeschleust und die Last erhöhen (Retrial-Queue).
* **Express-Anteil zufällig:** Jede Ankunft ist unabhängig mit 20 % Wahrscheinlichkeit ein Eilauftrag. Echte Eilserien kämen eher in Blöcken.
* **Keine Rüstzeiten, keine Ausfälle:** Farbwechsel zwischen Aufträgen und Störungen der Roboter sind nicht modelliert. Mit Farbwechseln wäre die Bedienzeit von der Reihenfolge abhängig, dann würde die Priorität auch die Gesamtleistung ändern.
* **Kabinenwahl:** immer die freie Kabine mit der kleinsten Nummer (siehe Abschnitt 7).
* **Diagramme in `docs/`:** Die PNGs in diesem Bericht sind mit denselben Simulationsdaten (Seed 42) erzeugt wie die App. Mit *Plots als PNG speichern* werden sie durch die Diagramme direkt aus der App ersetzt.
