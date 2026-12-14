# Quiz 04 - Test 09 (Prüfungstest): DES-Inversion, Impliziter Euler & Steifigkeit

**Test-ID:** `Test_09_Pruefung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_09_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q04_T09_Q1]: Warteschlangentheorie (Inversion): Durchsatz und mittlere Verweilzeit $\bar{W}$ *(cloze, 2.0 Pkt.)*

Ein Bearbeitungszentrum mit begrenztem Puffer hat eine externe Ankunftsrate von $\lambda = 60\,\frac{\text{Teile}}{\text{h}}$, wovon im stationären Betrieb $P_{\text{Block}} = 25\,\%$ wegen Überfüllung abgewiesen werden. Die zeitlich gemittelte Anzahl der Teile im Gesamtsystem beträgt $\bar{L} = 3{,}0$.

**a)** Berechnen Sie die **effektive Ankunftsrate** $\lambda_{\text{eff}}$ in **Teilen pro Stunde ($\text{h}^{-1}$)**: {1:NUMERICAL:=45.0:0.2#Exakt! lambda_eff = 60 * (1 - 0.25) = 45.0 Teile/h.~%50%15.0:0.2#Teilpunkte: 15.0 Teile/h ist die Rate der abgewiesenen Teile (lambda * P_Block) statt der angenommenen Teile.~%50%60.0:0.2#Teilpunkte: 60.0 ist die Brutto-Ankunftsrate ohne Abzug der 25 % Blockierung.}

**b)** Berechnen Sie die **mittlere Verweilzeit** $\bar{W}$ eines angenommenen Teils in **Minuten ($\text{min}$)**: {1:NUMERICAL:=4.0:0.05#Richtig! W = L / lambda_eff = 3.0 / 45.0 h = 1/15 h = 4.0 min.~%50%3.0:0.05#Teilpunkte: 3.0 min entsteht, wenn mit der Brutto-Rate 60/h statt der effektiven Rate 45/h gerechnet wird (3.0 / 60 h = 3.0 min).~%50%0.067:0.01#Teilpunkte: 0.067 h ist die Verweilzeit in Stunden statt in Minuten (4.0 min).}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Effektive Rate:** $\lambda_{\text{eff}} = \lambda (1 - P_{\text{Block}}) = 60 \cdot 0{,}75 = \mathbf{45{,}0\,\text{Teile/h}}$.

  * **Verweilzeit:** $\bar{W} = \frac{\bar{L}}{\lambda_{\text{eff}}} = \frac{3{,}0}{45{,}0\,\text{h}^{-1}} = \frac{1}{15}\,\text{h} = \mathbf{4{,}0\,\text{min}}$.

---

## Frage 2 [Q04_T09_Q2]: Expliziter vs. Impliziter Euler: Abweichung im Einzelschritt *(numerical, 1.5 Pkt.)*

Gegeben sei die schnell abklingende Differentialgleichung $\dot{x} = -4 \cdot x$ mit dem Anfangswert $x_0 = 2{,}0$ und einer großen Schrittweite $h = 0{,}5\,\text{s}$.

Berechnen Sie die **absolute Differenz** $|x_{1,\text{impl}} - x_{1,\text{expl}}|$ zwischen dem **impliziten Euler-Schritt** und dem **expliziten Euler-Schritt** (auf drei Nachkommastellen genau).

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `2.667` (± `0.02`) → 100%:** Exakt! Explizit: x_expl = 2.0 + 0.5*(-8.0) = -2.0 (Überschwingen!). Implizit: x_impl = 2.0 / (1 + 4*0.5) = 2/3 = 0.667. Differenz = |0.667 - (-2.0)| = 2.667.
* **Wert `0.667` (± `0.02`) → 50%:** Teilpunkte: 0.667 ist allein der implizite Euler-Wert x_impl ohne Bildung der Differenz zu x_expl = -2.0.
* **Wert `1.333` (± `0.02`) → 50%:** Teilpunkte: 1.333 entsteht durch Vorzeichenfehler beim Subtrahieren (|0.667 - 2.0| statt |0.667 - (-2.0)|).

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. **Expliziter Euler:** $x_{1,\text{expl}} = x_0 + h (-4 x_0) = 2{,}0 + 0{,}5 \cdot (-8{,}0) = -2{,}0$ (Wechsel ins Negative!).

2. **Impliziter Euler:** $x_{1,\text{impl}} = x_0 + h (-4 x_{1,\text{impl}}) \implies x_{1,\text{impl}} (1 + 4h) = x_0 \implies x_{1,\text{impl}} = \frac{2{,}0}{1 + 2{,}0} = \frac{2}{3} \approx 0{,}667$.

3. **Betragsdifferenz:** $|0{,}667 - (-2{,}0)| = \mathbf{2{,}667}$.

---

## Frage 3 [Q04_T09_Q3]: C#-Code-Tracing: Einzelschritt am geregelten 1D-Linearschlitten *(numerical, 1.5 Pkt.)*

Verfolgen Sie genau **einen** expliziten Euler-Schritt (`h = 0.5`) für den 1D-Linearschlitten mit Sättigung (`uMax = 3.0`):

```csharp
double m = 1.0, d = 2.0, h = 0.5;
double kp = 10.0, ki = 4.0, kd = 2.0, uMax = 3.0;
double w = 1.0, x = 0.5, v = 0.5, xi = 0.2;

