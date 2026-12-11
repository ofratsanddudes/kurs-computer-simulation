---
marp: true
theme: fhooe
header: 'Kapitel 9 (Anhang A): DES-Formalismus, C#-Klassen & Visualisierung'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 9 (Anhang A): DES-Formalismus & Code

Vertiefende Domänenbeispiele, mathematischer DES-Formalismus, vollständige C#-Klassen und `ScottPlot`-Auswertung zum Selbststudium:

- Typische DES-Anwendungsfelder: Warteschlangen, Produktionslinien & Computernetzwerke
- Abstrakter Formalismus ($\vec{z}(t)$, Übergangsfunktion $f$, Ereignisplanung $g$, Liste $L$)
- Vollständige C#-Klassenstruktur (`State`, `Event`, `ArrivalEvent`, `DepartureEvent`) & Mehrkanal-Erweiterung ($c > 1$)
- Aufzeichnung von Zeitreihen & Wartezeiten-Histogrammen mit `ScottPlot 5`

---

![bg](./Illustrationen/Abschnitt_1.jpg)

## A.1: Domänenbeispiele & Formalismus

Dieser Abschnitt umfasst die folgenden Inhalte:

- Typische Fragestellungen in Warteschlangen-, Produktions- und Netzwerksystemen
- Allgemeiner mathematischer Formalismus für Zustand $\vec{z}(t)$, Ereignisse $e$ und Liste $L$
- Formale Ereignisroutinen für Ankunft $e_A$ und Abfahrt $e_D$

---

### Anwendungsfelder: Warteschlangen, Produktion & Netzwerke

<div class="columns top">
<div class="two">

- **Warteschlangen:** Wie viele Kabinen begrenzen die Wartezeit? Wie hoch ist die Auslastung $\rho$?
- **Produktion & Logistik:** Wo liegen Engpässe, und wie groß müssen Puffer $K$ bei Ausfällen sein?
- **Computernetzwerke:** Wie verhalten sich Latenz, Paketverlust und Durchsatz bei Störungen?

</div>
<div class="two">

![](./Diagramme/Produktionssystem.svg)

</div>
</div>

> **Gemeinsamer Nenner:** Alle drei Domänen bestehen aus knappen Ressourcen, Puffern und isolierten Events.

---

### Allgemeiner DES-Formalismus ($\vec{z}, e, t, L$)

<div class="columns top">
<div class="two">

#### Komponenten eines DES-Modells
- **Systemzustand $\vec{z}(t)$:** Zustandsvektor, z. B. $\vec{z}(t) = (N(t), B(t))$ mit Kundenanzahl $N(t)$ und Serverstatus $B(t) \in \{0, 1\}$.
- **Ereignisse $e_i$:** Sprunghafte Auslöser (z. B. Ankunft $e_A$, Abfahrt $e_D$).
- **Simulationsuhr $t$ & Liste $L$:** Zeitlich geordnete Ereignisliste $L = [(e_1, t_1), (e_2, t_2), \dots]$ mit $t_1 \le t_2 \le \dots$

</div>
<div class="two">

#### Zwei Aufgaben je Ereignisroutine
1. **Zustandsänderung ($f$):**
   $$\vec{z}(t_{\text{neu}}) \leftarrow f(\vec{z}(t_{\text{alt}}), e_i)$$
2. **Ereignisplanung ($g$):**
   $$E_{\text{neu}} = g(\vec{z}(t_{\text{alt}}), e_i)$$
   $$L_{\text{neu}} = (L_{\text{alt}} \setminus \{(e_i, t_i)\}) \cup E_{\text{neu}}$$

</div>
</div>

> **Sortierinvariante:** Nach jeder Routine bleibt $L_{\text{neu}}$ nach Zeitstempeln sortiert — in C# automatisch durch `PriorityQueue<Event, double>`.

---

### Formale Ereignisroutine: Ankunft $e_A$ & Abfahrt $e_D$

<div class="columns top">
<div class="two">

#### Ankunft $e_A$ zum Zeitpunkt $t$
**Zustand:** $N_{\text{neu}} = N_{\text{alt}} + 1$, $\;B_{\text{neu}} = 1$.  
**Planung:** Nächste Ankunft $(e_A, t + \tau_A)$; falls $B_{\text{alt}} = 0$ zusätzlich $(e_D, t + \tau_S)$.

![](./Diagramme/ArrivalEvent.svg)

</div>
<div class="two">

#### Abfahrt $e_D$ zum Zeitpunkt $t$
**Zustand:** $N_{\text{neu}} = N_{\text{alt}} - 1$; falls $N_{\text{alt}} = 1$ dann $B_{\text{neu}} = 0$, sonst $B_{\text{neu}} = 1$.  
**Planung:** Falls $N_{\text{neu}} > 0$ plane $(e_D, t + \tau_S)$, sonst $\emptyset$.

![](./Diagramme/DepartureEvent.svg)

</div>
</div>

---

![bg](./Illustrationen/Abschnitt_2.jpg)

## A.2: Vollständige C#-Klassen & `ScottPlot`-Auswertung

Dieser Abschnitt umfasst die folgenden Inhalte:

