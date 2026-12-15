# Quiz 04 - Test 04 (Prüfungstest): Inversionsmethode, Monte-Carlo-Planung & RK4-Bug

**Test-ID:** `Test_04_Pruefung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_04_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q04_T04_Q1]: Stochastik (Inversion): Ankunftsrate aus Inversionsstichprobe *(cloze, 2.0 Pkt.)*

Bei der Erzeugung exponentialverteilter Zwischenankunftszeiten mittels Inversionsmethode liefert die gleichverteilte Zufallszahl $u = 0{,}50$ (mit $\ln(2) \approx 0{,}6931$) eine konkrete Zwischenankunftszeit von $\Delta t = 2{,}772\,\text{Minuten}$.

**a)** Rekonstruieren Sie die **Ankunftsrate $\lambda$** der Exponentialverteilung in **Ankünften pro Minute ($\text{min}^{-1}$)**: {1:NUMERICAL:=0.25:0.01#Exakt! Mit -ln(1 - 0.50) = ln(2) = 0.6931 folgt lambda = 0.6931 / 2.772 = 0.25 min^-1.~%50%4.0:0.1#Teilpunkte: 4.0 min ist der Kehrwert (mittlere Zwischenankunftszeit E[T] = 1 / lambda) statt der Rate lambda.~%50%0.50:0.02#Teilpunkte: 0.50 entsteht, wenn u = 0.50 ohne den natürlichen Logarithmus durch Delta t geteilt wird.}

**b)** Wie groß ist folglich die **erwartete mittlere Zwischenankunftszeit $E[T]$** dieses Ankunftsprozesses in **Minuten ($\text{min}$)**? {1:NUMERICAL:=4.0:0.1#Richtig! Für eine Exponentialverteilung beträgt der Erwartungswert E[T] = 1 / lambda = 1 / 0.25 = 4.0 min.~%50%2.0:0.05#Teilpunkte: 2.0 entsteht, wenn fälschlich der Median (ln(2)/lambda) bzw. 0.5 / lambda gerechnet wird.~%50%0.25:0.01#Teilpunkte: 0.25 ist die Rate lambda in min^-1 statt der mittleren Zwischenankunftszeit E[T] = 1 / lambda.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Ankunftsrate $\lambda$:** Aus $\Delta t = -\frac{\ln(1 - u)}{\lambda}$ folgt mit $1 - u = 0{,}50$: $\lambda = \frac{\ln(2)}{\Delta t} = \frac{0{,}6931}{2{,}772\,\text{min}} = \mathbf{0{,}25\,\text{min}^{-1}}$.

  * **Erwartete Zwischenankunftszeit:** $E[T] = \frac{1}{\lambda} = \frac{1}{0{,}25\,\text{min}^{-1}} = \mathbf{4{,}0\,\text{min}}$.

---

## Frage 2 [Q04_T04_Q2]: Monte-Carlo-Planung (Inversion): Mindestanzahl der Replikationen *(numerical, 1.5 Pkt.)*

In einer Vorstudie wurde für eine diskrete Ereignissimulation eine Stichproben-Standardabweichung der Wartezeit von $s_W = 0{,}40\,\text{min}$ ermittelt. Für die finale Auswertung soll die Halbbreite des 95%-Konfidenzintervalls (mit Faktor $1{,}96$) höchstens $\text{CI}_{\text{half}} \le 0{,}098\,\text{min}$ betragen.

Wie viele unabhängige Replikationen $R_{\min}$ müssen mindestens durchgeführt werden (ganzzahlig)?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `64` (± `0.1`) → 100%:** Exakt! Der maximal zulässige Standardfehler ist SE = 0.098 / 1.96 = 0.05 min. Aus 0.40 / sqrt(R) <= 0.05 folgt sqrt(R) >= 8, also R_min = 64.
* **Wert `8` (± `0.1`) → 50%:** Teilpunkte: 8 ist erst sqrt(R) = s_W / SE; das Quadrieren für die Replikationsanzahl R fehlt noch.
* **Wert `16` (± `0.1`) → 50%:** Teilpunkte: 16 entsteht, wenn die Zielbreite 0.098 mit dem Faktor 2 verwechselt oder der Faktor 1.96 vergessen wurde.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Maximal zulässiger Standardfehler: $\text{SE}_{\max} = \frac{0{,}098\,\text{min}}{1{,}96} = 0{,}05\,\text{min}$.

2. Erforderliche Stichprobengröße: $\frac{s_W}{\sqrt{R}} \le 0{,}05 \implies \sqrt{R} \ge \frac{0{,}40}{0{,}05} = 8 \implies R_{\min} = 8^2 = \mathbf{64}$.

---

## Frage 3 [Q04_T04_Q3]: C#-Code-Tracing: Zweischritt-Euler-Cromer am Federpendel *(numerical, 1.5 Pkt.)*

Verfolgen Sie zwei Zeitschritte des folgenden C#-Codes für ein ungedämpftes Federpendel:

```csharp
double m = 1.0, c = 4.0, h = 0.5;
double x = 2.0, v = 0.0;

