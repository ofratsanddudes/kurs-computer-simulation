---
marp: true
theme: fhooe
header: 'Kapitel 8: Kontinuierliche Dynamische Modelle'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 8: Kontinuierliche Dynamische Modelle

Dieses Kapitel umfasst die folgenden Abschnitte:

- 8.1: Zustandsraumdarstellung & Euler-Verfahren (RK1)
- 8.2: Fallstudie Federpendel: Update-Reihenfolge & Euler-Cromer
- 8.3: S-Function-Architektur & Algebraische Schleifen
- 8.4: Höhere Verfahren: Heun (RK2), RK4 & Schrittweitenwahl
- 8.5: Leitbeispiel: 1D-Positioniersystem (Schlitten) & Anti-Windup

---

<!-- _class: showcase -->

### Live-Showcase & Code-Defense: Termin 07

Präsentation der Hausübung aus Termin 07 (**Stufe 1: Basisaufgabe** + **Stufe 2: Track A oder B**, [Aufgabenblatt 07](../../07_Statik_FEM_Cholesky/Uebung/Aufgabenblatt.md)):

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: Portalkran-FEM (Industrie)
- Erweckung der T03-Geometrie via Cholesky
- Wandernde Kranlast ($F_{\text{Last}} = 50\,\text{kN}$)
- Überhöhte Verformungsdarstellung im Canvas
- Reale Normalkräfte (Zug blau, Druck rot)
- *Code-Defense:* Knicknachweis & Gleichgewicht

</div>
<div class="two">

#### Stufe 2 – Track B: Bridge Constructor (Game)
- Interaktive Fachwerkbrücke mit Lastkraftwagen-Überfahrt
- Schrittweise Cholesky-LGS-Lösung
- Auslastungs-Ampel (Grün $\to$ Gelb $\to$ Rot)
- Überlast-Alarm (Zug $N_{\text{zul}}$ & Knicken $N_{\text{knick}}$)
- *Code-Defense:* Sicherheitsfaktor $S_{\min}$ & $\sum \vec{F} = \vec{0}$

</div>
</div>

> **Code-Defense (Säule 2b, 20 %, ca. 2–3 Min. je Team):** Live-Demo am Beamer. Fokus: Globales Gleichgewicht ($< 10^{-8}\,\text{N}$), exakte Blockpartitionierung ohne Penalty-Tricks sowie Überlast-/Knickgrenzen.

---

<!-- _class: recap -->

### Kontext & Einordnung: Von der Statik zur Dynamik

<div class="columns top">
<div>

In **Termin 07** lösten wir statisches Gleichgewicht ($\sum \vec{F} = \mathbf{0} \implies \mathbf{K}\mathbf{u} = \mathbf{f}$) — heute folgt Bewegung:

- **Statik $\to$ Dynamik:** Bei $\sum \vec{F} = m\ddot{\mathbf{x}} \neq \mathbf{0}$ entsteht eine **Differentialgleichung (DGL)** im Zustandsraum: $\dot{\mathbf{x}}(t) = \mathbf{f}(t, \mathbf{x}(t), \mathbf{u}(t))$.
- **Semesterbrücke:** Nach Eulers Instabilität (T01) bauen wir eine modulare **S-Function-Architektur** mit **RK4**, **PID** & Anti-Windup sowie Trajektorien in `ScottPlot 5`.

</div>
<div>

![](./Diagramme/Semester_Bruecke_T08.svg)

</div>
</div>

> **Ziel heute:** Kontinuierliche Dynamik sicher beherrschen – vom Zustandsvektor über `RK4` bis zum geregelten 1D-Positioniersystem (`SFunctionSimulation`).

---

![bg](./Illustrationen/Abschnitt_1.jpg)

## 8.1: Zustandsraumdarstellung & Euler-Verfahren (RK1)

Dieser Abschnitt umfasst die folgenden Inhalte:

- Dynamische Systeme als Zustandsentwicklung: $\dot{\mathbf{x}} = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$
- Schrittweise Zerlegung einer DGL 2. Ordnung in zwei gekoppelte DGLs 1. Ordnung
- Expliziter Euler (RK1) als Rückblick auf Termin 01 mit Zahlenprobe
- Impliziter Euler (Euler-Rückwärts) als A-stabile Alternative

---

### Grundidee: Zustand und Änderung statt langer Formel

<div class="columns top">
<div class="two">

Wie entwickelt sich ein System ab dem Zeitpunkt $t$ weiter? Dafür genügt sein **Zustandsvektor** $\mathbf{x}(t)$:

- **Zustand $\mathbf{x}(t)$:** Speichert Energie/Vorgeschichte (Mechanik: Ort $y$, Tempo $v$, $\mathbf{x} = (y,\; v)^\top$).
- **Eingang $\mathbf{u}(t)$:** Äußere Anregung (Kraft, Spannung).
- **Rate $\dot{\mathbf{x}}(t) = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$:** Das Modell liefert $\frac{\mathrm{d}\mathbf{x}}{\mathrm{d}t}$ an den Integrator ($\int \dots \mathrm{d}t$).
- **Ausgang $\mathbf{y}(t)$:** Beobachtbare Messgröße.

</div>
<div class="two">

![](./Diagramme/Zustandsraum.svg)

</div>
</div>

> **Merksatz:** Kennen wir Zustand $\mathbf{x}(t)$ und Eingang $\mathbf{u}(t)$, liegt die gesamte Zukunft des Systems fest.

---

### Schritt für Schritt: DGL 2. Ordnung zerlegen

Feder-Masse-Dämpfer ($m = 1\,\mathrm{kg},\; k = 100\,\mathrm{N/m},\; d$): $m\ddot{y} + d\dot{y} + k y = F(t)$:

<div class="columns top">
<div class="two">

![](./Diagramme/Feder_Masse_Zustandsraum.svg)

</div>
<div class="two">

1. **Zwei Zustände:** Auslenkung $x_1(t) = y(t)$ (Ort) und Tempo $x_2(t) = v(t) = \dot{y}(t)$.
2. **Zwei DGLs 1. Ordnung:**
   $$\dot{x}_1 = x_2$$
   $$\dot{x}_2 = \frac{1}{m}\big(F(t) - d x_2 - k x_1\big)$$
3. **Matrixform-Ausblick:** Für lineare Systeme schreibt man kompakt $\dot{\mathbf{x}} = \mathbf{A}\mathbf{x} + \mathbf{B}F(t)$ ([Anhang A](./Folien_Anhang_A_Euler_Analyse_und_Oszillator.md)).

</div>
</div>