double e = w - x;
double uRaw = kp * e + ki * xi - kd * v;
double uSat = Math.Clamp(uRaw, -uMax, uMax);
double dv = (uSat - d * v) / m;

double vNext = v + h * dv;
```

Welchen exakten numerischen Wert besitzt `vNext` nach diesem Zeitschritt?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `1.5` (± `0.02`) → 100%:** Richtig! e = 0.5, uRaw = 5.0 + 0.8 - 1.0 = 4.8 -> uSat = 3.0. Damit ist dv = (3.0 - 2.0*0.5)/1.0 = 2.0 und vNext = 0.5 + 0.5*2.0 = 1.5.
* **Wert `2.4` (± `0.02`) → 50%:** Teilpunkte: 2.4 entsteht, wenn fälschlich mit der ungesättigten Kraft uRaw = 4.8 statt mit uSat = 3.0 weitergerechnet wird (dv = 3.8 -> vNext = 2.4).
* **Wert `2.0` (± `0.02`) → 50%:** Teilpunkte: 2.0 ist die Beschleunigung dv, ohne zuvor die Schrittweite h = 0.5 und den Startwert v = 0.5 einzubeziehen.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **PID & Sättigung:** $e = 1{,}0 - 0{,}5 = 0{,}5$; $u_{\text{raw}} = 10 \cdot 0{,}5 + 4 \cdot 0{,}2 - 2 \cdot 0{,}5 = 4{,}8\,\text{N} \implies u_{\text{sat}} = 3{,}0\,\text{N}$.

  * **Beschleunigung & Update:** $\dot{v} = \frac{3{,}0 - 2{,}0 \cdot 0{,}5}{1{,}0} = 2{,}0\,\text{m/s}^2 \implies v_{\text{next}} = 0{,}5 + 0{,}5 \cdot 2{,}0 = \mathbf{1{,}5\,\text{m/s}}$.

---

## Frage 4 [Q04_T09_Q4]: C#-Code-Lückentext: Box-Muller- & Log-Normal-Generator *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die Methode `LogNormalDistribution.Sample()` zur Erzeugung positiver, rechtsschiefer Bedienzeiten:

```csharp
public double Sample()
{
    double u1 = [[1]] - _random.NextDouble();
    double u2 = 1.0 - _random.NextDouble();
    double z = Math.Sqrt(-2.0 * [[2]](u1)) * Math.Cos(2.0 * Math.PI * u2);
    return Math.[[3]](MuLog + SigmaLog * z);
}
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `1.0`
* `[[2]]` (Gruppe 2): `Math.Log`
* `[[3]]` (Gruppe 3): `Exp`
* `[[4]]` (Gruppe 1): `0.0`
* `[[5]]` (Gruppe 1): `2.0`
* `[[6]]` (Gruppe 2): `Math.Exp`
* `[[7]]` (Gruppe 2): `Math.Sin`
* `[[8]]` (Gruppe 3): `Log`
* `[[9]]` (Gruppe 3): `Sqrt`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** `1.0 - _random.NextDouble()` verhindert `0.0` im Logarithmus, `Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(...)` liefert $Z \sim \mathcal{N}(0,1)$, und `Math.Exp(...)` transformiert auf die strikt positive Log-Normalverteilung.

