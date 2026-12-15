---
marp: true
theme: fhooe
header: 'Kapitel 10 (Anhang A): Hybrider Formalismus & S-Function-Architektur'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 10 (Anhang A): Formalismus & S-Functions

Vertiefende mathematische Herleitungen und Software-Architektur-Details zum Selbststudium:

- Analytische Freiflug- und Aufprallgleichungen des Bouncing Balls
- Fünf-Funktionen-Formalismus für hybride dynamische Systeme
- Erweiterung der `Block`- und `SampleTime`-Hierarchie in C#
- Blockmodelle *Naiv vs. Erweitert* im `SFunctionHybrid`-Framework

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## A.1: Erweiterter mathematischer Formalismus

Dieser Abschnitt umfasst die folgenden Inhalte:

- Analytische Lösung der Freiflugphase und des Aufprallzeitpunkts
- Kontinuierliche ($\mathbf{x}_c$) und diskrete ($\mathbf{x}_d$) Zustandsvektoren
- Die fünf Kernfunktionen ($\mathbf{f}, \mathbf{g}, \mathbf{z}, \mathbf{h}, T_{\text{next}}$)

---

### Analytische Lösung: Freiflug & Aufprallzeitpunkt

<div class="columns">
<div class="two">

Ausgehend vom Anfangszustand bei Zeit $t$ mit Position $y$ und Geschwindigkeit $v$ ergibt die Integration von $\dot{y} = v, \dot{v} = -g$:

$$v(t) = v_{\text{start}} - g(t - t_{\text{start}})$$
$$y(t) = y_{\text{start}} + v_{\text{start}}(t - t_{\text{start}}) - \frac{1}{2}g(t - t_{\text{start}})^2$$

Setzt man $y = 0$, liefert die positive Wurzel der quadratischen Gleichung den exakten Aufprallzeitpunkt $t_e$ und die Rückprallgeschwindigkeit $v^+ = -e \cdot v^-$.

</div>
<div class="two">

![](./Diagramme/BouncingBall_Freiflug_Position_Geschwindigkeit.tikz.svg)

</div>
</div>

---

### Der Fünf-Funktionen-Formalismus hybrider Systeme

<div class="columns top">
<div class="two">

**Zustandsraum:**
- **Kontinuierlich $\mathbf{x}_c(t) \in \mathbb{R}^{n_c}$:** Position, Geschwindigkeit, Druck.
- **Diskret $\mathbf{x}_d(t) \in \mathbb{R}^{n_d}$:** Schaltzustand, Zähler, Modus.

**Kontinuierlicher Fluss & Ausgang:**
1. $\dot{\mathbf{x}}_c(t) = \mathbf{f}(t, \mathbf{x}_c, \mathbf{x}_d, \mathbf{u})$
2. $\mathbf{y}(t) = \mathbf{g}(t, \mathbf{x}_c, \mathbf{x}_d, \mathbf{u})$

</div>
<div class="two">

**Ereignisse, Resets & Taktung:**
3. **Zero-Crossing $\mathbf{z}(t, \mathbf{x}_c, \mathbf{x}_d, \mathbf{u}) \in \mathbb{R}^{n_z}$:** Vorzeichenwechsel $z_i = 0$ signalisiert Ereignis bei $t_e$.
4. **Update $\mathbf{h}(t_e, \mathbf{x}_c^-, \mathbf{x}_d^-, \mathbf{u})$:** Berechnet $(\mathbf{x}_c^+, \mathbf{x}_d^+)$ sprunghaft nach dem Event.
5. **Nächster Hit $T_{\text{next}}(t, \mathbf{x}_c, \mathbf{x}_d, \mathbf{u})$:** Liefert den nächsten diskreten/variablen Schaltzeitpunkt.

</div>
</div>

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## A.2: Erweiterung der `Block`- & `Solver`-Architektur

Dieser Abschnitt umfasst die folgenden Inhalte:

- Basisklasse `Block` mit `DiscreteStates`, `ZeroCrossings` und `SampleTime`
- Deklaration von `ZeroCrossingDeclaration` und `SampleTime`-Hierarchie
- Blockmodelle des Bouncing Balls (*Naiv* vs. *Erweitert*)

---

### Basisklasse `Block` im `SFunctionHybrid`-Framework

Die Basisklasse `Block` berechnet zu `t` aus `c`, `d` und `u` die Ableitungen `dx` und Nulldurchgänge `zc`:

<div class="columns">
<div class="three">

```csharp
public abstract class Block
{
    public List<StateDeclaration> ContinuousStates { get; }
    public List<StateDeclaration> DiscreteStates { get; }
    public List<ZeroCrossingDeclaration> ZeroCrossings { get; }
    public SampleTime SampleTime { get; }

    public virtual void CalculateDerivatives(
        double t, double[] c, double[] d, double[] u, double[] dx);
    public virtual void CalculateZeroCrossings(
        double t, double[] c, double[] d, double[] u, double[] zc);
    public virtual void UpdateStates(
        double t, double[] c, double[] d, double[] u);
    public virtual double GetNextVariableHitTime(
        double t, double[] c, double[] d, double[] u);
}
```

</div>
<div class="two">

![](./Diagramme/SFunctionHybrid_Block.svg)

</div>
</div>

---

### `SampleTime`-Hierarchie im Framework

<div class="columns">
<div class="three">

Die `SampleTime`-Klassen unterscheiden kontinuierliche, konstante, geerbte, diskrete (`Offset`, `Period`) und variable (`Offset`) Abtastung:

```csharp
public abstract class SampleTime { }
public class ContinuousSampleTime : SampleTime { }
public class ConstantSampleTime : SampleTime { }
public class InheritedSampleTime : SampleTime { }
public class DiscreteSampleTime : SampleTime {
    public double Offset { get; }
    public double Period { get; }
}
public class VariableSampleTime : SampleTime {
    public double Offset { get; }
}
```

</div>
<div class="two">

![](./Diagramme/SFunctionHybrid_SampleTime.svg)

</div>
</div>

---

### Bouncing Ball: Naive Kopplung (`Example_BouncingBallNaive`)

<div class="columns">
<div class="two">

- **Freiflug:** `Constant` liefert $g = -9{,}81\,\text{m/s}^2$ an den Geschwindigkeitsintegrator (`IntegrateWithReset`, Zustand $v$) und weiter an die Position $y$.
- **Rückprall:** Ein `Gain`-Block skaliert $v$ beim Aufprall mit `Factor` $= -0{,}5$ für den Zustands-Reset.
- **Schwachstelle:** Ein separater `HitLowerLimit`-Block (`Value` $= 0$) prüft $y \le 0$ nur über Zero-Crossings — bei impliziter Integration kann der Ball beim 5. Sprung die Nulllinie durchbrechen.

</div>
<div class="two">

![](./Diagramme/Example_BouncingBallNaive.svg)

</div>
</div>

---

### Bouncing Ball: Erweiterter Integrator (`Example_BouncingBallExtended`)

<div class="columns">
<div class="two">

![](./Diagramme/Example_BouncingBallExtended.svg)

</div>
<div class="two">

- **Hartes Limit:** `IntegrateWithLowerLimit` klemmt die Position über die Konstante `Ground` $= 0$ direkt auf $y \ge 0$ — stabil für explizite & implizite Solver.
- **Rückprall-Steuerung:** `Constant` ($g = -9{,}81$), `Gain` (`Factor` $= -0{,}5$) und `HitLowerLimit` (`Value` $= 0$) lösen den Geschwindigkeits-Reset von $v$ weiterhin synchron aus.

</div>
</div>
