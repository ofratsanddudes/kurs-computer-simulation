---
marp: true
theme: fhooe
header: 'Kapitel 9: Diskrete Dynamische Modelle'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 9: Diskrete Dynamische Modelle

Dieses Kapitel umfasst die folgenden Abschnitte:

- 9.1: Diskrete Ereignissimulation (DES) & Next-Event Time Advance
- 9.2: Warteschlangentheorie, Zeitintegral & Little's Gesetz
- 9.3: Stochastische Prozesse, Inversionsmethode & Kausalität
- 9.4: Monte-Carlo-Replikationen, Konfidenz & TPL-Parallelisierung

---

<!-- _class: showcase -->

### Live-Showcase & Code-Defense: Termin 08

Präsentation der Hausübung aus Termin 08 (**Stufe 1: Basisaufgabe** + **Stufe 2: Track A oder B**, [Aufgabenblatt 08](../../08_DGL_und_SFunctions/Uebung/Aufgabenblatt.md)):

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: DC-Servomotor (Industrie)
- Zustand ($i_A, \omega, \theta, x_i, T_{\text{Cu}}$)
- Vergleich Euler, Heun & RK4-Verfahren
- PID-Regler & Anti-Windup-Clamping
- Stellbegrenzung ($u_{\max}$) & Lastsprung
- *Code-Defense:* Verhalten bei Aktor-Sättigung

</div>
<div class="two">

#### Stufe 2 – Track B: SpaceX Falcon Hop (Game)
- Raketen-Schwebeflug & dynamische Landung
- Gekoppelte Translation & Drehträgheit
- Kaskadierter PID & Schubvektor-Gimbal
- Balancer gegen Inverted-Pendulum-Kippen
- *Code-Defense:* RK4-Stabilität & Parameter

</div>
</div>

> **Code-Defense (20 %):** Live-Demo am Beamer — Fokus auf Anti-Windup Clamping und RK4- vs. Euler-Stabilitätsgrenze.

---

<!-- _class: recap -->

### Kontext & Einordnung: Von kontinuierlichen Zuständen zu diskreten Ereignissen

<div class="columns top">
<div class="two">

In **T08** integrierten wir **Ordinary Differential Equations (ODE)** im $1\,\mathrm{ms}$-Raster — warum versagt das in einer Fabrik?

- **Rückblick T08:** Strom $i(t)$ und Drehzahl $\omega(t)$ ändern sich stetig — ein festes $\Delta t$ passt zur Physik.
- **Engpass heute:** In Logistiklinien passiert minutenlang nichts (Millionen Leerschritte).
- **Lösung (DES):** Eine `PriorityQueue` springt von Event zu Event — skaliert via **Task Parallel Library (TPL)** (T06).

</div>
<div class="two">

![](./Diagramme/Semester_Bruecke_T09.svg)

</div>
</div>

> **Ziel heute:** Diskrete Ereignissimulation beherrschen — von der `PriorityQueue` über Little's Gesetz und Log-Normal bis zu parallelen Monte-Carlo-Studien.

---

![bg](./Illustrationen/Abschnitt_1.jpg)

## 9.1: Diskrete Ereignissimulation (DES) & Next-Event Time Advance

Dieser Abschnitt umfasst die folgenden Inhalte:

- Warum feste Zeitschritte bei Warteschlangen und Logistik versagen
- Zustand $(N(t), B(t))$, Ereignisse ($e_A, e_D$) und die **Future Event List (FEL)**
- Der **Next-Event-Time-Advance**-Algorithmus mit `PriorityQueue`
- Hand-Trace: Durchrechnen der Ereignisliste ohne Laptop

---

### Kontrast: Fester Zeitschritt vs. Next-Event Time Advance

Diskrete Systeme ändern ihren Zustand $N(t)$ (Anzahl Einheiten im System) ausschließlich an isolierten Ereigniszeitpunkten $t$ (z. B. Ankunft $e_A$, Abfahrt $e_D$):

![](./Diagramme/Zeitschritt_vs_DES_Kontrast.svg)

> **Kernidee:** Zwischen zwei Ereignissen bleibt der Systemzustand exakt konstant — statt $300\,000$ Leerschritten mit $\Delta t = 1\,\mathrm{ms}$ genügen $4$ exakte Zeitsprünge!

---

### Blick unter die Haube: Die Ereignisschleife & `PriorityQueue`

<div class="columns top">
<div class="two">

Herzstück jeder **Diskreten Ereignissimulation (DES)** ist die **Future Event List (FEL)** als `PriorityQueue<SimEvent, double>`:

