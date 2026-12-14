# Quiz 04 - Test 01 (Vorbereitungstest): DGL-Solver, DES & S-Functions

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

## Frage 2 [Q04_T01_Q2]: Monte-Carlo-Statistik: Standardfehler & 95-%-Konfidenzintervall *(numerical, 1.5 Pkt.)*

Eine diskrete Ereignissimulation (DES) eines Fertigungsplatzes wurde mit $R = 64$ unabhängigen Replikationen (unterschiedliche deterministische Seeds) ausgewertet. Über die 64 Einzelläufe ergaben sich für die mittlere Wartezeit ein Stichprobenmittelwert von $\bar{W} = 4{,}50\,\text{min}$ und eine Stichproben-Standardabweichung von $s_W = 0{,}80\,\text{min}$.

Berechnen Sie die **Halbbreite $\text{CI}_{\text{half}}$ des 95-%-Konfidenzintervalls** (mit dem $z$-Faktor $1{,}96$) in **Minuten ($\text{min}$)**.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `0.196` (± `0.005`) → 100%:** Exakt! Der Standardfehler beträgt SE = 0.80 / sqrt(64) = 0.10 min; die Halbbreite des 95-%-Konfidenzintervalls ist 1.96 * 0.10 = 0.196 min.
* **Wert `0.10` (± `0.005`) → 50%:** Teilpunkte: 0.10 min ist erst der Standardfehler SE = s_W / sqrt(R) vor der Multiplikation mit dem 95-%-Faktor 1.96.
* **Wert `0.392` (± `0.008`) → 50%:** Teilpunkte: 0.392 min ist die gesamte Intervallbreite (2 * CI_half) statt der gefragten Halbbreite.
* **Wert `0.0245` (± `0.002`) → 50%:** Teilpunkte: 0.0245 entsteht, wenn durch R = 64 statt durch sqrt(R) = 8 geteilt wird.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Standardfehler des Mittelwerts: $\text{SE} = \frac{s_W}{\sqrt{R}} = \frac{0{,}80\,\text{min}}{\sqrt{64}} = \frac{0{,}80}{8} = 0{,}10\,\text{min}$.

2. Halbbreite des 95-%-Konfidenzintervalls: $\text{CI}_{\text{half}} = 1{,}96 \cdot \text{SE} = 1{,}96 \cdot 0{,}10\,\text{min} = \mathbf{0{,}196\,\text{min}}$.

---

## Frage 3 [Q04_T01_Q3]: C#-Code-Tracing: Ereignisverarbeitung & Wartezeit in DES *(numerical, 1.5 Pkt.)*

In einer diskreten Ereignissimulation (DES) eines Einzelplatz-Servers wird bei jedem `Arrival`- und `Departure`-Ereignis die Summe der Wartezeiten (`sumWait`) aktualisiert. Verfolgen Sie folgenden C#-Codeausschnitt über fünf chronologische Ereignisse:

```csharp
bool isBusy = false;
var waitingQueue = new Queue<double>();
double sumWait = 0.0;

// Typ: 'A' = Arrival, 'D' = Departure
(char Type, double Time)[] events = {
    ('A', 1.0), ('A', 2.0), ('D', 4.0), ('A', 5.0), ('D', 6.5)
};

foreach (var ev in events)
{
    if (ev.Type == 'A')
    {
        if (!isBusy) isBusy = true;
        else waitingQueue.Enqueue(ev.Time);
    }
    else
    {
        if (waitingQueue.Count > 0)
            sumWait += ev.Time - waitingQueue.Dequeue();
        else
            isBusy = false;
    }
}
```

Welchen exakten numerischen Wert besitzt `sumWait` nach Beendigung der Schleife?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `3.5` (± `0.02`) → 100%:** Richtig! Kunde 2 wartet von t=2.0 bis t=4.0 (2.0 min), Kunde 3 von t=5.0 bis t=6.5 (1.5 min); sumWait = 2.0 + 1.5 = 3.5.
* **Wert `2.0` (± `0.02`) → 50%:** Teilpunkte: 2.0 berücksichtigt nur das erste Departure-Ereignis bei t=4.0 und lässt die Wartezeit 1.5 des nächsten Kunden bei t=6.5 weg.
* **Wert `1.75` (± `0.02`) → 50%:** Teilpunkte: 1.75 ist die mittlere Wartezeit der beiden wartenden Kunden (3.5 / 2) statt der gefragten Summe sumWait.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Ereignis `('A', 1.0)`:** Server frei $\implies$ `isBusy = true`, keine Warteschlange.

  * **Ereignis `('A', 2.0)`:** Server belegt $\implies$ `waitingQueue = [2.0]`.

  * **Ereignis `('D', 4.0)`:** Kunde bei `2.0` wird entnommen $\implies$ `sumWait += 4.0 - 2.0 = 2.0`.

  * **Ereignis `('A', 5.0)`:** Server weiterhin belegt $\implies$ `waitingQueue = [5.0]`.

  * **Ereignis `('D', 6.5)`:** Kunde bei `5.0` wird entnommen $\implies$ `sumWait += 6.5 - 5.0 = 1.5` $\implies$ `sumWait` $= \mathbf{3{,}5}$.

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
