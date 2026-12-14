# Quiz 04 - Test 02 (Vorbereitungstest): Monte-Carlo-CI, Euler-Cromer & DES-Mechanik

**Test-ID:** `Test_02_Vorbereitung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_02_Vorbereitung`  
**Status:** 🟢 Vorbereitungstest (Freigegeben zum Üben)

---

## Frage 1 [Q04_T02_Q1]: Monte-Carlo-Auswertung: Standardfehler und 95%-Konfidenzintervall *(cloze, 2.0 Pkt.)*

Eine parallele DES-Studie einer Fertigungslinie führt $R = 25$ unabhängige Replikationen mit unterschiedlichen deterministischen Seeds durch. Über diese $25$ Läufe ergibt sich eine mittlere Verweilzeit von $\bar{W} = 1{,}20\,\text{min}$ bei einer empirischen Stichproben-Standardabweichung von $s_W = 0{,}25\,\text{min}$.

**a)** Berechnen Sie den **Standardfehler des Mittelwerts** $\text{SE}$ in **Minuten ($\text{min}$)**: {1:NUMERICAL:=0.05:0.005#Exakt! Mit R = 25 gilt SE = s_W / sqrt(25) = 0.25 / 5 = 0.05 min.~%50%0.25:0.005#Teilpunkte: 0.25 min ist die Stichproben-Standardabweichung s_W ohne Division durch sqrt(R).~%50%0.01:0.002#Teilpunkte: 0.01 entsteht durch Division durch R = 25 statt durch sqrt(R) = 5.}

**b)** Berechnen Sie die **Halbbreite des 95%-Konfidenzintervalls** (mit Faktor $1{,}96$) in **Minuten ($\text{min}$)**: {1:NUMERICAL:=0.098:0.005#Richtig! Die Halbbreite beträgt 1.96 * SE = 1.96 * 0.05 = 0.098 min.~%50%0.49:0.01#Teilpunkte: 0.49 entsteht, wenn s_W = 0.25 direkt mit 1.96 multipliziert wird, statt den Standardfehler SE zu verwenden.~%50%0.196:0.01#Teilpunkte: 0.196 entspricht der vollen Intervallbreite (2 * 0.098) statt der gefragten Halbbreite.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Standardfehler:** $\text{SE} = \frac{s_W}{\sqrt{R}} = \frac{0{,}25\,\text{min}}{\sqrt{25}} = \frac{0{,}25}{5} = \mathbf{0{,}05\,\text{min}}$.

  * **95%-Konfidenzintervall-Halbbreite:** $\text{CI}_{\text{half}} = 1{,}96 \cdot \text{SE} = 1{,}96 \cdot 0{,}05\,\text{min} = \mathbf{0{,}098\,\text{min}}$.

---

## Frage 2 [Q04_T02_Q2]: Federpendel: Einzelschritt mit dem Euler-Cromer-Verfahren *(numerical, 1.5 Pkt.)*

Ein ungedämpftes Federpendel mit Masse $m = 1{,}0\,\text{kg}$ und Federsteifigkeit $c = 4{,}0\,\text{N/m}$ startet aus der ausgelenkten Ruhelage $x_0 = 1{,}0\,\text{m}$ und $v_0 = 0{,}0\,\text{m/s}$.

Berechnen Sie nach genau **einem Zeitschritt** mit der Schrittweite $h = 0{,}5\,\text{s}$ die neue Auslenkung **$x_1$ in Metern ($\text{m}$)** nach dem **Euler-Cromer-Verfahren** (semi-impliziter Euler).

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `0.0` (± `0.02`) → 100%:** Exakt! Die Beschleunigung beträgt a0 = -(4.0/1.0)*1.0 = -4.0 m/s^2. Euler-Cromer aktualisiert zuerst v1 = 0.0 + 0.5 * (-4.0) = -2.0 m/s und dann x1 = 1.0 + 0.5 * (-2.0) = 0.0 m.
* **Wert `1.0` (± `0.02`) → 50%:** Teilpunkte: 1.0 m ist das Ergebnis des expliziten Euler-Verfahrens (x1 = x0 + h * v0 = 1.0 + 0.5 * 0 = 1.0), bei dem noch v0 statt v1 verwendet wird.
* **Wert `2.0` (± `0.02`) → 50%:** Teilpunkte: Vorzeichenfehler bei der Rückstellkraft a0 = +c/m * x0 = +4.0 statt -4.0 (ergibt v1 = +2.0 und x1 = 2.0).

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Beschleunigung zu Schrittbeginn: $a_0 = -\frac{c}{m} x_0 = -\frac{4{,}0}{1{,}0} \cdot 1{,}0 = -4{,}0\,\text{m/s}^2$.

2. Geschwindigkeit zuerst aktualisieren (Euler-Cromer): $v_1 = v_0 + h \cdot a_0 = 0{,}0 + 0{,}5 \cdot (-4{,}0) = -2{,}0\,\text{m/s}$.

3. Position mit der bereits aktualisierten Geschwindigkeit $v_1$ berechnen: $x_1 = x_0 + h \cdot v_1 = 1{,}0 + 0{,}5 \cdot (-2{,}0) = \mathbf{0{,}0\,\text{m}}$.

---

## Frage 3 [Q04_T02_Q3]: C#-Code-Tracing: `PidController` mit Sättigung und Clamping *(numerical, 1.5 Pkt.)*

Verfolgen Sie den folgenden C#-Code für einen `PidController` mit den Grenzen `uMin = -3.0` und `uMax = 3.0` über zwei Zeitschritte (`dt = 0.5`), wobei der I-Anteil explizit nachgeführt wird:

```csharp
double kp = 10.0, ki = 4.0;
double uMin = -3.0, uMax = 3.0;
double xi = 0.0;
double[] errors = { 0.5, -0.2 };
double uSat = 0.0;

for (int k = 0; k < errors.Length; k++)
{
    double e = errors[k];
    double uRaw = kp * e + ki * xi;
    uSat = Math.Clamp(uRaw, uMin, uMax);
    bool saturated = (uRaw > uMax) || (uRaw < uMin);
    double dxi = (saturated && e * uRaw > 0.0) ? 0.0 : e;
    xi += 0.5 * dxi;
}

double result = uSat + xi;
```

Welchen exakten numerischen Wert besitzt `result` nach Beendigung der Schleife?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `-2.1` (± `0.02`) → 100%:** Richtig! Schritt 0: uRaw = 5.0 (gesättigt), e*uRaw > 0 -> dxi = 0, xi = 0.0. Schritt 1: uRaw = -2.0 (ungesättigt), uSat = -2.0, dxi = -0.2, xi = -0.1. Summe = -2.0 + (-0.1) = -2.1.
* **Wert `-0.85` (± `0.02`) → 50%:** Teilpunkte: Ohne Clamping wäre im ersten Schritt xi auf 0.25 gewachsen; im zweiten Schritt ergäbe sich uRaw = -1.0, uSat = -1.0 und xi = 0.15, also insgesamt result = -0.85 statt -2.1.
* **Wert `-2.0` (± `0.02`) → 50%:** Teilpunkte: Sie haben uSat = -2.0 im zweiten Schritt korrekt bestimmt, aber vergessen, dass im ungesättigten zweiten Schritt xi = -0.1 wird.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Schritt $k = 0$ (`e = 0.5`):** `uRaw = 10.0 * 0.5 + 4.0 * 0.0 = 5.0` $\implies$ `uSat = 3.0` (`saturated = true`). Da `e * uRaw = 2.5 > 0`, wird `dxi = 0.0` gesetzt; `xi` bleibt `0.0`.

  * **Schritt $k = 1$ (`e = -0.2`):** `uRaw = 10.0 * (-0.2) + 4.0 * 0.0 = -2.0` $\implies$ `uSat = -2.0` (`saturated = false`). Damit gilt `dxi = -0.2`, sodass `xi = 0.0 + 0.5 * (-0.2) = -0.1`.

  * **Ergebnis:** `result = uSat + xi = -2.0 + (-0.1) = -2.1`.

---

## Frage 4 [Q04_T02_Q4]: C#-Code-Lückentext: Exponentialverteilung per Inversionsmethode *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die Methode `Sample()` zur Erzeugung exponentialverteilter Zwischenankunftszeiten mit Rate `_lambda > 0`:

```csharp
public class ExponentialDistribution
{
    private readonly Random _random;
    private readonly double _lambda;

    public double Sample()
    {
        double u = [[1]] - _random.NextDouble();
        return -Math.[[2]](u) [[3]] _lambda;
    }
}
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `1.0`
* `[[2]]` (Gruppe 2): `Log`
* `[[3]]` (Gruppe 3): `/`
* `[[4]]` (Gruppe 1): `0.0`
* `[[5]]` (Gruppe 1): `-1.0`
* `[[6]]` (Gruppe 2): `Exp`
* `[[7]]` (Gruppe 2): `Sqrt`
* `[[8]]` (Gruppe 3): `*`
* `[[9]]` (Gruppe 3): `+`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** Mit `double u = 1.0 - _random.NextDouble()` wird das Intervall $[0, 1)$ auf $(0, 1]$ abgebildet und `Math.Log(0.0)` sicher ausgeschlossen. Die analytische Umkehrfunktion von $F(\tau) = 1 - \mathrm{e}^{-\lambda \tau}$ lautet $\tau = -\ln(u) / \lambda$.

---

## Frage 5 [Q04_T02_Q5]: Pipeline-Reihenfolge: Ablauf im Zeitschritt eines S-Function-Modells *(ddwtos, 1.0 Pkt.)*

Bringen Sie die **vier Phasen eines kontinuierlichen S-Function-Zeitschritts** vom Simulationsstart bis zum Vorrücken der Modellzeit in die richtige Reihenfolge (beachten Sie zwei Überhang-Bausteine):

**Phase 1:** [[1]] (Speicherblöcke mit Anfangswerten laden)  

**Phase 2:** [[2]] (Blockausgänge in topologischer Reihenfolge berechnen)  

**Phase 3:** [[3]] (Zustandsableitungen für den aktuellen Schritt ermitteln)  

**Phase 4:** [[4]] (Neuen Zustandsvektor berechnen und Modellzeit erhöhen)

**Drag-and-Drop-Bausteine (`ddwtos`):**
* `[[1]]` (Gruppe 1): `InitializeStates(x0) vor Eintritt in die Zeitschleife`
* `[[2]]` (Gruppe 1): `CalculateOutputs(...) gemäß Signal-Wiring auswerten`
* `[[3]]` (Gruppe 1): `CalculateDerivatives(...) zur Bestimmung von dx/dt aufrufen`
* `[[4]]` (Gruppe 1): `Solver.Step(h) ausführen und Simulationszeit um h erhöhen`
* `[[5]]` (Gruppe 1): `Solver.Step(h) vor der ersten Auswertung von CalculateOutputs`
* `[[6]]` (Gruppe 1): `PriorityQueue.Dequeue() für das nächste diskrete Ereignis aufrufen`

**Musterherleitung & Gesamt-Feedback:**

**Ablauf:** Zuerst lädt `InitializeStates(x0)` die Startzustände. In jedem Schritt folgen topologisch `CalculateOutputs`, dann `CalculateDerivatives` für $\dot{\mathbf{x}}$ und schließlich `Solver.Step(h)` zur Integration auf $t + h$.

---

## Frage 6 [Q04_T02_Q6]: S-Function-Architektur: Ursache algebraischer Schleifen *(multichoice, 1.0 Pkt.)*

In einem S-Function-`Model` sind drei Blöcke zu einer geschlossenen Rückkopplungsschleife verdrahtet. Wann entsteht dabei eine unauflösbare **algebraische Schleife** und warum stockt die topologische Auswertung?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Alle Blöcke im Kreis besitzen `DirectFeedThrough = true`, sodass kein Block seine Ausgabe ohne den eigenen Eingang berechnen kann.
  * *Feedback:* Exakt! Ohne mindestens einen Speicherblock (`DirectFeedThrough = false`) entsteht im selben Zeitschritt eine implizite Gleichung $y = g(y, u)$ ohne gültige Startreihenfolge.
* [ ] (0%) Mindestens ein `IntegrateBlock` im Kreis liefert `DirectFeedThrough = false`, weshalb die Signalverbindung im Graphen unterbrochen wird.
  * *Feedback:* Falsch. Genau ein `IntegrateBlock` mit `DirectFeedThrough = false` bricht die Schleife auf, weil sein Ausgang nur vom bereits bekannten Zustand `cStates[0]` abhängt.
* [ ] (0%) Die Methode `AddConnection` verbindet Ausgangsport `0` mit Eingangsport `0`, was in C# zu einer zirkulären Array-Referenz führt.
  * *Feedback:* Falsch. Port `0` bezeichnet lediglich den jeweils ersten Signalanschluss eines Blocks und erzeugt keinen Speicherfehler in C#.
* [ ] (0%) Der ODE-Solver verwendet zu Beginn der Schleife eine zu große Schrittweite `h`, wodurch die Ableitung `derivatives[0]` überläuft.
  * *Feedback:* Falsch. Eine algebraische Schleife ist ein rein strukturelles Topologieproblem bereits vor der Berechnung der Zeitschrittweite `h`.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Jeder Block mit `DirectFeedThrough = true` (z. B. `GainBlock`) benötigt für `CalculateOutputs` zwingend alle aktuellen Eingänge. Enthält ein geschlossener Zyklus keinen `IntegrateBlock` (`DirectFeedThrough = false`), wartet jeder Block zyklisch auf den Ausgang seines Vorgängers.

---

## Frage 7 [Q04_T02_Q7]: C#-Code-Diagnose: Inkonsistente Monte-Carlo-Ergebnisse in `Parallel.For` *(multichoice, 1.0 Pkt.)*

Ein Student parallelisiert $100$ Replikationen einer diskreten Ereignissimulation mit `Parallel.For`, übergibt aber allen Läufen dieselbe Zufallsinstanz:

```csharp
var sharedRng = new Random(42);
double[] meanW = new double[100];

Parallel.For(0, 100, r =>
{
    var sim = new QueueSimulator(lambda: 4.0, mu: 5.0, sharedRng);
    meanW[r] = sim.Run(1000.0);
});
```

Welches Fehlerbild tritt bei wiederholter Ausführung dieses Programms auf?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Parallele Zugriffe auf `sharedRng` erzeugen eine Race Condition, die den internen Zustand zerstört und reproduzierbare Ergebnisse verhindert.
  * *Feedback:* Richtig! `System.Random` ist nicht threadsicher; gleichzeitiges Lesen/Schreiben korrumpiert das interne Seed-Array und liefert im Extremfall dauerhaft Nullen.
* [ ] (0%) Das Schreiben in `meanW[r]` verursacht einen Schreibkonflikt im Arbeitsspeicher, weil sich aufeinanderfolgende Array-Elemente berühren.
  * *Feedback:* Falsch. Jeder Thread schreibt nur in seinen eigenen Index `r`; False Sharing verlangsamt zwar potenziell den Durchsatz, verfälscht aber niemals die Werte in `meanW[r]`.
* [ ] (0%) Der Compiler lehnt die Übergabe von `sharedRng` an den Lambda-Ausdruck ab, da Referenztypen in `Parallel.For` nicht erfasst werden dürfen.
  * *Feedback:* Falsch. C# erlaubt das Erfassen von Referenztypen in Lambdas problemlos; genau dadurch greifen alle Worker auf dasselbe Objekt zu.
* [ ] (0%) Die Methode `Parallel.For` führt alle 100 Schleifendurchläufe automatisch sequentiell aus, sobald im Rumpf eine `double`-Variable genutzt wird.
  * *Feedback:* Falsch. `Parallel.For` verteilt die Iterationen unabhängig von den verwendeten Datentypen auf mehrere Threads des ThreadPools.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** In `Parallel.For` muss jeder Lauf `r` seinen eigenen PRNG mit deterministischem Seed erzeugen (z. B. `int seed = 42 + r * 104729;`), damit keine Race Condition auf `System.Random` entsteht und die Studie bitgenau reproduzierbar bleibt.

---

## Frage 8 [Q04_T02_Q8]: Systemanalyse: DES-Grundmechanik & Future Event List (Kapitel 09) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zur Diskreten Ereignissimulation (DES) und zur Future Event List (FEL) sind technisch korrekt?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Beim Next-Event Time Advance springt die Simulationsuhr `clock` direkt zum kleinsten Zeitstempel der FEL ohne leere Zwischenschritte.
  * *Feedback:* Richtig! Zwischen zwei Ereignissen bleibt der diskrete Systemzustand konstant, sodass `clock` ereignisgesteuert vorrückt.
* [x] **(50%)** Eine `PriorityQueue<SimEvent, double>` entnimmt per `Dequeue()` stets das chronologisch nächste Ereignis als Min-Heap-Minimum.
  * *Feedback:* Richtig! Mit dem Ereigniszeitpunkt als Priorität liefert `Dequeue()` effizient das zeitlich früheste Ereignis in $\mathcal{O}(\log N)$.
* [ ] (-50%) Bei jedem `Arrival`-Ereignis wird zwingend ein bereits laufender Bedienvorgang sofort abgebrochen und neu gestartet.
  * *Feedback:* Falsch. In Standard-Wartesystemen wartet eine neu ankommende Einheit in der Queue, bis ein Server per `Departure` frei wird.
* [ ] (-50%) Die Future Event List speichert ausschließlich vergangene Ereignisse zur nachträglichen Berechnung des Zeitintegrals `areaUnderL`.
  * *Feedback:* Falsch. Die FEL verwaltet geplante *zukünftige* Ereignisse (`Arrival`, `Departure`), während `areaUnderL` beim Abarbeiten fortlaufend aufsummiert wird.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Eine DES-Engine verwaltet zukünftige Ereignisse in einer min-orientierten `PriorityQueue` (FEL) und lässt `clock` von Ereignis zu Ereignis springen (`Arrival` und `Departure`).
