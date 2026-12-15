# Quiz 04 - Test 07 (Prüfungstest): Federpendel-Energie, Monte-Carlo-Inversion & Konvergenzordnung

**Test-ID:** `Test_07_Pruefung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_07_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q04_T07_Q1]: Federpendel: Expliziter Euler-Schritt und Energiezuwachs *(cloze, 2.0 Pkt.)*

Ein ungedämpftes Federpendel mit Masse $m = 2{,}0\,\text{kg}$ und Federsteifigkeit $c = 8{,}0\,\text{N/m}$ startet bei $x_0 = 1{,}0\,\text{m}$ und $v_0 = 0{,}0\,\text{m/s}$ (Anfangsenergie $E_0 = 4{,}0\,\text{J}$). Es wird genau **ein** Schritt mit dem **expliziten Euler-Verfahren** bei Schrittweite $h = 0{,}5\,\text{s}$ gerechnet.

**a)** Berechnen Sie die neue Geschwindigkeit $v_1$ in **Metern pro Sekunde ($\text{m/s}$)** inklusive Vorzeichen: {1:NUMERICAL:=-2.0:0.05#Exakt! Mit a0 = -(c/m)*x0 = -(8/2)*1.0 = -4.0 m/s^2 folgt v1 = 0.0 + 0.5 * (-4.0) = -2.0 m/s.~%50%2.0:0.05#Teilpunkte: Betrag 2.0 stimmt, aber das Vorzeichen ist negativ, da die Feder bei positiver Auslenkung x0 > 0 zurückzieht.~%50%-4.0:0.05#Teilpunkte: -4.0 m/s^2 ist die Anfangsbeschleunigung a0 ohne Multiplikation mit der Schrittweite h = 0.5 s.}

**b)** Berechnen Sie die gesamte mechanische Energie $E_1$ nach diesem Schritt in **Joule ($\text{J}$)**: {1:NUMERICAL:=8.0:0.05#Richtig! Da x1 = 1.0 + 0.5 * 0.0 = 1.0 m bleibt und v1 = -2.0 m/s wird, steigt die Energie auf E1 = 0.5*8*1^2 + 0.5*2*(-2)^2 = 4.0 + 4.0 = 8.0 J (Verdopplung!).~%50%4.0:0.05#Teilpunkte: 4.0 J ist die Anfangsenergie E0; beim expliziten Euler wächst die Energie jedoch künstlich an.~%50%12.0:0.05#Teilpunkte: 12.0 J entsteht durch Vergessen des Faktors 0.5 in den Energie-Termen oder falsches x1.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Geschwindigkeit $v_1$:** $a_0 = -\frac{c}{m} x_0 = -4{,}0\,\text{m/s}^2 \implies v_1 = v_0 + h \cdot a_0 = 0{,}0 + 0{,}5 \cdot (-4{,}0) = \mathbf{-2{,}0\,\text{m/s}}$.

  * **Position $x_1$ & Energie $E_1$:** Beim expliziten Euler bleibt $x_1 = x_0 + h \cdot v_0 = 1{,}0\,\text{m}$. Damit folgt $E_1 = \frac{1}{2} \cdot 8{,}0 \cdot 1{,}0^2 + \frac{1}{2} \cdot 2{,}0 \cdot (-2{,}0)^2 = 4{,}0 + 4{,}0 = \mathbf{8{,}0\,\text{J}}$.

---

## Frage 2 [Q04_T07_Q2]: Monte-Carlo-Statistik (Inversion): Stichproben-Standardabweichung $s_W$ *(numerical, 1.5 Pkt.)*

In einer Monte-Carlo-Studie über $R = 25$ unabhängige DES-Replikationen wurde für die mittlere Wartezeit ein 95-%-Konfidenzintervall mit der Halbbreite $\text{CI}_{\text{half}} = 0{,}392\,\text{min}$ (mit $z$-Faktor $1{,}96$) ermittelt.

Rekonstruieren Sie die zugrundeliegende **Stichproben-Standardabweichung $s_W$** der 25 Replikationen in **Minuten ($\text{min}$)**.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `1.0` (± `0.03`) → 100%:** Exakt! Der Standardfehler beträgt SE = 0.392 / 1.96 = 0.20 min. Daraus folgt s_W = SE * sqrt(25) = 0.20 * 5 = 1.0 min.
* **Wert `0.2` (± `0.02`) → 50%:** Teilpunkte: 0.20 min ist erst der Standardfehler SE = CI_half / 1.96 vor der Multiplikation mit sqrt(R) = 5.
* **Wert `5.0` (± `0.1`) → 50%:** Teilpunkte: 5.0 min entsteht, wenn SE mit R = 25 statt mit sqrt(R) = 5 multipliziert wird.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Standardfehler aus der Konfidenzintervall-Halbbreite: $\text{SE} = \frac{0{,}392\,\text{min}}{1{,}96} = 0{,}20\,\text{min}$.

2. Stichproben-Standardabweichung: $s_W = \text{SE} \cdot \sqrt{R} = 0{,}20\,\text{min} \cdot \sqrt{25} = \mathbf{1{,}0\,\text{min}}$.

---

## Frage 3 [Q04_T07_Q3]: C#-Code-Tracing: Stichproben-Standardabweichung einer Monte-Carlo-Studie *(numerical, 1.5 Pkt.)*

Verfolgen Sie die folgende statistische Auswertung über $R = 3$ Monte-Carlo-Replikationen:

```csharp
double[] meanWPerRun = { 1.0, 1.4, 1.2 };
int replications = meanWPerRun.Length;

