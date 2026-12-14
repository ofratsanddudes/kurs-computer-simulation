# Quiz 04 - Test 10 (Prüfungstest): Monte-Carlo-Skalierung, DGL-Inversion & konstanter Seed

**Test-ID:** `Test_10_Pruefung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_10_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q04_T10_Q1]: Monte-Carlo-Skalierung (Inversion): Streuung $s_W$ und neue CI-Halbbreite *(cloze, 2.0 Pkt.)*

Eine erste Monte-Carlo-Studie mit $R_1 = 16$ unabhängigen DES-Läufen liefert für die mittlere Verweilzeit ein 95%-Konfidenzintervall mit der Halbbreite $\text{CI}_{1} = 0{,}245\,\text{min}$ (Faktor $1{,}96$).

**a)** Rekonstruieren Sie die **empirische Stichproben-Standardabweichung $s_W$** der $16$ Läufe in **Minuten ($\text{min}$)**: {1:NUMERICAL:=0.5:0.01#Exakt! Mit SE_1 = 0.245 / 1.96 = 0.125 min folgt s_W = SE_1 * sqrt(16) = 0.125 * 4 = 0.50 min.~%50%0.125:0.005#Teilpunkte: 0.125 min ist erst der Standardfehler SE_1 vor der Multiplikation mit sqrt(16) = 4.~%50%2.0:0.05#Teilpunkte: 2.0 min entsteht durch Multiplikation mit R_1 = 16 statt mit sqrt(R_1) = 4.}

**b)** Die Studie wird bei gleicher Streuung $s_W$ auf $R_2 = 100$ Läufe erweitert. Auf welchen Wert sinkt die **neue 95%-CI-Halbbreite $\text{CI}_2$** in **Minuten ($\text{min}$)**? {1:NUMERICAL:=0.098:0.005#Richtig! Mit R_2 = 100 gilt SE_2 = 0.50 / 10 = 0.05 min und CI_2 = 1.96 * 0.05 = 0.098 min.~%50%0.05:0.005#Teilpunkte: 0.05 min ist der neue Standardfehler SE_2 ohne den Faktor 1.96 für das 95%-Konfidenzintervall.~%50%0.039:0.005#Teilpunkte: 0.039 entsteht durch lineare Skalierung 0.245 * (16 / 100) statt Skalierung mit sqrt(16 / 100).}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Standardabweichung $s_W$:** $\text{SE}_1 = \frac{0{,}245}{1{,}96} = 0{,}125\,\text{min} \implies s_W = 0{,}125 \cdot \sqrt{16} = \mathbf{0{,}50\,\text{min}}$.

  * **Neue CI-Halbbreite:** $\text{SE}_2 = \frac{0{,}50}{\sqrt{100}} = 0{,}05\,\text{min} \implies \text{CI}_2 = 1{,}96 \cdot 0{,}05 = \mathbf{0{,}098\,\text{min}}$.

---

## Frage 2 [Q04_T10_Q2]: Zustandsraum (Inversion): Beschleunigung $\ddot{x}$ aus DGL 2. Ordnung *(numerical, 1.5 Pkt.)*

Ein mechanischer Einmassenschwinger mit Dämpfung wird durch $m\ddot{x} + d\dot{x} + c x = F(t)$ beschrieben ($m = 2{,}0\,\text{kg}$, $d = 6{,}0\,\text{N}\cdot\text{s/m}$, $c = 8{,}0\,\text{N/m}$). Zum Zeitpunkt $t_k$ betragen Position $x = 0{,}5\,\text{m}$, Geschwindigkeit $\dot{x} = 1{,}0\,\text{m/s}$ und äußere Anregungskraft $F = 14{,}0\,\text{N}$.

Berechnen Sie die resultierende **Momentanbeschleunigung $\ddot{x}$** in **$\text{m/s}^2$**.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `2.0` (± `0.02`) → 100%:** Exakt! x'' = (14.0 - 6.0*1.0 - 8.0*0.5) / 2.0 = (14.0 - 6.0 - 4.0) / 2.0 = 4.0 / 2.0 = 2.0 m/s^2.
* **Wert `4.0` (± `0.02`) → 50%:** Teilpunkte: 4.0 N ist die resultierende Gesamtkraft (F - d*v - c*x), bevor durch die Masse m = 2.0 kg dividiert wird.
* **Wert `12.0` (± `0.05`) → 50%:** Teilpunkte: 12.0 entsteht durch Vorzeichenfehler (+d*v + c*x statt -d*v - c*x beim Umstellen auf die rechte Seite).

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Umstellen der Bewegungsgleichung nach $\ddot{x}$: $\ddot{x} = \frac{F - d\dot{x} - cx}{m}$.

2. Einsetzen der Zustandswerte: $\ddot{x} = \frac{14{,}0 - 6{,}0 \cdot 1{,}0 - 8{,}0 \cdot 0{,}5}{2{,}0} = \frac{14{,}0 - 6{,}0 - 4{,}0}{2{,}0} = \frac{4{,}0}{2{,}0} = \mathbf{2{,}0\,\text{m/s}^2}$.

---

## Frage 3 [Q04_T10_Q3]: C#-Code-Tracing: `areaUnderL`-Auswertung bis Simulationsende `tEnd` *(numerical, 1.5 Pkt.)*

Verfolgen Sie die folgende Berechnung von `meanL` über drei Ereignisse und das abschließende Restintervall bis `tEnd = 10.0`:

```csharp
double clock = 0.0, areaUnderL = 0.0, tEnd = 10.0;
int L = 0;
double[] eventTimes = { 1.0, 3.0, 6.0 };
int[] deltaL        = {  +2,  +1,  -1 };

