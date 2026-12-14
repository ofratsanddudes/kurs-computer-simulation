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
- 9.2: Programmatische Zufallszahlenerzeugung & Inversionsmethode
- 9.3: Monte-Carlo-Methoden, Konfidenz & TPL-Parallelisierung

---

<!-- _class: showcase -->

### Live-Showcase & Code-Defense: Termin 08

Präsentation der Hausübung aus Termin 08 (**Stufe 1: Basisaufgabe** + **Stufe 2: Track A oder B**, [Aufgabenblatt 08](../../08_DGL_und_SFunctions/Uebung/Aufgabenblatt.md)):

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: 1D-Linearschlitten (Industrie)
- 3 Zustände ($x, v, x_i$) & Lastprofil
- Vergleich Euler, Heun & RK4 ($p \in \{1, 2, 4\}$)
- PID-Regler & Anti-Windup Clamping
- Stellkraftbegrenzung ($\pm u_{\max}$) & Störkraft
- *Code-Defense:* Vorzeichen-Freigabe $e \cdot u_{\text{raw}} < 0$

</div>
<div class="two">

#### Stufe 2 – Track B: 1D-Drohne / Lander (Game)
- Vertikaldynamik ($m\ddot{z} = F_{\text{Schub}} - mg - d\dot{z}$)
- Asymmetrischer Schub $F_{\text{Schub}} \in [0, F_{\max}]$
- Höhen-PID mit Anti-Windup Clamping
- Vertikale Windböe ($F_{\text{wind}}$) vor Touchdown ausregeln
- *Code-Defense:* RK4-Stufen & Schwebeschub

</div>
</div>

> **Code-Defense (20 %):** Live-Demo am Beamer — Fokus auf Anti-Windup Clamping und RK4- vs. Euler-Stabilitätsgrenze.

---

<!-- _class: recap -->

### Kontext & Einordnung: Von kontinuierlichen Zuständen zu diskreten Ereignissen

<div class="columns top">
<div class="two">

In **T08** integrierten wir **Ordinary Differential Equations (ODE)** im $1\,\mathrm{ms}$-Raster — warum versagt das in einer Fabrik?

- **Rückblick T08:** Schlitten-Position $x(t)$ und -Tempo $v(t)$ sind stetig — ein festes $\Delta t$ passt.
- **Engpass heute:** In Logistiklinien passiert minutenlang nichts (Millionen Leerschritte).
- **Lösung (DES):** Eine `PriorityQueue` springt von Event zu Event — skaliert via **Task Parallel Library (TPL)** (T06).

</div>
<div class="two">

![](./Diagramme/Semester_Bruecke_T09.svg)

</div>
</div>

> **Ziel heute:** Diskrete Ereignissimulation beherrschen — von der `PriorityQueue`-Ereignislogik über Inversionsmethode & Log-Normal bis zu parallelen Monte-Carlo-Studien.

---

![bg](./Illustrationen/Abschnitt_1.jpg)

## 9.1: Diskrete Ereignissimulation (DES) & Next-Event Time Advance

Dieser Abschnitt umfasst die folgenden Inhalte:

- Warum feste Zeitschritte bei Warteschlangen und Logistik versagen
- Der **Next-Event-Time-Advance**-Algorithmus mit `PriorityQueue`
- Ereignistypen, Zustandsvariablen und `if/else`-Zustandsübergänge in C#
- Durchgerechnetes Einzelplatz-Beispiel ($c = 1$) und Hand-Trace ohne Laptop

---

### Kontrast: Fester Zeitschritt vs. Next-Event Time Advance


Diskrete Systeme ändern ihren Zustand — etwa die **Anzahl Kunden im System $N(t)$** — ausschließlich an isolierten Ereigniszeitpunkten $t$ (Ankunft $e_A$, Abfahrt $e_D$):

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

### Blick unter die Haube: Die Ereignisschleife & `PriorityQueue`


<div class="columns top">
<div class="two">

