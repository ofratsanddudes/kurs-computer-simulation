# Quiz 04 - Test 06 (Prüfungstest): Linearschlitten-Inversion, Exponential-Rate & DES-Bug

**Test-ID:** `Test_06_Pruefung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_06_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q04_T06_Q1]: Linearschlitten (Inversion): Dämpfung $d$ und Masse $m$ rekonstruieren *(cloze, 2.0 Pkt.)*

Ein reibungsbehafteter 1D-Linearschlitten ($m\ddot{x} + d\dot{x} = u$) startet aus der Ruhe ($v(0) = 0$) und wird mit einer konstanten Antriebskraft $u_0 = 5{,}0\,\text{N}$ beaufschlagt. Im Experiment erreicht der Schlitten eine stationäre Endgeschwindigkeit von $v_{\infty} = 2{,}5\,\text{m/s}$ bei einer mechanischen Zeitkonstante von $T = 0{,}40\,\text{s}$.

**a)** Rekonstruieren Sie den viskosen **Dämpfungskoeffizienten $d$** in **$\text{N}\cdot\text{s/m}$**: {1:NUMERICAL:=2.0:0.05#Exakt! Im Gleichgewicht gilt d * v_inf = u0, also d = 5.0 / 2.5 = 2.0 N*s/m.~%50%12.5:0.1#Teilpunkte: 12.5 entsteht durch Multiplikation u0 * v_inf statt Division u0 / v_inf.~%50%0.5:0.02#Teilpunkte: 0.5 ist der Kehrwert v_inf / u0 statt u0 / v_inf.}

**b)** Rekonstruieren Sie die **Schlittenmasse $m$** in **Kilogramm ($\text{kg}$)**: {1:NUMERICAL:=0.8:0.02#Richtig! Aus der Zeitkonstanten T = m / d folgt m = T * d = 0.40 * 2.0 = 0.8 kg.~%50%5.0:0.05#Teilpunkte: 5.0 entsteht durch Division d / T (2.0 / 0.40) statt Multiplikation T * d.~%50%0.2:0.02#Teilpunkte: 0.2 entsteht durch Division T / d statt Multiplikation T * d.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Dämpfung $d$:** Im stationären Endzustand ($\dot{v} = 0$) gilt $d \cdot v_{\infty} = u_0 \implies d = \frac{5{,}0\,\text{N}}{2{,}5\,\text{m/s}} = \mathbf{2{,}0\,\text{N}\cdot\text{s/m}}$.

  * **Masse $m$:** Aus $T = \frac{m}{d}$ folgt $m = T \cdot d = 0{,}40\,\text{s} \cdot 2{,}0\,\text{N}\cdot\text{s/m} = \mathbf{0{,}8\,\text{kg}}$.

---

## Frage 2 [Q04_T06_Q2]: Inversionsmethode (Inversion): Ankunftsrate $\lambda$ rekonstruieren *(numerical, 1.5 Pkt.)*

In einem DES-Generator für exponentialverteilte Zwischenankunftszeiten liefert `Random.NextDouble()` den Wert $U = 0{,}75$. Die Inversionsmethode (`1.0 - U`) erzeugt daraus eine Zwischenankunftszeit von $\tau = 0{,}6931\,\text{min}$ (Verwenden Sie $\ln(0{,}25) \approx -1{,}3863$).

Rekonstruieren Sie die eingestellte **Ankunftsrate $\lambda$** in **Ankünften pro Minute ($\text{min}^{-1}$)**.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `2.0` (± `0.02`) → 100%:** Exakt! Mit 1.0 - U = 0.25 folgt aus tau = -ln(0.25) / lambda die Rate lambda = 1.3863 / 0.6931 = 2.0 / min.
* **Wert `0.5` (± `0.02`) → 50%:** Teilpunkte: 0.5 entsteht als Kehrwert tau / (-ln(1 - U)), d. h. als mittlere Zwischenankunftszeit 1/lambda statt der Rate lambda.
* **Wert `0.415` (± `0.02`) → 50%:** Teilpunkte: 0.415 entsteht, wenn fälschlich ln(U) = ln(0.75) = -0.2877 statt ln(1 - U) = ln(0.25) verwendet wurde.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Berechne $1 - U = 1{,}0 - 0{,}75 = 0{,}25$.

2. Umstellen der Inversionsformel nach $\lambda$: $\lambda = \frac{-\ln(1 - U)}{\tau} = \frac{1{,}3863}{0{,}6931\,\text{min}} = \mathbf{2{,}0\,\text{min}^{-1}}$.

---

## Frage 3 [Q04_T06_Q3]: C#-Code-Tracing: Integrator-Freigabe bei Vorzeichenwechsel *(numerical, 1.5 Pkt.)*

Verfolgen Sie den folgenden C#-Code für einen `PidController` mit `uMin = -2.0` und `uMax = 2.0` über zwei Zeitschritte (`dt = 0.5`), wobei der I-Zustand bereits bei `xi = 1.0` startet:

```csharp
double kp = 8.0, ki = 10.0;
double uMin = -2.0, uMax = 2.0;
double xi = 1.0;
double[] errors = { 0.5, -0.5 };

