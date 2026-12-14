# Quiz 04 - Test 08 (Prüfungstest): Konvergenzordnung, PID-Inversion & `PriorityQueue`

**Test-ID:** `Test_08_Pruefung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_08_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q04_T08_Q1]: Konvergenzstudie (Inversion): Fehlerfaktor und Konvergenzordnung $p$ *(cloze, 2.0 Pkt.)*

Bei der numerischen Lösung eines glatten, nicht-steifen Regelungssystems wird die Zeitschrittweite halbiert. Bei $h_1 = 0{,}04\,\text{s}$ beträgt der globale Positionsfehler gegenüber der Referenzlösung $e_1 = 3{,}20 \cdot 10^{-4}\,\text{m}$, bei $h_2 = 0{,}02\,\text{s}$ sinkt er auf $e_2 = 8{,}00 \cdot 10^{-5}\,\text{m}$.

**a)** Berechnen Sie den **Fehlerreduktionsfaktor** $e_1 / e_2$: {1:NUMERICAL:=4.0:0.05#Exakt! 3.20e-4 / 8.00e-5 = 32e-5 / 8e-5 = 4.0.~%50%0.25:0.02#Teilpunkte: 0.25 ist der Kehrwert e2 / e1 statt des Reduktionsfaktors e1 / e2.~%50%2.0:0.05#Teilpunkte: 2.0 ist lediglich das Schrittweitenverhältnis h1 / h2, nicht aber der Fehlerfaktor e1 / e2.}

**b)** Welche **globale Konvergenzordnung $p$** weist der verwendete Solver damit auf (ganzzahlig)? {1:NUMERICAL:=2:0.05#Richtig! Da 2^p = 4.0 gilt, besitzt der Solver die Ordnung p = 2 (Heun-Verfahren / RK2).~%50%4:0.05#Teilpunkte: Ordnung p = 4 (RK4) würde den Fehler bei Halbierung von h um Faktor 16 statt 4 reduzieren.~%50%1:0.05#Teilpunkte: Ordnung p = 1 (Euler) würde den Fehler bei Halbierung von h lediglich um Faktor 2 reduzieren.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Fehlerfaktor:** $\frac{e_1}{e_2} = \frac{3{,}20 \cdot 10^{-4}}{0{,}80 \cdot 10^{-4}} = \mathbf{4{,}0}$.

  * **Konvergenzordnung:** Aus $\left(\frac{h_1}{h_2}\right)^p = 2^p = 4{,}0$ folgt $p = \mathbf{2}$ (Verfahren von Heun / RK2).

---

## Frage 2 [Q04_T08_Q2]: PID-Regler (Inversion): Integratorzustand $x_i$ rekonstruieren *(numerical, 1.5 Pkt.)*

Ein geregelter 1D-Linearschlitten ($K_{\text{p}} = 20{,}0$, $K_{\text{i}} = 10{,}0$, $K_{\text{d}} = 5{,}0$) soll auf den konstanten Sollwert $w = 1{,}0\,\text{m}$ ($\dot{w} = 0$) fahren. Im aktuellen Zeitschritt befinden sich Position und Geschwindigkeit bei $x = 0{,}8\,\text{m}$ und $v = 0{,}2\,\text{m/s}$, während der Regler eine ungesättigte Rohstellgröße von $u_{\text{raw}} = 4{,}5\,\text{N}$ berechnet.

Rekonstruieren Sie den aktuellen **Integratorzustand $x_i$** in **$\text{m}\cdot\text{s}$**.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `0.15` (± `0.005`) → 100%:** Exakt! Mit e = 1.0 - 0.8 = 0.2 m und eDot = -v = -0.2 m/s gilt u_raw = 20*0.2 + 10*xi - 5*0.2 = 3.0 + 10*xi = 4.5, also xi = 1.5 / 10 = 0.15 m*s.
* **Wert `-0.05` (± `0.005`) → 50%:** Teilpunkte: -0.05 entsteht durch einen Vorzeichenfehler beim D-Anteil (+Kd * v statt -Kd * v), sodass 4.0 + 10*xi + 1.0 = 4.5 angesetzt wurde.
* **Wert `0.05` (± `0.005`) → 50%:** Teilpunkte: 0.05 entsteht, wenn der D-Anteil vollständig weggelassen wurde (4.0 + 10*xi = 4.5).

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Regelfehler und Fehlerableitung: $e = w - x = 1{,}0 - 0{,}8 = 0{,}2\,\text{m}$ und $\dot{e} = -v = -0{,}2\,\text{m/s}$.

2. Einsetzen in das PID-Gesetz: $u_{\text{raw}} = K_{\text{p}} e + K_{\text{i}} x_i + K_{\text{d}} \dot{e} \implies 4{,}5 = 20{,}0 \cdot 0{,}2 + 10{,}0 \cdot x_i - 5{,}0 \cdot 0{,}2 = 3{,}0 + 10{,}0 \cdot x_i$.

3. Auflösen nach $x_i$: $10{,}0 \cdot x_i = 1{,}5 \implies x_i = \mathbf{0{,}15\,\text{m}\cdot\text{s}}$.

---

## Frage 3 [Q04_T08_Q3]: C#-Code-Tracing: Min-Heap-Reihenfolge in `PriorityQueue` *(numerical, 1.5 Pkt.)*

Verfolgen Sie das Abarbeiten einer unsortiert befüllten `PriorityQueue<string, double>` (FEL) für einen einzelnen Server (`busy = false`):

```csharp
var fel = new PriorityQueue<string, double>();
fel.Enqueue("A", 3.0);
fel.Enqueue("A", 1.0);
fel.Enqueue("D", 2.5);
fel.Enqueue("A", 2.0);
fel.Enqueue("D", 5.0);
fel.Enqueue("A", 1.5);