---

## Frage 5 [Q04_T09_Q5]: Konzept-Zuordnung: Architektur-Komponenten (Kapitel 08 & 09) *(matching, 1.0 Pkt.)*

Ordnen Sie den vier C#-Komponenten aus Kapitel 08 und 09 jeweils ihre zentrale Aufgabe im Simulationskern zu (beachten Sie zwei Überhang-Distraktoren).

**Zuordnungspaare & Überhang-Distraktoren (`matching`):**
* `ISFunction` (`ComputeDerivatives` / `ComputeOutputs`) $\to$ **Entkopplung des kontinuierlichen Zustandsmodells vom ODE-Solver**
* `IntegrateBlock` (`DirectFeedThrough = false`) $\to$ **Aufbrechen geschlossener Rückkopplungsschleifen im Blockmodell**
* `PriorityQueue<SimEvent, double>` $\to$ **Verwaltung der Future Event List nach aufsteigender Zeit**
* `42 + r * 104729` $\to$ **Deterministische Seed-Trennung über parallele Monte-Carlo-Läufe**
* *(Überhang-Distraktor)* $\to$ **Paralleles Sortieren von kontinuierlichen Zustandsvektoren in RK4**
* *(Überhang-Distraktor)* $\to$ **Gleichzeitiges Teilen einer `Random`-Instanz über alle Threads**

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** `ISFunction` trennt Modell und Solver, `IntegrateBlock` bricht algebraische Schleifen, `PriorityQueue` bildet die FEL ab und `42 + r * 104729` garantiert reproduzierbare Seeds in `Parallel.For`.

---

## Frage 6 [Q04_T09_Q6]: Steife Systeme: Konsequenz für die Schrittweitenwahl *(multichoice, 1.0 Pkt.)*

Ein mechanisch-elektrisches System besitzt eine langsame mechanische Zeitkonstante ($T_1 = 2{,}0\,\text{s}$) und eine extrem schnelle elektrische Zeitkonstante ($T_2 = 0{,}001\,\text{s}$). Warum erzwingt dieses **steife System** bei expliziten Verfahren wie RK4 winzige Schrittweiten $h$?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Die Stabilitätsgrenze richtet sich nach der schnellsten Zeitkonstante $T_2$, auch wenn diese längst abgeklungen ist.
  * *Feedback:* Exakt! Selbst wenn der schnelle Vorgang nach wenigen Millisekunden abgeklungen ist, darf $h$ beim expliziten Solver die Grenze $\sim T_2$ nicht überschreiten, sonst explodiert die Lösung.
* [ ] (0%) Bei einem großen Verhältnis $T_1 / T_2$ verliert die Methode `ComputeDerivatives` in C# ihre Fließkommagenauigkeit.
  * *Feedback:* Falsch. 64-Bit-`double` löst Verhältnisse von $2000 : 1$ problemlos auf; das Limit ist rein numerischer Natur (Stabilitätsgebiet des expliziten Solvers).
* [ ] (0%) Die Konvergenzordnung von RK4 fällt automatisch von vier auf null, sobald zwei verschiedene Zeitkonstanten auftreten.
  * *Feedback:* Falsch. Die lokale und globale Ordnung bleibt für hinreichend kleine $h$ bestehen, aber für größere $h$ wird der explizite Schritt schlicht instabil.
* [ ] (0%) Ein `IntegrateBlock` kann in C# immer nur genau eine einzige Zeitkonstante pro `Model` korrekt abbilden.
  * *Feedback:* Falsch. Ein `Model` kann beliebig viele `IntegrateBlock`-Instanzen mit völlig unterschiedlichen Zeitkonstanten enthalten.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Steife Systeme kombinieren weit auseinanderliegende Zeitskalen ($T_1 \gg T_2$). Explizite Solver (Euler, Heun, RK4) müssen $h$ aus Stabilitätsgründen an die kleinste Zeitkonstante $T_2$ koppeln; Abhilfe schaffen implizite Verfahren.