> **Merksatz:** Jede höhere Ableitung wird zu einem eigenen Hilfszustand im Zustandsvektor $\mathbf{x}$.

---

### Expliziter Euler (RK1): Rückblick & Rechenprobe

<div class="columns top">
<div class="two">

Aus **Termin 01** bekannt: Der explizite Euler verlängert die Starttangente $f(t_k, x_k)$ um $h$: $x_{k+1} = x_k + h \cdot f(t_k, x_k)$.

- **Probe** ($\dot{x} = -2x + 4$, Schritt $k = 0$ mit $x_k = 1{,}0$, $h = 0{,}5\,\mathrm{s}$):
  - Startsteigung: $f(t_k, x_k) = -2 \cdot 1{,}0 + 4 = 2{,}0$
  - Folgewert: $x_{k+1} = 1{,}0 + 0{,}5 \cdot 2{,}0 = \mathbf{2{,}0}$ (exakt $x(t_{k+1}) = 1{,}632$)
- **Fehler $|x_{k+1} - x(t_{k+1})|$:** Lokal $\mathcal{O}(h^2)$, global $\mathcal{O}(h)$.

</div>
<div class="two">

![](./Diagramme/Euler_Explizit.svg)

</div>
</div>

> **Grenze:** Wird $h$ zu groß gewählt, schießt die Tangente bei $t_k$ über die exakte Kurve hinaus — das Verfahren wird instabil.

---

### Impliziter Euler (RK1): Am Zielpunkt ablesen

<div class="columns top">
<div class="two">

![](./Diagramme/Euler_Implizit.svg)

</div>
<div class="two">

Statt am Start $t_k$ nutzt das implizite Verfahren die unbekannte Zielsteigung $f(t_{k+1}, x_{k+1})$ ab $x(t_k)$: $x_{k+1} = x_k + h \cdot f(t_{k+1}, x_{k+1})$.

- **Auflösung** ($\dot{x} = -2x + 4$, $x_k = 1{,}0$, $h = 0{,}5\,\mathrm{s}$):
  - $x_{k+1} = 1{,}0 + 0{,}5 \cdot (-2 x_{k+1} + 4) = 3{,}0 - x_{k+1}$
  - $2 x_{k+1} = 3{,}0 \implies x_{k+1} = \mathbf{1{,}5}$ (näher an $x(t_{k+1}) = 1{,}632$)
- **A-Stabilität:** Kippt bei großem $h$ nie um, löst aber Gleichungen ([Anhang A](./Folien_Anhang_A_Euler_Analyse_und_Oszillator.md), [B](./Folien_Anhang_B_SFunction_Framework_und_Schleifen.md)).

</div>
</div>

> **Trade-off:** Explizit ist pro Schritt sofort berechenbar, kippt aber bei großem $h$; implizit ist A-stabil, erfordert aber Gleichungslösung.

---

<!-- _class: activity -->

### Aufgabe: Zustandsraum & einen Euler-Schritt rechnen

Üben Sie die DGL-Zerlegung und beide Euler-Varianten an zwei kompakten Beispielen (ohne Laptop):

| Teilaufgabe | Gegeben | Gesucht |
| :--- | :--- | :--- |
| **1. Zustandsraum** | $m\ddot{y} + d\dot{y} + k y = 0$ ($m=1,\; d=2,\; k=4$) | $\dot{x}_1, \dot{x}_2$ mit $x_1 = y,\; x_2 = \dot{y}$ |
| **2. Expliziter Euler** | Start $(x_{1,0},\; x_{2,0}) = (1{,}0;\; 0)$, Schritt $h = 0{,}2\,\mathrm{s}$ | Zustand $(x_{1,1},\; x_{2,1})$ nach 1 Schritt |
| **3. Impliziter Euler** | Skalare Test-DGL $\dot{x} = -2x$, $x_0 = 1{,}0$, $h = 0{,}5\,\mathrm{s}$ | Aufgelöster Zielwert $x_1$ (vs. explizit) |

1. Überführen Sie die Schwingungsgleichung in zwei gekoppelte DGLs 1. Ordnung für $x_1$ und $x_2$.
2. Berechnen Sie einen expliziten Euler-Schritt ab $(1{,}0;\; 0)$ mit $h = 0{,}2\,\mathrm{s}$.
3. Lösen Sie für $\dot{x} = -2x$ nach dem impliziten Zielwert $x_1$ auf und vergleichen Sie mit dem expliziten Ergebnis.

> **Aufgabe:** Rechnen Sie alle drei Teilaufgaben **3 Minuten** lang im 2er-Team auf Papier!

---

<!-- _class: solution -->

### Auflösung: Zustandsvektor & Schrittwert

1. **Zustandsraum-Zerlegung ($m = 1\,\mathrm{kg},\; d = 2\,\mathrm{N\cdot s/m},\; k = 4\,\mathrm{N/m}$):**
   - Mit $x_1 = y$ und $x_2 = \dot{y}$ folgt direkt:
     $$\dot{x}_1 = x_2, \qquad \dot{x}_2 = -4 x_1 - 2 x_2$$
2. **Expliziter Euler ($h = 0{,}2\,\mathrm{s}$ ab $x_{1,0} = 1{,}0,\; x_{2,0} = 0$):**
   - Ableitungen am Start: $\dot{x}_{1,0} = 0$, $\;\dot{x}_{2,0} = -4 \cdot 1{,}0 - 2 \cdot 0 = -4{,}0$.
   - Neuer Zustand: $x_{1,1} = 1{,}0 + 0{,}2 \cdot 0 = \mathbf{1{,}0\,\mathrm{m}}$, $\quad x_{2,1} = 0 + 0{,}2 \cdot (-4{,}0) = \mathbf{-0{,}8\,\mathrm{m/s}}$.
3. **Impliziter vs. expliziter Euler ($\dot{x} = -2x$, $x_0 = 1{,}0$, $h = 0{,}5\,\mathrm{s}$):**
   - **Explizit:** $x_1 = 1{,}0 + 0{,}5 \cdot (-2 \cdot 1{,}0) = \mathbf{0{,}0}$ (überspringt die Abklingkurve stark).
   - **Implizit:** $x_1 = 1{,}0 + 0{,}5 \cdot (-2 x_1) \implies 2 x_1 = 1{,}0 \implies x_1 = \mathbf{0{,}5}$ (exakt $\mathrm{e}^{-1} \approx 0{,}368$, stabil!).

> **Übergang:** Im 2-Zustands-Schritt oben änderte sich $x_1$ noch nicht, weil wir das alte $x_{2,0}=0$ genutzt haben — lohnt sich ein Update-Reihenfolgetausch?

