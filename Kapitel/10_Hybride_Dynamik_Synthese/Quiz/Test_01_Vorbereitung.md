# Quiz 04 - Test 01 (Vorbereitungstest): DGL-Solver, Little's Gesetz & S-Functions

**Test-ID:** `Test_01_Vorbereitung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_01_Vorbereitung`  
**Status:** 🟢 Vorbereitungstest (Freigegeben zum Üben)

---

## Frage 1 [Q04_T01_Q1]: Numerische Integration: Expliziter Euler vs. Heun (RK2) *(cloze, 2.0 Pkt.)*

Gegeben sei das skalare Anfangswertproblem erster Ordnung für den Zustand $x(t)$:
$$\dot{x}(t) = -2 \cdot x(t) + 4 \quad \text{mit dem Anfangswert } x(0) = 1{,}0$$

Ausgehend von $t_0 = 0\,\text{s}$ soll mit einer konstanten Schrittweite von $h = 0{,}5\,\text{s}$ genau ein Zeitschritt berechnet werden.

**a)** Welchen Näherungswert $x_{1,\text{Euler}}$ liefert das **explizite Euler-Verfahren (RK1)** nach einem Schritt? {1:NUMERICAL:=2.0:0.02#Exakt! Mit k1 = -2 * 1.0 + 4 = 2.0 ergibt sich x1 = 1.0 + 0.5 * 2.0 = 2.0.~%50%1.0:0.02#Teilpunkte: 1.0 wäre der unveränderte Startwert ohne Zeitschritt; die Steigung am Startpunkt beträgt k1 = 2.0.~%50%1.5:0.02#Teilpunkte: 1.5 ist bereits der korrigierte Wert des Heun-Verfahrens statt des expliziten Euler-Schritts.}

**b)** Welchen Näherungswert $x_{1,\text{Heun}}$ liefert das zweistufige **Verfahren von Heun (RK2)** nach demselben ersten Schritt? {1:NUMERICAL:=1.5:0.02#Richtig! Mit k1 = 2.0 folgt am Prädiktorpunkt x_temp = 2.0 die Endsteigung k2 = -2 * 2.0 + 4 = 0.0; der Mittelwert liefert x1 = 1.0 + 0.5 * (2.0 + 0.0) / 2 = 1.5.~%50%2.0:0.02#Teilpunkte: 2.0 ist lediglich der Prädiktorwert (expliziter Euler) vor der Mittelung mit k2.~%50%1.25:0.02#Teilpunkte: 1.25 entsteht, wenn man den Faktor 0.5 für h im Korrektorschritt doppelt anwendet.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Expliziter Euler (RK1):** Anfangssteigung $k_1 = f(1{,}0) = -2 \cdot 1{,}0 + 4 = 2{,}0 \implies x_{1,\text{Euler}} = x_0 + h \cdot k_1 = 1{,}0 + 0{,}5 \cdot 2{,}0 = \mathbf{2{,}0}$.

  * **Heun (RK2):** Der Prädiktorpunkt liegt bei $\tilde{x}_1 = 2{,}0$, dort gilt $k_2 = f(2{,}0) = -2 \cdot 2{,}0 + 4 = 0{,}0$. Die gemittelte Steigung ergibt $x_{1,\text{Heun}} = x_0 + \frac{h}{2}(k_1 + k_2) = 1{,}0 + \frac{0{,}5}{2}(2{,}0 + 0{,}0) = \mathbf{1{,}5}$.

---

## Frage 2 [Q04_T01_Q2]: Warteschlangentheorie & Little's Gesetz mit Blocking *(numerical, 1.5 Pkt.)*

Eine automatisierte Prüfstation in einer Fertigungslinie besitzt einen begrenzten Eingangspuffer und arbeitet im stationären Zustand. Aus einer Langzeitsimulation sind folgende Betriebskennzahlen bekannt:
* Externe Ankunftsrate der Rohteile am Systemeingang: $\lambda = 30\,\frac{\text{Teile}}{\text{h}}$
* Anteil der wegen vollem Eingangspuffer abgewiesenen Teile: $P_{\text{Block}} = 20\,\%$
* Mittlere Gesamtdurchlaufzeit eines angenommenen Werkstücks: $\bar{W} = 10{,}0\,\text{Minuten}$

Berechnen Sie die **zeitlich gemittelte Anzahl an Werkstücken $\bar{L}$ im Gesamtsystem**.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `4.0` (± `0.05`) → 100%:** Exakt! Die effektive Ankunftsrate beträgt lambda_eff = 30 * (1 - 0.20) = 24 Teile/h. Mit W = 10/60 h = 1/6 h folgt L = 24 * (1/6) = 4.0 Teile.
* **Wert `5.0` (± `0.05`) → 50%:** Teilpunkte: 5.0 verwendet die Brutto-Ankunftsrate lambda = 30/h statt der um die abgewiesenen Teile reduzierten effektiven Rate lambda_eff = 24/h.
* **Wert `240` (± `2.0`) → 50%:** Teilpunkte: 240 entsteht, wenn lambda_eff (pro Stunde) direkt mit W = 10 Minuten multipliziert wird, ohne Minuten in Stunden umzurechnen.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Effektive Ankunftsrate: $\lambda_{\text{eff}} = \lambda \cdot (1 - P_{\text{Block}}) = 30\,\text{h}^{-1} \cdot (1 - 0{,}20) = 24\,\text{Teile/h}$.

2. Umrechnung der Durchlaufzeit in Stunden: $\bar{W} = 10{,}0\,\text{min} = \frac{10}{60}\,\text{h} = \frac{1}{6}\,\text{h}$.

3. Little's Gesetz: $\bar{L} = \lambda_{\text{eff}} \cdot \bar{W} = 24\,\text{h}^{-1} \cdot \frac{1}{6}\,\text{h} = \mathbf{4{,}0}$.

---

## Frage 3 [Q04_T01_Q3]: C#-Code-Tracing: Zeitgewichtetes Flächenintegral (`areaUnderL`) in DES *(numerical, 1.5 Pkt.)*

In einer diskreten Ereignissimulation (DES) wird die mittlere Anzahl der Werkstücke im System (`meanL`) über das zeitgewichtete Flächenintegral `areaUnderL` bestimmt. Verfolgen Sie folgenden C#-Codeausschnitt über drei Ereignisse:

```csharp
double clock = 0.0;
double areaUnderL = 0.0;
int L = 0;

double[] eventTimes = { 2.0, 5.0, 10.0 };
int[] deltaL        = {  +2,  +1,   -2 };

for (int i = 0; i < eventTimes.Length; i++)
{
    double tNow = eventTimes[i];
    double dt = tNow - clock;
    areaUnderL += L * dt;
    L += deltaL[i];
    clock = tNow;
}

double meanL = areaUnderL / clock;
```

Welchen exakten numerischen Wert besitzt `meanL` nach Beendigung der Schleife?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `2.1` (± `0.02`) → 100%:** Richtig! Die Teilflächen betragen 0*2 + 2*3 + 3*5 = 21.0 über 10.0 Zeiteinheiten, also meanL = 21.0 / 10.0 = 2.1.
* **Wert `1.8` (± `0.02`) → 50%:** Teilpunkte: 1.8 entsteht, wenn L += deltaL[i] fälschlich vor areaUnderL += L * dt ausgeführt wird (2*2 + 3*3 + 1*5 = 18.0 / 10.0 = 1.8).
* **Wert `21.0` (± `0.1`) → 50%:** Teilpunkte: 21.0 ist das ungeteilte Flächenintegral areaUnderL vor der Division durch die Gesamtzeit clock = 10.0.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Ereignis $i = 0$ ($t = 2{,}0$):** $\Delta t = 2{,}0$, $\text{areaUnderL} \mathrel{+}= 0 \cdot 2{,}0 = 0{,}0$, danach $L = 2$, $\text{clock} = 2{,}0$.

  * **Ereignis $i = 1$ ($t = 5{,}0$):** $\Delta t = 3{,}0$, $\text{areaUnderL} \mathrel{+}= 2 \cdot 3{,}0 = 6{,}0$, danach $L = 3$, $\text{clock} = 5{,}0$.

  * **Ereignis $i = 2$ ($t = 10{,}0$):** $\Delta t = 5{,}0$, $\text{areaUnderL} \mathrel{+}= 3 \cdot 5{,}0 = 15{,}0 \implies \text{areaUnderL} = 21{,}0$, danach $L = 1$, $\text{clock} = 10{,}0$.

  * **Mittelwert:** $\text{meanL} = \frac{21{,}0}{10{,}0} = \mathbf{2{,}1}$.

---

## Frage 4 [Q04_T01_Q4]: C#-Code-Lückentext: Integratorblock in einer S-Function-Architektur *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die Klasse `IntegrateBlock`, die einen kontinuierlichen Zustand speichert, ohne algebraischen Durchgriff arbeitet und damit Rückkopplungsschleifen aufbricht:

```csharp
public class IntegrateBlock : Block
{
    public double StartValue;
    public IntegrateBlock(string name, double startValue) : base(name)
    {
        StartValue = startValue;
        ContinuousStates.Add(new StateDeclaration("X"));
        Inputs.Add(new InputDeclaration("U", [[1]]));
        Outputs.Add(new OutputDeclaration("Y"));
    }
    public override void InitializeStates(double[] cStates) => cStates[0] = StartValue;
    public override void CalculateDerivatives(double time, double[] cStates,
        double[] inputs, double[] derivatives) => derivatives[0] = [[2]];
    public override void CalculateOutputs(double time, double[] cStates,
        double[] inputs, double[] outputs) => outputs[0] = [[3]];
}
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `false`
* `[[2]]` (Gruppe 2): `inputs[0]`
* `[[3]]` (Gruppe 3): `cStates[0]`
* `[[4]]` (Gruppe 1): `true`
* `[[5]]` (Gruppe 1): `null`
* `[[6]]` (Gruppe 2): `cStates[0]`
* `[[7]]` (Gruppe 2): `outputs[0]`
* `[[8]]` (Gruppe 3): `inputs[0]`
* `[[9]]` (Gruppe 3): `derivatives[0]`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** Ein `IntegrateBlock` hat keinen direkten Durchgriff vom Eingang auf den Ausgang (`DirectFeedThrough = false`). `CalculateDerivatives` schreibt das Eingangssignal `inputs[0]` in `derivatives[0]`, während `CalculateOutputs` ausschließlich den gespeicherten Zustand `cStates[0]` ausgibt.

---

## Frage 5 [Q04_T01_Q5]: Konzept-Zuordnung: Kontinuierliche Solver & Konzepte (Kapitel 08) *(matching, 1.0 Pkt.)*

Ordnen Sie den vier Problemstellungen aus Kapitel 08 jeweils das passende numerische Verfahren bzw. Architekturkonzept zu (beachten Sie zwei Überhang-Distraktoren).

**Zuordnungspaare & Überhang-Distraktoren (`matching`):**
* Schnelles Einschrittverfahren für nicht-steife glatte Systeme mit vier Steigungsauswertungen pro Schritt $\to$ **Klassisches Runge-Kutta-Verfahren (RK4) mit globaler Ordnung 4**
* Einfacher Zeilentausch beim ungedämpften Federpendel zum Erhalt der beschränkten Phasenraum-Ellipse $\to$ **Symplektisches Euler-Cromer-Verfahren (semi-implizit)**
* Rückkopplungsschleife mehrerer Blöcke mit `DirectFeedThrough = true` ohne Zustandsspeicher $\to$ **Algebraische Schleife (implizite Gleichung im selben Zeitschritt)**
* Abschalten der Integrator-Nachführung bei anliegender Stellgrößenbegrenzung und gleichgerichtetem Fehler $\to$ **Anti-Windup Clamping (Conditional Integration)**
* *(Überhang-Distraktor)* $\to$ Symplektisches Euler-Verfahren durch Ersetzen des Zustandsvektors in `ComputeOutputs`
* *(Überhang-Distraktor)* $\to$ Direktes Invertieren der S-Function-Ableitung ohne Zeitschrittweite

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** RK4 liefert Ordnung 4 mit 4 Steigungen; Euler-Cromer nutzt die aktualisierte Geschwindigkeit sofort für die Position und stabilisiert die Pendel-Ellipse; geschlossene Schleifen ohne Integrator bilden eine algebraische Schleife; Anti-Windup Clamping friert den Integrator bei Sättigung ein.

---

## Frage 6 [Q04_T01_Q6]: Fallstudie Federpendel: Expliziter Euler vs. Euler-Cromer *(multichoice, 1.0 Pkt.)*

Ein ungedämpftes Federpendel wird mit fester Schrittweite $h$ einmal mit dem expliziten Euler-Verfahren und einmal mit dem Euler-Cromer-Verfahren simuliert. Welcher wesentliche Unterschied zeigt sich im Phasenraum?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Der explizite Euler spiralt durch künstliche Energiezufuhr nach außen, während Euler-Cromer auf einer geschlossenen Ellipse bleibt.
  * *Feedback:* Richtig! Beim expliziten Euler wächst die mechanische Gesamtenergie in jedem Schritt an; Euler-Cromer nutzt sofort das neue v für x und bleibt symplektisch beschränkt.
* [ ] (0%) Der explizite Euler dämpft die Schwingung künstlich bis zum Stillstand, während Euler-Cromer die Amplitude stetig anwachsen lässt.
  * *Feedback:* Falsch. Genau umgekehrt führt der explizite Euler beim ungedämpften Schwinger künstliche Energie zu, statt ihn zu dämpfen.
* [ ] (0%) Beide Verfahren liefern exakt dieselbe Energiekurve im Phasenraum, unterscheiden sich aber in der halben Periodendauer des Pendels.
  * *Feedback:* Falsch. Der einfache Zeilentausch (neues v zuerst) verändert das Stabilitäts- und Energieverhalten fundamental.
* [ ] (0%) Das Euler-Cromer-Verfahren erfordert für jeden Zeitschritt zwei zusätzliche Auswertungen der Federkraft im Vergleich zum Euler-Schritt.
  * *Feedback:* Falsch. Euler-Cromer benötigt wie der explizite Euler genau eine Kraftauswertung pro Zeitschritt und vertauscht lediglich die Update-Reihenfolge.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Beim ungedämpften Federpendel ($\dot{x}=v, \dot{v}=-(c/m)x$) besitzt die Systemmatrix rein imaginäre Eigenwerte. Der explizite Euler vergrößert den Radius im Phasenraum in jedem Schritt, während Euler-Cromer (`v += h*a; x += h*v;`) die Phasenraumfläche erhält und auf einer geschlossenen Ellipse bleibt.

---

## Frage 7 [Q04_T01_Q7]: C#-Code-Diagnose: Seiteneffekt im `EulerExplicitSolver` *(multichoice, 1.0 Pkt.)*

Ein Team implementiert `EulerExplicitSolver.Step` für den Vergleich mit `RungeKutta4Solver` und bemerkt beim Aufruf auf demselben Startvektor `x0`, dass auch der Startzustand in der aufrufenden Methode verändert wurde:

```csharp
public static double[] Step(ISFunction sys, double t, double[] x, double[] u, double h)
{
    double[] dxdt = sys.ComputeDerivatives(t, x, u);
    for (int i = 0; i < x.Length; i++)
        x[i] += h * dxdt[i];
    return x;
}
```

Welche konkrete Code-Ursache erklärt diesen unerwünschten Seiteneffekt?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Die Schleife mutiert das übergebene Array `x` direkt per Referenz, statt zuvor ein neues Ergebnisarray anzulegen.
  * *Feedback:* Exakt! Da Arrays in C# Referenztypen sind, überschreibt `x[i] += ...` den Speicher des Aufrufers; korrekt ist `double[] xNext = new double[x.Length];`.
* [ ] (0%) Die Methode `ComputeDerivatives` speichert den neuen Zustand bereits intern in einem statischen Pufferfeld der Klasse.
  * *Feedback:* Falsch. Eine saubere S-Function-Methode `ComputeDerivatives` berechnet nur Ableitungen und verändert keine Zustandsarrays.
* [ ] (0%) Das Schlüsselwort `static` erzwingt in C# eine globale Kopie aller Parameter, wodurch lokale Schleifenindizes überschrieben werden.
  * *Feedback:* Falsch. `static` bindet die Methode an die Klasse statt an eine Instanz und verändert nicht die Parameterübergabe von `x`.
* [ ] (0%) Die Schrittweite `h` wird als `double` übergeben und rundet beim Addieren in `x[i]` automatisch alle früheren Werte auf.
  * *Feedback:* Falsch. Gleitkomma-Addition rundet zwar auf 64-Bit-Präzision, verursacht aber keine In-Place-Mutation beim Aufrufer.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Arrays sind in C# Referenztypen. Eine Solver-Methode `Step(...)` darf das Eingangsarray `x` niemals direkt überschreiben, sondern muss ein neues Array `double[] xNext = new double[x.Length]` anlegen und zurückgeben.

---

## Frage 8 [Q04_T01_Q8]: Systemanalyse: Zustandsraumdarstellung & S-Function-Vertrag (Kapitel 08) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zur Zustandsraumdarstellung und zum Aufbau von S-Functions treffen zu?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Eine mechanische DGL zweiter Ordnung wird über Position und Geschwindigkeit in zwei gekoppelte DGLs erster Ordnung überführt.
  * *Feedback:* Richtig! Mit $x_1 = x$ und $x_2 = \dot{x}$ entsteht das 2D-System erster Ordnung $\dot{x}_1 = x_2$ und $\dot{x}_2 = f(t, x_1, x_2, u)$.
* [x] **(50%)** `ComputeDerivatives` berechnet ausschließlich Ableitungen, während allein der externe ODE-Solver den Zustand fortschreibt.
  * *Feedback:* Richtig! Durch diese strikte Trennung lassen sich Solver wie Euler, Heun oder RK4 ohne Modelländerung austauschen.
* [ ] (-50%) Die Methode `ComputeOutputs` überschreibt den aktuellen Zustandsvektor mit den Zeitschrittwerten vor dem Aufruf des Solvers.
  * *Feedback:* Falsch. `ComputeOutputs` berechnet rein lesend die Ausgangsgrößen aus $t, \mathbf{x}, \mathbf{u}$ und mutiert niemals den Zustand.
* [ ] (-50%) Ein Block mit `DirectFeedThrough = false` benötigt zur Ausgangsberechnung zwingend alle aktuellen Eingangssignale des Schritts.
  * *Feedback:* Falsch. Genau umgekehrt hängt ein Block ohne Durchgriff (wie `IntegrateBlock`) am Ausgang nur von seinem gespeicherten Zustand ab.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Höhere DGLs werden durch Zusatzvariablen auf Systeme 1. Ordnung reduziert. S-Functions kapseln Modellgleichungen (`ComputeOutputs`, `ComputeDerivatives`) strikt getrennt vom numerischen Integrator.
