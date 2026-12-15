---
marp: true
theme: fhooe
header: 'Kapitel 10 (Anhang C): Zeno-Phänomen & Sticking-Schutz'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 10 (Anhang C): Zeno-Phänomen & Sticking-Schutz

Vertiefende Analyse hybrider Grenzfall-Phänomene und Schutzmechanismen zum Selbststudium:

- Das Zeno-Phänomen: Unendlich viele Stöße in endlicher Zeit ($t_\infty$)
- Numerisches Chattering und CPU-Blockade bei Zero-Crossing-Solvern
- Diskreter Moduswechsel in den `IsSticking`-Ruhezustand (`RestingOnGround`)
- Wakeup-Logik über `ApplyVerticalImpulse` und Transfer auf Industrie-Modelle

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## C.1: Zeno-Phänomen & Sticking-Schutz

Dieser Abschnitt umfasst die folgenden Inhalte:

- Mathematische Herleitung der endlichen Grenzzeit $t_\infty$
- Chattering-Kollaps im Zero-Crossing-Solver
- `IsSticking`-Zustand, `ComputeDerivatives` und `ApplyVerticalImpulse`
- Diagnose-Beispiel: Zeno-Bug-Hunt im Kontaktmodell

---

### Das Zeno-Phänomen: Unendlich viele Stöße in endlicher Zeit

<div class="columns">
<div class="two">

Bei $e \in (0, 1)$ schrumpfen die Hüpfdauern $\Delta t_k$ geometrisch und summieren sich zu einer endlichen Grenzzeit $t_\infty$:

$$t_\infty = \sqrt{\frac{2h_0}{g}} \left(\frac{1 + e}{1 - e}\right) < \infty$$

- **Zahlenbeispiel ($h_0 = 1\,\text{m}, e = 0{,}75$):** Erster Fall $0{,}452\,\text{s}$, Stillstand nach nur $t_\infty \approx 3{,}16\,\text{s}$.
- **Zeno-Kollaps ohne Schutz:** $\Delta t_k \to 0$, der Solver detektiert endlos Nulldurchgänge (**Chattering**) und friert bei $t_\infty$ ein!

</div>
<div class="two">

![](./Diagramme/BouncingBall_Zeno_Chattering.svg)

</div>
</div>

> **Gefahr:** Ohne Zeno-Schutz verbraucht die Bisektionsschleife $100\,\%$ CPU-Last, während die Simulationszeit bei $t_\infty$ stehen bleibt.

---

### Lösung: `IsSticking`-Zustand & Wakeup-Logik

<div class="columns">
<div class="two">

Bei $|v^+| < v_{\text{stick}}$ (z. B. $0{,}02\,\text{m/s}$) greift der Ruhemodus; ein Impuls `dv` auf `x` weckt ihn auf:

```csharp
if (Math.Abs(vPost) < VStick)
{
    State = ContactState.RestingOnGround;
    x[0] = R; x[1] = 0.0;
}
public void ApplyVerticalImpulse(double[] x, double dv)
{
    x[1] += dv;
    if (State == ContactState.RestingOnGround && x[1] > VStick)
        State = ContactState.FreeFlight;
}
```

</div>
<div class="two">

![](./Diagramme/BouncingBall_Sticking_Ruhe.svg)

</div>
</div>

> **Merke:** Im Zustand `RestingOnGround` erzwingt `ComputeDerivatives` $\dot{y} = 0, \dot{v} = 0$ — nur ein expliziter Moduswechsel zurück in `FreeFlight` löst den Ball!

---

### Diagnose: Zeno-Bug-Hunt im Kontaktmodell

Ein Team implementiert den Zeno-Schutz und einen „Kick“-Button für den ruhenden Ball (`State == ContactState.RestingOnGround`). Im Test bleibt der Ball trotz Klick auf „Kick“ am Boden kleben! Finden Sie **zwei Fehler** im Code:

```csharp
void HandleZeroCrossing(double[] x)
{
    double vPost = -0.8 * x[1];
    x[1] = vPost;
    if (Math.Abs(vPost) > VStick)          // Fehler 1?
        State = ContactState.RestingOnGround;
}
void ApplyVerticalImpulse(double[] x, double dv)
{
    x[1] += dv;                            // Fehler 2?
}
```

> **Selbsttest:** Prüfen Sie vor dem Umblättern sowohl die Eintrittsbedingung in `RestingOnGround` als auch die Rückkehr in `FreeFlight`!

---

### Auflösung: Zeno-Bug-Hunt im Kontaktmodell

1. **Fehler 1 (Inverses Vergleichszeichen):** `Math.Abs(vPost) > VStick` setzt den Ball bei *hoher* Geschwindigkeit in die Ruhephase! Richtig ist `< VStick` (inkl. `x[0] = R; x[1] = 0.0;`).
2. **Fehler 2 (Fehlender Wakeup-Übergang):** `ApplyVerticalImpulse` erhöht zwar `x[1]`, lässt `State` aber auf `RestingOnGround`. Da `ComputeDerivatives` im Ruhezustand $\dot{y} = 0, \dot{v} = 0$ erzwingt, bleibt der Ball kleben. Fix: `if (State == ContactState.RestingOnGround && x[1] > VStick) State = ContactState.FreeFlight;`.

**Transfer auf komplexe Kontaktmodelle:** Bei einem Pneumatikzylinder übernimmt die Nettokraft $|p_1 A_1 - p_2 A_2| > F_{\text{Haft}}$ diese Rolle des Aufweck-Kriteriums; bei einem Pinball-Spielfeld ist es der erneute Abschuss-Impuls aus dem Ruhezustand `AtBottom` am unteren Spielfeldrand ($\epsilon_v = 0{,}02\,\text{m/s}$).

> **Merksatz:** Ein hybrider Automat braucht sowohl eine Eintrittsschwelle in die Haftung (`< VStick`) als auch eine explizite Ausbruchsbedingung (Impuls bzw. Losbrechkraft $> F_{\text{Haft}}$).