---

![bg](./Illustrationen/Abschnitt_2.jpg)

## 8.2: Fallstudie Federpendel: Update-Reihenfolge & Euler-Cromer

Dieser Abschnitt umfasst die folgenden Inhalte:

- Fallstudie Federpendel: Warum der explizite Euler im Zeit- und Phasenraum explodiert
- Der eine Zeilentausch: Semi-impliziter Euler (Euler-Cromer) am Federpendel
- Herleitung: Warum $v_{k+1}$ vor $y_{k+1}$ die Energie im Mittel erhält (Phasenraum-Ellipse)

---

### Fallstudie: Warum der explizite Euler beim Pendel versagt

<div class="columns top">
<div class="two">

![](./Diagramme/Pendelsimulation_Vergleich.svg)

</div>
<div class="two">

Federpendel ($m\ddot{y}+ky=0$, $y_0=1\,\mathrm{m}, v_0=0$, $h=0{,}02\,\mathrm{s}$):

- **Analytisch (blau):** Exakte Schwingung mit konstanter Amplitude $\pm 1\,\mathrm{m}$.
- **Explizit (rot):** Tangente schießt über die Kurve hinaus — schaukelt über $\pm 4\,\mathrm{m}$ auf!
- **Implizit (bernstein):** Rückwärts-Tangente dämpft künstlich gegen $0$.
- **Energie-Check:** $E = \frac{1}{2}ky^2 + \frac{1}{2}mv^2$ misst die numerische Drift pro Schritt.

</div>
</div>

> **Kernbeobachtung:** Beim Federpendel summiert sich der Schrittfehler zu einem unphysikalischen Anstieg der Energie $E$ (Wurf-Fallstudie & Tafelbilder in [Anhang A](./Folien_Anhang_A_Euler_Analyse_und_Oszillator.md)).

---

### Der eine Zeilentausch: Explizit vs. Euler-Cromer am Federpendel

Mit Federkonstante $k$, Masse $m$ (`omega0Sq` $= k/m$) und Zeitschritt $h$ entscheidet beim Update von (`y`, `v`) nach (`yNext`, `vNext`) eine einzige Zeile:

<div class="columns top">
<div class="two">

**Expliziter Euler (Forward Euler)**
```csharp
// Zustand (y, v) zum Zeitpunkt k
double yNext = y + h * v;
double vNext = v - h * omega0Sq * y;
```
- Nutzt für `yNext` noch die **alte** Geschwindigkeit `v`.
- Pumpt in jedem Schritt künstliche Energie ins Federpendel.

</div>
<div class="two">

**Semi-Impliziter Euler (Euler-Cromer)**
```csharp
// Erst vNext aktualisieren, dann yNext!
double vNext = v - h * omega0Sq * y;
double yNext = y + h * vNext;
```
- Aktualisiert zuerst `vNext` und nutzt es sofort für `yNext`.
- Hält Schwingungsbahnen im Phasenraum dauerhaft geschlossen!

</div>
</div>

> **Mentales Modell:** Durch `vNext` vor `yNext` bremst die neue Rückstellkraft den Ortsschritt rechtzeitig ab — statt Energie aufzupumpen!

---

### Blick unter die Haube: Energie-Erhaltung & Phasenraum-Ellipse

**Explizit** ($y_{\text{neu}} = y + h v$) ergibt $E_{k+1} = E_k(1 + \omega_0^2 h^2)$ ($\omega_0 = \sqrt{k/m}$, **Spirale**). **Euler-Cromer** ($v_{\text{neu}}$ vor $y_{\text{neu}}$) erhält die Modifikations-Energie $\tilde{E} = \frac{1}{2}ky^2 + \frac{1}{2}mv^2 - \frac{1}{2}hkyv$ (**Ellipse** für $\omega_0 h < 2$).

![](./Diagramme/Euler_Phasenraum_Kontrast.svg)

> **Wichtig:** Kleinere $h$ verlangsamen das Aufschaukeln beim expliziten Euler, verhindern es für $h > 0$ aber **nie** — erst Euler-Cromer schließt die Bahn!

---

<!-- _class: activity -->

### Aufgabe: Euler-Verfahren am Federpendel bewerten

Federpendel mit $m = 1{,}0\,\mathrm{kg}$, $k = 100\,\mathrm{N/m}$ ($\omega_0 = \sqrt{k/m} = 10\,\mathrm{rad/s}$), Start $(y_0 = 1{,}0\,\mathrm{m}, v_0 = 0\,\mathrm{m/s})$, $h = 0{,}05\,\mathrm{s}$ *(Gesamtenergie $E = \frac{1}{2} k y^2 + \frac{1}{2} m v^2$)*:

| Verfahren | Zustandsupdate Schritt $0 \to 1$ | Energie $E_1$ & Ratio $E_1 / E_0$ | Phasenraum-Bahn $(N \to \infty)$ |
| :--- | :---: | :---: | :---: |
| **Expliziter Euler** | $y_1 = \;?,\quad v_1 = \;?$ | $E_1 = \;?,\quad E_1/E_0 = \;?$ | $?$ |
| **Euler-Cromer (semi-implizit)** | $v_1 = \;?,\quad y_1 = \;?$ | — | $?$ |

1. Berechnen Sie für den **expliziten Euler** zuerst $(y_1, v_1)$ sowie $E_0$ und $E_1$ aus der Energieformel, und lesen Sie das Verhältnis $E_1 / E_0$ ab.
2. Warum divergiert der explizite Euler selbst bei einer sehr kleinen Schrittweite $h = 0{,}001\,\mathrm{s}$?
3. Berechnen Sie $(v_1, y_1)$ für **Euler-Cromer** und beschreiben Sie seine Bahn im Phasenraum.

> **Aufgabe:** Rechnen und diskutieren Sie die drei Punkte **3–4 Minuten** lang zu zweit (ohne Laptop)!

---

<!-- _class: solution -->

### Auflösung: Energiezuwachs & Euler-Cromer

1. **Expliziter Euler ($h = 0{,}05\,\mathrm{s}$, $\omega_0^2 = k/m = 100\,\mathrm{s}^{-2}$):**
   - $y_1 = 1{,}0 + 0{,}05 \cdot 0 = 1{,}0\,\mathrm{m}$, $\quad v_1 = 0 - 0{,}05 \cdot 100 \cdot 1{,}0 = -5{,}0\,\mathrm{m/s}$.
   - Energien: $E_0 = \frac{1}{2}\cdot 100\cdot 1{,}0^2 = \mathbf{50{,}0\,\mathrm{J}}$, $E_1 = 50 + \frac{1}{2}\cdot 1{,}0\cdot(-5)^2 = \mathbf{62{,}5\,\mathrm{J}} \implies E_1 / E_0 = \mathbf{1{,}25} = 1 + \omega_0^2 h^2$ (**+25 %**!).