Herzstück jeder **Diskreten Ereignissimulation (DES)** ist die **Future Event List (FEL)** (`fel`) als `PriorityQueue<SimEvent, double>`:

- **Zustand:** $N(t)$, **Server-Belegung** $B(t) \in \{0, 1\}$ (`isBusy`) und `waitingQueue` ([Anhang D](./Folien_Anhang_D_Warteschlangentheorie_und_Littles_Gesetz.md)).
- **Schleife:** `Dequeue()` holt das nächste Event in $\mathcal{O}(\log n)$ und setzt `clock = ev.Time`.
- **Folge:** $e_A$ plant nächste Ankunft und bei freier Station $e_D$ bei `clock + Δt_next` ([Anhang A](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)).

</div>
<div class="two">

![](./Diagramme/DES_Ereignisschleife_FEL.svg)

</div>
</div>

> **Architektur-Regel:** Niemals `Thread.Sleep` oder `DispatcherTimer` verwenden — eine echte DES simuliert $50\,000$ Betriebsstunden in wenigen Millisekunden!

---

### Anwendungsbeispiel: Einzelplatz-Warteschlange in C#


<div class="columns top">
<div class="three">

![](./Diagramme/Warteschlange_Zeitverlauf.svg)

</div>
<div class="two">

Wir modellieren eine **Einzelplatz-Station** ($c = 1$):

- **Ereignistypen (`EventType`):** `Arrival` & `Departure`.
- **Zustand:** `clock`, `isBusy`, **First-In-First-Out (FIFO)**-`waitingQueue` (`Queue<double>`), `fel`.
- **Ziel:** `waitTimes` ($\to \bar{W}_q$; Systemzeit $\bar{W}$ in [Anhang D](./Folien_Anhang_D_Warteschlangentheorie_und_Littles_Gesetz.md)).
- **Vorteil:** Keine Leerlauf-Ticks über die Zeit $t$.

</div>
</div>

> **Kernidee:** Zwischen zwei Ereignissen passiert nichts — erst ein `Arrival` oder `Departure` verändert `isBusy` oder `waitingQueue`!

---

### Der Code: Ereignistypen, Zustand & Hauptschleife


<div class="columns top">
<div class="three">

```csharp
enum EventType { Arrival, Departure }
record SimEvent(double Time, EventType Type);

double clock = 0.0;
double firstArrival = 0.0;
double tMax = 100.0;
bool isBusy = false;
var waitingQueue = new Queue<double>();
var fel = new PriorityQueue<SimEvent, double>();
var waitTimes = new List<double>();
// Start-Ankunft einplanen & Schleife starten
fel.Enqueue(new SimEvent(firstArrival, EventType.Arrival), firstArrival);
while (fel.Count > 0 && clock < tMax)
{
    var ev = fel.Dequeue();
    clock = ev.Time; // Zeitsprung zum Ereignis
    // -> if/else für Arrival & Departure (nächste Folie)
}
```

</div>
<div class="two">

#### Aufbau des Simulators
- **`SimEvent` (`Time`, `Type`):** Eintrag in `fel` mit Zeitstempel und `EventType`.
- **Zustand:** `isBusy`, `waitingQueue` und `waitTimes` speichern Belegung und Wartezeiten.
- **Start (`firstArrival`):** Erstes `Enqueue` vor der Schleife.
- **Abbruch (`tMax`):** Läuft bis `tMax` oder leerer `fel`.

</div>
</div>

> **Merke:** `clock = ev.Time` ersetzt jede feste Zeitschrittweite $\Delta t$ — die Uhr springt direkt zum nächsten Ereignis!

---

### Der Code: Zustandsübergänge für `Arrival` & `Departure`


Zustandsübergänge für `isBusy`, `waitingQueue`, `waitTimes`, `nextArrival`, `arrivalTime`, `end` mit Zwischenankunftszeit `nextInterArrival` und Bedienzeit `serviceTime`:

<div class="columns top">
<div class="two">