for (int step = 0; step < 2; step++)
{
    double a = -(c / m) * x;
    v += h * a;
    x += h * v;
}

double result = x + v;
```

Welchen exakten numerischen Wert besitzt `result` nach den zwei Schleifendurchläufen?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `-6.0` (± `0.02`) → 100%:** Richtig! Schritt 0: a=-8, v=-4, x=0. Schritt 1: a=0, v=-4, x=-2.0. Damit ist result = -2.0 + (-4.0) = -6.0.
* **Wert `-2.0` (± `0.02`) → 50%:** Teilpunkte: -2.0 ist nur die Endposition x am Ende von Schritt 1, ohne die Geschwindigkeit v = -4.0 zu addieren.
* **Wert `-8.0` (± `0.02`) → 50%:** Teilpunkte: -8.0 ergibt sich, wenn mit der alten Geschwindigkeit (expliziter Euler) statt Euler-Cromer gerechnet wird: Schritt 0 (x=2.0, v=-4.0), Schritt 1 (a=-8.0, x=0.0, v=-8.0), Summe = -8.0.
* **Wert `-4.0` (± `0.02`) → 50%:** Teilpunkte: -4.0 ist nur die Endgeschwindigkeit v am Ende von Schritt 1, ohne die Position x = -2.0 zu addieren.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Schritt `step = 0`:** $a = -4 \cdot 2{,}0 = -8{,}0$; $v = 0{,}0 + 0{,}5 \cdot (-8{,}0) = -4{,}0$; $x = 2{,}0 + 0{,}5 \cdot (-4{,}0) = 0{,}0$.

  * **Schritt `step = 1`:** $a = -4 \cdot 0{,}0 = 0{,}0$; $v = -4{,}0 + 0{,}5 \cdot 0{,}0 = -4{,}0$; $x = 0{,}0 + 0{,}5 \cdot (-4{,}0) = -2{,}0$.

  * **Summe:** $\text{result} = -2{,}0 + (-4{,}0) = \mathbf{-6{,}0}$.

---

## Frage 4 [Q04_T04_Q4]: C#-Code-Lückentext: Anti-Windup Clamping im `PidController` *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die Methode `ComputeIntegratorDerivative`, die das Aufintegrieren des I-Zustands bei gesättigtem Aktor und gleichgerichtetem Regelfehler einfriert:

```csharp
public double ComputeIntegratorDerivative(double e, double uRaw)
{
    bool isSaturated = (uRaw > [[1]]) || (uRaw < [[2]]);
    if (isSaturated && [[3]] > 0.0)
        return 0.0;
    return e;
}
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `UMax`
* `[[2]]` (Gruppe 2): `UMin`
* `[[3]]` (Gruppe 3): `e * uRaw`
* `[[4]]` (Gruppe 1): `UMin`
* `[[5]]` (Gruppe 1): `0.0`
* `[[6]]` (Gruppe 2): `UMax`
* `[[7]]` (Gruppe 2): `0.0`
* `[[8]]` (Gruppe 3): `e + uRaw`
* `[[9]]` (Gruppe 3): `e / uRaw`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** Sättigung liegt vor bei `uRaw > UMax || uRaw < UMin`. Nur wenn zusätzlich `e * uRaw > 0.0` gilt (Fehler und Stellgröße zeigen in dieselbe Richtung), wird die Integrator-Ableitung auf `0.0` eingefroren.