bool busy = false;
int q = 0, maxQ = 0, served = 0;
while (fel.Count > 0)
{
    string ev = fel.Dequeue();
    if (ev == "A")
    {
        if (!busy) busy = true;
        else { q++; if (q > maxQ) maxQ = q; }
    }
    else
    {
        served++;
        if (q > 0) q--;
        else busy = false;
    }
}
int result = maxQ + served + q;
```

Welchen exakten ganzzahligen Wert besitzt `result` nach der Schleife?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `5` (± `0.05`) → 100%:** Richtig! Chronologische Folge: 1.0(A: busy), 1.5(A: q=1), 2.0(A: q=2, maxQ=2), 2.5(D: served=1, q=1), 3.0(A: q=2), 5.0(D: served=2, q=1). Damit result = 2 + 2 + 1 = 5.
* **Wert `4` (± `0.05`) → 50%:** Teilpunkte: 4 entsteht, wenn die Queue fälschlich in Einfügereihenfolge (FIFO) statt nach dem kleinsten Zeitstempel abgearbeitet wurde.
* **Wert `3` (± `0.05`) → 50%:** Teilpunkte: 3 entsteht, wenn ein Term in `maxQ + served + q` (z. B. der Restbestand `q = 1` oder `maxQ`) übersehen wurde.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * `PriorityQueue` entnimmt streng aufsteigend nach Zeitstempel: `1.0 (A)` $\to$ `1.5 (A)` $\to$ `2.0 (A)` $\to$ `2.5 (D)` $\to$ `3.0 (A)` $\to$ `5.0 (D)`.

  * Nach `2.0 (A)` erreicht `q` das Maximum `maxQ = 2`. Nach `5.0 (D)` gilt `served = 2` und `q = 1`.

  * Gesamtergebnis: `result = 2 + 2 + 1 = 5`.

---

## Frage 4 [Q04_T08_Q4]: C#-Code-Lückentext: Klassisches RK4 (`RungeKutta4Solver.Step`) *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie den zentralen Abschnitt von `RungeKutta4Solver.Step` mit den vier Steigungsvektoren `k1` bis `k4`:

```csharp
double[] k1 = sys.ComputeDerivatives(t, x, u);
for (int i = 0; i < n; i++) xTemp[i] = x[i] + [[1]] * k1[i];
double[] k2 = sys.ComputeDerivatives(t + 0.5 * h, xTemp, u);
for (int i = 0; i < n; i++) xTemp[i] = x[i] + 0.5 * h * [[2]];
double[] k3 = sys.ComputeDerivatives(t + 0.5 * h, xTemp, u);
for (int i = 0; i < n; i++) xTemp[i] = x[i] + h * k3[i];
double[] k4 = sys.ComputeDerivatives(t + h, xTemp, u);