```csharp
if (ev.Type == EventType.Arrival)
{
    double nextArrival = clock + nextInterArrival;
    var a = new SimEvent(nextArrival, EventType.Arrival);
    fel.Enqueue(a, nextArrival);
    if (!isBusy) // Station frei -> sofort bedienen
    {
        isBusy = true;
        double end = clock + serviceTime;
        var d = new SimEvent(end, EventType.Departure);
        fel.Enqueue(d, end);
    }
    else waitingQueue.Enqueue(clock);
}
```

</div>
<div class="two">

```csharp
else // ev.Type == EventType.Departure
{
    if (waitingQueue.Count > 0) // Wartet jemand?
    {
        // Nächsten Kunden bedienen
        double arrivalTime = waitingQueue.Dequeue();
        waitTimes.Add(clock - arrivalTime);
        double end = clock + serviceTime;
        var d = new SimEvent(end, EventType.Departure);
        fel.Enqueue(d, end);
    }
    else isBusy = false; // Station wird frei
}
```

</div>
</div>

> **Praxis-Check:** `Arrival` plant bei `!isBusy` `Departure`; `Departure` startet bei `Count > 0` den nächsten Kunden!

---

### Durchgerechnetes Beispiel: Schritt-für-Schritt-Trace


Wir spielen die `if/else`-Logik Schritt für Schritt an **K1** (`Arrival` $t = 0$, Bedienzeit $4$) und **K2** (`Arrival` $t = 2$, Bedienzeit $3$) durch:

| `clock` | Event | `isBusy` | `waitingQueue` | `fel` danach | C#-Zweig |
| :---: | :---: | :---: | :---: | :--- | :--- |
| `0` | Init | `false` | `[]` | `[(A,0)]` | Start vor Schleife (`firstArrival`) |
| `0` | `A` (K1) | `true` | `[]` | `[(A,2), (D,4)]` | `!isBusy` $\to$ `Enqueue(D,4)` |
| `2` | `A` (K2) | `true` | `[2]` | `[(D,4)]` | `isBusy` $\to$ `waitingQueue.Enqueue(2)` |
| `4` | `D` (K1) | `true` | `[]` | `[(D,7)]` | `Count>0` $\to$ `wait=2`, `Enqueue(D,7)` |
| `7` | `D` (K2) | `false` | `[]` | `[]` | `Count==0` $\to$ `isBusy=false` |

> **Kontrolle:** K1 wartet $0$ Zeiteinheiten (`!isBusy`), K2 wartet $4 - 2 = 2$ Zeiteinheiten (`clock - arrivalTime`) — jetzt sind Sie dran!

---

<!-- _class: activity -->

### Aufgabe: Ereignisliste & Next-Event-Trace rechnen


Ein Einzelplatz-System ($c = 1$, Start `clock = 0`, `isBusy = false`, `waitingQueue = []`, `fel = [(A,1)]`; jede Ankunft plant nächste) verarbeitet drei Kunden (ohne Laptop):

<div class="columns top">
<div class="two">

| Kunde | Ankunft ($e_A$) | Bedienzeit | Start (`clock = 0`) |
| :--- | :---: | :---: | :--- |
| **K1** | $t = 1$ | $3$ | `isBusy = false` |
| **K2** | $t = 2$ | $2$ | `waitingQueue = []` |
| **K3** | $t = 5$ | $3$ | `fel = [(A,1)]` |

</div>
<div class="two">

1. Notieren Sie bis $t = 9$ für jedes Ereignis `clock`, `isBusy`, `waitingQueue` und die verbleibende `fel` nach dem Ereignis.
2. Wann entsteht `(D, 4)` in der `fel`, und warum springt `clock` von $t = 2$ direkt auf $t = 4$?
3. Wie lange wartet jeder der drei Kunden (`K1`, `K2`, `K3`) in der Warteschlange, und wie groß ist der Mittelwert $\bar{W}_q$?

</div>
</div>

