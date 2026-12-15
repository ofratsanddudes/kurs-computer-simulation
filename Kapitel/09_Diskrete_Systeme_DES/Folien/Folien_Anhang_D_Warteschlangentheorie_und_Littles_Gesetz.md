---
marp: true
theme: fhooe
header: 'Kapitel 9 (Anhang D): Warteschlangentheorie, Zeitintegral & Little''s Gesetz'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 9 (Anhang D): Warteschlangentheorie & Little's Gesetz

Vollständige Einführung in zeitgewichtete Statistik, Kendall-Notation, Pufferdimensionierung und Little's Gesetz als Referenz für Laborübung 09 und das Selbststudium:

- Warum der ungewichtete Event-Mittelwert $\bar{L}$ verfälscht und wie `areaUnderL` funktioniert
- Ankunftsrate $\lambda$, Bedienrate $\mu$, Exponentialverteilung ($M$) und Kendall-Notation ($A/S/c/K$)
- Auslastung $\rho$, endlicher Puffer $K$ mit Blocking ($P_{\text{Block}}$) und effektiver Durchsatz $\lambda_{\text{eff}}$
- Little's Gesetz ($\bar{L} = \lambda_{\text{eff}}\bar{W}$), Kontrollwerte für Stufe 1 sowie Prioritäts-Warteschlangen

---

![bg](./Illustrationen/Abschnitt_2.jpg)

## D.1: Zeitgewichtetes Flächenintegral (`areaUnderL`)

Dieser Abschnitt umfasst die folgenden Inhalte:

- Warum der ungewichtete Mittelwert über Ereigniszeitpunkte den Bestand $\bar{L}$ verfälscht
- Zeitgewichtetes Flächenintegral `areaUnderL` $= \sum L(t)\,\Delta t$ im C#-Event-Loop
- Reihenfolge von Flächen-Update und Zustandswechsel

---

### Kontrast: Zeitgewichtetes Flächenintegral statt Event-Mittel

Bei ungleichmäßigen Ereignisabständen $\Delta t$ zählt jeder Zustand $L(t)$ proportional zu seiner **Verweildauer** (`areaUnderL` $= \sum L(t)\,\Delta t$, `meanL` $= \text{areaUnderL} / T$):

![](./Diagramme/Flaechenintegral_Kontrast.svg)

> **Was passiert ohne Zeitgewichtung?** Kurze Spitzen mit vielen Events verzerren den Mittelwert — `meanL` widerspricht dann Little's Gesetz!

---

### Der Code zum Zeitintegral (`areaUnderL`)


<div class="columns top">
<div class="three">

```csharp
while (fel.Count > 0)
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
- **Zeitspanne `dt`:** Differenz von `ev.Time` (`fel`) bis `lastEventTime` (begrenzt durch `tMax`).
- **Gewichtung:** `waitingQueue.Count` und `busyServers` fließen in `areaQueueLength` / `areaSystemCount` ein.
- **Ergebnis:** `areaSystemCount / tMax` liefert $\bar{L}$ (`ScottPlot`-Plots siehe [Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

</div>
</div>

> **Konventions-Brücke:** Fläche immer **vor** dem Zustandswechsel addieren!

---

![bg](./Illustrationen/Abschnitt_2.jpg)

## D.2: Exponentialverteilung, Kendall-Notation & Puffer $K$

Dieser Abschnitt umfasst die folgenden Inhalte:

- Ankunftsrate $\lambda$, Bedienrate $\mu$ und die Exponentialverteilung ($M$ = Markov)
- Die **Kendall-Notation** ($A/S/c/K$) als Steckbrief eines Wartesystems
- Auslastung $\rho$ und wann die Warteschlange kippt ($\rho \to 1$)
- Endlicher Puffer $K$, Abweisungsrate $P_{\text{Block}}$ und effektiver Durchsatz $\lambda_{\text{eff}}$

---

### Ankunftsrate $\lambda$ & Bedienrate $\mu$ als Exponentialverteilung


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

![bg](./Illustrationen/Abschnitt_2.jpg)

## D.3: Little's Gesetz, Kontrollwerte & Prioritäten

Dieser Abschnitt umfasst die folgenden Inhalte:

- **Little's Gesetz** ($\bar{L} = \lambda_{\text{eff}} \cdot \bar{W}$ und $\bar{L}_q = \lambda_{\text{eff}} \cdot \bar{W}_q$)
- Analytische Kontrollwerte für die Laborübung Stufe 1 ($M/M/1$)
- Non-Preemptive Priority Queuing für Express- und Prioritäts-Jobs (Track A & Track B)
- Selbsttest-Aufgabe & Auflösung zu Flächenintegral, $\lambda_{\text{eff}}$ und Stabilität

---

### Little's Gesetz: Bestand = Durchsatz $\times$ Verweilzeit

In jedem stabilen Wartesystem gilt unabhängig von der Verteilung **Little's Gesetz** ($\bar{L} = \lambda_{\text{eff}} \cdot \bar{W}$ mit $\lambda_{\text{eff}} = \lambda(1 - P_{\text{Block}})$ sowie $\bar{L}_q = \lambda_{\text{eff}} \cdot \bar{W}_q$):

![](./Diagramme/Littles_Gesetz_Anschauung.svg)

> **Alltags-Eselsbrücke:** Betreten $\lambda_{\text{eff}} = 18\,\text{Kunden/h}$ ein Café und bleiben im Schnitt $\bar{W} = 0{,}25\,\mathrm{h}$ ($15\,\mathrm{min}$), sitzen dort im Mittel $\bar{L} = 18 \cdot 0{,}25 = 4{,}5$ Kunden!

---

### Kontrollwerte Stufe 1 & Prioritäts-Warteschlangen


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
**Very Important Person (VIP)**-Jobs überholen (`next` aus `vipQueue` vor `standardQueue`):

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

### Selbsttest: Flächenintegral & Little's Gesetz mit Blocking


Rechnen Sie beide Kernformeln an prüfungsnahen Beispielen zur Selbstkontrolle nach:

| Teilaufgabe | Gegeben | Gesucht |
| :--- | :--- | :--- |
| **1. Zeitintegral** | $T = 8\,\mathrm{min}$; $L = 1$ auf $[0, 2)$, $L = 3$ auf $[2, 6)$, $L = 0$ auf $[6, 8)$ | `areaUnderL` und $\bar{L}$ |
| **2. Little + Blocking** | $\lambda = 20/\mathrm{h}$, $P_{\text{Block}} = 10\,\%$, $\bar{W} = 15\,\mathrm{min}$ | $\lambda_{\text{eff}}$ und Bestand $\bar{L}$ |
| **3. Stabilität ($c = 1$)** | Einzelstation mit $\mu = 5{,}0/\mathrm{h}$, $\lambda = 4{,}0/\mathrm{h}$ bzw. $\lambda = 5{,}5/\mathrm{h}$ | Auslastung $\rho$ & Stabilität |

1. Berechnen Sie `areaUnderL` und $\bar{L}$ (im Vergleich zum naiven Event-Mittel).
2. Bestimmen Sie $\lambda_{\text{eff}}$ und $\bar{L}$ (Achtung auf konsistente Zeiteinheiten!).
3. Berechnen Sie $\rho = \frac{\lambda}{\mu}$ für beide Ankunftsraten und bewerten Sie die Stabilität.

---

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
