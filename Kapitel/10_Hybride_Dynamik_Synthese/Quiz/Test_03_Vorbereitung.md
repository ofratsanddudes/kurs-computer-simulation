# Quiz 04 - Test 03 (Vorbereitungstest): Linearschlitten, RK4-`xTemp` & Inversionsmethode

**Test-ID:** `Test_03_Vorbereitung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_03_Vorbereitung`  
**Status:** 🟢 Vorbereitungstest (Freigegeben zum Üben)

---

## Frage 1 [Q04_T03_Q1]: Zustandsraummodell: 1D-Linearschlitten im offenen Kreis *(cloze, 2.0 Pkt.)*

Ein reibungsbehafteter 1D-Linearschlitten wird durch die Bewegungsgleichung $m\ddot{x} + d\dot{x} = u$ beschrieben. Die Parameter betragen $m = 2{,}0\,\text{kg}$ und $d = 4{,}0\,\text{N}\cdot\text{s/m}$. Der Schlitten startet aus der Ruhe ($v(0) = 0$) und wird ab $t = 0$ mit einer konstanten Antriebskraft $u_0 = 6{,}0\,\text{N}$ beschleunigt.

**a)** Berechnen Sie die **stationäre Endgeschwindigkeit** $v_{\infty}$ des Schlittens in **Metern pro Sekunde ($\text{m/s}$)**: {1:NUMERICAL:=1.5:0.02#Exakt! Im Gleichgewicht (dv/dt = 0) gilt d * v_inf = u0, also v_inf = 6.0 / 4.0 = 1.5 m/s.~%50%3.0:0.02#Teilpunkte: 3.0 m/s entsteht durch Division u0 / m (Anfangsbeschleunigung a0 = 3.0 m/s^2) statt u0 / d.~%50%0.75:0.02#Teilpunkte: 0.75 entsteht durch Division durch (m * d) statt durch d.}

**b)** Berechnen Sie die **mechanische Zeitkonstante** $T$ des Geschwindigkeitsanstiegs in **Sekunden ($\text{s}$)**: {1:NUMERICAL:=0.5:0.02#Richtig! Aus m * dv/dt + d * v = u0 folgt die Zeitkonstante T = m / d = 2.0 / 4.0 = 0.5 s.~%50%2.0:0.02#Teilpunkte: 2.0 s ist der Kehrwert d / m statt m / d.~%50%8.0:0.02#Teilpunkte: 8.0 entsteht durch Multiplikation m * d statt Division m / d.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Endgeschwindigkeit:** Im stationären Zustand gilt $\dot{v} = 0$, also $d \cdot v_{\infty} = u_0 \implies v_{\infty} = \frac{u_0}{d} = \frac{6{,}0\,\text{N}}{4{,}0\,\text{N}\cdot\text{s/m}} = \mathbf{1{,}5\,\text{m/s}}$.

  * **Zeitkonstante:** Umstellen auf $\frac{m}{d}\dot{v} + v = \frac{u_0}{d}$ liefert direkt $T = \frac{m}{d} = \frac{2{,}0}{4{,}0} = \mathbf{0{,}5\,\text{s}}$.

---

## Frage 2 [Q04_T03_Q2]: Inversionsmethode: Exponentialverteilte Zwischenankunftszeit berechnen *(numerical, 1.5 Pkt.)*

In einer diskreten Ereignissimulation sollen exponentialverteilte Zwischenankunftszeiten mit einer Ankunftsrate von $\lambda = 2{,}0\,\text{Kunden/min}$ erzeugt werden. Der Zufallsgenerator liefert den Wert $U = 0{,}50$ (Verwenden Sie $\ln(0{,}5) \approx -0{,}6931$).

Berechnen Sie mithilfe der Inversionsmethode (`1.0 - U`) die resultierende **Zwischenankunftszeit $\tau$ in Minuten ($\text{min}$)** (auf drei Nachkommastellen genau).

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `0.347` (± `0.005`) → 100%:** Exakt! Mit 1.0 - U = 0.50 ergibt sich tau = -ln(0.50) / 2.0 = 0.6931 / 2.0 = 0.3466 min.
* **Wert `1.386` (± `0.01`) → 50%:** Teilpunkte: 1.386 min entsteht, wenn mit lambda = 2.0 multipliziert statt durch lambda dividiert wird (-ln(0.5) * 2.0).
* **Wert `-0.347` (± `0.005`) → 50%:** Teilpunkte: Vorzeichenfehler! Das Minuszeichen vor dem Logarithmus sorgt dafür, dass Bedien- und Ankunftszeiten stets positiv bleiben.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Mit $U = 0{,}50$ ist $1 - U = 0{,}50$.

2. Einsetzen in die Inversionsformel: $\tau = -\frac{1}{\lambda}\ln(1 - U) = -\frac{\ln(0{,}50)}{2{,}0} = \frac{0{,}6931}{2{,}0} \approx \mathbf{0{,}347\,\text{min}}$.

---

## Frage 3 [Q04_T03_Q3]: C#-Code-Tracing: Klassisches RK4 mit `xTemp` *(numerical, 1.5 Pkt.)*

Verfolgen Sie genau **einen** RK4-Schritt für das skalare System $\dot{x} = -x$ (`f(x) = -x`) ausgehend von `x = 2.0` mit der Schrittweite `h = 1.0`:

```csharp
double x = 2.0;
double h = 1.0;

double k1 = -x;
double xTemp2 = x + 0.5 * h * k1;
double k2 = -xTemp2;
double xTemp3 = x + 0.5 * h * k2;
double k3 = -xTemp3;
double xTemp4 = x + h * k3;
double k4 = -xTemp4;

double xNext = x + (h / 6.0) * (k1 + 2.0 * k2 + 2.0 * k3 + k4);
```

Welchen numerischen Wert besitzt `xNext` nach diesem Schritt (auf drei Nachkommastellen genau)?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `0.75` (± `0.01`) → 100%:** Richtig! Es folgen k1 = -2.0, k2 = -1.0, k3 = -1.5, k4 = -0.5; damit ist xNext = 2.0 + (1/6)*(-2 - 2 - 3 - 0.5) = 2.0 - 7.5/6 = 0.75.
* **Wert `0.0` (± `0.01`) → 50%:** Teilpunkte: 0.0 ist das Ergebnis des expliziten Euler-Schritts (x + h * k1 = 2.0 - 2.0 = 0.0) statt RK4.
* **Wert `1.167` (± `0.01`) → 50%:** Teilpunkte: 1.167 entsteht, wenn die mittleren Steigungen k2 und k3 in der RK4-Formel einfach statt mit Faktor 2 gewichtet werden (2.0 + (-2.0 - 1.0 - 1.5 - 0.5) / 6.0 = 1.167).
* **Wert `1.0` (± `0.01`) → 50%:** Teilpunkte: 1.0 ist das Ergebnis des Heun-Verfahrens (RK2) statt des vierstufigen RK4-Verfahrens (2.0 + 0.5 * (-2.0 + 0.0) = 1.0).

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Stufe 1:** $k_1 = -2{,}0$.

  * **Stufe 2:** $x_{\text{temp},2} = 2{,}0 + 0{,}5 \cdot (-2{,}0) = 1{,}0 \implies k_2 = -1{,}0$.

  * **Stufe 3:** $x_{\text{temp},3} = 2{,}0 + 0{,}5 \cdot (-1{,}0) = 1{,}5 \implies k_3 = -1{,}5$.

  * **Stufe 4:** $x_{\text{temp},4} = 2{,}0 + 1{,}0 \cdot (-1{,}5) = 0{,}5 \implies k_4 = -0{,}5$.

  * **Kombination:** $x_{\text{next}} = 2{,}0 + \frac{1}{6}(-2{,}0 + 2(-1{,}0) + 2(-1{,}5) - 0{,}5) = 2{,}0 - \frac{7{,}5}{6} = \mathbf{0{,}750}$.

---

## Frage 4 [Q04_T03_Q4]: C#-Code-Lückentext: Parallele Monte-Carlo-Replikationen & Streuung *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie den C#-Code für $100$ deterministische Monte-Carlo-Replikationen und die anschließende Berechnung der Stichproben-Standardabweichung `stdDev`:

```csharp
int replications = 100;
double[] meanWPerRun = new double[replications];

Parallel.For(0, replications, r =>
{
    int seed = 42 + r * [[1]];
    var sim = new QueueSimulator(lambda, mu, seed);
    meanWPerRun[r] = sim.Run(tMax);
});

double mean = meanWPerRun.Average();
double sqDiff = meanWPerRun.Sum(w => (w - mean) * (w - mean));
double stdDev = Math.Sqrt(sqDiff / ([[2]]));
double ciHalf = [[3]] * (stdDev / Math.Sqrt(replications));
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `104729`
* `[[2]]` (Gruppe 2): `replications - 1`
* `[[3]]` (Gruppe 3): `1.96`
* `[[4]]` (Gruppe 1): `0`
* `[[5]]` (Gruppe 1): `1`
* `[[6]]` (Gruppe 2): `replications`
* `[[7]]` (Gruppe 2): `replications + 1`
* `[[8]]` (Gruppe 3): `0.95`
* `[[9]]` (Gruppe 3): `2.58`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** Der große Primzahl-Abstand `104729` trennt die Seeds deterministisch pro Lauf `r`. Die Stichprobenstreuung nutzt die Bessel-Korrektur `replications - 1`, und `1.96` liefert die 95%-Konfidenzintervall-Halbbreite.

---

## Frage 5 [Q04_T03_Q5]: Konzept-Zuordnung: Stochastik & Monte-Carlo in DES (Kapitel 09) *(matching, 1.0 Pkt.)*

Ordnen Sie den vier Aufgabenstellungen in der diskreten Ereignissimulation jeweils die passende mathematische Methode zu (beachten Sie zwei Überhang-Distraktoren).

**Zuordnungspaare & Überhang-Distraktoren (`matching`):**
* Positive Zwischenankunftszeiten eines Poisson-Prozesses aus Gleichverteilung erzeugen $\to$ **Inversionsmethode mit negativem natürlichem Logarithmus**
* Zwei unabhängige Standardnormal-Variablen ohne analytische Umkehrfunktion erzeugen $\to$ **Box-Muller-Transformation mit Sinus und Kosinus**
* Rechtsschiefe, garantiert positive Bedienzeiten für manuelle Tätigkeiten modellieren $\to$ **Log-Normalverteilung über Exponentialfunktion von Normalvariablen**
* Genauigkeit des geschätzten Mittelwerts über viele Replikationen quantifizieren $\to$ **Standardfehler durch Division der Streuung durch Wurzel der Laufzahl**
* *(Überhang-Distraktor)* $\to$ Direktes Einsetzen einer unverschobenen Normalverteilung für Bedienzeiten
* *(Überhang-Distraktor)* $\to$ Teilen der Stichprobenstreuung durch die doppelte Replikationsanzahl

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Poisson-Ankünfte nutzen die Inversionsmethode ($\text{Exp}(\lambda)$), Normalvariablen entstehen per Box-Muller, positive rechtsschiefe Bedienzeiten über Log-Normal und die Mittelwertpräzision über $\text{SE} = s / \sqrt{R}$.

---

## Frage 6 [Q04_T03_Q6]: Inversionsmethode: Bedeutung von `1.0 - NextDouble()` *(multichoice, 1.0 Pkt.)*

Warum wird in C# bei der Inversionsmethode für exponentialverteilte Zeiten explizit `1.0 - _random.NextDouble()` statt direkt `_random.NextDouble()` in `Math.Log(...)` eingesetzt?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** `NextDouble()` liefert Werte aus `[0.0, 1.0)`, sodass `1.0 - NextDouble()` auf `(0.0, 1.0]` liegt und `Math.Log(0.0)` vermeidet.
  * *Feedback:* Exakt! Da `0.0` im Rückgabebereich von `NextDouble()` enthalten ist, schließt `1.0 - NextDouble()` den Pol `Math.Log(0.0) = -Infinity` sicher aus.
* [ ] (0%) `NextDouble()` erzeugt intern normalverteilte Zahlen um `0.5`, die durch die Subtraktion erst auf `[0.0, 1.0]` skaliert werden.
  * *Feedback:* Falsch. `Random.NextDouble()` erzeugt bereits gleichverteilte Zahlen auf `[0.0, 1.0)`, keine Normalverteilung.
* [ ] (0%) Die Methode `Math.Log` erwartet in .NET ausschließlich negative Argumente, um positive Zeitdauern zurückgeben zu können.
  * *Feedback:* Falsch. Der reelle Logarithmus ist nur für strikt positive Argumente (`> 0`) definiert; negative Argumente liefern `NaN`.
* [ ] (0%) Durch `1.0 - NextDouble()` verdoppelt sich die effektive Ankunftsrate `lambda` des Poisson-Prozesses ohne Zusatzkosten.
  * *Feedback:* Falsch. Da $U$ und $1 - U$ identisch gleichverteilt sind, bleibt die Ankunftsrate $\lambda$ exakt unverändert.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** In .NET gilt $0{,}0 \le \text{NextDouble()} < 1{,}0$. Durch die Spiegelung `1.0 - U` liegt das Argument von `Math.Log` garantiert in $(0{,}0;\; 1{,}0]$, sodass niemals durch Null oder `Infinity` geteilt wird.

---

## Frage 7 [Q04_T03_Q7]: C#-Code-Diagnose: Fehlverhalten im `PidController` bei Clamping *(multichoice, 1.0 Pkt.)*

Ein Regelungsteam testet seinen `PidController` am 1D-Linearschlitten. Beim Sollwertsprung läuft der Aktor in die Sättigung (`uRaw > uMax`) und erreicht schließlich den Sollwert (`e` wird negativ). Trotzdem bleibt der Schlitten lange Zeit stark überschwingend:

```csharp
public double ComputeIntegratorDerivative(double e, double uRaw)
{
    bool isSaturated = (uRaw > UMax) || (uRaw < UMin);
    if (isSaturated && e * uRaw < 0.0)
        return 0.0;
    return e;
}
```

Welcher Logikfehler in dieser Methode verursacht das massive Überschwingen?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Die Bedingung prüft `e * uRaw < 0.0` statt `> 0.0`, sodass der Integrator beim Abbau noch einfriert und vorher weiter aufintegriert.
  * *Feedback:* Richtig! Während der Aktor in Sättigung getrieben wird (`e * uRaw > 0`), wächst der Integrator ungebremst weiter; beim Zurückführen (`e * uRaw < 0`) wird er dann fälschlich gesperrt.
* [ ] (0%) Die Variable `isSaturated` verknüpft beide Grenzvergleiche mit `||` statt `&&`, wodurch die Bedingung immer wahr bleibt.
  * *Feedback:* Falsch. Da `uRaw` nicht gleichzeitig größer als `UMax` und kleiner als `UMin` sein kann, ist `||` genau der richtige Operator.
* [ ] (0%) Die Methode gibt im ungesättigten Fall `e` statt `Ki * e` zurück, wodurch der Integralanteil bei jedem Schritt um `Ki` zu klein wird.
  * *Feedback:* Falsch. Der Integratorzustand $x_i$ integriert direkt den Fehler $e$; die Multiplikation mit $K_i$ erfolgt erst beim Berechnen von `uRaw`.
* [ ] (0%) Bei negativem `uRaw` wird das Vorzeichen von `UMin` durch den Vergleich `< UMin` umgekehrt und schaltet den Regler komplett aus.
  * *Feedback:* Falsch. Der Vergleich `uRaw < UMin` prüft korrekt auf Unterschreitung der unteren Stellgrenze ohne Vorzeichenumkehr.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Anti-Windup Clamping muss den Integrator genau dann einfrieren (`return 0.0;`), wenn `isSaturated && e * uRaw > 0.0` gilt (Fehler treibt weiter in dieselbe Sättigung). Sobald `e * uRaw < 0.0` gilt, muss der Integrator sofort wieder freigegeben werden.

---

## Frage 8 [Q04_T03_Q8]: Systemanalyse: Heun, RK4 & Schrittweitenwahl (Kapitel 08) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zu höheren Einschrittverfahren (Heun, RK4) und zur Schrittweitenwahl treffen zu?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Bei Halbierung der Schrittweite $h$ sinkt der globale Fehler von Heun auf ein Viertel und bei RK4 auf ein Sechzehntel.
  * *Feedback:* Richtig! Heun besitzt die globale Konvergenzordnung $p = 2$ ($\mathcal{O}(h^2)$) und RK4 die Ordnung $p = 4$ ($\mathcal{O}(h^4)$).
* [x] **(50%)** Bei steifen Systemen erzwingen schnell abklingende Zeitkonstanten aus Stabilitätsgründen sehr kleine explizite Schrittweiten.
  * *Feedback:* Richtig! Explizite Solver wie RK4 sind dort nicht durch die Genauigkeit, sondern durch die Stabilitätsgrenze der kleinsten Zeitkonstante limitiert.
* [ ] (-50%) In RK4 darf der Zustandsvektor `x` direkt zwischen den Stufen $k_1$ bis $k_4$ überschrieben werden, um `xTemp` einzusparen.
  * *Feedback:* Falsch. Alle vier Steigungen müssen ausgehend vom selben Startpunkt `x` berechnet werden; ein Überschreiben von `x` zerstört $k_2, k_3, k_4$.
* [ ] (-50%) Da RK4 vier Auswertungen benötigt, ist es bei gleicher Genauigkeit stets langsamer als der explizite Euler mit sehr kleinem $h$.
  * *Feedback:* Falsch. Dank Ordnung $4$ erreicht RK4 dieselbe Genauigkeit mit einem Bruchteil der Zeitschritte und ist bei glatten Systemen deutlich schneller.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Heun ($p=2$) und RK4 ($p=4$) reduzieren den Fehler quadratisch bzw. mit der vierten Potenz von $h$, benötigen dafür jedoch ein separates `xTemp`-Array und bleiben bei steifen Systemen stabilitätsbegrenzt.