> **Aufgabe:** Führen Sie den Hand-Trace **3 Minuten** im 2er-Team auf Papier durch!

---

<!-- _class: solution -->

### Auflösung: Ereignisliste & Wartezeiten

| `clock` | Event | `isBusy` | `waitingQueue` | `fel` danach | Vorgang |
| :---: | :---: | :---: | :---: | :--- | :--- |
| $0$ | Init | `false` | `[]` | `[(A,1)]` | Start vor Schleife |
| $1$ | `A` | `true` | `[]` | `[(A,2),(D,4)]` | K1 $\to$ `(D,4)`, plant `(A,2)` |
| $2$ | `A` | `true` | `[2]` | `[(D,4),(A,5)]` | K2 wartet, plant `(A,5)` |
| $4$ | `D` | `true` | `[]` | `[(A,5),(D,6)]` | K1 fertig; K2 $\to$ `(D,6)` |
| $5$ | `A` | `true` | `[5]` | `[(D,6)]` | K3 wartet |
| $6$ | `D` | `true` | `[]` | `[(D,9)]` | K2 fertig; K3 $\to$ `(D,9)` |
| $9$ | `D` | `false` | `[]` | `[]` | K3 fertig, leer |

**2. Zeitsprung:** `(D, 4)` ab $t=1$; kein Event bis $t=4$ $\implies$ `clock = 4`. · **3. Wartezeiten:** K1: $0$, K2: $2$, K3: $1$ ($\bar{W}_q = 1{,}0$).

> **Merksatz:** Die `fel` sichert Chronologie — kein Event übersprungen!

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## 9.2: Programmatische Zufallszahlenerzeugung & Inversionsmethode

Dieser Abschnitt umfasst die folgenden Inhalte:

- Von gleichverteilten Zufallszahlen (`NextDouble()`) zu realistischen Ereignisabständen
- Die **Inversionsmethode** für die Exponentialverteilung ($F^{-1}(U)$) in C#
- Der kritische Numerik-Schutz: `1.0 - rng.NextDouble()` gegen `Infinity`
- **Stochastische Kausalität ($T > 0$):** Warum Normalverteilung versagt und **Box-Muller + Log-Normal** retten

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

### Der Code zur Inversionsmethode: `1.0 - NextDouble()`


Invertierung von $F(x)$ für $U \sim \mathcal{U}(0, 1)$ in der `PriorityQueue`:

<div class="columns top">
<div class="three">

$$F(x) = 1 - \mathrm{e}^{-\lambda x} = U \implies x = -\frac{1}{\lambda}\ln(1 - U)$$

```csharp
// Sicher gegen Math.Log(0.0) = -Infinity:
public double SampleExponential(double lambda, Random rng)
{
    double u = 1.0 - rng.NextDouble(); // liegt in (0, 1]
    return -Math.Log(u) / lambda;
}
// Einsatz in der DES-Ereignisschleife:
double dt = SampleExponential(lambda, rng);
fel.Enqueue(new SimEvent(clock + dt, EventType.Arrival), clock + dt);
```

</div>
<div class="two">

#### Die 2-Zeilen-Umkehrung in C#
- **Formel:** Invertiert die Exponential-CDF für $\lambda$ (`dt` für `clock + dt`).
- **Falle:** .NET liefert $[0;\; 1)$ — bei $U = 0$ erzeugt `Math.Log(0.0)` ein `+Infinity` in `fel`!
- **Fix:** `1.0 - rng.NextDouble()` bildet auf $(0;\; 1]$ ab (`Math.Log(1.0) == 0`).

</div>
</div>

> **Merke:** $U$ und $1 - U$ sind verteilungsgleich — aber nur `1.0 - rng.NextDouble()` verhindert, dass die Ereigniskette bei `Infinity` abreißt!

---

### Kausalität: Warum Bedienzeiten positiv sein müssen