for (int k = 0; k < errors.Length; k++)
{
    double e = errors[k];
    double uRaw = kp * e + ki * xi;
    bool saturated = (uRaw > uMax) || (uRaw < uMin);
    double dxi = (saturated && e * uRaw > 0.0) ? 0.0 : e;
    xi += 0.5 * dxi;
}
```

Welchen exakten numerischen Wert besitzt `xi` nach Beendigung der Schleife?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `0.75` (± `0.02`) → 100%:** Richtig! Schritt 0: uRaw = 14.0 (gesättigt, e*uRaw > 0 -> dxi = 0, xi = 1.0). Schritt 1: uRaw = 6.0 (noch gesättigt, aber e*uRaw = -3.0 < 0 -> Integrator wird freigegeben: dxi = -0.5, xi = 1.0 - 0.25 = 0.75).
* **Wert `1.0` (± `0.02`) → 50%:** Teilpunkte: 1.0 entsteht, wenn der Integrator im zweiten Schritt fälschlich gesperrt bleibt, weil uRaw = 6.0 noch größer als uMax = 2.0 ist (Vorzeichenbedingung e * uRaw > 0 übersehen).
* **Wert `1.25` (± `0.02`) → 50%:** Teilpunkte: 1.25 entsteht ohne Clamping nach Schritt 0 (xi = 1.25), wobei im zweiten Schritt wieder auf 1.0 abgebaut wird (bzw. 1.0 ohne Clamping).

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Schritt $k = 0$ (`e = +0.5`):** `uRaw = 4.0 + 10.0 = 14.0 > 2.0` und `e * uRaw > 0` $\implies$ `dxi = 0.0`, `xi` bleibt `1.0`.

  * **Schritt $k = 1$ (`e = -0.5`):** `uRaw = -4.0 + 10.0 = +6.0 > 2.0`. Obwohl `uRaw` noch gesättigt ist, gilt `e * uRaw = (-0.5) * 6.0 = -3.0 < 0`! Der Integrator wird sofort freigegeben: `dxi = -0.5`, `xi = 1.0 + 0.5 * (-0.5) = 0.75`.

---

## Frage 4 [Q04_T06_Q4]: C#-Code-Lückentext: Verfahren von Heun (`HeunSolver.Step`) *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die Methode `HeunSolver.Step`, die das zweistufige Heun-Verfahren (RK2) seiteneffektfrei umsetzt:

```csharp
public static double[] Step(ISFunction sys, double t, double[] x, double[] u, double h)
{
    int n = x.Length;
    double[] k1 = sys.ComputeDerivatives(t, x, u);
    double[] xTemp = new double[n];
    for (int i = 0; i < n; i++)
        xTemp[i] = x[i] + [[1]] * k1[i];

    double[] k2 = sys.ComputeDerivatives(t + h, [[2]], u);
    double[] xNext = new double[n];
    for (int i = 0; i < n; i++)
        xNext[i] = x[i] + 0.5 * h * ([[3]]);
    return xNext;
}
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `h`
* `[[2]]` (Gruppe 2): `xTemp`
* `[[3]]` (Gruppe 3): `k1[i] + k2[i]`
* `[[4]]` (Gruppe 1): `0.5 * h`
* `[[5]]` (Gruppe 1): `2.0 * h`
* `[[6]]` (Gruppe 2): `x`
* `[[7]]` (Gruppe 2): `k1`
* `[[8]]` (Gruppe 3): `k1[i] - k2[i]`
* `[[9]]` (Gruppe 3): `2.0 * k1[i] + k2[i]`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** Heun bildet zunächst den vollen Euler-Prädiktor `xTemp = x + h * k1`, wertet dort `k2` bei `t + h` aus und mittelt beide Steigungen mit `0.5 * h * (k1[i] + k2[i])`.