2. **Warum selbst $h = 0{,}001\,\mathrm{s}$ versagt:**
   - Da $(1 + \omega_0^2 h^2) > 1$ für **jedes** $h > 0$ gilt, wächst $E_N = E_0 (1 + \omega_0^2 h^2)^N$ exponentiell — feinere $h$ verschieben die Spirale nur nach hinten.
3. **Semi-impliziter Euler (Euler-Cromer):**
   - Erst $v_1 = 0 - 0{,}05 \cdot 100 \cdot 1{,}0 = -5{,}0\,\mathrm{m/s}$, dann $y_1 = 1{,}0 + 0{,}05 \cdot (-5{,}0) = \mathbf{0{,}75\,\mathrm{m}}$.
   - Die diskrete Bahn schließt sich auf einer flächenerhaltenden Ellipse (mathematischer Nachweis in [Anhang A](./Folien_Anhang_A_Euler_Analyse_und_Oszillator.md)).

> **Übergang:** Für reale mechatronische Systeme brauchen wir eine modulare Block-Architektur und höhere Integrationsordnungen (`RK4`).

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## 8.3: S-Function-Architektur & Algebraische Schleifen

Dieser Abschnitt umfasst die folgenden Inhalte:

- Das S-Function-Prinzip nach Simulink: Modell strikt vom Solver trennen
- Bausteine & Signal-Wiring: `GainBlock`, `IntegrateBlock` und `Model` (`AddBlock` / `AddConnection`)
- Ablauf im Zeitschritt: Topologische Auswertungsreihenfolge vor der Integration
- Algebraische Schleifen (direkter Durchgriff $D \neq 0$) vs. Integrator-Rückkopplung (Laplace-Integrator $1/s$)

---

### Warum S-Functions? Modell und Solver entkoppeln

<div class="columns top">
<div class="two">

- **Baukasten (Matrix Laboratory (MATLAB)/Simulink):** `ConstantBlock` ($u$), `GainBlock` ($D$), `IntegrateBlock` ($x$, $1/s$), `RecordBlock` ($y$), `SumBlock`
- **Solver:** `EulerExplicitSolver`, `HeunSolver`, `RungeKutta4Solver`
- **Übung (`ISFunction`, [Anhang B](./Folien_Anhang_B_SFunction_Framework_und_Schleifen.md)):**
```csharp
public interface ISFunction {
    int StateDimension { get; }
    double[] ComputeDerivatives(double t, double[] x, double[] u);
}
```

</div>
<div class="two">

![](./Diagramme/SFunction_Model.svg)

</div>
</div>

> **Architektur-Ziel:** Das Modell formuliert nur `InitializeStates`, `CalculateOutputs` und `CalculateDerivatives` — allein der Solver integriert über die Zeit!

---

### Konkreter Block mit Durchgriff: `GainBlock` (`DirectFeedThrough = true`)

Die Basisklasse `Block` stellt `Inputs`, `Outputs` und `ContinuousStates` bereit; der `bool`-Parameter in `InputDeclaration("U", true/false)` setzt das `DirectFeedThrough`-Flag:

<div class="columns top">
<div class="three">

```csharp
public class GainBlock : Block {
    public double Factor;
    public GainBlock(string name, double factor)
        : base(name) {
        Factor = factor;
        Inputs.Add(new InputDeclaration("U", true));
        Outputs.Add(new OutputDeclaration("Y"));
    }
    public override void CalculateOutputs(double time,
        double[] cStates, double[] inputs,
        double[] outputs)
        => outputs[0] = Factor * inputs[0];
}
```

</div>
<div class="two">

- **`GainBlock` (`Block`):** `name`, `factor` $\to$ `Factor`; registriert `Inputs` (`InputDeclaration`) & `Outputs` (`OutputDeclaration`).
- **Durchgriff (`DirectFeedThrough = true`):** `CalculateOutputs` skaliert `inputs[0]` mit `Factor` direkt nach `outputs[0]` (ohne `time`, `cStates`) — `GainBlock` speichert keinen Zustand.

</div>
</div>

> **Direkter Durchgriff:** `InputDeclaration(..., true)` koppelt `"Y"` sofort an `"U"` (flach in `ISFunction`: [Anhang C](./Folien_Anhang_C_RK4_Stabilitaet_und_Reglerdetails.md)).

---

### Konkreter Block ohne Durchgriff: `IntegrateBlock` (`DirectFeedThrough = false`)

<div class="columns top">
<div class="two">

- **Aufbau (`IntegrateBlock` : `Block`):** `name`, `startValue` (`StartValue`); `ContinuousStates` (`StateDeclaration`), `Inputs` (`InputDeclaration`), `Outputs` (`OutputDeclaration`).
- **Ablauf:** `InitializeStates` (`cStates[0] = StartValue`), `CalculateDerivatives` (`time`, `inputs[0]` $\to$ `derivatives[0]`), `CalculateOutputs` (`cStates[0]` $\to$ `outputs[0]`).

</div>
<div class="two">

```csharp
public class IntegrateBlock : Block {
    public double StartValue;
    public IntegrateBlock(string name, double startValue)
        : base(name) {
        StartValue = startValue;
        ContinuousStates.Add(new StateDeclaration("X"));
        Inputs.Add(new InputDeclaration("U", false));
        Outputs.Add(new OutputDeclaration("Y"));
    }
    public override void InitializeStates(double[] cStates)
        => cStates[0] = StartValue;
    public override void CalculateDerivatives(
        double time, double[] cStates,
        double[] inputs, double[] derivatives)
        => derivatives[0] = inputs[0];
    public override void CalculateOutputs(double time, double[] cStates,
        double[] inputs, double[] outputs) => outputs[0] = cStates[0];
}
```

</div>
</div>

> **Schleifenbrecher:** Nur `IntegrateBlock` (`DirectFeedThrough = false`) entkoppelt `CalculateOutputs` von `inputs` und bricht Rückkopplungen auf!

---

### Signal-Wiring im `Model`: `AddBlock` und `AddConnection`

<div class="columns top">
<div class="three">