Bedienzeiten $T$ müssen positiv sein ($P(T < 0) = 0$) — statt $\mathcal{N}(m, s^2)$ garantiert **Log-Normal** $X = \exp(\mu_{ln} + \sigma_{ln} Z)$ ($\mu_{ln}, \sigma_{ln}$ Log-Parameter, nicht Bedienrate $\mu$; $Z \sim \mathcal{N}(0, 1)$) Kausalität:

![](./Diagramme/Kausalitaet_Normal_vs_LogNormal.svg)

> **Warum Streuung zählt:** Bei $m = 0{,}20\,\mathrm{min}$ bleibt konstante Bedienung kompakt, während **Log-Normal**-Ausreißer ($s = 0{,}40\,\mathrm{min}$) den Stau aufblähen ([Anhang D](./Folien_Anhang_D_Warteschlangentheorie_und_Littles_Gesetz.md))!

---

### Warum Box-Muller statt direkter Inversion?


Für die Gauß-Dichte $\varphi(x)$ mit Lageparameter $\mu$ und Streuung $\sigma$ (Standardnormal $Z \sim \mathcal{N}(0, 1)$, nicht Bedienrate) besitzt die Verteilungsfunktion $\Phi(x)$ **keine** elementare Umkehrfunktion:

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

### Der Code zu Box-Muller & Log-Normal (`LogNormalDistribution`)


<div class="columns top">
<div class="three">

```csharp
public class LogNormalDistribution(double mean, double stdDev, Random rng)
{
    double sigma2 = Math.Log(1.0 + Math.Pow(stdDev / mean, 2));
    public double MuLog { get; } = Math.Log(mean) - 0.5 * sigma2;
    public double SigmaLog { get; } = Math.Sqrt(sigma2);

    public double Sample()
    {
        double u1 = 1.0 - rng.NextDouble(); // (0, 1]
        double u2 = rng.NextDouble();       // [0, 1)
        double z = Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(Math.Tau * u2);
        return Math.Exp(MuLog + SigmaLog * z); // strikt > 0
    }
}
```

</div>
<div class="two">

#### Drei Schritte zur kausalen Zeit
1. **Log-Raum (`MuLog`, `SigmaLog`):** Aus `mean`, `stdDev` über `sigma2` ([Anhang B](./Folien_Anhang_B_Verteilungen_und_Herleitungen.md)).
2. **Box-Muller (`Sample`):** `u1`, `u2` aus `rng` ergeben $Z \sim \mathcal{N}(0, 1)$ (`z`).
3. **Exp-Mapping:** `Math.Exp(...)` garantiert strikt $X > 0$ — keine Zeitreisen in der `fel`!

</div>
</div>

> **Konventions-Brücke:** Auch bei Box-Muller für `u1` stets `1.0 - rng.NextDouble()` nutzen!

---

<!-- _class: activity -->

### Frage: Inversionsmethode & Kausalität im Check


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


1. **Exponential-Sample bei $U = 0{,}50$, $\lambda = 2/\mathrm{min}$:**
   - $x = -\frac{1}{2} \cdot \ln(1 - 0{,}50) = -\frac{1}{2} \cdot (-0{,}69) \approx \mathbf{0{,}35\,\mathrm{min}}$ (der Median liegt knapp unter dem Mittelwert $1/\lambda = 0{,}50\,\mathrm{min}$).
2. **Warum keine Normalverteilung für Bedienzeiten:**
   - Bei $m = 0{,}20$ und $s = 0{,}40$ liegen rund $31\,\%$ aller Werte unter $0$ — eine negative Bedienzeit würde in der `FEL` ein Ereignis in der **Vergangenheit** einplanen!
3. **Singularität bei `NextDouble() == 0.0`:**
   - `Math.Log(0.0)` liefert `-Infinity`, mit Minuszeichen also `+Infinity` als Zeitstempel — die `PriorityQueue` plant ein Ereignis bei $t = +\infty$, die Ankunftskette reißt ab.
   - **Abhilfe:** `1.0 - rng.NextDouble()` bildet das Intervall sicher auf $(0;\; 1]$ ab.