---

## Frage 5 [Q04_T06_Q5]: Pipeline-Reihenfolge: Box-Muller- & Log-Normal-Bedienzeit *(ddwtos, 1.0 Pkt.)*

Bringen Sie die **vier Berechnungsschritte einer log-normalverteilten Bedienzeit** in `LogNormalDistribution.Sample()` in die richtige Reihenfolge (beachten Sie zwei Überhang-Bausteine):

**Schritt 1:** [[1]] (Zwei unabhängige Zufallszahlen strikt größer Null erzeugen)  

**Schritt 2:** [[2]] (Radius und Winkel für die Box-Muller-Formel bilden)  

**Schritt 3:** [[3]] (Standardnormal-Zufallszahl mit Erwartungswert Null erhalten)  

**Schritt 4:** [[4]] (Auf strikt positive, rechtsschiefe Bedienzeit transformieren)

**Drag-and-Drop-Bausteine (`ddwtos`):**
* `[[1]]` (Gruppe 1): `u1 = 1.0 - _random.NextDouble(); u2 = 1.0 - _random.NextDouble();`
* `[[2]]` (Gruppe 1): `r = Math.Sqrt(-2.0 * Math.Log(u1)); phi = 2.0 * Math.PI * u2;`
* `[[3]]` (Gruppe 1): `z = r * Math.Cos(phi);`
* `[[4]]` (Gruppe 1): `return Math.Exp(MuLog + SigmaLog * z);`
* `[[5]]` (Gruppe 1): `return -Math.Log(u1) / MuLog;`
* `[[6]]` (Gruppe 1): `return MuLog + SigmaLog * z;`

**Musterherleitung & Gesamt-Feedback:**

**Ablauf:** Zuerst liefert `1.0 - NextDouble()` zwei Zahlen in `(0, 1]`. Danach berechnet Box-Muller Polarradius und Winkel sowie `z = r * cos(phi)`, und `Math.Exp(...)` transformiert auf die positive Log-Normalverteilung.

---

## Frage 6 [Q04_T06_Q6]: Monte-Carlo-Statistik: Bessel-Korrektur & Konfidenzintervall *(multichoice, 1.0 Pkt.)*

In der statistischen Auswertung einer Monte-Carlo-Studie über $R$ Replikationen wird `stdDev` durch `replications - 1` geteilt und der Standardfehler mit `1 / Math.Sqrt(replications)` skaliert. Welche Wirkung hat eine Vervierfachung der Replikationszahl auf $4R$?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Die Stichprobenstreuung bleibt im Mittel gleich, während sich Standardfehler und CI-Breite exakt halbieren.
  * *Feedback:* Exakt! Da der Standardfehler $\text{SE} = s_W / \sqrt{R}$ mit $1/\sqrt{R}$ skaliert, senkt eine Vervierfachung von $R$ die Breite des 95%-Konfidenzintervalls um den Faktor $\sqrt{4} = 2$.
* [ ] (0%) Die Stichprobenstreuung `stdDev` sinkt um den Faktor vier und halbiert damit zusätzlich die Simulationszeit.
  * *Feedback:* Falsch. `stdDev` misst die Streuung der einzelnen Simulationsläufe untereinander und konvergiert gegen die wahre Standardabweichung $\sigma$, statt gegen Null zu schrumpfen.
* [ ] (0%) Sowohl `stdDev` als auch die Breite des 95%-Konfidenzintervalls sinken linear um den Faktor vier.
  * *Feedback:* Falsch. Nur der Standardfehler (und damit die CI-Breite) schrumpft, und zwar mit der Quadratwurzel $\sqrt{4} = 2$, nicht linear mit $4$.
* [ ] (0%) Durch `replications - 1` wächst das 95%-Konfidenzintervall bei großen Replikationszahlen unbegrenzt an.
  * *Feedback:* Falsch. Die Bessel-Korrektur `R - 1` korrigiert lediglich den Freiheitsgrad des geschätzten Mittelwerts und nähert sich für große $R$ dem Faktor $R$ an.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Die Streuung `stdDev` charakterisiert die Varianz eines einzelnen Laufs und bleibt bei wachsendem $R$ stabil. Der Standardfehler $\text{SE} = s / \sqrt{R}$ (und damit $\text{CI}_{95\%}$) halbiert sich bei Vervierfachung von $R$.

---

## Frage 7 [Q04_T06_Q7]: C#-Code-Diagnose: Parallelbedienung im Einzelplatz-Server (`HandleArrival`) *(multichoice, 1.0 Pkt.)*