double sum = 0.0;
for (int r = 0; r < replications; r++)
    sum += meanWPerRun[r];
double mean = sum / replications;

double sqDiff = 0.0;
for (int r = 0; r < replications; r++)
    sqDiff += (meanWPerRun[r] - mean) * (meanWPerRun[r] - mean);

double stdDev = Math.Sqrt(sqDiff / (replications - 1));
```

Welchen exakten numerischen Wert besitzt `stdDev`?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `0.2` (± `0.01`) → 100%:** Richtig! mean = 3.6 / 3 = 1.2. sqDiff = (-0.2)^2 + (+0.2)^2 + 0 = 0.08. Mit Bessel-Korrektur (3 - 1 = 2) folgt stdDev = sqrt(0.08 / 2) = sqrt(0.04) = 0.20.
* **Wert `0.163` (± `0.01`) → 50%:** Teilpunkte: 0.163 entsteht, wenn durch replications = 3 statt durch (replications - 1) = 2 geteilt wird.
* **Wert `0.04` (± `0.005`) → 50%:** Teilpunkte: 0.04 ist die Stichprobenvarianz s^2 vor dem Ziehen der Quadratwurzel Math.Sqrt.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Mittelwert:** $\text{mean} = \frac{1{,}0 + 1{,}4 + 1{,}2}{3} = 1{,}2$.

  * **Summe der Abweichungsquadrate:** $\text{sqDiff} = (1{,}0 - 1{,}2)^2 + (1{,}4 - 1{,}2)^2 + (1{,}2 - 1{,}2)^2 = 0{,}04 + 0{,}04 + 0 = 0{,}08$.

  * **Stichproben-Standardabweichung:** $\text{stdDev} = \sqrt{\frac{0{,}08}{3 - 1}} = \sqrt{0{,}04} = \mathbf{0{,}20}$.

---

## Frage 4 [Q04_T07_Q4]: C#-Code-Lückentext: `GainBlock` mit direktem Durchgriff *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die Klasse `GainBlock` in der S-Function-Blockarchitektur:

```csharp
public class GainBlock : Block
{
    public double Factor;
    public GainBlock(string name, double factor) : base(name)
    {
        Factor = factor;
        Inputs.Add(new InputDeclaration("U", [[1]]));
        Outputs.Add(new [[2]]("Y"));
    }
    public override void CalculateOutputs(double time,
        double[] cStates, double[] inputs, double[] outputs)
        => outputs[0] = [[3]];
}
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `true`
* `[[2]]` (Gruppe 2): `OutputDeclaration`
* `[[3]]` (Gruppe 3): `Factor * inputs[0]`
* `[[4]]` (Gruppe 1): `false`
* `[[5]]` (Gruppe 1): `null`
* `[[6]]` (Gruppe 2): `StateDeclaration`
* `[[7]]` (Gruppe 2): `InputDeclaration`
* `[[8]]` (Gruppe 3): `Factor * cStates[0]`
* `[[9]]` (Gruppe 3): `Factor + inputs[0]`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** Ein `GainBlock` besitzt `DirectFeedThrough = true`, deklariert seinen Ausgang als `OutputDeclaration("Y")` und skaliert direkt `Factor * inputs[0]`.