> **Merksatz:** `Exp(λ)` invertiert man direkt per `ln(1 - u)`; positive Bedienzeiten mit beliebiger Streuung liefert `LogNormal` via Box-Muller!

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## 9.3: Monte-Carlo-Methoden, Konfidenz & TPL-Parallelisierung

Dieser Abschnitt umfasst die folgenden Inhalte:

- Warum ein einziger Zufallslauf (Sample Path) kein belastbares Ergebnis liefert
- **Standardfehler (SE)** $= s / \sqrt{R}$ und $95\,\%$-Konfidenzintervall
- Parallele Replikationen mit `Parallel.For` und deterministischen Seeds (Brücke zu T06 & T04)
- Vollständige C#-Auswertung von Mittelwert, Streuung und Konfidenzintervall

---

### Die Einzellauf-Falle: Ein Lauf ist kein Ergebnis

<div class="columns top">
<div class="two">

![](./Diagramme/Monte_Carlo_Einzellauf_Falle.svg)

</div>
<div class="two">

Ein einzelner DES-Lauf mit einem festen `Seed` liefert nur **eine** zufällige Stichprobe der mittleren System-/Wartezeit $\bar{W}$ (bzw. $\bar{W}_q$):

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

### Der Code: Parallele Replikationen mit `Parallel.For`

Mit `QueueSimulator(lambda, mu, seed)` und `sim.Run(tMaxReplication)` parallelisieren:

<div class="columns top">
<div class="three">

```csharp
int replications = 100;
double lambda = 1.8;
double mu = 2.0;
double tMaxReplication = 1000.0;
double[] meanWPerRun = new double[replications];

Parallel.For(0, replications, r =>
{
    int seed = 42 + r * 104729; // Prime-Stride entkorreliert
    var sim = new QueueSimulator(lambda, mu, seed);
    meanWPerRun[r] = sim.Run(tMaxReplication);
});

// Kein Lock nötig: jeder Thread schreibt an Index r
```

</div>
<div class="two">

#### Rückbrücke zu T06 & T04
- **Entkorreliert:** Prime-Stride `104729` (`42 + r * 104729`) je `seed` (`lambda`, `mu`).
- **Kollisionsfrei (T06):** `sim.Run(tMaxReplication)` $\to$ `meanWPerRun[r]` (`replications`).
- **Großstudien ($R \ge 10^6$):** **Welford (T04)** & **Chan** ([Anhang C](./Folien_Anhang_C_Welford_Chan_und_Parallele_Reduktion.md)).

</div>
</div>

> **Performance:** Weil Replikationen nicht miteinander kommunizieren, skaliert `Parallel.For` nahezu linear mit der Anzahl der CPU-Kerne!

---

### Deterministische Seeds statt Race Conditions

Teilen sich mehrere Threads denselben **Pseudo-Random Number Generator (PRNG)**, entstehen Race Conditions — jeder Lauf `r` braucht seinen eigenen deterministischen `seed`:

![](./Diagramme/TPL_Seeds_Isolation.svg)

> **Was passiert ohne eigene Seeds?** Gleichzeitige Zugriffe korrumpieren den internen Zustand von `Random` — im Extremfall liefert er dauerhaft `0.0`!

---

### Der Code: Mittelwert, Streuung & Konfidenzintervall


<div class="columns top">
<div class="three">

```csharp
double sum = 0.0;
for (int r = 0; r < replications; r++)
    sum += meanWPerRun[r];
double mean = sum / replications;

double sqDiff = 0.0;
for (int r = 0; r < replications; r++)
    sqDiff += (meanWPerRun[r] - mean) * (meanWPerRun[r] - mean);

double stdDev = Math.Sqrt(sqDiff / (replications - 1));
double se = stdDev / Math.Sqrt(replications);
double ciHalf = 1.96 * se;

Console.WriteLine($"95%-CI: {mean:F3} ± {ciHalf:F3} min");
```

</div>
<div class="two">