```csharp
// 1. Bausteine anlegen & registrieren
Model model = new Model();
var u = new ConstantBlock("U", 1.0);
var k = new GainBlock("K", 2.0);
var x = new IntegrateBlock("X", 0.0);
var y = new RecordBlock("Y");

model.AddBlock(u);
model.AddBlock(k);
model.AddBlock(x);
model.AddBlock(y);

// 2. Ports gerichtet verdrahten
model.AddConnection(u, 0, k, 0);
model.AddConnection(k, 0, x, 0);
model.AddConnection(x, 0, y, 0);
```

</div>
<div class="two">

- **`Model` (`model`):** Verwaltet Bausteine und gerichtete Signal-Kanten vor dem Start.
- **`AddBlock(...)`:** Registriert `ConstantBlock` (`u`), `GainBlock` (`k`), `IntegrateBlock` (`x`) und `RecordBlock` (`y`).
- **`AddConnection(...)`:** Verdrahtet Ausgangsport `0` des Quellblocks mit Eingangsport `0` des Zielblocks (`u` $\to$ `k` $\to$ `x` $\to$ `y`).

</div>
</div>

> **Graph-Aufbau:** Erst alle Blöcke per `AddBlock` registrieren, dann jede Signalverbindung gerichtet über `AddConnection` knüpfen.

---

### Ablauf im Zeitschritt: Vom Start bis zum nächsten Zustand

<div class="columns top">
<div class="two">

![](./Diagramme/Simulationsschleife_Explizit.svg)

</div>
<div class="two">

1. **Start ($t = 0$):** `InitializeStates` lädt den Startzustand $x_0$ in alle Speicherblöcke.
2. **Topologische Ordnung:** `CalculateOutputs` wertet Blöcke erst dann aus, sobald alle Eingänge bereitstehen.
3. **Schleife ($t \le t_{\max}$):** `CalculateDerivatives(t)` liefert $\mathrm{d}x/\mathrm{d}t$; `Solver.Step(h)` bildet $x_{k+1} = x_k + h\dot{x}$ (RK4: 4 Stufen), $t \mathrel{+}= h$.
4. **Alarm:** Stockt die Auswertungsreihe vor $t_{\max}$, liegt eine **algebraische Schleife** vor!

</div>
</div>

> **Merke:** Jeder Block muss zuerst seine Eingänge kennen, bevor sein Ausgang berechnet werden kann — außer er speichert einen Zustand!

---

### Algebraische Schleife vs. Integrator-Rückkopplung

<div class="columns top">
<div class="three">

Wann lässt sich ein gekoppeltes Blockdiagramm Schritt für Schritt auflösen und wann entsteht eine Schleife?

- **1. Zulässig (Mit Integrator $1/s$):** Ein `IntegrateBlock` hängt am Ausgang nur vom gespeicherten Zustand $x$ ab ($D = 0$, `DirectFeedThrough = false`), nicht vom aktuellen Eingang (`k` mit $\mathrm{d}x/\mathrm{d}t = f(x, u)$) — explizit lösbar!
- **2. Algebraische Schleife ($D \neq 0$):** Koppeln rein direkte Blöcke ($k_1, k_2$, `DirectFeedThrough = true`) ohne Speicher im Kreis, entsteht im selben Zeitschritt die implizite Gleichung $y = g(y, u)$.
- **Diagnose & Lösung ([Anhang B](./Folien_Anhang_B_SFunction_Framework_und_Schleifen.md)):** Vor Simulationsstart markiert MSAGL Zykluskanten rot; Detailbeispiele und Loop-Solver stehen in Anhang B.

</div>
<div>

![](./Diagramme/Mini_Algebraic_Loop_Mechanik.svg)

</div>
</div>

> **Faustregel:** Jede geschlossene Signal-Schleife **ohne** mindestens einen Integrator ($1/s$) im Kreis bildet eine algebraische Schleife!

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## 8.4: Höhere Verfahren: Heun (RK2), RK4 & Schrittweitenwahl

Dieser Abschnitt umfasst die folgenden Inhalte:

- Schritt 1: Prädiktor-Korrektor-Idee von Heun (RK2, Fehlerordnung $\mathcal{O}(h^2)$)
- Schritt 2: Klassisches Runge-Kutta 4. Ordnung (RK4, $\mathcal{O}(h^4)$) & Puffer `xTemp`
- Praxis-Faustregel für Schrittweite $h$, Zeitkonstanten und steife Systeme

---

### Schritt 1: Heun (RK2) — Rückbrücke zu T01 & Rechenprobe

<div class="columns top">
<div class="two">

Wie in **T01** (`StepHeun`): Euler nutzt nur $\mathbf{k}_1$ — **Heun (RK2)** mittelt zwei Steigungen:

1. **Prädiktor:** $\tilde{\mathbf{x}}_1 = \mathbf{x}_k + h\mathbf{k}_1$ ($\mathbf{k}_1 = \mathbf{f}(t_k, \mathbf{x}_k)$)
2. **Endsteigung:** $\mathbf{k}_2 = \mathbf{f}(t_{k+1}, \tilde{\mathbf{x}}_1)$
3. **Korrektor:** $\mathbf{x}_{k+1} = \mathbf{x}_k + \frac{h}{2}(\mathbf{k}_1 + \mathbf{k}_2)$

- **Probe ($\dot{x}=-2x+4,\; x_k=1,\; h=0{,}5$):** $k_1=2 \to \tilde{x}_1=2{,}0 \to k_2=0 \implies x_{k+1}=\mathbf{1{,}5}$ (exakt $1{,}632$).
- **Vorteil:** Zwei explizite Steigungen ohne Gleichungslöser.

</div>
<div class="two">

![](./Diagramme/Heun_Verfahren_Geometrie.svg)

</div>
</div>

> **Fehlerordnung $\mathcal{O}(h^2)$:** Eine Halbierung der Schrittweite ($h \to h/2$) senkt den globalen Fehler beim Heun-Verfahren um Faktor **$4$**.

---

### Schritt 2: Klassisches RK4 — Vier Steigungen ($1:2:2:1$)

<div class="columns top">
<div class="two">

![](./Diagramme/RK4_Vier_Steigungen.svg)

</div>
<div class="two">

**RK4** tastet $[t_k, t_k + h]$ viermal ab und mittelt per Simpson ($1:2:2:1$):