- **Zustand:** $N(t)$ (Bestand), $B(t) \in \{0, 1\}$ (Station) und Zeitintegral `areaUnderL`.
- **Schleife:** `Dequeue()` holt das nächste Event in $\mathcal{O}(\log n)$ und setzt `Clock = ev.Time`.
- **Folgeereignisse:** Ankunft $e_A$ plant nächste Ankunft (und bei freiem Server Abfahrt $e_D$ via `Enqueue` bei `Clock + Δt_next`; [Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

</div>
<div class="two">

![](./Diagramme/DES_Ereignisschleife_FEL.svg)

</div>
</div>

> **Architektur-Regel:** Niemals `Thread.Sleep` oder `DispatcherTimer` verwenden — eine echte DES simuliert $50\,000$ Betriebsstunden in wenigen Millisekunden!

---

### Anwendungsbeispiel: Warteschlangensystem in C#

<div class="columns top">
<div class="three">

![](./Screenshots/DynamischWarteschlange_Screenshot.png)

</div>
<div class="two">

In `DiscreteEventSimulation` trennen wir **FEL**, **Zustand** und **Statistik**:

- **Zustand:** `waitingQueue` (**First-In-First-Out (FIFO)**) und `busyServers` mit $0 \le \text{busy} \le c$.
- **Ankunft (`Arrival`):** Ist `busyServers < Servers`, startet Bedienung sofort; sonst `waitingQueue`.
- **Abfahrt (`Departure`):** Wartet jemand, startet der nächste Kunde; sonst `busyServers--` ([Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

</div>
</div>

> **Praxis-Check:** Jedes `Arrival`-Event erzeugt selbst das nächste `Arrival`-Event — dadurch bleibt die Ereigniskette dauerhaft in Bewegung.

---

<!-- _class: activity -->

### Aufgabe: Ereignisliste & Next-Event-Trace rechnen

Ein Einzelplatz-System ($c = 1$, Start `Clock = 0`, `Busy = false`, `Queue = 0`) verarbeitet drei Kunden (ohne Laptop):

| Kunde | Ankunft ($e_A$) | Bedienzeit | Startzustand (`Clock = 0`) |
| :--- | :---: | :---: | :--- |
| **K1** | $t = 1$ | $3$ | `State = (Busy: false, Queue: 0)` |
| **K2** | $t = 2$ | $2$ | `FEL = [(A, 1), (A, 2), (A, 5)]` |
| **K3** | $t = 5$ | $3$ | Gesucht: Verlauf bis `FEL = []` |

1. Notieren Sie bis $t = 9$ für jedes Ereignis `Clock`, `State (Busy, Queue)` und die verbleibende `FEL`.
2. Wann entsteht `(D, 4)` in der `FEL`, und warum springt `Clock` von $t = 2$ direkt auf $t = 4$?
3. Wie lange wartet jeder der drei Kunden (`K1`, `K2`, `K3`) in der Warteschlange?

> **Aufgabe:** Führen Sie den Hand-Trace **3 Minuten** im 2er-Team auf Papier durch!

---

<!-- _class: solution -->

### Auflösung: Ereignisliste & Wartezeiten

<style scoped>
table { font-size: 0.80em; line-height: 1.20; }
ol { font-size: 0.92em; line-height: 1.24; }
</style>

1. **Tabellarischer Next-Event-Trace:**

| `Clock` | Event | `State (Busy, Queue)` | `FEL` nach Ereignis | Vorgang |
| :---: | :---: | :---: | :--- | :--- |
| $0$ | Init | `(false, 0)` | `[(A,1), (A,2), (A,5)]` | Startzustand |
| $1$ | `A` | `(true, 0)` | `[(A,2), (D,4), (A,5)]` | K1 startet sofort $\to$ `(D, 1+3=4)` |
| $2$ | `A` | `(true, 1)` | `[(D,4), (A,5)]` | K2 wartet in Schlange |
| $4$ | `D` | `(true, 0)` | `[(A,5), (D,6)]` | K1 fertig; K2 startet $\to$ `(D, 4+2=6)` |
| $5$ | `A` | `(true, 1)` | `[(D,6)]` | K3 wartet in Schlange |
| $6$ | `D` | `(true, 0)` | `[(D,9)]` | K2 fertig; K3 startet $\to$ `(D, 6+3=9)` |
| $9$ | `D` | `(false, 0)` | `[]` | K3 fertig, Station leer |

2. **Zeitsprung $2 \to 4$:** `(D, 4)` entsteht bei $t = 1$; bis $t = 4$ gibt es kein Event $\implies$ `Clock` springt auf $4$.
3. **Wartezeiten $W_q$:** K1: $0$, K2: $4 - 2 = 2$, K3: $6 - 5 = 1$ ($\bar{W}_q = 1{,}0$).

> **Merksatz:** Die `FEL` garantiert strenge Chronologie — kein Event wird übersprungen, keine Leerzeit gerechnet!

---

![bg](./Illustrationen/Abschnitt_2.jpg)

## 9.2: Warteschlangentheorie, Zeitintegral & Little's Gesetz

Dieser Abschnitt umfasst die folgenden Inhalte:

- Warum der ungewichtete Mittelwert über Events den Bestand $\bar{L}$ verfälscht
- Zeitgewichtetes Flächenintegral `areaUnderL` im C#-Event-Loop
- Kendall-Notation ($M/M/1$ & $M/M/c/K$), Blocking $P_{\text{Block}}$ und Prioritäten
- Little's Gesetz mit effektivem Durchsatz $\lambda_{\text{eff}} = \lambda (1 - P_{\text{Block}})$

---

### Kontrast: Zeitgewichtetes Flächenintegral statt Event-Mittel

Bei ungleichmäßigen Ereignisabständen $\Delta t$ zählt jeder Zustand $L(t)$ proportional zu seiner **Verweildauer** (`areaUnderL` $= \sum L(t)\,\Delta t$, `meanL` $= \text{areaUnderL} / T$):

![](./Diagramme/Flaechenintegral_Kontrast.svg)

> **Was passiert ohne Zeitgewichtung?** Kurze Spitzen mit vielen Events verzerren den Mittelwert — `meanL` widerspricht dann Little's Gesetz!

---

### Der Code zu Zeitintegral & Pufferlimit (`QueueSystem.cs`)

<style scoped>
pre { font-size: 0.64em; line-height: 1.22; }
ul { font-size: 0.95em; line-height: 1.38; }
</style>

<div class="columns top">
<div class="three">

```csharp
while (!fel.IsEmpty)
{
    var ev = fel.Dequeue();
    if (ev.Time > tMax) break; // Restintervall bis tMax

    // 1. ZUERST Fläche mit altem Bestand aufsummieren
    double dt = ev.Time - lastEventTime;
    areaQueueLength += waitingQueue.Count * dt;
    areaSystemCount += (waitingQueue.Count + busyServers) * dt;
    lastEventTime = ev.Time;

    // 2. DANACH Zustand ändern (Stufe 1 - Aufgabe 1.1)
    if (ev.Type == SimEventType.Arrival)
    {
        // Nächste Ankunft vorab einplanen (t + Exp(lambda))
        if (waitingQueue.Count >= Capacity) blockedCustomers++;
        else { /* busyServers < Servers ? bedienen : waitingQueue */ }
    }
}
```

</div>
<div class="two">

#### Reihenfolge im Loop
- **1. Vor dem Wechsel:** `dt` aus `ev` (`fel`) und `lastEventTime` gewichtet `waitingQueue` + `busyServers` in `areaQueueLength` / `areaSystemCount` *(entspricht `areaUnderL`)*.
- **2. Puffer (`1.1`):** Nächste Ankunft immer vorab planen; `Capacity` trennt `blockedCustomers` von Bedienung/Queue (bis `tMax`).
- **3. Kennzahl:** `areaSystemCount / tMax` liefert $\bar{L}$ (`ScottPlot` in [Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

</div>
</div>

> **Konventions-Brücke:** Fläche immer **vor** dem Zustandswechsel addieren — sonst misst man das falsche Intervall!

---

### Warteschlangentheorie: $M/M/c/K$, Blocking & Little's Gesetz

Nach **Kendall ($A/S/c/K$)** stehen $M$ für Exponentialprozesse, $c$ Server ($\mu$), Puffer $K$ (Verlust $P_{\text{Block}}$) und $\rho = \lambda/(c\mu)$:

![](./Diagramme/MMcK_Blocking_Little.svg)

> **Kontrollformeln ($M/M/1$, $K=\infty$, $\rho < 1$):** $L = \rho/(1-\rho)$, $L_q = \rho^2/(1-\rho)$, $W = 1/(\mu - \lambda)$, $W_q = \rho/(\mu - \lambda)$ — bei $\rho \ge 1$ divergiert die Schlange!

---

### Prioritäts-Warteschlangen & Golden Reference Numbers

<div class="columns top">
<div class="two">

#### Non-Preemptive Priority (Track A & B)
- **Prinzip:** Express- bzw. **Very Important Person (VIP)**-Aufträge überholen im Puffer; laufende Jobs laufen zu Ende.
- **Zwei-Queue-Muster:** `vipQueue` liefert den nächsten Auftrag (`next`) immer vor `standardQueue`.

```csharp
var next = vipQueue.Count > 0
    ? vipQueue.Dequeue()
    : standardQueue.Dequeue();
```

</div>
<div class="two">

#### Kontrollwerte Stufe 1 ($\lambda = 4/\mathrm{min},\; \mu = 5/\mathrm{min}$)
- **Auslastung:** $\rho = \frac{4}{5} = \mathbf{0{,}80}$ ($80\,\%$ — stabil unter $1{,}0$).
- **Queue & Bestand:** $\bar{L}_q = \frac{0{,}8^2}{0{,}2} = \mathbf{3{,}20}$, $\;\bar{L} = \mathbf{4{,}00}$.
- **Zeiten:** $\bar{W}_q = \mathbf{0{,}80\,\mathrm{min}}$, $\;\bar{W} = \frac{1}{5 - 4} = \mathbf{1{,}00\,\mathrm{min}}$.
- **Puffer ($K = 10$):** Nur mit $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$ gilt $\bar{L} = \lambda_{\text{eff}}\bar{W}$ ($< 0{,}5\,\%$ Fehler)!

</div>
</div>

> **5-Sekunden-Selbsttest:** Stimmt dein Simulator bei $K = \infty$ gegen $\bar{L}_q = 3{,}20$ und $\bar{W} = 1{,}00\,\mathrm{min}$? Erst danach $K$ aktivieren!

---

<!-- _class: activity -->

### Aufgabe: Flächenintegral & Little's Gesetz mit Blocking

<style scoped>
table { font-size: 0.95em; line-height: 1.38; }
table th, table td { padding: 11px 12px; }
ol { font-size: 0.98em; line-height: 1.44; }
ol li { margin-bottom: 6px; }
</style>

Rechnen Sie beide Kernformeln an prüfungsnahen Beispielen nach (ohne Laptop):

| Teilaufgabe | Gegeben | Gesucht |
| :--- | :--- | :--- |
| **1. Zeitintegral** | $T = 8\,\mathrm{min}$; $L = 1$ auf $[0, 2)$, $L = 3$ auf $[2, 6)$, $L = 0$ auf $[6, 8)$ | `areaUnderL` und $\bar{L}$ |
| **2. Little + Blocking** | $\lambda = 20/\mathrm{h}$, $P_{\text{Block}} = 10\,\%$, $\bar{W} = 15\,\mathrm{min}$ | $\lambda_{\text{eff}}$ und Bestand $\bar{L}$ |
| **3. Stabilität** | $M/M/3$-Lackierstraße mit $\mu = 1{,}5/\mathrm{h}$ je Kabine, $\lambda = 4{,}0/\mathrm{h}$ | Auslastung $\rho$ & Stabilität |

1. Berechnen Sie `areaUnderL` und $\bar{L}$ (im Vergleich zum naiven Event-Mittel).
2. Bestimmen Sie $\lambda_{\text{eff}}$ und $\bar{L}$ (Achtung auf konsistente Zeiteinheiten!).
3. Berechnen Sie $\rho = \frac{\lambda}{c\mu}$ und prüfen Sie den Ausfall einer Kabine ($c = 2$).

> **Aufgabe:** Lösen Sie alle drei Teilaufgaben **3 Minuten** im 2er-Team!

---

<!-- _class: solution -->

### Auflösung: Flächenintegral, $\lambda_{\text{eff}}$ & Stabilität

1. **Zeitgewichtetes Flächenintegral ($T = 8\,\mathrm{min}$):**
   - $\text{areaUnderL} = 1 \cdot 2 + 3 \cdot 4 + 0 \cdot 2 = 2 + 12 + 0 = \mathbf{14{,}0}$
   - $\bar{L} = \frac{14{,}0}{8{,}0} = \mathbf{1{,}75}$ *(naives Event-Mittel $(1+3+0)/3 = 1{,}33$ wäre um $24\,\%$ zu niedrig!)*
2. **Little's Gesetz mit Blocking ($\lambda = 20/\mathrm{h}$, $P_{\text{Block}} = 0{,}10$, $\bar{W} = 15\,\mathrm{min} = 0{,}25\,\mathrm{h}$):**
   - Effektiver Durchsatz: $\lambda_{\text{eff}} = 20 \cdot (1 - 0{,}10) = \mathbf{18{,}0/\mathrm{h}}$
   - Bestand: $\bar{L} = \lambda_{\text{eff}} \cdot \bar{W} = 18{,}0\,\mathrm{h}^{-1} \cdot 0{,}25\,\mathrm{h} = \mathbf{4{,}5}$ Werkstücke *(naiv mit $\lambda$ wären es falsch $5{,}0$!).*
3. **Lackierstraße ($c = 3$, $\mu = 1{,}5/\mathrm{h}$, $\lambda = 4{,}0/\mathrm{h}$):**
   - Bei $c = 3$: $\rho = \frac{4{,}0}{3 \cdot 1{,}5} = \frac{4{,}0}{4{,}5} \approx \mathbf{0{,}889 < 1}$ (**stabil**).
   - Bei Ausfall einer Kabine ($c = 2$): $\rho = \frac{4{,}0}{3{,}0} = \mathbf{1{,}333 > 1}$ $\implies$ Puffer läuft voll, $P_{\text{Block}}$ explodiert!

> **Merksatz:** In Little's Gesetz gehören immer **zusammenpassende Einheiten** ($\mathrm{h}^{-1} \cdot \mathrm{h}$) und bei Verlusten zwingend $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$!

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## 9.3: Stochastische Prozesse, Inversionsmethode & Kausalität

Dieser Abschnitt umfasst die folgenden Inhalte:

- Von deterministischen Beispielen zu stochastischen Ankunfts- und Bedienzeiten
- Exponentialverteilung & analytische **Inversionsmethode** ohne $\ln(0)$-Singularität
- **Stochastische Kausalität ($T > 0$):** Warum Normalverteilung versagt und **Log-Normal + Box-Muller** rettet

---

### Exponentialverteilung & Inversionsmethode (`1.0 - NextDouble()`)

<style scoped>
pre { font-size: 0.66em; line-height: 1.24; margin-top: 8px; margin-bottom: 4px; }
</style>

<div class="columns top">
<div class="two">

Für Poisson-Ankünfte ($\lambda$) gilt die **Cumulative Distribution Function (CDF)** $F(x) = 1 - \mathrm{e}^{-\lambda x}$ mit $\mathbb{E}[X] = 1/\lambda$:

- **Umkehrung ($U \sim \mathcal{U}(0, 1)$):** $x = -\frac{1}{\lambda}\ln(1 - U)$ ([Anhang B](./Folien_Anhang_B_Verteilungen_und_Herleitungen.md)).
- **Warum `1.0 - rng.NextDouble()`?** .NET liefert $[0;\; 1)$ — bei $U = 0$ erzeugt `Math.Log(0.0)` ein `+Infinity` in der `PriorityQueue`!

```csharp
double u = 1.0 - rng.NextDouble(); // (0, 1]
return -Math.Log(u) / lambda;
```

</div>
<div class="two">

![](./Diagramme/Inversionsmethode_Exp.svg)

</div>
</div>

> **Merke:** $U$ und $1 - U$ sind verteilungsgleich — aber `1.0 - rng.NextDouble()` schützt die `PriorityQueue` vor `Infinity`!

---

### Kontrast: Stochastische Kausalität — Normal vs. Log-Normal

Bedienzeiten $T$ müssen strikt positiv sein ($P(T < 0) = 0$) — statt $\mathcal{N}(m, s^2)$ garantiert **Log-Normal** $X = \exp(\mu_{ln} + \sigma_{ln} Z)$ Kausalität:

![](./Diagramme/Kausalitaet_Normal_vs_LogNormal.svg)

> **Pollaczek-Khinchine-Effekt:** Bei gleichem Mittel $m = 0{,}20\,\mathrm{min}$ halbiert $M/D/1$ die Schlange ($\bar{L}_q \approx 1{,}60$), während Log-Normal ($s = 0{,}40\,\mathrm{min}$) sie stark aufbläht!

---

### Der Code zu Box-Muller & Log-Normal (`LogNormalDistribution.cs`)

<style scoped>
pre { font-size: 0.68em; line-height: 1.28; }
</style>

<div class="columns top">
<div class="three">

```csharp
// 1. Konstruktor: Parameterumrechnung (Vorlage)
double sigma2 = Math.Log(1.0 + (stdDev * stdDev) / (mean * mean));
SigmaLog = Math.Sqrt(sigma2);
MuLog = Math.Log(mean) - 0.5 * sigma2;

// 2. Sample() in Aufgabe 1.2: Box-Muller -> Log-Normal
public double Sample()
{
    double u1 = 1.0 - _random.NextDouble(); // (0, 1]
    double u2 = 1.0 - _random.NextDouble();
    double z = Math.Sqrt(-2.0 * Math.Log(u1))
             * Math.Cos(2.0 * Math.PI * u2);
    return Math.Exp(MuLog + SigmaLog * z);  // > 0
}
```

</div>
<div class="two">

#### Drei Schritte zur kausalen Zeit
1. **Log-Raum:** `mean` und `stdDev` liefern über `sigma2` `MuLog` und `SigmaLog` ([Anhang B](./Folien_Anhang_B_Verteilungen_und_Herleitungen.md)).
2. **Box-Muller:** `u1`, `u2` aus `_random` ergeben $z \sim \mathcal{N}(0, 1)$.
3. **Exp-Mapping (`Sample`):** `Math.Exp(...)` garantiert strikt $X > 0$ — keine Zeitreisen in der `FEL`.

</div>
</div>

> **Konventions-Brücke:** Nutze auch bei Box-Muller für `u1` stets `1.0 - _random.NextDouble()`, damit `Math.Log(u1)` niemals `-Infinity` liefert!

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## 9.4: Monte-Carlo-Replikationen, Konfidenz & TPL-Parallelisierung

Dieser Abschnitt umfasst die folgenden Inhalte:

- Warum ein einziger Zufallslauf (Sample Path) keine belastbare Kennzahl liefert
- **Monte-Carlo-Replikationen**, **Standardfehler (SE)** $= s / \sqrt{R}$ und $95\,\%$-Konfidenzintervall
- Deterministisches Seeding & parallele Skalierung mit `Parallel.For` (Brücke zu T06 & T04)
- Code-Defense-Check zu Kausalität, Blocking & Statistik

---

### Blick unter die Haube: Einzellauf-Falle & Konvergenz $\mathcal{O}(1/\sqrt{R})$

<div class="columns top">
<div class="two">

Ein einzelner DES-Lauf ist nur eine Stichprobe — erst $R$ unabhängige Replikationen sichern den Erwartungswert $\mathbb{E}[W]$ ab:

- **Standardfehler & 95 %-Confidence Interval (CI):**
  $$\text{SE} = \frac{s}{\sqrt{R}}, \qquad \text{CI}_{95} = \bar{W} \pm 1{,}96 \cdot \text{SE}$$
- **Kosten der Genauigkeit:** Für **halben** Fehler braucht es **$4\times$** so viele Läufe; von $R = 5$ auf $R = 100$ ($20\times$) schrumpft $\text{CI}_{95}$ um $\sqrt{20} \approx 4{,}5$ ($\pm 0{,}068 \to \pm 0{,}015$)!

</div>
<div class="two">

![](./Diagramme/Monte_Carlo_Konvergenz_CI.svg)

</div>
</div>

> **Ingenieur-Standard:** Berichte in stochastischen Simulationen **niemals** nur einen Punktwert — gib immer Mittelwert **und** $95\,\%$-Konfidenzintervall an!

---

### Der Code zu parallelen Replikationen (`Parallel.For` & Seeds)

<style scoped>
pre { font-size: 0.74em; line-height: 1.42; }
ul { font-size: 0.93em; line-height: 1.38; }
</style>

<div class="columns top">
<div class="three">

```csharp
// Stufe 1 - Aufgabe 1.3 (MainWindow.xaml.cs)
int replications = 100;
double[] meanWPerRun = new double[replications];

Parallel.For(0, replications, r =>
{
    // Deterministischer Prime-Stride-Seed je Lauf r!
    int seed = 42 + r * 104729;
    var qs = new QueueSystem(lambda, mu, servers, capacity);
    var runRes = qs.Simulate(tMaxReplication, seed);
    meanWPerRun[r] = runRes.MeanSystemTimeW;
});
```

</div>
<div class="two">

#### Rückbrücke zu T06 & T04
- **Thread-Sicherheit (T06):** Lauf `r` nutzt eigenes `qs` (`lambda`, `mu`, `servers`, `capacity`) & eigenen **Pseudo-Random Number Generator (PRNG)** für `runRes` (`tMaxReplication`) in `meanWPerRun` (`replications`).
- **Determinismus:** `seed = 42 + r * 104729` garantiert bitgenaue Läufe.
- **Große Studien:** **Welford (T04)** & **Chan-Merge** ([Anhang C](./Folien_Anhang_C_Welford_Chan_und_Parallele_Reduktion.md)).

</div>
</div>

> **Was passiert ohne eigene Seeds?** Race Conditions verzerren den **PRNG** — im Extremfall liefert `Random` dauerhaft `0.0`!

---

<!-- _class: activity -->

### Frage: Code-Defense-Check zu Kausalität, Blocking & Monte-Carlo

Beim Live-Showcase zu Beginn von Termin 10 prüfen wir Ihre DES-Engine auf drei typische Implementierungsfehler:

1. **Singularität in der Inversionsmethode:**  
   Was passiert in `PriorityQueue<SimEvent, double>`, wenn ein Student versehentlich `-Math.Log(rng.NextDouble()) / lambda` statt `1.0 - rng.NextDouble()` schreibt und `NextDouble()` exakt `0.0` liefert?
2. **Blocking-Falle (`Aufgabe 1.1`):**  
   Warum liefert Little's Gesetz bei $K = 10$ und Überlast ($\lambda = 6 > \mu = 5$) mit der Brutto-Rate $\lambda$ einen massiven Fehler, mit $\lambda_{\text{eff}}$ hingegen $< 0{,}5\,\%$?
3. **Monte-Carlo-Skalierung:**  
   Ihr $95\,\%$-Konfidenzintervall ist bei $R = 100$ Replikationen noch doppelt so breit wie gefordert ($\pm 0{,}04\,\mathrm{min}$ statt $\pm 0{,}02\,\mathrm{min}$). Wie viele Replikationen $R$ benötigen Sie?

> **Aufgabe:** Beantworten Sie alle drei Code-Defense-Fragen **3 Minuten** lang im 2er-Team!

---

<!-- _class: solution -->

### Auflösung: Code-Defense-Checks

1. **Singularität bei `rng.NextDouble() == 0.0`:**
   - `Math.Log(0.0)` ergibt `-Infinity`, mit Vorzeichenwechsel also `+Infinity` als Zeitstempel — die `PriorityQueue` plant ein Ereignis bei $t = +\infty$, die Ankunftskette reißt ab!
   - `1.0 - rng.NextDouble()` bildet $[0; 1)$ sicher auf $(0; 1]$ ab (`Math.Log(1.0) == 0.0`).
2. **Brutto-$\lambda$ vs. effektives $\lambda_{\text{eff}}$:**
   - Abgewiesene Kunden betreten das System **nie** und tragen weder zu $\bar{L}$ noch zu $\bar{W}$ bei — nur der tatsächlich durchlaufende Strom $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$ erfüllt $\bar{L} = \lambda_{\text{eff}}\bar{W}$.
3. **Vervierfachung der Replikationen:**
   - Wegen $\text{SE} = s / \sqrt{R}$ erfordert eine Halbierung der CI-Breite die **4-fache** Stichprobe: $R = 4 \cdot 100 = \mathbf{400}$ Replikationen (dank `Parallel.For` in Sekundenbruchteilen!).

> **Merksatz:** Sichere Grenzen (`1.0 - u`, `X > 0`), saubere Bilanzgrenze ($\lambda_{\text{eff}}$) und Konfidenzintervalle ($\propto 1/\sqrt{R}$) machen eine DES erst ingenieurtauglich!

---

<!-- _class: summary -->

# Zusammenfassung Kapitel 9

- **Next-Event Time Advance:** Die `PriorityQueue` (**FEL**) springt in $\mathcal{O}(\log n)$ exakt von Ereignis zu Ereignis — keine Leerschritte, kein `DispatcherTimer`.
- **Zeitgewichtete Statistik:** Mittlerer Bestand $\bar{L} = \frac{1}{T}\int_0^T L(t)\,\mathrm{d}t$ entsteht durch `areaUnderL += L * dt` **vor** dem Zustandswechsel.
- **Warteschlangentheorie & Little:** Für $M/M/c/K$ mit Blocking gilt $\rho = \frac{\lambda}{c\mu}$ und exakt $\bar{L} = \lambda_{\text{eff}}\bar{W}$ mit $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$.
- **Stochastische Kausalität:** Exponential-Ankünfte via `-Math.Log(1.0 - u) / lambda`; Bedienzeiten strikt positiv via **Log-Normal + Box-Muller** statt Normalverteilung.
- **Monte-Carlo & TPL:** Unabhängige Läufe via `Parallel.For` mit deterministischen Seeds liefern belastbare $95\,\%$-Konfidenzintervalle ($\text{SE} = s/\sqrt{R}$).

> **Kernbotschaft:** Diskrete Ereignissimulation kombiniert exakte Chronologie (`FEL`), stochastische Kausalität ($T > 0$) und statistische Absicherung ($\text{CI}_{95\%}$)!

---

<!-- _class: appendix -->

### Vertiefung im Selbststudium: Anhänge A–C

<div class="columns top">
<div>

Drei optionale Vertiefungs-Anhänge fürs Selbststudium:

- **[Anhang A: DES & Code](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)** — Domänen, Formalismus $(f, g, L)$, komplette C#-Klassen & `ScottPlot`.
- **[Anhang B: Verteilungen](./Folien_Anhang_B_Verteilungen_und_Herleitungen.md)** — PDF/CDF, Inversions- & Box-Muller-Beweis, Log-Normal-Umrechnung.
- **[Anhang C: Welford & Chan](./Folien_Anhang_C_Welford_Chan_und_Parallele_Reduktion.md)** — 2-Pass-Falle, Welford (1962), Chan-Merge & `ParallelWelfordAccumulator`.

</div>
<div>

![](./Diagramme/Anhang_Uebersicht_T09.svg)

</div>
</div>

> **Prüfungshinweis:** Alle Pflichtinhalte für Laborübung 09 & **Quiz 04** stehen im Hauptfoliensatz; Anhänge A–C vertiefen optional.

---

<!-- _class: outlook -->

### Ausblick: Hybride Dynamische Systeme (Termin 10)

<div class="columns top">
<div class="three">

In der Automatisierungstechnik existieren kontinuierliche Physik und diskrete Ereignisse selten getrennt:

- **Kontinuierlich (Kapitel 8):** Differentialgleichungen $\dot{\mathbf{x}} = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$ beschreiben Massen, Ströme und Temperaturen.
- **Diskret (Kapitel 9):** Ereignisse schalten Ventile, Puffer oder Telegramme einer **Speicherprogrammierbaren Steuerung (SPS)**.
- **Synthese in Termin 10:** Harte Anschläge (*Zero-Crossing-Bisektion*), Zeno-Schutz (*Sticking*), **Functional Mock-up Interface (FMI)** und **Virtuelle Inbetriebnahme (VIBN)** — zu Beginn: **Quiz 04** (Kap. 08–09)!

</div>
<div class="two">

![](./Illustrationen/Ausblick_Hybrid.png)

</div>
</div>

---

<!-- _class: homework -->

### Hausübung Termin 09: Diskrete Ereignissimulation (DES)

**Stufe 1 (Basisaufgabe `1.1`–`1.4` für alle Teams auf `DiscreteEventSimulation.sln`):** Wartepuffer $K$ & Little's Gesetz, Box-Muller Log-Normal, `Parallel.For`-Monte-Carlo & Unit-Tests ([Aufgabenblatt 09](../Uebung/Aufgabenblatt.md)) $\to$ **Stufe 2 (Vertiefung – Wahl: Track A ODER Track B, 10 Pkt.):**

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: Automobil-Lackierstraße (Industrie)
- **Szenario:** Lackierstraße ($c = 3$, $\mu = 1{,}5/\mathrm{h}$)
- Puffer mit Blocking ($K = 25$) & $P_{\text{Block}}$
- Priority Queue (20 % Express vs. 80 % Standard)
- Verifikation Little's Gesetz ($\bar{L} = \lambda_{\text{eff}}\bar{W}$)
- 100 Monte-Carlo-Läufe (`Parallel.For`) & Plot

</div>
<div class="two">

#### Stufe 2 – Track B: Theme Park Rush (Game)
- **Szenario:** Achterbahn-Station ($c = 3$ Drehkreuze)
- Begrenzter Wartebereich ($K = 25$, Lost Visitors)
- VIP-Fastpass (20 % VIP vs. 80 % Regulär)
- Getrennte Wartezeitstatistik & Little's Gesetz
- 100 Monte-Carlo-Läufe (12-h-Tag) & Plot

</div>
</div>

> **Fahrplan & Code-Defense:** **Quiz 04** zu Beginn von **T10** (Kap. 08–09) · **HÜ-Abgabe & Showcase** in **T10** (Zeitintegral `areaUnderL`, $\lambda_{\text{eff}}$ unter Blocking, Log-Normal-Kausalität & `dotnet test`).