#### Statistische Auswertung in C#
- **Mittelwert (`mean`):** Durchschnitt aus `sum` über alle `replications` Läufe (`meanWPerRun`).
- **Stichprobenstreuung (`stdDev`):** `sqDiff` wird durch `replications - 1` (Bessel-Korrektur) geteilt.
- **Konfidenzintervall (`ciHalf`):** `se` skaliert mit $1 / \sqrt{R}$; Faktor `1.96` liefert die $95\,\%$-Grenzen.

</div>
</div>

> **Reproduzierbarkeit:** Dank deterministischer Seeds `42 + r * 104729` liefert derselbe Lauf trotz `Parallel.For` bitgenau dasselbe `ciHalf`!

---

<!-- _class: activity -->

### Frage: Monte-Carlo, Seeds & Konfidenzintervall im Check


Beim Live-Showcase prüfen wir Ihre Monte-Carlo-Auswertung auf drei typische Implementierungsfehler:

1. **Parallele `Random`-Falle:**  
   Warum ist ein gemeinsam genutztes `Random`-Objekt in `Parallel.For` fehlerhaft, und welchen Vorteil bietet `int seed = 42 + r * 104729` gegenüber `new Random()`?
2. **Monte-Carlo-Skalierung:**  
   Ihr $95\,\%$-Konfidenzintervall ist bei $R = 100$ Replikationen noch doppelt so breit wie gefordert ($\pm 0{,}04\,\mathrm{min}$ statt $\pm 0{,}02\,\mathrm{min}$). Wie viele Replikationen $R$ benötigen Sie?
3. **Streuung vs. Standardfehler:**  
   Warum dividiert man bei der Stichprobenstreuung $s$ durch `replications - 1` und teilt für $\text{SE}$ zusätzlich durch $\sqrt{R}$?
   *(Hinweis: Unterscheiden Sie die Streuung einzelner Läufe von der Unsicherheit des Gesamtmittelwerts.)*

> **Aufgabe:** Beantworten Sie alle drei Fragen **3 Minuten** lang im 2er-Team!

---

<!-- _class: solution -->

### Auflösung: Monte-Carlo, Seeds & Konfidenzintervall

1. **Thread-Isolation & Reproduzierbarkeit:**
   - Ein geteiltes `Random`-Objekt ist nicht threadsicher (Race Conditions korrumpieren den Zustand). `42 + r * 104729` trennt alle Threads sauber **und** macht jeden Lauf unabhängig von der Thread-Reihenfolge bitgenau reproduzierbar.
2. **Vervierfachung der Replikationen:**
   - Wegen $\text{SE} = s / \sqrt{R}$ erfordert eine Halbierung der CI-Breite die **4-fache** Stichprobe: $R = 4 \cdot 100 = \mathbf{400}$ Replikationen (dank `Parallel.For` in Sekundenbruchteilen!).
3. **Bessel-Korrektur & Standardfehler:**
   - `replications - 1` korrigiert die Unterschätzung der Varianz aus der eigenen Stichprobe; $\text{SE} = s / \sqrt{R}$ misst die Unsicherheit des **Mittelwerts** $\bar{W}$ (nicht die Streuung einzelner Läufe).

> **Merksatz:** Isolierte Seeds, `Parallel.For` und $\text{CI}_{95} = \bar{W} \pm 1{,}96 \cdot s/\sqrt{R}$ machen stochastische Simulationen reproduzierbar und belastbar!

---

<!-- _class: summary -->

# Zusammenfassung Kapitel 9