- Datenklassen `State` und `Event`-Hierarchie aus dem Vorlesungsbeispiel `DynamischWarteschlange`
- Vollständige Ereignisbehandlung in `Simulation.Run()`
- Mehrkanal-Erweiterung ($c > 1$ Server) für Parallelschaltungen und Laborvorlage
- Visualisierung von $L(t)$ und Wartezeiten-Histogramm $W_i$ mit `ScottPlot 5`

---

### Datenklassen: `State` & `Event`-Hierarchie

<div class="columns top">
<div class="two">

<style scoped>
pre { font-size: 0.64em; line-height: 1.22; }
</style>

```csharp
namespace DynamischWarteschlange.Model
{
    internal class State
    {
        public bool Busy { get; set; } = false;
        public Queue<double> Queue { get; } = new();
    }

    internal abstract class Event
    {
        public double Timestamp { get; set; }
        protected Event(double timestamp)
            => Timestamp = timestamp;
    }

    internal class ArrivalEvent : Event { /* ... */ }
    internal class DepartureEvent : Event { /* ... */ }
}
```

</div>
<div class="two">

#### Entkopplung im Vorlesungsmodell
- **`State`:** Kapselt die Belegung (`Busy`) sowie die Ankunftszeitstempel wartender Kunden (`Queue<double>`).
- **`Event`:** Abstrakte Basisklasse mit `Timestamp`; konkrete Ereignisse (`ArrivalEvent`, `DepartureEvent`) tragen nur ereignisspezifische Daten.
- **Brücke zur Laborvorlage:** `DiscreteEventSimulation` erweitert `bool Busy` auf `int busyServers` ($c \ge 1$) und speichert `Customer`-Objekte mit `Priority`.

</div>
</div>

---

### Vollständige Ereignisbehandlung (`Arrival` & `Departure`)

<div class="columns top">
<div class="two">

<style scoped>
pre { font-size: 0.62em; line-height: 1.2; }
</style>

```csharp
// Ankunftsereignis (ArrivalEvent)
if (State.Busy)
{
    State.Queue.Enqueue(Clock);
}
else
{
    State.Busy = true;
    var serviceTime = NextServiceTime();
    Add(new DepartureEvent(Clock + serviceTime));
}
```

</div>
<div class="two">

```csharp
// Abfahrtsereignis (DepartureEvent)
if (State.Queue.Count == 0)
{
    State.Busy = false;
}
else
{
    var arrivalTime = State.Queue.Dequeue();
    var waitTime = Clock - arrivalTime;
    WaitTimes.Add(waitTime);
    var serviceTime = NextServiceTime();
    Add(new DepartureEvent(Clock + serviceTime));
}
```

</div>
</div>

> **Kernmuster:** `Arrival` plant bei freier Station eine `Departure` mit `serviceTime`; `Departure` liest `arrivalTime`, misst `waitTime`, zieht die nächste `serviceTime` und plant über `Add(...)` neu ein.

---

### Mehrkanal-Erweiterung ($c > 1$ Server)

<div class="columns top">
<div class="two">

- **Zustandszähler:** `int busyServers` ($0 \le \text{busyServers} \le c$) ersetzt `bool isBusy` ($c = 1$).
- **Ankunft:** Bei `busyServers < Servers` folgt `busyServers++` + Abfahrt; sonst `waitingQueue.Enqueue(...)`.
- **Abfahrt:** Bei `waitingQueue.Count > 0` folgt `var next = waitingQueue.Dequeue()` + neue Abfahrt; sonst `busyServers--`.
- **Auslastung & Labor:** $\rho = \lambda / (c\mu)$ – z. B. in **Track A** (Lackierstraße, $c = 3$) & **Track B** (Achterbahn, $c = 3$).

</div>
<div class="two">

<style scoped>
pre { font-size: 0.52em; line-height: 1.15; }
</style>

```csharp
// Ankunft (Arrival)
if (busyServers < Servers) {
    busyServers++;
    ScheduleDeparture(Clock + NextServiceTime());
} else {
    waitingQueue.Enqueue(customer);
}

// Abfahrt (Departure)
if (waitingQueue.Count > 0) {
    var next = waitingQueue.Dequeue();
    ScheduleDeparture(Clock + NextServiceTime());
} else {
    busyServers--;
}
```

</div>
</div>

> **Invariante:** $0 \le \text{busyServers} \le c$; `waitingQueue.Count > 0` nur bei `busyServers == Servers`.

---

### `ScottPlot`-Auswertung: Verlauf $L(t)$ & Wartezeiten-Histogramm

<div class="columns top">
<div class="two">

**Treppenverlauf der Schlangenlänge $L(t)$:**
- Bei jedem Event wird `(Clock, Queue.Count)` protokolliert; `ScatterLine` zeigt Stauphasen und Leerlauf.

![](./Illustrationen/Queue_Laenge_Verlauf.png)

</div>
<div class="two">

**Histogramm der Wartezeiten $W_i$:**
- Bei $M/M/1$ fällt die Häufigkeit exponentiell ab; Ausreißer (*Long Tail*) werden im Histogramm sofort sichtbar.

![](./Illustrationen/Queue_Wartezeit_Histogramm.png)

</div>
</div>