$$\mathbf{k}_1 = \mathbf{f}(t_k, \mathbf{x}_k), \quad \mathbf{k}_2 = \mathbf{f}\!\left(t_k + \tfrac{h}{2}, \mathbf{x}_k + \tfrac{h}{2}\mathbf{k}_1\right)$$
$$\mathbf{k}_3 = \mathbf{f}\!\left(t_k + \tfrac{h}{2}, \mathbf{x}_k + \tfrac{h}{2}\mathbf{k}_2\right), \quad \mathbf{k}_4 = \mathbf{f}(t_k + h, \mathbf{x}_k + h\mathbf{k}_3)$$
- **Update:** $\mathbf{x}_{k+1} = \mathbf{x}_k + \frac{h}{6}\left(\mathbf{k}_1 + 2\mathbf{k}_2 + 2\mathbf{k}_3 + \mathbf{k}_4\right)$
- **Ordnung:** Lokal $\mathcal{O}(h^5)$, global **$\mathcal{O}(h^4)$** — $h \to h/2$: Euler $\div\,2$, Heun $\div\,4$, **RK4 $\div\,16$** ([Anhang C](./Folien_Anhang_C_RK4_Stabilitaet_und_Reglerdetails.md)).

</div>
</div>

> **Vorgriff auf den Code:** Alle Zwischenstufen $\mathbf{k}_1\dots\mathbf{k}_4$ müssen stets vom unveränderten Startzustand $\mathbf{x}_k$ ausgehen!

---

### Praxis-Faustregel: Schrittweite $h$ und steife Systeme

Wie wählt man die Schrittweite $h$ in der Praxis — ohne komplexe Eigenwerte auszurechnen?

<div class="columns top">
<div class="two">

1. **Genauigkeit ($h \to h/2$):** Euler $\div\,2$, Heun $\div\,4$, **RK4 $\div\,16$** ($\mathcal{O}(h^4)$).
2. **Dynamik ($T_{\min}$):** **$10$–$20$ Schritte** pro kürzester Zeitkonstante ($h \le T_{\min}/10$).
3. **Steifigkeit ($T_{\min} \ll T_{\max}$):** Erzwingt $T_{\min}$ winzige Schritte, braucht es einen **impliziten** Solver.

</div>
<div class="three">

| Kriterium | Richtwert | Solver-Wahl |
| :--- | :--- | :--- |
| **Genauigkeit** | $h/2 \implies \div\,16$ | **RK4** ($10\times$ größeres $h$) |
| **Dynamik** | $h \le T_{\min}/10$ | **RK4** (Euler kippt) |
| **Steifigkeit** | $T_{\max}/T_{\min} > 100$ | **Implizit** (A-stabil) |

- **Praxis-Check:** Starte mit $h = T_{\min}/10$, halbiere auf $h/2$ — ändert sich die Kurve kaum, ist $h$ sicher!

</div>
</div>

> **Faustregel:** Richte $h$ stets nach der **schnellsten** Zeitkonstante $T_{\min}$ ($h \le T_{\min}/10$) — bei starker Steifigkeit wähle einen **impliziten** Solver (Stabilitätsgebiete $\mathcal{S}$ in [Anhang C](./Folien_Anhang_C_RK4_Stabilitaet_und_Reglerdetails.md)).

---

<!-- _class: activity -->

### Frage: Schrittweite, Konvergenzordnung & Steifigkeit

Wenden Sie $\mathcal{O}(h^p)$ und die Faustregel ($10$–$20$ Schritte pro $T_{\min}$) auf drei Fälle an:

| Szenario | Gegeben | Gesucht |
| :--- | :--- | :--- |
| **1. Genauigkeits-Skalierung** | RK4-Fehler bei $h = 0{,}1\,\mathrm{s}$: $1{,}6 \cdot 10^{-3}$ | Erwarteter Fehler bei $h = 0{,}05\,\mathrm{s}$ |
| **2. Federpendel** | Schwingungsperiode $T_0 \approx 0{,}63\,\mathrm{s}$ ($\omega_0 = 10\,\mathrm{rad/s}$) | Praxisgerechte Schrittweite $h$ |
| **3. Steifes System** | $T_{\min} = 0{,}1\,\mathrm{ms}$, $T_{\max} = 2\,\mathrm{s}$ | Warum wird RK4 ineffizient? |

1. Wie stark sinkt der Fehler bei Halbierung der Schrittweite ($h = 0{,}1\,\mathrm{s} \to 0{,}05\,\mathrm{s}$) unter RK4?
2. Welche Schrittweite $h$ wählen Sie nach der Faustregel für das Federpendel?
3. Warum erfordert Szenario 3 einen **impliziten** Solver?

> **Aufgabe:** Diskutieren Sie alle drei Fragen **3 Minuten** lang im 2er-Team!

---

<!-- _class: solution -->

### Auflösung: Schrittweitenwahl & Steifigkeits-Diagnose

Vergleich der Schrittweiten-Strategie und Solver-Auswahl für alle drei Szenarien:

| Szenario | Ergebnis | Begründung |
| :--- | :--- | :--- |
| **1. Genauigkeit (RK4)** | $\mathbf{1{,}0 \cdot 10^{-4}}$ | Halbierung $h \to h/2$ senkt Fehler bei $\mathcal{O}(h^4)$ um Faktor $2^4 = \mathbf{16}$ |
| **2. Federpendel** | **$h \approx 0{,}03\text{–}0{,}05\,\mathrm{s}$** | $T_0 / 15 \approx 0{,}042\,\mathrm{s}$ tastet jede Schwingung sauber ab (Euler kippt) |
| **3. Steifes System** | **$20\,000+$ Schritte** | Explizites RK4 bleibt an $T_{\min} = 0{,}1\,\mathrm{ms}$ gebunden; implizit löst $h$ von $T_{\min}$ |

- **Solver-Wahl:** Normalfall: **RK4** ($h \le T_{\min}/10$); extreme Steifigkeit ($T_{\min} \ll T_{\max}$): **A-stabiler impliziter** Solver.
- **Konvergenz-Test:** Ein Vergleichslauf mit $h/2$ sichert die numerische Genauigkeit empirisch ab.

> **Steifigkeit (Stiffness):** Liegen schnelle und langsame Zeitkonstanten weit auseinander, diktiert stets die schnellste Zeitkonstante $T_{\min}$ den expliziten Zeitschritt!

---

### Der Code zu RK4: Warum `xTemp` unverzichtbar ist

`RungeKutta4Solver.Step` integriert `system` (`ISFunction`, `n`) ab `t, x, u, h` (`hHalf`, `hSixth`) nach `xNext`:

```csharp
public static double[] Step(ISFunction system, double t, double[] x, double[] u, double h) {
    int n = system.StateDimension;
    double hHalf = h * 0.5;
    double hSixth = h / 6.0;
    double[] xTemp = new double[n];
    double[] xNext = new double[n];
    double[] k1 = system.ComputeDerivatives(t, x, u);
    for (int i = 0; i < n; i++) xTemp[i] = x[i] + hHalf * k1[i];
    double[] k2 = system.ComputeDerivatives(t + hHalf, xTemp, u);
    for (int i = 0; i < n; i++) xTemp[i] = x[i] + hHalf * k2[i];
    double[] k3 = system.ComputeDerivatives(t + hHalf, xTemp, u);
    for (int i = 0; i < n; i++) xTemp[i] = x[i] + h * k3[i];
    double[] k4 = system.ComputeDerivatives(t + h, xTemp, u);
    for (int i = 0; i < n; i++) xNext[i] = x[i] + hSixth * (k1[i] + 2.0 * k2[i] + 2.0 * k3[i] + k4[i]);
    return xNext;
}
```

> **Ohne `xTemp`:** Überschriebe man `x`, läsen `k2`..`k4` falsche Startwerte — $\mathcal{O}(h^4)$ bricht ein!

---

![bg](./Illustrationen/Abschnitt_5.jpg)

## 8.5: Leitbeispiel: 1D-Positioniersystem (Schlitten) & Anti-Windup

Dieser Abschnitt umfasst die folgenden Inhalte:

- Physikalisches Modell: 1D-Masse-Dämpfer-Schlitten ($m\ddot{x} + d\dot{x} = u$) im Zustandsraum
- Geschlossener PID-Regelkreis, Stellkraftbegrenzung ($|u| \le u_{\max}$) und Integrator-Windup
- Anti-Windup Clamping (`e * uRaw > 0`) und C#-Umsetzung

---

### Physikalisches Modell: 1D-Positioniersystem im Zustandsraum

Schlitten ($m = 1{,}0\,\mathrm{kg}$, $d = 2{,}0\,\mathrm{N\cdot s/m}$, $u_{\max} = 3{,}0\,\mathrm{N}$, Rohstellkraft $u_{\text{raw}}$, $u = \operatorname{clamp}(u_{\text{raw}}, \pm u_{\max})$): $m\ddot{x} + d\dot{x} = u$, $\mathrm{d}x_1/\mathrm{d}t = x_2$, $\mathrm{d}x_2/\mathrm{d}t = (u - d x_2)/m$:

![](./Diagramme/Linearschlitten_Modell.svg)

> **Modell-Brücke:** Zwei Streckenzustände $(x_1, x_2) = (x, v)$ mit $\dot{x}_1 = x_2$ und $\dot{x}_2 = (u - d x_2)/m$ — kombiniert mit dem PID-Integrator $x_I$ ergibt sich ein 3-Zustands-System!

---

### Regelkreis, Windup & Anti-Windup Clamping in C#

Sollwert $w$, Fehler $e = w - x$, $\dot{e} = -v$ (`eDot`), $K_p, K_i, K_d$: Bei $u = \operatorname{clamp}(u_{\text{raw}}, \pm u_{\max})$ droht Windup:

<div class="columns top">
<div class="two">

![](./Diagramme/Blockschaltbild_Linearschlitten.svg)

</div>
<div class="two">

$$\dot{x}_I = 0 \;\text{ bei }\; |u_{\text{raw}}| \ge u_{\max} \land e \cdot u_{\text{raw}} > 0 \quad (\text{sonst } e)$$

```csharp
// PidController (1D-Linearschlitten)
double uRaw = Kp * e + Ki * xi + Kd * eDot;
double u = Math.Clamp(uRaw, UMin, UMax);
bool isSaturated = (uRaw > UMax) || (uRaw < UMin);
double dxi_dt = (AntiWindupEnabled && isSaturated
    && (e * uRaw) > 0.0) ? 0.0 : e;
```
- `uRaw` ($K_p, K_i, K_d, x_I, \dot{e}$), `u` (`[UMin, UMax]`), `dxi_dt` bei `AntiWindupEnabled` ($e \cdot u_{\text{raw}} > 0$) einfrieren (**+42,0 %** $\to$ **+7,6 %**)!
- **Freigabe:** Bei $e \cdot u_{\text{raw}} < 0$ sofort wieder integrieren.

</div>
</div>

> **Kernregel:** Integrator bei Sättigung ($e \cdot u_{\text{raw}} > 0$) einfrieren — sonst sofort freigeben!

---

<!-- _class: activity -->

### Frage: Code-Defense-Check zu Anti-Windup & Linearschlitten

Beim Live-Showcase zu Beginn von Termin 09 prüfen wir Sättigung, Clamping und das geregelte 1D-Positioniersystem:

1. **Warum reicht `if (isSaturated) dxi_dt = 0;` NICHT aus?**  
   Was passiert am Linearschlitten, wenn der Integrator auch bei Vorzeichenwechsel ($e \cdot u_{\text{raw}} < 0$) blockiert bleibt?
2. **Live-Stresstest am Beamer (`AntiWindupEnabled = false`):**  
   Wie erwarten Sie den Unterschied im Verlauf von $x_I(t)$ und $x(t)$ mit vs. ohne Clamping beim Sollwertsprung $w = 1{,}0\,\mathrm{m}$?

*(Brückenhinweis zur Laborvorlage `SFunctionSimulation`: Warum besitzt der geregelte Linearschlitten genau **3** kontinuierliche Zustände $(x, v, x_I)$?)*

> **Aufgabe:** Diskutieren Sie beide Fragen und den Brückenhinweis **3 Minuten** lang im 2er-Team!

---

<!-- _class: solution -->

### Auflösung: Anti-Windup-Wirkung am Linearschlitten

<div class="columns top">
<div class="two">

1. **Vorzeichen (`e * uRaw > 0`):** Nur bei $e \cdot u_{\text{raw}} > 0$ blockieren; bei $e \cdot u_{\text{raw}} < 0$ sofort freigeben — sonst klebt die Stellkraft und der Schlitten verfehlt den Sollwert $w$!
2. **Vergleichsplot ($u_{\max} = 3{,}0\,\mathrm{N}$):** Ohne Clamping wächst $x_I$ auf **$0{,}68\,\mathrm{m\cdot s}$** (**+42,0 %**); mit Clamping bleibt $x_I \le \mathbf{0{,}10\,\mathrm{m\cdot s}}$ bei **+7,6 %**.
3. **3 Zustände:** Position $x$, Geschwindigkeit $v$ der Strecke plus PID-Integrator $x_I$ (optionales 4-Zustands-Motormodell in [Anhang C](./Folien_Anhang_C_RK4_Stabilitaet_und_Reglerdetails.md)).