---

## Frage 5 [Q04_T04_Q5]: Pipeline-Reihenfolge: Ereignisverarbeitung in der DES-Schleife *(ddwtos, 1.0 Pkt.)*

Bringen Sie die **vier Schritte bei der Verarbeitung eines `Arrival`-Ereignisses** in der DES-Hauptschleife in die richtige Reihenfolge (beachten Sie zwei Überhang-Bausteine):

**Schritt 1:** [[1]] (Zeitlich nächstes Ereignis aus der FEL entnehmen)  

**Schritt 2:** [[2]] (Simulationsuhr auf den Zeitstempel des Ereignisses vorrücken)  

**Schritt 3:** [[3]] (Nächste Ankunft per Inversionsmethode in der FEL einplanen)  

**Schritt 4:** [[4]] (Einheit bedienen oder in die Warteschlange einreihen)

**Drag-and-Drop-Bausteine (`ddwtos`):**
* `[[1]]` (Gruppe 1): `Event ev = fel.Dequeue();`
* `[[2]]` (Gruppe 1): `clock = ev.Time;`
* `[[3]]` (Gruppe 1): `fel.Enqueue(new Event(Arrival, clock + exp.Sample()), ...);`
* `[[4]]` (Gruppe 1): `Wenn Server frei: Departure planen; sonst Queue.Enqueue(...)`
* `[[5]]` (Gruppe 1): `clock += fixedDt; mit festem Zeitschritt vor dem Entnehmen`
* `[[6]]` (Gruppe 1): `waitTimes.Add(clock - ev.ArrivalTime); bereits beim Arrival-Ereignis`

**Musterherleitung & Gesamt-Feedback:**

**Ablauf:** Zuerst liefert `fel.Dequeue()` das nächste Ereignis. Danach wird `clock = ev.Time` gesetzt, bevor die Folge-Ankunft eingeplant und der Server- bzw. Warteschlangenzustand aktualisiert wird.

---

## Frage 6 [Q04_T04_Q6]: S-Function-Diagnose: Zyklus zweier `GainBlock`-Instanzen *(multichoice, 1.0 Pkt.)*

In einem S-Function-`Model` wird der Ausgang von `GainBlock A` direkt mit dem Eingang von `GainBlock B` und dessen Ausgang wieder mit dem Eingang von `GainBlock A` verbunden. Warum meldet das Modell einen Fehler vor Simulationsbeginn?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Beide Blöcke haben `DirectFeedThrough = true`, sodass eine algebraische Schleife ohne Zustandsspeicher entsteht.
  * *Feedback:* Exakt! Da beide Blöcke sofort auf ihren Eingang durchgreifen, hängt der Ausgang von A direkt von sich selbst ab und verhindert eine topologische Ordnung.
* [ ] (0%) Die Methode `AddConnection` erlaubt maximal eine Verbindung pro Block und lehnt Rückleitungen grundsätzlich ab.
  * *Feedback:* Falsch. Rückkopplungen sind ausdrücklich erlaubt, sobald mindestens ein `IntegrateBlock` (`DirectFeedThrough = false`) im Kreis liegt.
* [ ] (0%) Beide `GainBlock`-Instanzen teilen sich dasselbe interne Array `ContinuousStates`, was einen Zugriffskonflikt auslöst.
  * *Feedback:* Falsch. Ein reiner `GainBlock` besitzt gar keine kontinuierlichen Zustände (`ContinuousStates` ist leer).
* [ ] (0%) Die Verstärkungsfaktoren beider Blöcke müssen bei Rückkopplung immer exakt den Wert eins besitzen, sonst stoppt der Solver.
  * *Feedback:* Falsch. Unabhängig von den Zahlenwerten der Verstärkungsfaktoren liegt hier ein struktureller Zyklus ohne Integrator vor.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Eine geschlossene Schleife aus Blöcken mit `DirectFeedThrough = true` bildet eine algebraische Schleife. Erst ein `IntegrateBlock` (`DirectFeedThrough = false`) entkoppelt Ausgang und Eingang und macht den Graphen explizit lösbar.

---

## Frage 7 [Q04_T04_Q7]: C#-Code-Diagnose: Verfälschte Konvergenzordnung im RK4-Solver *(multichoice, 1.0 Pkt.)*