- **Next-Event Time Advance:** Die `PriorityQueue` (**FEL**) springt in $\mathcal{O}(\log n)$ exakt von Ereignis zu Ereignis (`clock = ev.Time`) — keine Leerschritte, kein `DispatcherTimer`.
- **Zustandsübergänge in C#:** `Arrival` plant die nächste Ankunft und bei `!isBusy` sofort die `Departure`; `Departure` startet bei `waitingQueue.Count > 0` den nächsten Kunden.
- **Stochastische Kausalität:** Exponential-Ankünfte via `-Math.Log(1.0 - u) / lambda`; positive Bedienzeiten mit beliebiger Streuung via **Box-Muller + Log-Normal** statt Normalverteilung.
- **Monte-Carlo & TPL:** Unabhängige Läufe via `Parallel.For` mit deterministischen Seeds (`42 + r * 104729`) liefern belastbare $95\,\%$-Konfidenzintervalle ($\text{SE} = s/\sqrt{R}$).

> **Kernbotschaft:** Diskrete Ereignissimulation verbindet exakte Chronologie (`FEL`), kausale Zufallszahlen ($T > 0$) und statistische Absicherung ($\text{CI}_{95\%}$)!

---

<!-- _class: appendix -->

### Vertiefung im Selbststudium: Anhänge A–D


<div class="columns top">
<div>

Vier Vertiefungs-Anhänge fürs Selbststudium:

- **[Anhang A: DES & Code](./Folien_Anhang_A_DES_Formalismus_und_Implementierung.md)** — Formalismus $(f, g, L)$, Klassen & `ScottPlot`.
- **[Anhang B: Verteilungen](./Folien_Anhang_B_Verteilungen_und_Herleitungen.md)** — Inversions- & Box-Muller-Beweis.
- **[Anhang C: Welford & Chan](./Folien_Anhang_C_Welford_Chan_und_Parallele_Reduktion.md)** — Welford (1962) & Chan-Merge.
- **[Anhang D: Warteschlangentheorie](./Folien_Anhang_D_Warteschlangentheorie_und_Littles_Gesetz.md)** — `areaUnderL`, $A/S/c/K$, $\rho$, $K$ & Little.

</div>
<div>

![](./Diagramme/Anhang_Uebersicht_T09.svg)

</div>
</div>

> **Hinweis zu HÜ 09:** Alle Formeln zu `areaUnderL`, Puffer $K$, $\lambda_{\text{eff}}$ und Little's Gesetz finden Sie vollständig ausgearbeitet in **Anhang D**!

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


**Stufe 1 (Basisaufgabe `1.1`–`1.4` für alle Teams auf `DiscreteEventSimulation.sln`):** Wartepuffer $K$ & Little's Gesetz, Box-Muller Log-Normal, `Parallel.For`-Monte-Carlo & Unit-Tests ([Aufgabenblatt 09](../Uebung/Aufgabenblatt.md), Theorie in [Anhang D](./Folien_Anhang_D_Warteschlangentheorie_und_Littles_Gesetz.md)) $\to$ **Stufe 2 (Vertiefung – Wahl: Track A ODER Track B, 10 Pkt.):**

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: Automobil-Lackierstraße (Industrie)
- **Szenario:** Lackierstraße ($c = 3$, $\mu = 1{,}5/\mathrm{h}$)
- Puffer mit Blocking ($K = 25$) & $P_{\text{Block}}$
- Priority Queue (20 % Express / 80 % Standard)
- Verifikation Little's Gesetz ($\bar{L} = \lambda_{\text{eff}}\bar{W}$)
- 100 Monte-Carlo-Läufe (`Parallel.For`) & Plot

</div>
<div class="two">

#### Stufe 2 – Track B: Theme Park Rush (Game)
- **Szenario:** Achterbahn-Station ($c = 3$ Drehkreuze)
- Puffer ($K = 25$, Lost Visitors)
- Very Important Person (VIP) (20 % vs. 80 %)
- Getrennte Wartezeitstatistik & Little's Gesetz
- 100 Monte-Carlo-Läufe (12-h-Tag) & Plot

</div>
</div>

> **Fahrplan & Code-Defense:** **Quiz 04** zu Beginn von **T10** (Kap. 08–09) · **HÜ-Abgabe & Showcase** in **T10** (Zeitintegral `areaUnderL`, $\lambda_{\text{eff}}$ unter Blocking, Log-Normal-Kausalität & `dotnet test`).