In einer diskreten Ereignissimulation eines Einzelplatz-Servers werden in `waitTimes` fast nur noch Wartezeiten von `0.0` gemessen, obwohl die Ankunftsrate hoch ist:

```csharp
private void HandleArrival()
{
    ScheduleNextArrival(_clock + _interArrivalDist.Sample());
    if (!_isBusy)
    {
        _waitTimes.Add(0.0);
        ScheduleDeparture(_clock + _serviceDist.Sample());
    }
    else
    {
        _waitingQueue.Enqueue(_clock);
    }
}
```

Worauf beruht dieses fehlerhafte Verhalten in `HandleArrival()`?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Das Flag `_isBusy = true` wird bei Bedienbeginn nicht gesetzt, sodass nachfolgende Ankünfte den Server fälschlich als frei sehen.
  * *Feedback:* Richtig! Ohne `_isBusy = true` bleibt der Server dauerhaft frei, und jeder ankommende Kunde startet sofort ein paralleles `Departure`-Ereignis statt zu warten.
* [ ] (0%) Die Folge-Ankunft wird zu Beginn von `HandleArrival()` geplant, bevor der aktuelle Kunde in `_waitingQueue` eingereiht wurde.
  * *Feedback:* Falsch. Die Planung der nächsten Ankunft hängt nicht vom Server-Zustand ab und verändert die Wartezeit des aktuellen Kunden nicht.
* [ ] (0%) Bei freiem Server darf `0.0` nicht zu `_waitTimes` hinzugefügt werden, weil sonst der Durchschnitt aller Wartezeiten verfälscht wird.
  * *Feedback:* Falsch. Auch Kunden ohne Wartezeit gehören mit `0.0` zur Stichprobe der mittleren Wartezeit, solange der Server korrekt belegt markiert wird.
* [ ] (0%) Im `else`-Zweig muss statt `_clock` direkt der Rückgabewert von `_serviceDist.Sample()` in `_waitingQueue` gespeichert werden.
  * *Feedback:* Falsch. Für die spätere Berechnung von `_clock - arrivalTime` bei `Departure` muss zwingend der Ankunftszeitpunkt `_clock` gemerkt werden.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Beginnt ein Kunde bei freiem Server sofort mit der Bedienung, muss zwingend `_isBusy = true;` gesetzt werden, damit nachfolgende Ankünfte korrekt in `_waitingQueue` eingereiht werden.

---

## Frage 8 [Q04_T06_Q8]: Systemanalyse: S-Function-Blockarchitektur & `DirectFeedThrough` (Kapitel 08) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zur S-Function-Blockarchitektur (`Block`, `GainBlock`, `IntegrateBlock`, `Model`) treffen zu?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Ein `GainBlock` besitzt `DirectFeedThrough = true`, weil `CalculateOutputs` direkt vom aktuellen Eingang `inputs[0]` abhängt.
  * *Feedback:* Richtig! Bei einem proportionalen Verstärker ändert sich der Ausgang sofort im selben Zeitpunkt mit dem Eingang.
* [x] **(50%)** Nach dem Verdrahten über `AddConnection` lässt sich dasselbe `Model` ohne Codeänderung mit Euler, Heun oder RK4 lösen.
  * *Feedback:* Richtig! Die strikte Trennung von Modelltopologie (`Model`/`Block`) und Zeitintegration (`Solver`) macht das Modell solver-unabhängig.
* [ ] (-50%) Ein `IntegrateBlock` besitzt zwei getrennte `DirectFeedThrough`-Flags, da er sowohl in `Inputs` als auch `ContinuousStates` schreibt.
  * *Feedback:* Falsch. `DirectFeedThrough` ist eine Eigenschaft der `InputDeclaration` und beträgt beim `IntegrateBlock` für den Eingang `U` genau `false`.
* [ ] (-50%) Die Methode `InitializeStates` wird in jedem einzelnen Zeitschritt nach `CalculateDerivatives` erneut vom Solver aufgerufen.
  * *Feedback:* Falsch. `InitializeStates` lädt den Anfangszustand `StartValue` nur einmalig zu Simulationsbeginn ($t = 0$).

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** `GainBlock` hat `DirectFeedThrough = true`, `IntegrateBlock` hat `false` (Schleifenbrecher) und lädt `StartValue` einmalig in `InitializeStates`. Das verdrahtete `Model` ist vollständig solver-unabhängig.