Ein Entwickler schreibt einen RK4-Schritt, misst aber bei der Konvergenzstudie statt Ordnung $4$ nur noch Ordnung $1$ bis $2$:

```csharp
double[] k1 = sys.ComputeDerivatives(t, x, u);
for (int i = 0; i < n; i++) x[i] += 0.5 * h * k1[i];
double[] k2 = sys.ComputeDerivatives(t + 0.5 * h, x, u);
// ... Berechnung von k3, k4 und finalem Update auf x ...
```

Welcher Fehler in diesen ersten Zeilen zerstört die theoretische Genauigkeit des RK4-Verfahrens?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Der Startzustand `x` wird für `k2` direkt überschrieben, statt ein temporäres Hilfsarray `xTemp` zu verwenden.
  * *Feedback:* Richtig! Wenn `x` in-place verändert wird, starten die Folgestufen `k3`, `k4` und das finale Update von einem verfälschten Basiswert aus.
* [ ] (0%) Der Zeitparameter bei `k2` muss `t + h` statt `t + 0.5 * h` lauten, damit die Steigung am Intervallende liegt.
  * *Feedback:* Falsch. Die zweite RK4-Stufe wertet das Vektorfeld korrekt bei der Intervallmitte `t + 0.5 * h` aus.
* [ ] (0%) Die Steigung `k1` darf in einem Mehrstufenverfahren nicht mit dem Faktor `0.5 * h` multipliziert werden.
  * *Feedback:* Falsch. Für den Mittelpunkts-Prädiktor von `k2` ist der Halb-Schritt `0.5 * h * k1[i]` mathematisch exakt vorgeschrieben.
* [ ] (0%) Die Schleife über `i < n` addiert die Komponenten rückwärts, was bei `double`-Werten zu Auslöschung führt.
  * *Feedback:* Falsch. Die Schleife läuft vorwärts (`0` bis `n - 1`), und jede Komponente `x[i]` wird unabhängig berechnet.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** In Mehrstufenverfahren (Heun, RK4) muss der Startvektor `x` über alle Stufen hinweg unverändert bleiben. Alle Zwischenpunkte gehören zwingend in ein separates Hilfsarray `xTemp`.

---

## Frage 8 [Q04_T04_Q8]: Systemanalyse: Anti-Windup Clamping am 1D-Linearschlitten (Kapitel 08) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zum Anti-Windup Clamping bei begrenzter Stellgröße $u \in [u_{\min}, u_{\max}]$ treffen zu?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Bei Sättigung und gleichgerichtetem Fehler (`e * uRaw > 0`) wird `dxi/dt = 0` gesetzt, um weiteres Windup zu stoppen.
  * *Feedback:* Richtig! Solange der Fehler den Aktor weiter in die bestehende Sättigung treibt, darf der Integrator nicht weiter aufintegrieren.
* [x] **(50%)** Sobald der Regelfehler sein Vorzeichen wechselt (`e * uRaw < 0`), wird der Integrator trotz Sättigung sofort freigegeben.
  * *Feedback:* Richtig! Ein entgegengesetzter Fehler baut den gespeicherten Integralanteil gezielt ab und führt den Aktor schnell aus der Begrenzung.
* [ ] (-50%) Anti-Windup Clamping setzt den Integratorzustand `xi` bei jeder Erreichung von `uMax` sofort hart auf den Wert Null zurück.
  * *Feedback:* Falsch. Ein hartes Nullsetzen von `xi` würde die stationäre Störgrößenkompensation zerstören; Clamping friert lediglich die Ableitung ein.
* [ ] (-50%) Durch aktiviertes Clamping wird der D-Anteil des PID-Reglers bei Sollwertsprüngen vollständig aus der Stellgröße entfernt.
  * *Feedback:* Falsch. Anti-Windup Clamping wirkt ausschließlich auf die Nachführung des Integralanteils `xi` und lässt P- und D-Anteil unberührt.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Conditional Integration (Clamping) friert $\dot{x}_i = 0$ ein, solange `isSaturated && e * uRaw > 0`, und gibt die Integration sofort frei, sobald `e * uRaw < 0` aus der Sättigung herausführt.