---

## Frage 7 [Q04_T09_Q7]: C#-Code-Diagnose: Fehlende Auswertungsreihenfolge im `Model` *(multichoice, 1.0 Pkt.)*

Beim Verdrahten eines Regelkreises im S-Function-`Model` wird die Rückkopplung versehentlich direkt über zwei `GainBlock`-Instanzen ohne `IntegrateBlock` geschlossen:

```csharp
model.AddConnection(gainError, 0, gainController, 0);
model.AddConnection(gainController, 0, gainError, 0);
model.Run(tMax: 5.0, h: 0.01);
```

Welches Problem tritt beim Starten von `model.Run(...)` auf?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Die topologische Sortierung erkennt einen Zyklus aus `DirectFeedThrough`-Blöcken und meldet eine algebraische Schleife.
  * *Feedback:* Richtig! Da beide Blöcke `DirectFeedThrough = true` haben, existiert kein gültiger Startblock für `CalculateOutputs`.
* [ ] (0%) Der Solver halbiert automatisch die Schrittweite `h` bis auf Null, um die Rückkopplung zu glätten.
  * *Feedback:* Falsch. Eine algebraische Schleife ist ein strukturelles Topologieproblem, das vor dem ersten Zeitschritt erkannt wird und nicht durch Verkleinern von `h` verschwindet.
* [ ] (0%) `gainController` überschreibt beim zweiten Aufruf die `StartValue`-Eigenschaft von `gainError` mit `0.0`.
  * *Feedback:* Falsch. `GainBlock` besitzt gar keinen Zustand und keine `StartValue`-Eigenschaft.
* [ ] (0%) Die Schleife wird ohne Fehler ausgeführt, liefert aber nach genau `500` Schritten negative Zeitstempel.
  * *Feedback:* Falsch. Ohne `IntegrateBlock` im Zyklus lässt sich das Blockdiagramm gar nicht erst topologisch auswerten.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Eine geschlossene Signalkette ohne `IntegrateBlock` (`DirectFeedThrough = false`) erzeugt eine algebraische Schleife und verhindert die topologische Auswertung von `CalculateOutputs`.

---

## Frage 8 [Q04_T09_Q8]: Systemanalyse: Box-Muller & Log-Normalverteilung in DES (Kapitel 09) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zur Box-Muller-Transformation und Log-Normalverteilung in diskreten Ereignissimulationen treffen zu?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Die Box-Muller-Formel benötigt zwei unabhängige Gleichverteilte $u_1, u_2 \in (0, 1]$, um eine Standardnormalvariable zu erzeugen.
  * *Feedback:* Richtig! Da die Standardnormalverteilung keine geschlossene Umkehrfunktion besitzt, nutzt Box-Muller den Polartrick über $u_1$ (Radius) und $u_2$ (Winkel).
* [x] **(50%)** Mit wachsender Streuung $\sigma_{\text{service}}$ einer Log-Normal-Bedienzeit steigt die mittlere Schlangenlänge trotz gleichem $\rho$.
  * *Feedback:* Richtig! Die Rechtsschiefe (seltene lange Bedienzeiten) vergrößert die Varianz der Bedienzeiten und lässt die Warteschlange anwachsen.
* [ ] (-50%) Wenn `u1` und `u2` durch denselben einmaligen `NextDouble()`-Aufruf ersetzt werden, bleibt die Normalverteilung erhalten.
  * *Feedback:* Falsch. Radius und Winkel müssen statistisch unabhängig sein; identische Werte zerstören die Normalverteilung komplett.
* [ ] (-50%) Die Exponentialfunktion `Math.Exp(...)` verwandelt eine rechtsschiefe Verteilung in eine symmetrische Verteilung um Null.
  * *Feedback:* Falsch. `Math.Exp(...)` transformiert die symmetrische Normalverteilung um Null gerade in die rechtsschiefe, strikt positive Log-Normalverteilung.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Box-Muller erzeugt aus zwei unabhängigen $u_1, u_2 \in (0, 1]$ eine Standardnormalvariable; `Math.Exp(MuLog + SigmaLog * z)` liefert positive, rechtsschiefe Bedienzeiten, deren Varianz die Queue verlängert.