for (int i = 0; i < eventTimes.Length; i++)
{
    double tNow = eventTimes[i];
    areaUnderL += L * (tNow - clock);
    L += deltaL[i];
    clock = tNow;
}
areaUnderL += L * (tEnd - clock);
double meanL = areaUnderL / tEnd;
```

Welchen exakten numerischen Wert besitzt `meanL` am Ende des Programms?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `2.1` (± `0.02`) → 100%:** Richtig! Ereignisflächen: 0*1 + 2*2 + 3*3 = 13.0. Restintervall [6.0, 10.0] bei L=2 liefert 2*4.0 = 8.0, Summe = 21.0, also meanL = 21.0 / 10.0 = 2.1.
* **Wert `1.3` (± `0.02`) → 50%:** Teilpunkte: 1.3 entsteht, wenn das Restintervall nach der Schleife (L * (tEnd - clock) = 8.0) vergessen und 13.0 durch tEnd = 10.0 geteilt wurde.
* **Wert `2.167` (± `0.02`) → 50%:** Teilpunkte: 2.167 teilt die Teilfläche 13.0 durch clock = 6.0 und übersieht das finale Restintervall bis tEnd = 10.0.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Ereignisse:** `i=0`: `area += 0*1 = 0`, `L=2`; `i=1`: `area += 2*2 = 4`, `L=3`; `i=2`: `area += 3*3 = 13`, `L=2`, `clock=6.0`.

  * **Restintervall bis `tEnd`:** `area += 2 * (10.0 - 6.0) = 8.0` $\implies$ `areaUnderL = 21.0`.

  * **Mittelwert:** $\text{meanL} = \frac{21{,}0}{10{,}0} = \mathbf{2{,}1}$.

---

## Frage 4 [Q04_T10_Q4]: C#-Code-Lückentext: DES-Hauptschleife mit `PriorityQueue` *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die zentrale Ereignisschleife eines diskreten Warteschlangensimulators:

```csharp
while (fel.Count > 0)
{
    SimEvent ev = fel.[[1]]();
    if (ev.Time > tMax) break;

    areaUnderL += L * (ev.Time - [[2]]);
    clock = ev.Time;

    if (ev.Type == EventType.Arrival)
        HandleArrival(fel, clock);
    else
        HandleDeparture(fel, clock);
}
```

*(Hinweis: Beim Planen neuer Ereignisse innerhalb von `HandleArrival` wird `fel.[[3]](newEv, newEv.Time)` aufgerufen.)*

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `Dequeue`
* `[[2]]` (Gruppe 2): `clock`
* `[[3]]` (Gruppe 3): `Enqueue`
* `[[4]]` (Gruppe 1): `Enqueue`
* `[[5]]` (Gruppe 1): `Peek`
* `[[6]]` (Gruppe 2): `tMax`
* `[[7]]` (Gruppe 2): `ev.Time`
* `[[8]]` (Gruppe 3): `Dequeue`
* `[[9]]` (Gruppe 3): `Clear`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** `fel.Dequeue()` entnimmt das früheste Ereignis, `ev.Time - clock` liefert die verstrichene Zeitspanne seit dem letzten Ereignis, und `fel.Enqueue(newEv, newEv.Time)` plant Folgeereignisse chronologisch ein.

---

## Frage 5 [Q04_T10_Q5]: Pipeline-Reihenfolge: Monte-Carlo-Studie mit `Parallel.For` *(ddwtos, 1.0 Pkt.)*

Bringen Sie die **vier Phasen einer parallelen Monte-Carlo-DES-Studie** in die richtige Ausführungsreihenfolge (beachten Sie zwei Überhang-Bausteine):

**Phase 1:** [[1]] (Ergebnisarray anlegen und Läufe mit eigenen Seeds parallel ausführen)  

**Phase 2:** [[2]] (Gesamtmittelwert und Stichprobenstreuung mit Bessel-Korrektur berechnen)  

**Phase 3:** [[3]] (Standardfehler über die Wurzel der Replikationszahl bestimmen)  

**Phase 4:** [[4]] (95%-Konfidenzintervall mit Faktor 1,96 ausweisen)

**Drag-and-Drop-Bausteine (`ddwtos`):**
* `[[1]]` (Gruppe 1): `Parallel.For(0, R, r => { seed = 42 + r * 104729; ... })`
* `[[2]]` (Gruppe 1): `mean und stdDev = Math.Sqrt(sqDiff / (R - 1)) berechnen`
* `[[3]]` (Gruppe 1): `se = stdDev / Math.Sqrt(R) aus der Stichprobenstreuung ableiten`
* `[[4]]` (Gruppe 1): `ciHalf = 1.96 * se als Konfidenzgrenze ausgeben`
* `[[5]]` (Gruppe 1): `var sharedRng = new Random(42); vor Parallel.For für alle Threads anlegen`
* `[[6]]` (Gruppe 1): `se = stdDev / R ohne Quadratwurzel berechnen`

**Musterherleitung & Gesamt-Feedback:**

**Ablauf:** Zuerst laufen alle `R` Simulationen parallel mit eigenen Seeds, danach folgen `mean` und `stdDev` (mit `R - 1`), der Standardfehler `stdDev / sqrt(R)` und zuletzt `ciHalf = 1.96 * se`.

---

## Frage 6 [Q04_T10_Q6]: S-Function-Architektur: Funktion des `IntegrateBlock` *(multichoice, 1.0 Pkt.)*

Warum löst das Einfügen eines `IntegrateBlock` eine algebraische Schleife in einem rückgekoppelten S-Function-`Model` vollständig auf?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Sein Ausgang hängt nur vom gespeicherten Zustand `cStates[0]` ab, sodass `CalculateOutputs` ohne aktuellen Eingang läuft.
  * *Feedback:* Exakt! Durch `DirectFeedThrough = false` ist der Ausgang des Integrators zu Beginn des Schritts bereits bekannt und startet die topologische Auswertung.
* [ ] (0%) Der `IntegrateBlock` reduziert beim Verdrahten alle Verstärkungsfaktoren im Kreis automatisch auf unter eins.
  * *Feedback:* Falsch. Ein `IntegrateBlock` verändert keine Parameter benachbarter `GainBlock`-Instanzen, sondern entkoppelt Ausgang und Eingang zeitlich.
* [ ] (0%) Die Klasse `IntegrateBlock` berechnet intern vorab vier RK4-Stufen und liefert immer konstante Ausgänge.
  * *Feedback:* Falsch. Der Integrator kennt den Solver gar nicht; `CalculateOutputs` gibt einfach den aktuellen Zustand `cStates[0]` zurück.
* [ ] (0%) Durch `IntegrateBlock` wird die Methode `AddConnection` automatisch in eine parallele `Parallel.For`-Schleife umgewandelt.
  * *Feedback:* Falsch. Die Signalverdrahtung beschreibt den Datenfluss innerhalb eines Zeitschritts und hat nichts mit TPL-Multithreading zu tun.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Da ein `IntegrateBlock` (`DirectFeedThrough = false`) in `CalculateOutputs` ausschließlich `cStates[0]` zurückgibt, bricht er jede geschlossene Rückkopplungsschleife auf.

---

## Frage 7 [Q04_T10_Q7]: C#-Code-Diagnose: Verdächtig schmales Konfidenzintervall (`CI = ±0.000`) *(multichoice, 1.0 Pkt.)*

Ein Team führt $100$ Monte-Carlo-Replikationen einer DES-Warteschlange parallel aus und wundert sich über eine Standardabweichung von exakt `0.000`:

```csharp
double[] meanWPerRun = new double[100];
Parallel.For(0, 100, r =>
{
    int seed = 42;
    var sim = new QueueSimulator(lambda: 4.0, mu: 5.0, seed);
    meanWPerRun[r] = sim.Run(1000.0);
});
```

Welche Code-Ursache führt zu diesem scheinbar perfekten Ergebnis `stdDev = 0.0`?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Jeder Lauf `r` erhält denselben konstanten `seed = 42` und erzeugt dadurch exakt dieselbe Zufallsfolge.
  * *Feedback:* Richtig! Wenn alle 100 Simulatoren mit demselben Seed starten, berechnen alle 100 Durchläufe bitgenau denselben Wert, sodass `stdDev = 0` wird.
* [ ] (0%) Die Laufzeit `1000.0` ist so groß, dass das Gesetz der großen Zahlen alle Zufallsschwankungen exakt auf Null drückt.
  * *Feedback:* Falsch. Selbst bei `tMax = 1000.0` weisen echte unabhängige stochastische Läufe weiterhin eine messbare Streuung auf.
* [ ] (0%) `Parallel.For` überspringt bei Konstanten im Rumpf alle Schleifen außer `r = 0` und kopiert den ersten Wert.
  * *Feedback:* Falsch. `Parallel.For` führt alle 100 Iterationen vollständig aus; sie liefern nur wegen `seed = 42` identische Resultate.
* [ ] (0%) Die Bessel-Korrektur `replications - 1` rundet kleine Streuungen in `double` unterhalb von eins auf Null ab.
  * *Feedback:* Falsch. `replications - 1 = 99` skaliert lediglich die Varianz; `stdDev = 0` entsteht einzig durch identische Werte in `meanWPerRun`.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Ein fester `seed = 42` ohne Abhängigkeit von `r` liefert 100 identische Kopien desselben Laufs. Korrekt ist z. B. `int seed = 42 + r * 104729;`.

---

## Frage 8 [Q04_T10_Q8]: Systemanalyse: Kontinuierliche DGL-Solver & DES (Kapitel 08 & 09) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zu kontinuierlichen DGL-Solvern und diskreten Ereignissimulationen sind fachlich korrekt?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Während kontinuierliche Solver mit Zeitschritten `h` integrieren, springt DES ereignisgesteuert von Zeitstempel zu Zeitstempel.
  * *Feedback:* Richtig! Kontinuierliche Systeme verändern sich stetig und nutzen Euler/Heun/RK4; DES springt über die FEL direkt von Ereignis zu Ereignis.
* [x] **(50%)** Sowohl in RK4 (`xTemp`) als auch in `Parallel.For` (`meanWPerRun[r]`) verhindert saubere Datentrennung Verfälschungen.
  * *Feedback:* Richtig! `xTemp` schützt den Startvektor vor Stufen-Seiteneffekten, disjunkte Array-Slots und eigene Seeds schützen vor Race Conditions.
* [ ] (-50%) Die Inversionsmethode `1.0 - NextDouble()` darf nur bei `EulerExplicitSolver`, nicht aber bei DES-Ankünften eingesetzt werden.
  * *Feedback:* Falsch. Die Inversionsmethode dient gerade in DES zur Erzeugung exponentialverteilter Zwischenankunftszeiten.
* [ ] (-50%) Anti-Windup Clamping ersetzt in einer DES-Warteschlange die `PriorityQueue`, sobald der Puffer `Capacity` voll ist.
  * *Feedback:* Falsch. Anti-Windup Clamping gehört zu kontinuierlichen PID-Reglern; Pufferüberläufe in DES werden über Blocking (`P_Block`) behandelt.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Kontinuierliche DGL-Solver (Euler, Heun, RK4 mit `xTemp`, PID-Clamping) und DES (`PriorityQueue`, Inversionsmethode, `Parallel.For`) bilden die beiden zentralen Modellierungs- und Simulationsparadigmen vor der hybriden Synthese.