double[] xNext = new double[n];
for (int i = 0; i < n; i++)
    xNext[i] = x[i] + (h / 6.0) * (k1[i] + [[3]] + k4[i]);
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `0.5 * h`
* `[[2]]` (Gruppe 2): `k2[i]`
* `[[3]]` (Gruppe 3): `2.0 * k2[i] + 2.0 * k3[i]`
* `[[4]]` (Gruppe 1): `h`
* `[[5]]` (Gruppe 1): `h / 6.0`
* `[[6]]` (Gruppe 2): `k1[i]`
* `[[7]]` (Gruppe 2): `k3[i]`
* `[[8]]` (Gruppe 3): `k2[i] + k3[i]`
* `[[9]]` (Gruppe 3): `4.0 * k2[i] + k3[i]`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** RK4 nutzt für `k2` und `k3` jeweils den Halbschritt `0.5 * h` (`x + 0.5 * h * k1` bzw. `x + 0.5 * h * k2`) und kombiniert alle vier Steigungen im Verhältnis `1 : 2 : 2 : 1`.

---

## Frage 5 [Q04_T08_Q5]: Pipeline-Reihenfolge: Integrationsschritt mit `ISFunction` *(ddwtos, 1.0 Pkt.)*

Bringen Sie die **vier Schritte eines kontinuierlichen ODE-Zeitschritts** mit `ISFunction` und `RungeKutta4Solver` in die richtige Reihenfolge (beachten Sie zwei Überhang-Bausteine):

**Schritt 1:** [[1]] (Aktuelle Eingangsgrößen und Sollwerte zum Zeitpunkt t bestimmen)  

**Schritt 2:** [[2]] (Vier Stufensteigungen k1..k4 mittels `xTemp` seiteneffektfrei berechnen)  

**Schritt 3:** [[3]] (Neuen Zustandsvektor `xNext` gewichtend zusammenführen)  

**Schritt 4:** [[4]] (Ausgangsgrößen `y` für Plot und Statistik aus `xNext` berechnen)

**Drag-and-Drop-Bausteine (`ddwtos`):**
* `[[1]]` (Gruppe 1): `u = GetInputs(t) für Sollwert und Störkraft ermitteln`
* `[[2]]` (Gruppe 1): `sys.ComputeDerivatives(...) viermal mit xTemp aufrufen`
* `[[3]]` (Gruppe 1): `xNext = x + (h/6)*(k1 + 2*k2 + 2*k3 + k4) bilden`
* `[[4]]` (Gruppe 1): `y = sys.ComputeOutputs(t + h, xNext, u) auswerten`
* `[[5]]` (Gruppe 1): `x[i] += h * k1[i] in-place vor dem Aufruf von k2 ausführen`
* `[[6]]` (Gruppe 1): `fel.Dequeue() für das nächste Ereignis in ComputeOutputs aufrufen`

**Musterherleitung & Gesamt-Feedback:**

**Ablauf:** Zuerst liegen die Eingänge `u` vor, dann ermittelt RK4 mit `xTemp` die Stufen `k1..k4`, bildet `xNext` und wertet abschließend `ComputeOutputs` auf dem neuen Zustand aus.

---

## Frage 6 [Q04_T08_Q6]: TPL-Parallelisierung: Lock-freies Schreiben in `Parallel.For` *(multichoice, 1.0 Pkt.)*

In der Monte-Carlo-Auswertung schreiben bis zu $16$ CPU-Threads gleichzeitig Ergebnisse in das gemeinsame Array `double[] meanWPerRun = new double[100];` über `meanWPerRun[r] = sim.Run(...);`. Warum ist hierbei **kein** `lock`-Block nötig?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Jeder Schleifenindex `r` wird exklusiv an genau einen Worker vergeben, sodass sich Schreibzugriffe niemals überschneiden.
  * *Feedback:* Exakt! Da `Parallel.For(0, 100, r => ...)` jeden Index `r` genau einmal vergibt, greift kein Thread jemals schreibend auf denselben Array-Slot wie ein anderer Thread zu.
* [ ] (0%) Der Werttyp `double` garantiert in .NET atomare Speicherzugriffe, sodass konkurrierende Zuweisungen automatisch konsistent bleiben.
  * *Feedback:* Falsch. Element-Atomarität schützt nicht vor Datenrennen bei gemeinsamen Zuweisungen; die Sicherheit entsteht hier allein durch disjunkte Indizes `r`.
* [ ] (0%) Die .NET-Runtime legt für jedes Element von `meanWPerRun` eine eigene ThreadPool-Sperre an und serialisiert den Zugriff.
  * *Feedback:* Falsch. Arrays besitzen keine elementweisen Locks; bei gemeinsamem Schreiben auf denselben Index gäbe es echte Race Conditions.
* [ ] (0%) Weil `sim.Run(...)` eine lokale Variable zurückgibt, wird das gesamte Array `meanWPerRun` nach jedem Lauf neu kopiert.
  * *Feedback:* Falsch. Alle Threads schreiben in dasselbe bestehende Array im Heap, aber eben an streng getrennte Indizes `r`.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Disjunkte Partitionierung über den eindeutigen Laufindex `r` (`meanWPerRun[r]`) verhindert Datenrennen ohne teure Synchronisation (`lock`).

