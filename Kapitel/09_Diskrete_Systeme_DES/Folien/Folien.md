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
- Zeitverlauf von Bestand $N(t)$, Belegung $B(t)$ und Flächenintegral `areaUnderL`
- Der **Next-Event-Time-Advance**-Algorithmus mit `PriorityQueue`
- Einzelplatz-Warteschlange ($c = 1$) in C# und Hand-Trace ohne Laptop

---

### Kontrast: Fester Zeitschritt vs. Next-Event Time Advance

<style scoped>
img { max-height: 315px; width: auto; display: block; margin: 0 auto; }
</style>

Diskrete Systeme ändern ihren Zustand $N(t)$ ausschließlich an isolierten Ereigniszeitpunkten $t$ (Ankunft $e_A$, Abfahrt $e_D$):

![](./Diagramme/Zeitschritt_vs_DES_Kontrast.svg)

<div class="columns">
<div class="two">

- **Festes $\Delta t = 1\,\mathrm{ms}$:** $300\,000$ Leerschritte ohne Zustandsänderung.

</div>
<div class="two">

- **Next-Event Time Advance:** $4$ exakte Zeitsprünge von Event zu Event!

</div>
</div>

---

### Systemzustand im Zeitverlauf: $N(t)$, $B(t)$ und `areaUnderL`

Zwischen Ereignissen $e_A, e_D$ bleiben Bestand $N(t)$ und Belegung $B(t) \in \{0, 1\}$ konstant ($\bar{L} = \text{areaUnderL} / T$, Auslastung $\hat{\rho}$):

![](./Diagramme/Zustandsverlauf_N_B_Area.svg)

> **Beobachtung:** Jede Rechteckfläche $N(t) \cdot \Delta t$ addiert sich zu `areaUnderL` — erst danach springt der Zustand!

---

### Blick unter die Haube: Die Ereignisschleife & `PriorityQueue`

<div class="columns top">
<div class="two">

Herzstück jeder **Diskreten Ereignissimulation (DES)** ist die **Future Event List (FEL)** als `PriorityQueue<SimEvent, double>`:

- **Zustand:** $N(t)$ (Bestand), $B(t) \in \{0, 1\}$ (Station) und Zeitintegral `areaUnderL`.
- **Schleife:** `Dequeue()` holt das nächste Event in $\mathcal{O}(\log n)$ und setzt `Clock = ev.Time`.
- **Folgeereignisse:** Ankunft $e_A$ plant nächste Ankunft (und bei freier Station Abfahrt $e_D$ via `Enqueue` bei `Clock + Δt_next`; [Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

</div>
<div class="two">

![](./Diagramme/DES_Ereignisschleife_FEL.svg)

</div>
</div>

> **Architektur-Regel:** Niemals `Thread.Sleep` oder `DispatcherTimer` verwenden — eine echte DES simuliert $50\,000$ Betriebsstunden in wenigen Millisekunden!

---

### Anwendungsbeispiel: Einzelplatz-Warteschlange in C#

<style scoped>
img { max-height: 335px; width: auto; display: block; margin: 0 auto; }
p, ul { font-size: 0.94em; line-height: 1.36; }
</style>

<div class="columns top">
<div class="three">

![](./Screenshots/DynamischWarteschlange_Screenshot.png)

</div>
<div class="two">

In `DiscreteEventSimulation` betrachten wir zunächst **einen Server** ($c = 1$) und trennen **FEL**, **Zustand** (`waitingQueue`, `isBusy`) und **Statistik**:

- **Ankunft (`Arrival`):** Ist `!isBusy`, startet Bedienung sofort (`isBusy = true`); sonst **First-In-First-Out (FIFO)** in `waitingQueue`.
- **Abfahrt (`Departure`):** Wartet jemand, startet der nächste Kunde; sonst `isBusy = false` (Mehrkanal $c > 1$ siehe [Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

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
- Ankunftsrate $\lambda$, Bedienrate $\mu$ und die **Exponentialverteilung** ($M$)
- **Kendall-Notation** ($A/S/c/K$), Auslastung $\rho$, Puffer $K$ & **Little's Gesetz**

---

### Kontrast: Zeitgewichtetes Flächenintegral statt Event-Mittel

Bei ungleichmäßigen Ereignisabständen $\Delta t$ zählt jeder Zustand $L(t)$ proportional zu seiner **Verweildauer** (`areaUnderL` $= \sum L(t)\,\Delta t$, `meanL` $= \text{areaUnderL} / T$):

![](./Diagramme/Flaechenintegral_Kontrast.svg)

> **Was passiert ohne Zeitgewichtung?** Kurze Spitzen mit vielen Events verzerren den Mittelwert — `meanL` widerspricht dann Little's Gesetz!

---

### Der Code zum Zeitintegral (`areaUnderL`)

<style scoped>
pre { font-size: 0.72em; line-height: 1.32; }
ul { font-size: 0.96em; line-height: 1.44; }
</style>

<div class="columns top">
<div class="three">

```csharp
while (!fel.IsEmpty)
{
    var ev = fel.Dequeue();
    if (ev.Time > tMax) break;

    // 1. ZUERST Fläche mit altem Bestand aufsummieren
    double dt = ev.Time - lastEventTime;
    areaQueueLength += waitingQueue.Count * dt;
    areaSystemCount += (waitingQueue.Count + busyServers) * dt;
    lastEventTime = ev.Time;

    // 2. DANACH Zustand ändern ...
}
```

</div>
<div class="two">

#### Drei Schritte je Ereignis
- **Zeitspanne `dt`:** Differenz von `ev.Time` (`fel`) bis `lastEventTime` (bis `tMax`).
- **Gewichtung:** `waitingQueue.Count` und `busyServers` fließen in `areaQueueLength` / `areaSystemCount` ein.
- **Ergebnis:** `areaSystemCount / tMax` liefert $\bar{L}$ (`ScottPlot` in [Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

</div>
</div>

> **Konventions-Brücke:** Fläche immer **vor** dem Zustandswechsel addieren — sonst misst man das falsche Zeitintervall!

---

### Ankunftsrate $\lambda$ & Bedienrate $\mu$ als Exponentialverteilung

<style scoped>
p, ul { font-size: 0.94em; line-height: 1.40; }
</style>

<div class="columns top">
<div class="two">

In Warteschlangen geben **Raten** an, wie viele Ereignisse pro Zeiteinheit passieren — ihr Kehrwert ist die mittlere Dauer:

- **Ankunftsrate $\lambda$:** Bei $\lambda = 4/\mathrm{min}$ kommt im Mittel alle $1/\lambda = 0{,}25\,\mathrm{min}$ ($15\,\mathrm{s}$) ein Kunde ($T_A \sim \text{Exp}(\lambda)$).
- **Bedienrate $\mu$:** Bei $\mu = 5/\mathrm{min}$ dauert eine Bedienung im Mittel $1/\mu = 0{,}20\,\mathrm{min}$ ($12\,\mathrm{s}$, $T_S \sim \text{Exp}(\mu)$).
- **Verteilung $f(t)$:** Viele kurze Abstände, wenige lange Ausreißer!

</div>
<div class="two">

![](./Diagramme/Exponential_Rate_vs_Zeit.svg)

</div>
</div>

> **Eselsbrücke:** Rate ($\lambda, \mu$) = *Kunden pro Minute*; Kehrwert ($1/\lambda, 1/\mu$) = *Minuten pro Kunde*!

---

### Die Exponentialverteilung: Dichte, Kurve & Gedächtnislosigkeit

<style scoped>
img { max-height: 300px; width: auto; display: block; margin: 0 auto; }
ul { font-size: 0.92em; line-height: 1.34; }
</style>

Für $x \ge 0$ beschreiben Dichte $f(x) = \lambda \mathrm{e}^{-\lambda x}$ und Verteilungsfunktion $F(x) = 1 - \mathrm{e}^{-\lambda x}$ zufällige Zeitabstände:

![](./Diagramme/Exponential_PDF_CDF.svg)

<div class="columns">
<div class="two">

- **Hohe Rate ($\lambda = 1{,}5$):** Steiler Abfall — fast alle Abstände sind sehr kurz.

</div>
<div class="two">

- **Gedächtnislos ($M$ = Markov):** Bisheriges Warten beeinflusst die Restzeit nicht!

</div>
</div>

---

### Die Kendall-Notation: Steckbrief eines Wartesystems

Mit vier Buchstaben $A/S/c/K$ beschreibt **Kendall** jedes Wartesystem — am Beispiel $M/M/1/K$ mit Ankunftsabstand $T_A$ (Rate $\lambda$) und Bedienzeit $T_S$ (Rate $\mu$; $M$ = *Markov* / Exponentialverteilung):

![](./Diagramme/Kendall_Notation_Baukasten.svg)

> **Merke:** Fehlt der vierte Parameter ($M/M/1$), ist der Puffer unbegrenzt ($K = \infty$) — mit $K$ werden neue Kunden abgewiesen ($N(t) = K \implies \lambda_{\text{eff}}$)!

---

### Auslastung $\rho$ und wann die Schlange kippt

<style scoped>
p { line-height: 1.48; }
ul { font-size: 1.00em; line-height: 1.54; }
</style>

<div class="columns top">
<div class="two">

Für ein Einzelplatz-System ($c = 1$) vergleicht die **Auslastung** $\rho = \frac{\lambda}{\mu}$ die Ankunftsrate $\lambda$ mit der Bedienrate $\mu$:

- **Stabil ($\rho < 1$):** Station arbeitet schneller als Kunden eintreffen ($\bar{L} = \frac{\rho}{1 - \rho}$).
- **Grenzfall ($\rho \to 1$):** Zufallsschwankungen lassen die Schlange stark wachsen.
- **Überlast ($\rho \ge 1$):** Schlange divergiert (bei endlichem $K$ läuft der Puffer voll).

</div>
<div class="two">

![](./Diagramme/Auslastung_Rho_Stabilitaet.svg)

</div>
</div>

> **Faustregel:** Schon bei $\rho = 0{,}80$ liegen im Mittel $\bar{L} = 4{,}0$ Kunden im System — ab $\rho = 0{,}90$ explodiert die Wartezeit ($\bar{L} = 9{,}0$)!

---

### Begrenzter Puffer $K$ & effektiver Durchsatz $\lambda_{\text{eff}}$

<style scoped>
pre { font-size: 0.74em; line-height: 1.30; }
ul { font-size: 1.02em; line-height: 1.56; }
</style>

<div class="columns top">
<div class="three">

```csharp
// Stufe 1 - Aufgabe 1.1 (QueueSystem.cs)
if (ev.Type == SimEventType.Arrival)
{
    ScheduleNextArrival(ev.Time);
    if (waitingQueue.Count >= Capacity)
    {
        blockedCustomers++;
    }
    else
    {
        /* bedienen oder waitingQueue */
    }
}
```

</div>
<div class="two">

#### Was passiert bei vollem Puffer?
- **Abweisung (`Capacity`):** Ist `waitingQueue` voll, zählt `blockedCustomers++` für $P_{\text{Block}}$.
- **Effektive Rate:** Nur $\lambda_{\text{eff}} = \lambda (1 - P_{\text{Block}})$ betritt das System.
- **Wichtig:** `ScheduleNextArrival` läuft auch bei Blocking!

</div>
</div>

> **Bilanzgrenze:** Abgewiesene Kunden betreten den Wartebereich nie — sie tragen weder zu $\bar{L}$ noch zu $\bar{W}$ bei!

---

### Little's Gesetz: Bestand = Durchsatz $\times$ Verweilzeit

In jedem stabilen Wartesystem gilt unabhängig von der Verteilung **Little's Gesetz** ($\bar{L} = \lambda_{\text{eff}} \cdot \bar{W}$ mit $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$ sowie $\bar{L}_q = \lambda_{\text{eff}} \cdot \bar{W}_q$):

![](./Diagramme/Littles_Gesetz_Anschauung.svg)

> **Alltags-Eselsbrücke:** Betreten $\lambda_{\text{eff}} = 18\,\text{Kunden/h}$ ein Café und bleiben im Schnitt $\bar{W} = 0{,}25\,\text{h}$ ($15\,\mathrm{min}$), sitzen dort im Mittel $\bar{L} = 18 \cdot 0{,}25 = 4{,}5$ Kunden!

---

### Kontrollwerte Stufe 1 & Prioritäts-Warteschlangen

<style scoped>
pre { font-size: 0.74em; line-height: 1.34; }
</style>

<div class="columns top">
<div class="two">

#### Kontrollwerte ($M/M/1$, $\lambda = 4/\mathrm{min},\; \mu = 5/\mathrm{min}$)
- **Auslastung:** $\rho = \frac{4}{5} = \mathbf{0{,}80}$ ($80\,\%$ — stabil).
- **Bestand:** $\bar{L}_q = \frac{\rho^2}{1-\rho} = \mathbf{3{,}20}$, $\;\bar{L} = \mathbf{4{,}00}$.
- **Zeiten:** $\bar{W}_q = \mathbf{0{,}80\,\mathrm{min}}$, $\;\bar{W} = \frac{1}{\mu - \lambda} = \mathbf{1{,}00\,\mathrm{min}}$.
- **Mit Puffer ($K = 10$):** $\bar{L} = \lambda_{\text{eff}}\bar{W}$ gilt auf $< 0{,}5\,\%$ genau!

</div>
<div class="two">

#### Prioritäten (Track A & B)
**Very Important Person (VIP)**- oder Express-Jobs überholen im Puffer (`next` aus `vipQueue` vor `standardQueue`; laufende Jobs laufen zu Ende):

```csharp
var next = vipQueue.Count > 0
    ? vipQueue.Dequeue()
    : standardQueue.Dequeue();
```

- Laufende Bedienung wird nie unterbrochen (*non-preemptive*).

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
| **3. Stabilität ($c = 1$)** | Einzelstation mit $\mu = 5{,}0/\mathrm{h}$, $\lambda = 4{,}0/\mathrm{h}$ bzw. $\lambda = 5{,}5/\mathrm{h}$ | Auslastung $\rho$ & Stabilität |

1. Berechnen Sie `areaUnderL` und $\bar{L}$ (im Vergleich zum naiven Event-Mittel).
2. Bestimmen Sie $\lambda_{\text{eff}}$ und $\bar{L}$ (Achtung auf konsistente Zeiteinheiten!).
3. Berechnen Sie $\rho = \frac{\lambda}{\mu}$ für beide Ankunftsraten und bewerten Sie die Stabilität.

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
3. **Stabilität der Einzelstation ($\mu = 5{,}0/\mathrm{h}$):**
   - Bei $\lambda = 4{,}0/\mathrm{h}$: $\rho = \frac{4{,}0}{5{,}0} = \mathbf{0{,}80 < 1}$ (**stabil**, $\bar{L} = 4{,}0$).
   - Bei $\lambda = 5{,}5/\mathrm{h}$: $\rho = \frac{5{,}5}{5{,}0} = \mathbf{1{,}10 > 1}$ $\implies$ Puffer läuft voll, $P_{\text{Block}}$ steigt stark an!

> **Merksatz:** In Little's Gesetz gehören immer **zusammenpassende Einheiten** ($\mathrm{h}^{-1} \cdot \mathrm{h}$) und bei Verlusten zwingend $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$!

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## 9.3: Stochastische Prozesse, Inversionsmethode & Kausalität

Dieser Abschnitt umfasst die folgenden Inhalte:

- Von gleichverteilten Zufallszahlen (`NextDouble()`) zu realistischen Ereignisabständen
- Die **Inversionsmethode** für die Exponentialverteilung ($F^{-1}(U)$)
- Der kritische Numerik-Schutz: `1.0 - rng.NextDouble()` gegen `Infinity`
- **Stochastische Kausalität ($T > 0$):** Warum Normalverteilung versagt und **Log-Normal** rettet

---

### Von festen Zeiten zu zufälligen Ereignissen

<div class="columns top">
<div class="two">

![](./Diagramme/Inversionsmethode_Idee.svg)

</div>
<div class="two">

In realen Systemen treffen Kunden nicht im exakten Takt ein — unser Zufallsgenerator liefert jedoch nur eine **Gleichverteilung** $U \sim \mathcal{U}(0, 1)$:

- **Ausgangspunkt:** `rng.NextDouble()` erzeugt gleichmäßig verteilte Zahlen im Intervall $[0;\; 1)$.
- **Problem:** Gleichverteilte Abstände bilden weder Staus noch seltene Ausreißer realistisch ab.
- **Ziel:** Viele kurze und wenige lange Abstände ($\text{Exp}(\lambda)$) über die Umkehrfunktion $F^{-1}(U)$.

</div>
</div>

> **Grundidee:** Die Inversionsmethode biegt gleichverteilte Zufallszahlen $U \in [0, 1)$ exakt in jede gewünschte Zielverteilung um!

---

### Die Inversionsmethode: Grafisch umkehren

<div class="columns top">
<div class="two">

Für Poisson-Ankünfte mit Rate $\lambda$ steigt die **Cumulative Distribution Function (CDF)** $F(x) = 1 - \mathrm{e}^{-\lambda x}$ monoton von $0$ auf $1$ ($\mathbb{E}[X] = 1/\lambda$):

1. Ziehe eine Zufallszahl $U \in (0, 1]$ auf der **y-Achse**.
2. Gehe waagrecht bis zur blauen Kurve $F(x)$.
3. Lies den gesuchten Zeitabstand $x$ auf der **x-Achse** ab ([Anhang B](./Folien_Anhang_B_Verteilungen_und_Herleitungen.md)).

</div>
<div class="two">

![](./Diagramme/Inversionsmethode_Exp.svg)

</div>
</div>

> **Anschauung:** Weil die Kurve bei kleinem $x$ steil ist, landen viele $U$-Werte bei kurzen Abständen — flache Bereiche erzeugen seltene lange Ausreißer!

---

### Formel & Numerik-Schutz: `1.0 - NextDouble()`

<style scoped>
pre { font-size: 0.90em; line-height: 1.62; }
ul { font-size: 0.92em; line-height: 1.36; }
</style>

Um aus $U \sim \mathcal{U}(0, 1)$ einen exakten Zeitabstand für die `PriorityQueue` zu berechnen, invertieren wir $F(x)$ analytisch:

<div class="columns top">
<div class="three">

$$F(x) = 1 - \mathrm{e}^{-\lambda x} = U \implies x = -\frac{1}{\lambda}\ln(1 - U)$$

```csharp
// Sicher gegen Math.Log(0.0) = -Infinity:
public double SampleExponential(double lambda, Random rng)
{
    double u = 1.0 - rng.NextDouble(); // (0, 1]
    return -Math.Log(u) / lambda;
}
```

</div>
<div class="two">

#### Die 1-Zeilen-Umkehrung
- **Formel:** Invertiert die Exponential-CDF direkt für Rate $\lambda$.
- **Die Falle:** .NET liefert $[0;\; 1)$ — bei $U = 0$ erzeugt `Math.Log(0.0)` ein `+Infinity` in der `PriorityQueue`!
- **Der Fix:** `1.0 - rng.NextDouble()` bildet sicher auf $(0;\; 1]$ ab (`Math.Log(1.0) == 0.0`).

</div>
</div>

> **Merke:** $U$ und $1 - U$ sind verteilungsgleich — aber nur `1.0 - rng.NextDouble()` verhindert, dass die Ereigniskette bei `Infinity` abreißt!

---

### Kausalität: Warum Bedienzeiten positiv sein müssen

Bedienzeiten $T$ müssen strikt positiv sein ($P(T < 0) = 0$) — statt $\mathcal{N}(m, s^2)$ garantiert **Log-Normal** $X = \exp(\mu_{ln} + \sigma_{ln} Z)$ Kausalität:

![](./Diagramme/Kausalitaet_Normal_vs_LogNormal.svg)

> **Pollaczek-Khinchine-Effekt:** Bei gleichem Mittel $m = 0{,}20\,\mathrm{min}$ halbiert $M/D/1$ die Schlange ($\bar{L}_q \approx 1{,}60$), während Log-Normal ($s = 0{,}40\,\mathrm{min}$) sie stark aufbläht!

---

### Warum Box-Muller statt direkter Inversion?

<style scoped>
img { max-height: 280px; width: auto; display: block; margin: 0 auto; }
ul { font-size: 0.92em; line-height: 1.34; }
</style>

Für die Gauß-Dichte $\varphi(x)$ mit Mittelwert $\mu$ und Streuung $\sigma$ besitzt die Verteilungsfunktion $\Phi(x)$ **keine** elementare Umkehrfunktion:

![](./Diagramme/Normal_PDF_CDF.svg)

<div class="columns">
<div class="two">

- **Problem:** $\Phi^{-1}(U)$ hat keine geschlossene Formel wie $\text{Exp}(\lambda)$ mit $\ln$.

</div>
<div class="two">

- **Lösung (Box-Muller):** Zwei gleichverteilte Zufallszahlen liefern ein Standardnormal-Paar!

</div>
</div>

---

### Der Code zu Log-Normal (`LogNormalDistribution.cs`)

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

<!-- _class: activity -->

### Frage: Inversionsmethode & Kausalität im Check

<style scoped>
table { font-size: 0.94em; line-height: 1.38; }
table th, table td { padding: 10px 12px; }
ol { font-size: 0.98em; line-height: 1.48; }
ol li { margin-bottom: 6px; }
</style>

Prüfen Sie drei typische Stolpersteine bei der Zufallszahlengenerierung (ohne Laptop):

| Szenario | Gegeben | Gesucht |
| :--- | :--- | :--- |
| **1. Inversions-Sample** | Exponentialverteilung $\lambda = 2/\mathrm{min}$, $U = 0{,}50$, $\ln(0{,}5) \approx -0{,}69$ | Zeitabstand $x$ |
| **2. Kausalitäts-Falle** | Normalverteilung $\mathcal{N}(0{,}20;\; 0{,}40^2)$ für Bedienzeiten | Zulässigkeit in DES |
| **3. Numerik-Grenze** | `rng.NextDouble()` liefert exakt `0.0` ohne `1.0 - ...` | Effekt auf `FEL` |

1. Welcher Zeitabstand $x = -\frac{1}{\lambda}\ln(1 - U)$ ergibt sich in Szenario 1?
2. Warum darf man Bedienzeiten $T$ in einer DES **nicht** aus der Normalverteilung ziehen?
3. Was passiert in `PriorityQueue`, wenn `Math.Log(0.0)` ausgeführt wird?

> **Aufgabe:** Diskutieren Sie alle drei Fragen **2 Minuten** im 2er-Team!

---

<!-- _class: solution -->

### Auflösung: Inversionsmethode & Kausalität

<style scoped>
ol { font-size: 1.04em; line-height: 1.60; }
ol li { margin-bottom: 12px; }
</style>

1. **Exponential-Sample bei $U = 0{,}50$, $\lambda = 2/\mathrm{min}$:**
   - $x = -\frac{1}{2} \cdot \ln(1 - 0{,}50) = -\frac{1}{2} \cdot (-0{,}69) \approx \mathbf{0{,}35\,\mathrm{min}}$ (der Median liegt knapp unter dem Mittelwert $1/\lambda = 0{,}50\,\mathrm{min}$).
2. **Warum keine Normalverteilung für Bedienzeiten:**
   - Bei $m = 0{,}20$ und $s = 0{,}40$ liegen rund $31\,\%$ aller Werte unter $0$ — eine negative Bedienzeit würde in der `FEL` ein Ereignis in der **Vergangenheit** einplanen!
3. **Singularität bei `NextDouble() == 0.0`:**
   - `Math.Log(0.0)` liefert `-Infinity`, mit Minuszeichen also `+Infinity` als Zeitstempel — die `PriorityQueue` plant ein Ereignis bei $t = +\infty$, die Ankunftskette reißt ab.

> **Merksatz:** `Exp(λ)` invertiert man direkt per `ln(1 - u)`; positive Bedienzeiten mit beliebiger Streuung liefert `LogNormal` via Box-Muller!

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## 9.4: Monte-Carlo-Replikationen, Konfidenz & TPL-Parallelisierung

Dieser Abschnitt umfasst die folgenden Inhalte:

- Warum ein einziger Zufallslauf (Sample Path) kein belastbares Ergebnis liefert
- **Standardfehler (SE)** $= s / \sqrt{R}$ und $95\,\%$-Konfidenzintervall
- Parallele Replikationen mit `Parallel.For` (Brücke zu T06 & T04)
- Deterministische Seeds statt Race Conditions & Code-Defense-Check

---

### Die Einzellauf-Falle: Ein Lauf ist kein Ergebnis

<div class="columns top">
<div class="two">

![](./Diagramme/Monte_Carlo_Einzellauf_Falle.svg)

</div>
<div class="two">

Ein einzelner DES-Lauf mit einem festen `Seed` liefert nur **eine** zufällige Stichprobe von $\bar{W}$:

- **Zufallsstreuung:** Startet man den Lauf mit einem anderen `Seed`, springt das Ergebnis deutlich um den wahren Erwartungswert $\mathbb{E}[W]$.
- **Trugschluss:** Ein einzelner Lauf kann zufällig extrem optimistisch oder pessimistisch ausfallen.
- **Lösung:** Wir wiederholen die Simulation $R$-mal unabhängig (**Monte-Carlo-Replikationen**).

</div>
</div>

> **Ingenieur-Standard:** Vertraue niemals einem einzelnen Zufallslauf — ein einzelner `Seed` kann ein System künstlich gut oder schlecht aussehen lassen!

---

### Standardfehler & $95\,\%$-Konfidenzintervall

<div class="columns top">
<div class="two">

Aus $R$ unabhängigen Läufen (mit Stichprobenstreuung $s$) sichern wir den Mittelwert $\bar{W}$ über **Standardfehler (SE)** und **95 %-Confidence Interval (CI)** ab:

$$\text{SE} = \frac{s}{\sqrt{R}}, \qquad \text{CI}_{95} = \bar{W} \pm 1{,}96 \cdot \text{SE}$$

- **Kosten der Genauigkeit:** Für **halben** Fehler braucht es **$4\times$** so viele Läufe ($R = 5 \to 100$ schrumpft $\text{CI}_{95}$ um $\sqrt{20} \approx 4{,}5$).
- **Ablese-Regel:** Das Intervall wird mit jedem Lauf schmaler, aber nie exakt Null.

</div>
<div class="two">

![](./Diagramme/Monte_Carlo_Konvergenz_CI.svg)

</div>
</div>

> **Praxis-Regel:** Berichte in stochastischen Simulationen immer Mittelwert **und** $95\,\%$-Konfidenzintervall!

---

### Parallele Replikationen mit `Parallel.For`

<style scoped>
pre { font-size: 0.82em; line-height: 1.50; }
ul { font-size: 0.92em; line-height: 1.36; }
</style>

<div class="columns top">
<div class="three">

```csharp
// Stufe 1 - Aufgabe 1.3 (MainWindow.xaml.cs)
int replications = 100;
double[] meanWPerRun = new double[replications];

Parallel.For(0, replications, r =>
{
    int seed = 42 + r * 104729;
    var qs = new QueueSystem(lambda, mu, servers, capacity);
    var runRes = qs.Simulate(tMaxReplication, seed);
    meanWPerRun[r] = runRes.MeanSystemTimeW;
});
```

</div>
<div class="two">

#### Rückbrücke zu T06 & T04
- **Unabhängigkeit (T06):** Jeder Lauf `r` erstellt sein eigenes `qs` (`lambda`, `mu`, `servers`, `capacity`) bis `tMaxReplication`.
- **Ergebnis-Array:** `runRes.MeanSystemTimeW` landet kollisionsfrei in `meanWPerRun[r]` (`replications`).
- **Große Studien:** **Welford (T04)** & **Chan-Merge** ([Anhang C](./Folien_Anhang_C_Welford_Chan_und_Parallele_Reduktion.md)).

</div>
</div>

> **Performance:** Weil Replikationen nicht miteinander kommunizieren, skaliert `Parallel.For` nahezu linear mit der Anzahl der CPU-Kerne!

---

### Deterministische Seeds statt Race Conditions

Teilen sich mehrere Threads denselben **Pseudo-Random Number Generator (PRNG)**, entstehen Race Conditions — jeder Lauf `r` braucht seinen eigenen deterministischen `seed`:

![](./Diagramme/TPL_Seeds_Isolation.svg)

> **Was passiert ohne eigene Seeds?** Gleichzeitige Zugriffe korrumpieren den internen Zustand von `Random` — im Extremfall liefert er dauerhaft `0.0`!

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
