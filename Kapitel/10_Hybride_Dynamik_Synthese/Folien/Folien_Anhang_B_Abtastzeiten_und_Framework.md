---
marp: true
theme: fhooe
header: 'Kapitel 10 (Anhang B): Diskrete & Variable Abtastzeiten im Framework'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 10 (Anhang B): Abtastzeiten im Framework

Vertiefende Implementierungsdetails zu zeit- und ereignisgesteuerten Abtastzeiten zum Selbststudium:

- Periodische Abtastung (`DiscreteSampleTime`) & Zero-Order Hold (ZOH)
- Signalgesteuerte variable Abtastung (`VariableSampleTime`)
- Schrittweitenbegrenzung & `NextVariableHitTimes` im Solver
- Spezielle Event-Blöcke (`HitLowerLimit`, `IntegrateWithReset`, `IntegrateWithLowerLimit`)

---

![bg right](./Illustrationen/Abschnitt_6.jpg)

## B.1: Diskrete Abtastzeiten (`DiscreteSampleTime`)

Dieser Abschnitt umfasst die folgenden Inhalte:

- Digitaler Sensor mit periodischer Abtastung ($t_k = k \cdot T_s$) und Zero-Order Hold
- `ZeroOrderHoldBlock` und `DiscreteTimeIntegratorBlock`
- Solver-Integration über `NextVariableHitTimes` und `Math.Min`

---

### Digitaler Sensor & Zero-Order Hold (ZOH)

<div class="columns">
<div class="three">

Ein zeitgesteuerter Sensor tastet ein kontinuierliches Eingangssignal $U(t) = A \sin(\omega t + \phi)$ zu festen Zeitpunkten $t_k = k \cdot T_s$ ab und hält den Wert konstant:

$$U_{\text{sens}}(t) = U(t_k) \quad \text{für } t_k \le t < t_{k+1}$$

- **Abtastzeit:** `DiscreteSampleTime(Offset, Period)`
- **Zustand:** Ein diskreter Zustand `dStates[0]` speichert den gehaltenen Messwert bis zum nächsten Takt.

</div>
<div class="two">

![](./Illustrationen/Analog_Digital.jpg)

</div>
</div>

---

### `ZeroOrderHold` & `DiscreteTimeIntegrator`

Beide Blöcke verarbeiten `t`, `c`, `d`, `u` sowie `period` (Abtastperiode $T_s$, Eingangskonstante `Value` $= 1$) in `UpdateStates`:

<div class="columns">
<div class="two">

```csharp
// ZeroOrderHoldBlock: Übernimmt u zum Zeitpunkt t in d[0] (c ungenutzt)
public override void UpdateStates(
    double t, double[] c, double[] d, double[] u)
{
    d[0] = u[0];
}
// DiscreteTimeIntegratorBlock: Akkumuliert u über period in d[0]
public override void UpdateStates(
    double t, double[] c, double[] d, double[] u)
{
    double period = ((DiscreteSampleTime)SampleTime).Period;
    d[0] += u[0] * period;
}
```

</div>
<div class="two">

![](./Diagramme/Example_DiscreteSampleTime.svg)

</div>
</div>

---

### Berücksichtigung diskreter Hits im Solver

<div class="columns">
<div class="three">

Der Solver darf niemals über einen geplanten Abtastzeitpunkt hinweg integrieren. Daher begrenzt er `timeStep` vor jedem Schritt:

```csharp
// 1. In Solver.InitializeStates()
if (b.SampleTime is DiscreteSampleTime dst)
    NextVariableHitTimes[b] = dst.Offset;

// 2. Vor jedem Integrationsschritt
foreach (Block b in Blocks)
    if (b.SampleTime is DiscreteSampleTime)
        timeStep = Math.Min(timeStep, NextVariableHitTimes[b] - time);

// 3. Nach Erreichen des Zeitpunkts t
if (Math.Abs(t - NextVariableHitTimes[b]) < 1e-9) {
    b.UpdateStates(t, cStates, dStates, inputs);
    NextVariableHitTimes[b] += ((DiscreteSampleTime)b.SampleTime).Period;
}
```

</div>
<div class="two">

![](./Screenshots/ZeroOrderHold_Explizit.png)

</div>
</div>

---

![bg right](./Illustrationen/Abschnitt_7.jpg)

## B.2: Variable Abtastzeiten (`VariableSampleTime`)

Dieser Abschnitt umfasst die folgenden Inhalte:

- Signalgesteuerte Abtastrate über die Änderungsrate $c(t) = |dU/dt|$
- `VariableSampleTimeBlock` & `GetNextVariableHitTime`
- Event-Blöcke `HitLowerLimit`, `IntegrateWithReset` & `IntegrateWithLowerLimit`

---

### Signalgesteuerte variable Abtastung

<div class="columns">
<div class="three">

Starre Abtastung verschwendet Rechenzeit bei ruhigen Signalen oder verliert Spitzen bei steilen Flanken. Bei variabler Abtastung steuert die Änderungsrate $c(t) = |dU/dt|$ die nächste Periode:

$$\Delta t = \frac{T_{\max}}{1 + \text{gain} \cdot c(t)}$$

- **Hohes $c(t)$:** Kurzes $\Delta t$ (dichte Abtastung).
- **Kleines $c(t)$:** Langes $\Delta t$ (Rechenzeit sparen).

</div>
<div class="two">

![](./Diagramme/DigitalerSensor_VariableAbtastrate_Signal.tikz.svg)

</div>
</div>

---

### `VariableSampleTimeBlock` & Solver-Kopplung

<div class="columns">
<div class="three">

Nach `UpdateStates` fragt der Solver den Block über `GetNextVariableHitTime` (mit `time`, `cStates`, `dStates`, `inputs`), wann er das nächste Mal aufgerufen werden möchte, und berechnet daraus `deltaT`:

```csharp
public override double GetNextVariableHitTime(
    double time, double[] cStates, double[] dStates, double[] inputs)
{
    double deltaT = inputs[0];
    return deltaT > 0 ? time + deltaT : double.MaxValue;
}
```

In `Solver.UpdateStates(t)` wird der Rückgabewert direkt in `NextVariableHitTimes[b]` gespeichert und beim nächsten Schritt per `Math.Min` exakt getroffen.

</div>
<div class="two">

![](./Screenshots/VariableSampleTime_Explizit.png)

</div>
</div>

---

### Event-Blöcke: `HitLowerLimit` & Reset

Verarbeitet `t`, `c`, `d`, `u` für Nulldurchgänge (`zc`) bzw. harte Zustands-Resets:

<div class="columns">
<div class="two">

```csharp
// HitLowerLimitBlock (nur Detektion):
public override void CalculateZeroCrossings(
    double t, double[] c, double[] d, double[] u, double[] zc)
{
    zc[0] = u[0] - LowerLimit;
}
// IntegrateWithLowerLimit:
public override void UpdateStates(
    double t, double[] c, double[] d, double[] u)
{
    if (c[0] < LowerLimit) c[0] = u[1];
}
```

</div>
<div class="two">

![](./Screenshots/IntegrateWithLowerLimit_Explizit.png)

</div>
</div>