---

## Frage 7 [Q04_T08_Q7]: C#-Code-Diagnose: Instabiles Federpendel trotz geplanter Euler-Cromer-Logik *(multichoice, 1.0 Pkt.)*

Ein Team möchte das Euler-Cromer-Verfahren für ein ungedämpftes Federpendel umsetzen, beobachtet aber im Phasenraum genau denselben Energiezuwachs wie beim expliziten Euler:

```csharp
for (int step = 0; step < 1000; step++)
{
    double a = -(c / m) * x;
    x += h * v;
    v += h * a;
}
```

Welcher Fehler in diesen drei Schleifenzeilen hebt die symplektische Eigenschaft auf?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Die Position `x` wird vor `v` aktualisiert, sodass `x` noch die alte Geschwindigkeit nutzt und faktisch expliziter Euler läuft.
  * *Feedback:* Richtig! Für Euler-Cromer muss zwingend zuerst `v += h * a;` und erst danach `x += h * v;` berechnet werden.
* [ ] (0%) Die Beschleunigung `a` muss am Ende der Schleife nach `v += h * a` mit der neuen Position neu berechnet werden.
  * *Feedback:* Falsch. Euler-Cromer berechnet `a` zu Beginn aus dem aktuellen `x` und tauscht lediglich die Update-Reihenfolge von `v` und `x`.
* [ ] (0%) Der Quotient `c / m` muss bei einem ungedämpften Pendel positiv addiert werden, um die Rückstellkraft abzubilden.
  * *Feedback:* Falsch. Eine Feder zieht immer entgegen der Auslenkung `x` zurück, daher ist das Minuszeichen `-(c / m) * x` physikalisch zwingend.
* [ ] (0%) Die Schleife über `1000` Schritte überschreitet die Genauigkeit von `double` und erzeugt dadurch Rundungsrauschen.
  * *Feedback:* Falsch. 1000 Schritte sind für 64-Bit-`double` völlig unkritisch; Ursache ist einzig die falsche Update-Reihenfolge.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Der Unterschied zwischen dem instabilen expliziten Euler und dem energieerhaltenden Euler-Cromer liegt allein im Zeilentausch: erst `v += h * a;`, dann `x += h * v;`.

---

## Frage 8 [Q04_T08_Q8]: Systemanalyse: DES-Ereignisverarbeitung & Verteilungen (Kapitel 09) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zur Diskreten Ereignissimulation (DES) und zur Zufallszahlenerzeugung treffen zu?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Bei der Inversionsmethode verhindert `1.0 - rng.NextDouble()` ein Argument `0.0` in `Math.Log`, weil `NextDouble()` im Intervall `[0, 1)` liegt.
  * *Feedback:* Richtig! Da `NextDouble()` `0.0` liefern kann, aber niemals `1.0` erreicht, liegt `1.0 - u` garantiert in `(0, 1]` und `Math.Log` bleibt endlich.
* [x] **(50%)** Bei einem `Departure`-Ereignis startet ein direkt wartender Kunde aus `waitingQueue` seine Bedienung, ohne dass `isBusy` auf `false` wechselt.
  * *Feedback:* Richtig! Solange mindestens ein Kunde in `waitingQueue` wartet, übernimmt der Server sofort den nächsten Kunden und plant direkt das nächste `Departure`.
* [ ] (-50%) Die Normalverteilung eignet sich direkt für Bedienzeiten, weil ihr Mittelwert immer größer als null und damit kausal bleibt.
  * *Feedback:* Falsch. Eine Normalverteilung besitzt unbeschränkten Träger $(-\infty, +\infty)$ und kann daher unphysikalische negative Bedienzeiten ziehen.
* [ ] (-50%) In `PriorityQueue<SimEvent, double>` wird beim Einfügen eines neuen `Arrival`-Ereignisses stets die Simulationsuhr `clock` zurückgesetzt.
  * *Feedback:* Falsch. `clock` rückt beim *Entnehmen* (`Dequeue`) monoton vorwärts; das Einfügen (`Enqueue`) plant lediglich einen zukünftigen Zeitstempel ein.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** `1.0 - rng.NextDouble()` schützt `Math.Log` vor `0.0`, und bei `Departure` übernimmt der Server direkt den nächsten wartenden Kunden, solange `waitingQueue` nicht leer ist.