</div>
<div class="two">

![](./Diagramme/AntiWindup_Schlitten_Vergleich.svg)

</div>
</div>

> **Praxistransfer (`PidController`):** `AntiWindupEnabled` hält den Integrator beim Beschleunigen sauber in Schach (`+42,0 %` $\to$ `+7,6 %`).

---

<!-- _class: summary -->

# Zusammenfassung Kapitel 8

- **Zustandsraum & Euler (RK1):** Höhere DGLs $\to$ DGLs 1. Ordnung ($\dot{\mathbf{x}} = \mathbf{f}$); explizit $\mathcal{O}(h)$, implizit A-stabil.
- **Update-Reihenfolge (Euler-Cromer):** Expliziter Euler pumpt Oszillatoren auf ($1 + \omega_0^2 h^2$); das Vorziehen von $v_{k+1}$ (Euler-Cromer) erhält geschlossene Bahnen ([Anhang A](./Folien_Anhang_A_Euler_Analyse_und_Oszillator.md)).
- **S-Functions & Schleifen:** `Model` & `Block` trennen Struktur vom `Solver`; Zyklen ohne $1/s$ bilden Schleifen ($D \neq 0$).
- **Heun & RK4:** $\mathcal{O}(h^2)$ / $\mathcal{O}(h^4)$ ($h/2 \implies \div\,4$ bzw. $\div\,16$); Faustregel $h \le T_{\min}/10$, implizit bei Steifigkeit ($T_{\min} \ll T_{\max}$).
- **Anti-Windup (1D-Linearschlitten):** Clamping friert Integrator nur bei $|u_{\text{raw}}| \ge u_{\max} \land e \cdot u_{\text{raw}} > 0$ ein (`+42,0 %` $\to$ `+7,6 %`).

> **Kernbotschaft:** Wähle Integrator und Schrittweite stets passend zur schnellsten Zeitkonstante $T_{\min}$ — und sichere jeden begrenzten PID-Regelkreis mit Anti-Windup ab!

---

<!-- _class: appendix -->

### Vertiefung im Selbststudium: Anhänge A–C

<div class="columns top">
<div>

Für wen lohnt sich welcher optionale Vertiefungs-Anhang?

- **[Anhang A: Euler & Oszillator](./Folien_Anhang_A_Euler_Analyse_und_Oszillator.md)** — Wurf-Tafelbilder, Zustandsraum-Matrizen ($\mathbf{A}$–$\mathbf{D}$) & Symplektizität ($\det(\mathbf{J}) \equiv 1$).
- **[Anhang B: S-Functions & Schleifen](./Folien_Anhang_B_SFunction_Framework_und_Schleifen.md)** — Volle `Block`-Klasse, Diode, *Added Mass*, Zyklussuche & Loop-Solver.
- **[Anhang C: RK4 & Reglerdetails](./Folien_Anhang_C_RK4_Stabilitaet_und_Reglerdetails.md)** — Butcher-Tableaus, Konvergenz, Dahlquist $R(z)$ & `Block` $\leftrightarrow$ `ISFunction`.

</div>
<div>

![](./Diagramme/Anhang_Uebersicht_T08.svg)

</div>
</div>

> **Prüfungshinweis:** Alle Pflichtinhalte für Laborübung 08 & **Quiz 04** stehen im Hauptfoliensatz; Anhänge A–C vertiefen optional.

---

<!-- _class: outlook -->

### Ausblick: Von stetigen Zeitschritten zu diskreten Ereignissen (Termin 09)

Mit S-Functions, RK4 und PID-Regelung simulieren wir nun beliebige **kontinuierliche Systeme** im festen Zeittakt $h$ – wann stößt dieses Zeitraster an Effizienzgrenzen?

- **Leerlauf-Problem:** In Produktionslinien oder Logistiknetzen geschieht oft minutenlang nichts, bis zu einem exakten Zeitpunkt $t$ ein Auftrag eintrifft oder eine Maschine ausfällt.
- **Nächster Schritt (Termin 09):** Wir springen per Ereignis-Warteschlange (`PriorityQueue`) direkt von Event zu Event (**Discrete Event Simulation (DES)**) statt jeden Zeitschritt abzutasten.
- **Monte-Carlo-Skalierung:** Unabhängige Simulationsläufe mit reproduzierbaren Zufalls-Seeds parallel auf alle Prozessorkerne verteilen.

```csharp
// T08 Kontinuierlich (heute):    x = RungeKutta4Solver.Step(system, t, x, u, dt); // Fester Zeitschritt dt
// T09 Ereignisdiskret (nächste): t = eventQueue.Dequeue().Time; // Sprung zum nächsten Ereignis
```

> **Nächste Woche (T09):** Ereignisbasierte Simulation mit `PriorityQueue` für Produktions- & Logistiksysteme sowie parallele Monte-Carlo-Szenarien!

---

<!-- _class: homework -->

### Hausübung Termin 08: DGL-Solver, S-Functions & Anti-Windup

**Stufe 1 (`SFunctionSimulation.sln`):** `EulerExplicitSolver.Step`, `PidController`, `dotnet test` ([Aufgabenblatt 08](../Uebung/Aufgabenblatt.md)) $\to$ **Stufe 2:**

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: Linearschlitten & Lastprofil (Industrie)
- **Verfahrensvergleich:** `Euler (RK1)`, `Heun (RK2)` & `RK4`
- **Streckenmodell:** Position $x$, Tempo $v$, Integrator $x_i$ ($m\ddot{x} + d\dot{x} = u$)
- **Lastprofil:** Sollwertsprünge & Störkraft ($\pm u_{\max}$)
- **Validierung:** Konvergenzordnung $p \in \{1,2,4\}$ & `dotnet test`

</div>
<div class="two">

#### Stufe 2 – Track B: 1D-Drohnen-Regelung (Game)
- **Flugdynamik:** 1D-Vertikaldynamik ($m\ddot{z} = F_{\text{Schub}} - m g - d\dot{z}$)
- **Aktorgrenzen:** Schubbegrenzung $F_{\text{Schub}} \in [0, F_{\max}]$
- **Höhen-PID:** Sollhöhe halten mit Anti-Windup Clamping
- **Windböe:** Störkraft vor Touchdown ausregeln

</div>
</div>

> **Fahrplan & Code-Defense:** **Quiz 04** in **T10** · **Abgabe & Showcase** in **T09** (Anti-Windup, $e \cdot u_{\text{raw}} < 0$, RK4, `dotnet test`).