---

## Frage 5 [Q04_T07_Q5]: Konzept-Zuordnung: Regelkreis- & S-Function-Begriffe (Kapitel 08) *(matching, 1.0 Pkt.)*

Ordnen Sie den vier Größen bzw. Eigenschaften aus dem S-Function- und PID-Regelkreis jeweils ihre exakte Bedeutung zu (beachten Sie zwei Überhang-Distraktoren).

**Zuordnungspaare & Überhang-Distraktoren (`matching`):**
* `uRaw` im `PidController` $\to$ **Ungesättigter Stellwert vor Anwendung der Aktorgrenzen**
* `uSat` im `PidController` $\to$ **Physikalisch begrenzte Stellkraft am Ausgang des Aktors**
* `xi` im 3-Zustands-Linearschlitten $\to$ **Zustandsgröße des Integralanteils für bleibende Störkompensation**
* `DirectFeedThrough = false` $\to$ **Ausgang hängt nur vom gespeicherten Zustand und nicht vom Eingang ab**
* *(Überhang-Distraktor)* $\to$ **Direkte Multiplikation von `cStates[0]` im `GainBlock`**
* *(Überhang-Distraktor)* $\to$ **Hartes Zurücksetzen von `xi` auf Null bei jedem Sollwertsprung**

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** `uRaw` ist die unbegrenzte Reglerausgabe, `uSat` die geclampte Aktorgröße, `xi` der Integralzustand und `DirectFeedThrough = false` die Eigenschaft zustandsbasierter Speicherblöcke.

---

## Frage 6 [Q04_T07_Q6]: Numerische Verfahren: Konvergenzordnung bei Schrittweiten-Halbierung *(multichoice, 1.0 Pkt.)*

In einer Konvergenzstudie wird die Zeitschrittweite $h$ bei einem glatten, nicht-steifen System für **Euler (RK1)**, **Heun (RK2)** und **RK4** jeweils halbiert ($h \to h/2$). Um welchen Faktor verringert sich jeweils der globale Endfehler?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Der Fehler sinkt bei Euler auf etwa ein Halb, bei Heun auf ein Viertel und bei RK4 auf ein Sechzehntel.
  * *Feedback:* Exakt! Da der globale Fehler mit $\mathcal{O}(h^p)$ skaliert, liefert $(1/2)^p$ für $p \in \{1, 2, 4\}$ genau die Faktoren $1/2$, $1/4$ und $1/16$.
* [ ] (0%) Der Fehler sinkt bei allen drei Verfahren um denselben Faktor zwei, da sich lediglich die Schrittanzahl verdoppelt.
  * *Feedback:* Falsch. Eine lineare Fehlerreduktion ($1/2$) gilt nur für Verfahren erster Ordnung (Euler), nicht für Heun oder RK4.
* [ ] (0%) Der Fehler sinkt bei Euler auf ein Viertel, bei Heun auf ein Achtel und bei RK4 auf ein Zweiunddreißigstel.
  * *Feedback:* Falsch. Diese Verhältnisse entsprechen den lokalen Einzelschritt-Ordnungen nicht korrekt; global gilt exakt $(1/2)^p$.
* [ ] (0%) Der Fehler sinkt bei RK4 nur bei unendlich kleinen Schrittweiten, während Euler und Heun quadratisch konvergieren.
  * *Feedback:* Falsch. Euler hat lediglich Ordnung $1$, Heun Ordnung $2$, und RK4 zeigt seine $\mathcal{O}(h^4)$-Konvergenz bereits bei moderaten Schrittweiten.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Die globale Konvergenzordnung $p$ bestimmt das Skalierungsverhalten $\text{Fehler}(h) \approx C \cdot h^p$. Bei $h \to h/2$ sinkt der Fehler auf $2^{-1} = 1/2$ (Euler), $2^{-2} = 1/4$ (Heun) und $2^{-4} = 1/16$ (RK4).

---

## Frage 7 [Q04_T07_Q7]: C#-Code-Diagnose: Fehlerhafte Exponentialverteilung in DES *(multichoice, 1.0 Pkt.)*

In einer diskreten Ereignissimulation liefert die Klasse `ExponentialDistribution` schon nach kurzer Laufzeit negative Ereigniszeitpunkte, sodass die `PriorityQueue` eine rückwärts laufende Simulationsuhr anzeigt:

```csharp
public double Sample()
{
    double u = 1.0 - _random.NextDouble();
    return Math.Log(u) / _lambda;
}
```

Welche konkrete Code-Ursache erklärt die negativen Zwischenankunftszeiten?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Vor `Math.Log(u)` fehlt das Minuszeichen, sodass für jedes `u` aus `(0, 1)` ein negativer Logarithmus entsteht.
  * *Feedback:* Richtig! Da $u \in (0, 1]$ gilt, ist $\ln(u) \le 0$; erst das Minuszeichen in `-Math.Log(u) / _lambda` macht alle Zeitdauern nicht-negativ.
* [ ] (0%) Die Subtraktion `1.0 - _random.NextDouble()` kehrt das Vorzeichen um und erzeugt Zahlen zwischen `-1.0` und `0.0`.
  * *Feedback:* Falsch. Da `NextDouble()` in `[0.0, 1.0)` liegt, befindet sich `1.0 - NextDouble()` stets im positiven Intervall `(0.0, 1.0]`.
* [ ] (0%) Die Methode `Math.Log` berechnet in C# standardmäßig den Logarithmus zur Basis zwei statt des natürlichen Logarithmus.
  * *Feedback:* Falsch. `Math.Log(u)` berechnet in .NET den natürlichen Logarithmus $\ln(u)$, und auch $\log_2(u)$ hätte dasselbe Vorzeichenproblem.
* [ ] (0%) Die Division durch `_lambda` muss durch eine Multiplikation ersetzt werden, um kleine Raten nicht zu invertieren.
  * *Feedback:* Falsch. Die Inversionsformel lautet $\tau = -\ln(u)/\lambda$; eine Multiplikation mit $\lambda$ hätte falsche physikalische Einheiten ($\text{min}^{-1}$ statt $\text{min}$).

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Für $u \in (0, 1)$ ist $\ln(u) < 0$. Fehlt das führende Minuszeichen in `-Math.Log(u) / _lambda`, werden alle gezogenen Zeitdauern negativ und zerstören die Kausalität der DES-Uhr.

---

## Frage 8 [Q04_T07_Q8]: Systemanalyse: Parallele Monte-Carlo-Replikationen (Kapitel 09) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zur Parallelisierung von Monte-Carlo-Simulationen mit `Parallel.For` und deterministischen Seeds treffen zu?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Ein deterministischer Seed wie `42 + r * 104729` pro Lauf `r` macht die parallele Studie trotz ThreadPool bitgenau reproduzierbar.
  * *Feedback:* Richtig! Da jeder Lauf `r` unabhängig von der Thread-Ausführungsreihenfolge seinen eigenen Seed nutzt, sind die Ergebnisse exakt wiederholbar.
* [x] **(50%)** Weil jeder Worker eine eigene Simulator-Instanz anlegt und nur in `meanWPerRun[r]` schreibt, sind keine Locks nötig.
  * *Feedback:* Richtig! Vollständig disjunkte Speicherbereiche pro Replikation `r` ermöglichen lineare Skalierung ohne Synchronisations-Overhead.
* [ ] (-50%) Jeder Lauf `r` muss mit `lock` auf eine gemeinsame `PriorityQueue` zugreifen, um die Gesamtreihenfolge der Replikationen zu wahren.
  * *Feedback:* Falsch. Jede Replikation ist eine völlig eigenständige Simulation mit eigener `PriorityQueue` und eigener Simulationsuhr.
* [ ] (-50%) Bei `Parallel.For` darf `r` nicht als Multiplikator im Seed verwendet werden, da sonst alle Läufe denselben Zahlenstrom ziehen.
  * *Feedback:* Falsch. Gerade die Abhängigkeit von `r` (`42 + r * 104729`) garantiert, dass jede Replikation einen anderen, gut getrennten Seed erhält.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Unabhängige Replikationen in `Parallel.For` benötigen eigene Simulator- und PRNG-Instanzen mit `r`-abhängigem deterministischem Seed sowie disjunkte Ergebnis-Slots `meanWPerRun[r]`.
