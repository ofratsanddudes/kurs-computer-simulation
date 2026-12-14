---
marp: true
theme: fhooe
header: 'Kapitel 10: Hybride Dynamische Modelle'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 10: Hybride Dynamische Modelle

Dieses Kapitel umfasst die folgenden Abschnitte:

- 10.1: Hybride Systeme & Leitbeispiel Bouncing Ball
- 10.2: Zero-Crossing-Detektion & Bisektions-Algorithmus
- 10.3: Hybride Taktkopplung & Abtastzeiten
- 10.4: Synthese: Co-Simulation, VIBN & Architektur-Gesamtbild

---

<!-- _class: showcase -->

### Live-Showcase & Code-Defense: Termin 09

Zu Terminbeginn **Moodle-Quiz 4 (15 Min., Kap. 08–09)**, danach Präsentation der Hausübung aus Termin 09 (**Stufe 1** + **Stufe 2**, [Aufgabenblatt 09](../../09_Diskrete_Systeme_DES/Uebung/Aufgabenblatt.md)):

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: Lackierstraße M/M/c (Industrie)
- Automobil-Lackierstraße mit 3 Kabinen
- Puffer mit Blocking ($K = 25$) & Abweisung
- Prioritätswarteschlange (Express vs. Standard)
- Numerische Verifikation via Little's Gesetz
- *Code-Defense:* Zeitintegral & 95-%-Konfidenz

</div>
<div class="two">

#### Stufe 2 – Track B: Theme Park Queue (Game)
- Achterbahn-Warteschlangen-Rush
- Stochastische Peaks & Zwischenankünfte
- VIP-Fastpass mit `PriorityQueue`
- Interaktives Dashboard gegen Queue-Kollaps
- *Code-Defense:* Stochastische Kausalität & Seeds

</div>
</div>

> **Code-Defense (Säule 2b, 20 %):** Live-Demo am Beamer. Fokus: Little's Gesetz ($\bar{L} = \lambda_{\text{eff}}\bar{W}$), Pufferüberlauf und Monte-Carlo-Konfidenzintervalle.

---

<!-- _class: recap -->

### Kontext & Einordnung: Synthese zu gekoppelten cyber-physischen Systemen

<div class="columns top">
<div class="three">

**T08** (ODE) und **T09** (DES) trennten Kontinuum und Ereignis:

- **Warum T08 oder T09 allein nicht reichen:** Eine Presse folgt **DGLn (T08)**, trifft aber auf **harte Anschläge und SPS-Takte (T09)**.
- **Engpass:** Ein fester RK4-Schritt $\Delta t$ überspringt den Aufprall (**Tunneling-Fehler**).
- **Heute (4. Modellart: Hybrid):** ODE + Ereignisse via **Zero-Crossing-Bisektion** & Taktkopplung.

</div>
<div class="two">

![](./Diagramme/Semester_Bruecke_T10.svg)

</div>
</div>

> **Ziel heute:** Hybride Systeme mit exakter Nullstellen-Bisektion, deterministischer Taktkopplung und sauberer Trennung von Physik und UI meistern — als direktes Fundament für die 10. Hausübung, die Virtuelle Inbetriebnahme (VIBN) und den abschließenden Epilog in Kapitel 11.

---

![bg](./Illustrationen/Abschnitt_1.jpg)

## 10.1: Hybride Systeme & Leitbeispiel Bouncing Ball

Dieser Abschnitt umfasst die folgenden Inhalte:

- Abgrenzung: Kontinuierlich, Diskret und Hybrid
- Leitbeispiel Bouncing Ball: Freiflugphase und Aufprallgesetz
- Warum der naive Festschritt versagt (Tunneling & Energieverlust)
- Hybrider Automat: Zustände, Guards und diskrete Resets

---

### Abgrenzung: Kontinuierlich, Diskret und Hybrid

Reale mechatronische Systeme vereinen stetige Physik mit sprunghafter Steuerungslogik:

<div class="columns">
<div class="three">

- **Kontinuierlich (T08):** Der stetige Zustand $\mathbf{x}_c(t)$ ändert sich glatt mit Rate $\dot{\mathbf{x}}_c = \mathbf{f}(\mathbf{x}_c)$ (z. B. Feder-Masse-Dämpfer).
- **Diskret (T09):** Der diskrete Zustand $\mathbf{x}_d(t)$ springt per Übergangsfunktion $\mathbf{x}^+ = \mathbf{h}(\mathbf{x}^-)$ von vor ($\mathbf{x}^-$) auf nach ($\mathbf{x}^+$) dem Ereignis.
- **Hybrid (T10):** Koppelt stetige Phasen ($\dot{\mathbf{x}}_c = \mathbf{f}(\mathbf{x}_c)$) mit Resets ($\mathbf{x}^+ = \mathbf{h}(\mathbf{x}^-)$) bei $z(\mathbf{x}) = 0$ ([Anhang A](./Folien_Anhang_A_Formalismus_und_SFunction.md)).
- **Solver-Anforderung:** Exakte Ortung der Schaltfunktion $z(\mathbf{x}) = 0$ ohne Überspringen von Zustandswechseln.

</div>
<div class="two">

![](./Diagramme/Modellarten_Kontrast.svg)

</div>
</div>

> **Kernaussage:** Erst die Kopplung aus kontinuierlicher Integration und diskreten Zustandsresets bildet mechatronische Kontakte realitätsgetreu ab.

---

### Leitbeispiel: Der Bouncing Ball (1D-Kontaktmechanik)

<div class="columns">
<div class="two">

Ein Ball (Radius $R$, Höhe $y$, Geschwindigkeit $v$) fällt unter $g$:

$$\dot{y} = v, \quad \dot{v} = -g$$

- **Schaltfunktion:** $z(y) = y - R = 0$ bei Fall ($v < 0$).
- **Reset ($^-$ vor / $^+$ nach Stoß):** $v^+ = -e \cdot v^-$ mit **Restitutionskoeffizient (Stoßzahl)** $e \in [0, 1]$.
- **Sprunghöhe:** Mit Stoßzahl $e$ schrumpft die Fallhöhe $h_0$ pro Aufprall auf $h_1 = e^2 \cdot h_0$ (bei $e = 1$ bleibt sie exakt erhalten).

</div>
<div class="two">

```csharp
// Zustand: x[0] = Höhe y, x[1] = Geschwindigkeit v
const double g = 9.81;
dx[0] = x[1];   // dy/dt = v
dx[1] = -g;     // dv/dt = -g

// Schaltfunktion & Stoßgesetz bei Kontakt
double z = x[0] - R;
bool isFalling = x[1] < 0.0;
// NAIVER Ansatz (erst am Schrittende korrigiert!)
if (z <= 0.0 && isFalling)
{
    x[0] = R;            // Bodenkontakt y = R
    x[1] = -e * x[1];    // v^+ = -e * v^-
}
```

</div>
</div>

> **Laborbezug:** In `HybridZeroCrossing.sln` bildet `BouncingContactModel` genau dieses 1D-Kontaktmodell als gemeinsame Baseline für Stufe 1 ab.

---

### Warum der naive Festschritt scheitert: Tunneling & Energieverlust

Ein fester Zeitschritt $\Delta t = t_{k+1} - t_k$ erkennt den Kontakt erst *nach* dem Überschreiten der Bodengrenze:

<div class="columns">
<div class="two">

![](./Diagramme/BouncingBall_Naiv_Tunneling.svg)

</div>
<div class="three">

- **Bodenpenetration (*Tunneling*):** Am Schrittende gilt $y_{k+1} < R$; der Ball dringt zentimetertief in den Boden ein oder durchschlägt dünne Wände komplett.
- **Künstlicher Energieverlust:** Das naive Hochsetzen `y = R` vernichtet schlagartig potenzielle Energie $m g (R - y_{k+1})$.
- **Verfälschte Rückprallhöhe:** Da $|v_{k+1}|$ vor dem Zurücksetzen bereits zu groß ist, stimmt die Steighöhe $h_1$ nach dem Stoß nicht mehr.

</div>
</div>

> **Messung in Aufgabe 1.1:** Bei $\Delta t = 0{,}048\,\text{s}$ entsteht im naiven Modus eine Bodenpenetration von über $30\,\text{mm}$ bei deutlich verfälschter Energiebilanz.

---

### Der hybride Automat: Ablauf von Freiflug & Reset

<div class="columns">
<div class="three">

Um Tunneling und Energiefehler zu vermeiden, trennt der hybride Automat strikt zwischen kontinuierlicher Phase und diskretem Sprung:

1. **Freiflug (`FreeFlight`):** Integriere $\dot{y} = v, \dot{v} = -g$ solange $z(y) > 0$.
2. **Ereignisdetektion:** Überwache die Schaltfunktion $z(y) = 0$ bei $v < 0$.
3. **Exakter Reset:** Friere den Zustand exakt am Kontaktpunkt $t^*$ ein und wende $v^+ = -e \cdot v^-$ an.
4. **Fortsetzung:** Integriere ab dem exakten Stoßzeitpunkt $t^*$ mit der neuen Geschwindigkeit $v^+$ weiter.

*Merksatz: Der Zustand wird erst nach exakter Lokalisierung des Kontaktzeitpunkts zurückgesetzt — niemals nachträglich am Schrittende. Erst dadurch bleiben Position und Energie konsistent.*

</div>
<div class="one">

![](./Diagramme/BouncingBall_Simulation.svg)

</div>
</div>

---

<!-- _class: activity -->

### Frage: Energiebilanz & Aufprall beim Bouncing Ball

Ein Ball startet aus Ruhe ($v_0 = 0\,\text{m/s}$) über einem starren Boden und fällt frei bis zum ersten Kontakt:

| Parameter | Masse $m$ | Radius $R$ | Starthöhe $y_0$ | Fallhöhe $h_0$ | Restitution $e$ |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Wert** | $1{,}0\,\text{kg}$ | $0{,}10\,\text{m}$ | $5{,}10\,\text{m}$ | $5{,}00\,\text{m}$ | $0{,}80$ |

1. Welcher Anteil der Fallhöhe $h_0$ bleibt nach dem **ersten** Aufprall als neue Steighöhe erhalten, und welche maximale Höhe $y_{\max}$ erreicht der Ball danach?
2. Was passiert mit der Gesamtenergie beim **naiven Festschritt** ($\Delta t = 0{,}048\,\text{s}$), wenn nach der Kollision einfach `y = R` gesetzt wird?
3. Warum reicht bei einer dünnen Wand im 2D-Pinball ein bloßes Prüfen auf $z(\mathbf{x}_{k+1}) \le 0$ am Ende eines zu großen Zeitschritts manchmal nicht aus?

> **Hinweis:** Überlegen Sie in Zweiergruppen (2 Min.) — alle drei Effekte treten in **Aufgabe 1.1** direkt im Plot auf!

---

<!-- _class: solution -->

### Auflösung: Energiebilanz & Aufprall beim Bouncing Ball

1. **Steighöhe nach dem Stoß:**
   - Aus $v^+ = -e \cdot v^-$ folgt $h_1 = e^2 \cdot h_0 = 0{,}80^2 \cdot 5{,}00\,\text{m} = 3{,}20\,\text{m}$ ($64\,\%$ von $h_0$).
   - Damit erreicht der Ball maximal $y_{\max} = R + h_1 = 3{,}30\,\text{m}$.
2. **Naiver Festschritt:** Durch das Eindringen ($y_{k+1} < R$) wurde potenzielle Energie in Geschwindigkeit umgewandelt; das harte Zurücksetzen auf `y = R` löscht die Eindringtiefe und verfälscht die Rückprallhöhe.
3. **Tunneling:** Überspringt der Ball im einzigen Schritt $\Delta t$ die gesamte Wanddicke, liegt er davor und dahinter auf derselben Seite ($z_k > 0$ und $z_{k+1} > 0$) – der Vorzeichenwechsel bleibt unsichtbar!

**Kontrolle (Geschwindigkeit):** Vor dem Aufprall gilt $|v^-| = \sqrt{2 g h_0} \approx 9{,}90\,\text{m/s}$, danach $v^+ = 0{,}80 \cdot 9{,}90 \approx 7{,}92\,\text{m/s}$.

> **Merksatz:** Ein sauberer Hybrid-Solver korrigiert niemals nachträglich die Position, sondern lokalisiert zuerst den exakten Schaltzeitpunkt auf der Grenzfläche $z(\mathbf{x}) = 0$.

---

![bg](./Illustrationen/Abschnitt_2.jpg)

## 10.2: Zero-Crossing-Detektion & Bisektions-Algorithmus

Dieser Abschnitt umfasst die folgenden Inhalte:

- Schaltfunktion $z(\mathbf{x})$ und der Zwischenwertsatz von Bolzano
- Blick unter die Haube: Echte Intervall-Bisektion vs. starre Halbierung
- Hybride Zeitschritt-Teilung: $\alpha^*\Delta t$, Event und Restschritt $(1-\alpha^*)\Delta t$
- C#-Implementierung in `BisectionRootFinder`

---

### Schaltfunktion $z(t)$ & Vorzeichenwechsel (Bolzano)

<div class="columns">
<div class="two">

Eine stetige Indikatorfunktion $z(t) = z(\mathbf{x}(t))$ misst entlang der Zustandskurve $\mathbf{x}(t)$ den Abstand zur Schaltgrenze ($z = 0$):

- **Bolzano-Kriterium ($\Delta t = t_{k+1} - t_k$):** Bei Vorzeichenwechsel
  $$z(t_k) \cdot z(t_{k+1}) \le 0$$
  existiert $t^* = t_k + \alpha^* \Delta t$ mit $\alpha^* \in [0, 1]$.
- **Teilung:** $\Delta t_1 = \alpha^* \Delta t$, Reset bei $t^*$, Rest $\Delta t_2 = (1 - \alpha^*) \Delta t$.

</div>
<div class="two">

![](./Diagramme/Nulldurchgang.svg)

</div>
</div>

> **Bolzano-Garantie:** Solange $z(t)$ stetig ist und das Vorzeichen wechselt, konvergiert die Intervallhalbierung garantiert gegen $t^*$.

---

### Blick unter die Haube: Echte Bisektion vs. starre Halbierung

Naive Implementierungen halbieren nur `dt /= 2` ab $t_k$ und verfehlen jede Nullstelle mit $\alpha^* > 0{,}5$. Echte Bisektion schachtelt das Intervall $[t_{\text{left}}, t_{\text{right}}]$ über den Mittelpunkt `t_mid` dynamisch ein:

![](./Diagramme/ZeroCrossing_Bisektion_Intervall.svg)

---

### Hybride Zeitschritt-Teilung im Solver

<div class="columns">
<div class="three">

Nach der Bisektion läuft jeder Zeitschritt in **drei sauberen Phasen** ab:

1. **Teil-Integration $\alpha^*\Delta t$:** Zustand vom Schrittanfang bis exakt zum Ereigniszeitpunkt $t^*$ integrieren ($|z(t^*)|$ innerhalb der Toleranz).
2. **Diskreter Event-Reset:** `HandleZeroCrossing` aufrufen (z. B. $v^+ = -e \cdot v^-$) und Modus ggf. umschalten.
3. **Restschritt $(1-\alpha^*)\Delta t$:** Mit dem neuen Zustand ab $t^*$ bis zum ursprünglichen Schrittende weiterintegrieren.
4. **Zeit-Synchronität:** Die Summe $\alpha^*\Delta t + (1-\alpha^*)\Delta t = \Delta t$ hält das globale Zeitraster exakt synchron.

*Ohne Restschritt driftet das globale Zeitraster auseinander! Bei $10\,\text{ms}$ Schrittweite und $10\,\text{ns}$ Toleranz genügen maximal $20$ Bisektionsschritte.*

</div>
<div class="one">

![](./Diagramme/Solver_Logik.svg)

</div>
</div>

---

### Der Code zu `BisectionRootFinder`

`evalZ` wertet $z$ bei normiertem $\alpha \in [0, 1]$ aus, `zStart` ist $z$ bei $\alpha = 0$, `tol` die Abbruchschranke (max. $60$ Iterationen). Ohne Vorzeichenwechsel (`zStart * evalZ(1.0) > 0.0`) wird `1.0` zurückgegeben (für `alphaStar < 1.0` in 10.3):

```csharp
public static double FindRoot(Func<double, double> evalZ, double zStart, double tol = 1e-10)
{
    if (zStart * evalZ(1.0) > 0.0) return 1.0; // kein Vorzeichenwechsel
    double alphaLeft = 0.0, alphaRight = 1.0, zLeft = zStart;
    for (int i = 0; i < 60 && (alphaRight - alphaLeft) > tol; i++)
    {
        double alphaMid = 0.5 * (alphaLeft + alphaRight);
        double zMid = evalZ(alphaMid);
        if (Math.Abs(zMid) < 1e-12) return alphaMid;
        if (zLeft * zMid <= 0.0) alphaRight = alphaMid;
        else { alphaLeft = alphaMid; zLeft = zMid; }
    }
    return 0.5 * (alphaLeft + alphaRight);
}
```

---

### Der Code zu `Step` & `HandleZeroCrossing`

<div class="columns">
<div class="three">

```csharp
public void Step(double dt, double[] cStates)
{
    // 1. Vorzeichenwechsel-Bisektion bis t* = alphaStar * dt
    double zStart = PredictZ(cStates, 0.0);
    Func<double, double> evalZ = alpha => PredictZ(cStates, alpha * dt);
    double alphaStar = FindRoot(evalZ, zStart);

    // 2. Teil-Integration, exakter Reset und Restschritt
    IntegrateContinuous(0.0, alphaStar * dt, cStates);
    HandleZeroCrossing(cStates);
    IntegrateContinuous(alphaStar * dt, (1.0 - alphaStar) * dt, cStates);
}

public void HandleZeroCrossing(double[] cStates)
{
    cStates[0] = R;               // y(t*) = R
    cStates[1] = -e * cStates[1]; // v^+ = -e * v^-
}
```

</div>
<div class="two">

- **`PredictZ` & `FindRoot`:** `PredictZ` prüft $z = y - R$ ohne Zustandsmutation; `FindRoot(evalZ, zStart)` liefert `alphaStar` ($\alpha^*$).
- **`IntegrateContinuous`:** `(startTime, stepDt, cStates)` integriert `cStates` über `stepDt` ($\alpha^* dt$, dann $(1-\alpha^*)dt$).
- **`HandleZeroCrossing`:** Setzt `cStates[0] = R` ($y$) und `cStates[1] = -e * cStates[1]` ($v$) bei $t^*$ ($z = 0$).

</div>
</div>

> **Merke:** `PredictZ` testet den Schritt ohne Zustandsmutation; erst `HandleZeroCrossing` schreibt den Event-Reset bei $t^*$.

---

<!-- _class: activity -->

### Aufgabe: Bisektionsschritt & Restzeit bestimmen

Ein Solver macht bei $t_k = 1{,}00\,\text{s}$ einen Probeschritt $\Delta t = 0{,}04\,\text{s}$ bis $t_{k+1} = 1{,}04\,\text{s}$ und misst die folgenden Werte der Schaltfunktion $z(t)$:

| Zeitpunkt | $t_k = 1{,}00$ | $t_{\text{mid},1} = 1{,}02$ | $t_{\text{mid},2} = 1{,}03$ | $t_{k+1} = 1{,}04$ |
| :--- | :---: | :---: | :---: | :---: |
| **Wert $z(t)$** | $+0{,}12$ | $+0{,}04$ | $0{,}00$ | $-0{,}04$ |

1. Zwischen welchen Grenzen liegt das Suchintervall nach dem **ersten** Bisektionsschritt ($t_{\text{mid},1} = 1{,}02\,\text{s}$)?
2. Welchen Bruchteil $\alpha^*$ liefert Schritt 2 ($t_{\text{mid},2} = 1{,}03\,\text{s}$)?
3. Wie groß sind der Vortrieb $\Delta t_1 = \alpha^*\Delta t$ vor dem Stoß und der Restschritt $\Delta t_2 = (1-\alpha^*)\Delta t$ nach dem Stoß?
4. Wie prüfen Sie am Ende des Schritts, ob das ursprüngliche Zeitraster exakt erhalten bleibt?

> **Hinweis:** Prüfen Sie in Schritt 1 das Vorzeichenprodukt $z(t_k) \cdot z(t_{\text{mid},1})$! Arbeiten Sie zu zweit (2 Min.).

---

<!-- _class: solution -->

### Auflösung: Bisektionsschritt & Restzeit bestimmen

1. **Intervall nach Schritt 1:** Da $z(t_k) \cdot z(t_{\text{mid},1}) = (+0{,}12)(+0{,}04) > 0$, liegt die Nullstelle in der rechten Hälfte $[1{,}02;\, 1{,}04]\,\text{s}$.
2. **Bruchteil $\alpha^*$:** Bei $t^* = 1{,}03\,\text{s}$ gilt $z(t_{\text{mid},2}) = 0{,}00$, also $\alpha^* = \frac{1{,}03 - 1{,}00}{0{,}04} = 0{,}75$.
3. **Zeitschritt-Teilung:** Vortrieb vor dem Stoß $\Delta t_1 = 0{,}75 \cdot 0{,}04 = 0{,}03\,\text{s}$, Restschritt nach dem Stoß $\Delta t_2 = 0{,}25 \cdot 0{,}04 = 0{,}01\,\text{s}$.

**Kontrolle:** Die Summe der beiden Teilschritte $\Delta t_1 + \Delta t_2 = 0{,}03\,\text{s} + 0{,}01\,\text{s} = 0{,}04\,\text{s}$ entspricht wieder exakt dem ursprünglichen Probeschritt $\Delta t$.

**Numerische Einordnung:** Bei fortgesetzter Halbierung bis $10^{-10}\,\text{s}$ schrumpft die Restunsicherheit exponentiell ($2^{-k}$), sodass die Ereigniszeit ohne Drift im Gesamtsystem getroffen wird.

> **Merksatz:** Die Bisektion halbiert stets das Intervall mit dem Vorzeichenwechsel $z_{\text{left}} \cdot z_{\text{mid}} \le 0$ und bewahrt über $\Delta t_1 + \Delta t_2 = \Delta t$ das exakte Zeitraster.

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## 10.3: Hybride Taktkopplung & Abtastzeiten

Dieser Abschnitt umfasst die folgenden Inhalte:

- Zeitgesteuerte vs. ereignisgesteuerte Events (`SampleTime`)
- Takt-Klemmung (`Math.Min`) und Zero-Order Hold (`ZeroOrderHold`)
- C#-Implementierung der hybriden Taktkopplung im Solver-Schritt

---

### Zeit- vs. ereignisgesteuerte Events: `SampleTime` im Überblick

<div class="columns">
<div class="three">

Neben zustandsgesteuerten Zero-Crossings verarbeitet ein hybrider Solver auch geplante Ereignisse über `SampleTime`:

- **Kontinuierlich (`ContinuousSampleTime`):** DGL-Integration in jedem Schritt.
- **Periodisch-Diskret (`DiscreteSampleTime`):** Feste Abtastperiode, z. B. Digitaler Sensor mit Zero-Order Hold (ZOH) oder SPS-Zyklus.
- **Variabel (`VariableSampleTime`):** Dynamischer nächster Hit via `GetNextVariableHitTime`.
- **Konstant / Geerbt (`ConstantSampleTime`, `InheritedSampleTime`):** Zeitunabhängige Parameter bzw. Übernahme vom Vorgängerblock.
- **Solver-Regel:** `Math.Min(dt, nextHit - time)` verhindert das Überspringen diskreter Takte ([Anhang B](./Folien_Anhang_B_Abtastzeiten_und_Framework.md)).

</div>
<div class="one">

![](./Diagramme/DigitalerSensor_Abtastung.tikz.svg)

</div>
</div>

---

### Blick unter die Haube: Takt-Klemmung gegen Jitter

Feste Schritte `dt` verpassen den Takt `nextHit` (Periode `period`); erst `Math.Min(dt, nextHit - time)` landet exakt:

![](./Diagramme/Taktkopplung_Kontrast.svg)

---

### Bausteine: `IntegrateContinuous` & `ZeroOrderHold`

Bevor wir Takt und Physik koppeln, definieren wir die beiden Hilfsmethoden auf `cStates` (via S-Function-Ableitung `CalculateDerivatives` aus Kap. 08) und `dStates`:

<div class="columns">
<div class="two">

- **`IntegrateContinuous(t, dt, cStates)`:** Berechnet `dx = CalculateDerivatives(t, cStates)` und integriert `cStates` über `dt`.
- **`ZeroOrderHold(dStates, u)`:** Tastet `u` am Taktzeitpunkt ab (`dStates[0] = u[0]`) und hält ihn konstant.

</div>
<div class="three">

```csharp
// Kontinuierliche DGL-Integration über Schritt dt
void IntegrateContinuous(double t, double dt, double[] cStates)
{
    double[] dx = CalculateDerivatives(t, cStates); // S-Function-Ableitung (Kap. 08)
    for (int i = 0; i < cStates.Length; i++)
        cStates[i] += dt * dx[i]; // Euler / RK4-Schritt
}

// Diskretes Abtasten & Halten bis zum nächsten Takt
void ZeroOrderHold(double[] dStates, double[] u)
{
    dStates[0] = u[0];
}
```

</div>
</div>

> **Merke:** `IntegrateContinuous` bewegt die stetige Physik (`cStates`), während `ZeroOrderHold` die diskreten Haltewerte (`dStates`) nur exakt auf den Takten aktualisiert.

---

### Der Code zu hybrider Taktkopplung: `DiscreteSampleTime` & `ZeroOrderHold`

<div class="columns">
<div class="three">

Ohne Schrittweitenbegrenzung überspringt ein ODE-Schritt `dt` den Takt `nextHit`. Der Solver klemmt `timeStep` über `Math.Min(dt, nextHit - time)` auf `time`, ruft `IntegrateContinuous` für `cStates` auf, prüft `Math.Abs`, aktualisiert `ZeroOrderHold` (`dStates[0] = u[0]`) und schiebt `nextHit` um `period` weiter:

```csharp
double timeStep = Math.Min(dt, nextHit - time);
IntegrateContinuous(time, timeStep, cStates);
time += timeStep;
if (Math.Abs(time - nextHit) < 1e-9)
{
    ZeroOrderHold(dStates, u); // dStates[0] = u[0]
    nextHit += period;         // DiscreteSampleTime
}
```

</div>
<div class="two">

![](./Diagramme/Analog_Digital_ZOH.svg)

</div>
</div>

> **Merke:** Nur bei exakter Landung auf `nextHit` bleiben Physik und Takt phasenrein (Zeno-Grenzfall: [Anhang C](./Folien_Anhang_C_Zeno_und_Sticking.md)).

---

### Mehrere Takte & Zero-Crossings kombinieren

<div class="columns">
<div class="two">

1. **Klemmen:** `h_eff = Math.Min(dt, nextHit - time)` setzt das Takt-Limit.
2. **Bisektion:** `zStart` (`PredictZ`) & `FindRoot` (`zStart * evalZ(1.0) <= 0.0`, `alpha`) steuern `alphaStar < 1.0` für `IntegrateContinuous` & `HandleZeroCrossing`.
3. **ZOH:** Bei `Math.Abs(time - nextHit) < 1e-9`: `ZeroOrderHold(dStates, u)`, `nextHit += period`.

</div>
<div class="three">

```csharp
double h_eff = Math.Min(dt, nextHit - time);
double zStart = PredictZ(cStates, 0.0);
double alphaStar = FindRoot(alpha => PredictZ(cStates, alpha * h_eff), zStart);
if (alphaStar < 1.0)
{
    IntegrateContinuous(time, alphaStar * h_eff, cStates);
    HandleZeroCrossing(cStates);
    IntegrateContinuous(time + alphaStar * h_eff, (1.0 - alphaStar) * h_eff, cStates);
}
else
{
    IntegrateContinuous(time, h_eff, cStates);
}
time += h_eff;
if (Math.Abs(time - nextHit) < 1e-9)
{
    ZeroOrderHold(dStates, u);
    nextHit += period;
}
```

</div>
</div>

> **Reihenfolge:** Erst auf `nextHit` klemmen, dann im Substep bisektieren, zuletzt ZOH schalten.

---

<!-- _class: activity -->

### Aufgabe: Bug-Hunt in der hybriden Taktkopplung

Ein Regelkreis (`dt = 0.015`) wird mit einem SPS-Takt (`period = 0.02`, `nextHit = 0.02`) gekoppelt; dabei bleiben Sensorwerte `dStates` zum Eingang `u` veraltet. Finden Sie **zwei Fehler**:

```csharp
double timeStep = dt;                          // Fehler 1?
IntegrateContinuous(time, timeStep, cStates);
time += timeStep;
if (time == nextHit)                           // Fehler 2?
{
    ZeroOrderHold(dStates, u);
    nextHit += period;
}
```

1. Welcher Schritt passiert bei `time = 0.015` mit `dt = 0.015`, und warum wird `nextHit = 0.02` verpasst?
2. Warum schlägt `if (time == nextHit)` in `double`-Arithmetik selbst **mit** Takt-Klemmung fehl?

> **Hinweis:** Prüfen Sie in Zweiergruppen (2 Min.) beide Fehler und formulieren Sie den exakten C#-Fix!

---

<!-- _class: solution -->

### Auflösung: Bug-Hunt in der hybriden Taktkopplung

1. **Fehler 1 (Fehlende Takt-Klemmung):** `double timeStep = dt;` springt bei `dt = 0.015` von `time = 0.015` auf `0.030` über `nextHit = 0.020` hinweg — der Takt wird verpasst (`+10 ms` Jitter). **Fix:** `double timeStep = Math.Min(dt, nextHit - time);`.
2. **Fehler 2 (Gleitkomma-Exaktvergleich `time == nextHit`):** Durch binäre Rundungsfehler (z. B. `0.015 + 0.005` oder wiederholtes `nextHit += 0.02`) weichen `time` und `nextHit` um wenige Maschinen-Epsilon ($\approx 10^{-16}$) voneinander ab — `==` liefert `false`! **Fix:** Toleranzvergleich `if (Math.Abs(time - nextHit) < 1e-9)`.

**Transfer auf Stufe 2:** In Track A (Pneumatik) tastet genau dieser `DiscreteSampleTime`-Mechanismus die Endschalter für die SPS-Schrittkette ab; in Track B (Pinball) steuert er das periodische Takt-Update für Punktezähler und Telemetrie.

> **Merksatz:** Diskrete Takte dürfen niemals durch feste ODE-Schritte übersprungen oder mit `==` geprüft werden — `Math.Min(dt, nextHit - time)` und `Math.Abs(time - nextHit) < 1e-9` erzwingen deterministische Synchronisation.

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## 10.4: Synthese: Co-Simulation, VIBN & Architektur-Gesamtbild

Dieser Abschnitt umfasst die folgenden Inhalte:

- Industriestandard: Functional Mock-up Interface (FMI) & Functional Mock-up Unit (FMU)
- Virtuelle Inbetriebnahme (VIBN): Kopplung von Anlagenphysik & SPS-Takt
- Die 4 Modellierungsarten des Kurses im Vergleich
- Architektur-Checkliste für die finale Hausübung (Stufe 1 + Track A/B)

---

### Industriestandard: Functional Mock-up Interface (FMI)

Für die industrielle Zusammenarbeit werden hybride Teilmodelle standardisiert gekapselt:

<div class="columns">
<div class="three">

In der Industrie werden Teilmodelle (Mechanik, Thermik, Steuerung) werkzeugübergreifend über das **Functional Mock-up Interface (FMI)** als gekapselte **Functional Mock-up Unit (FMU)** ausgetauscht:

- **Model Exchange:** Die FMU liefert $\dot{\mathbf{x}}_c$ und $\mathbf{z}(\mathbf{x})$; ein zentraler Master-Solver führt Integration und Bisektion aus.
- **Co-Simulation:** Jede FMU bringt ihren eigenen Solver mit; der Master synchronisiert alle Kommunikationsschritte $H$.

</div>
<div class="one">

![](./Illustrationen/HybrideModelle.jpg)

</div>
</div>

> **Praxis-Nutzen:** Lieferanten teilen gekapselte FMUs über Werkzeuggrenzen hinweg (z. B. Simulink, Modelica, C#), ohne geistiges Eigentum im Quellcode offenzulegen.

---

### Virtuelle Inbetriebnahme (VIBN): Physik & SPS-Takt koppeln

<div class="columns">
<div class="two">

![](./Diagramme/SFunctionHybrid_Block.svg)

</div>
<div class="three">

Bei der **Virtuellen Inbetriebnahme (VIBN)** wird die reale SPS-Steuerung (Endschalter, Timer, Ventile) gegen ein hybrides Anlagenmodell getestet:

- **Kontinuierliche Anlage:** Druckaufbau der beiden **Kammerdrücke** ($\dot{p}_1, \dot{p}_2$) und **Kolbenposition** $x$ gemäß $m\ddot{x}$ (DGL).
- **Hybride Kontakte:** Harte **Endanschläge** via Zero-Crossing ($z_{\text{links}}, z_{\text{rechts}}$) und taktgenaue SPS-Kopplung (`DiscreteSampleTime`).
- **Goldene Regel:** Physik-Engine und Bisektion laufen strikt getrennt vom UI-Thread (`WPF Canvas` / `ScottPlot 5`).

</div>
</div>

> **Track A:** Genau diese Kopplung aus Pneumatik-DGL, Bisektion und SPS-Schrittkette setzen Sie in Track A um.

---

### Die 4 Modellierungsarten im Überblick (Kap. 01–10)

| Modellierungsart | Zustand | Zeitfortschritt | Kernwerkzeug / Solver | Typisches Beispiel |
| :--- | :--- | :--- | :--- | :--- |
| **Statisch (T02, T07)** | Verschiebungen $\mathbf{u}$ | Zeitunabhängig | LGS / Cholesky ($\mathbf{K}\mathbf{u}=\mathbf{b}$) | Fachwerkbrücke, Wärmefeld |
| **Kontinuierlich (T01, T08)** | Stetig $\mathbf{x}_c(t)$ | Fester/adaptiver Schritt | Euler, Heun, RK4 | Federpendel, Positionierachse |
| **Diskret (T09)** | Sprunghaft $\mathbf{x}_d$ | Next-Event (`PriorityQueue`) | DES, Little's Gesetz | Lackierstraße, Warteschlange |
| **Hybrid (T10)** | Gemischt $(\mathbf{x}_c, \mathbf{x}_d)$ | Schritt + Bisektion $\alpha^*$ | Zero-Crossing + Taktkopplung | Bouncing Ball, VIBN-Zylinder |

> **Synthese-Kern:** Ein realer Digitaler Zwilling kombiniert je nach Subsystem alle vier Paradigmen unter einer gemeinsamen Architektur.

---

### Architektur-Checkliste für Hausübung Termin 10

<div class="columns top">
<div class="two">

#### Stufe 1 & Track A (VIBN Pneumatik)
- **Stufe 1 (`1.1`–`1.4`):** `BisectionRootFinder.FindRoot`, Taktkopplung (`DiscreteSampleTime` & `ZeroOrderHold`), Festschritt- vs. Takt-Vergleich im Plot, `dotnet test` grün.
- **Track A:** Kammerdrücke $\dot{p}_1, \dot{p}_2$, zwei Anschläge $z_{\text{links}}, z_{\text{rechts}}$, Endschalter & SPS-Abtasttakt (`DiscreteSampleTime`, $T_{\text{SPS}} = 10\,\text{ms}$).

</div>
<div class="two">

#### Track B (Pinball) & Goldene Regel
- **Track B:** Geneigtes Spielfeld ($6{,}5^\circ$), 2 aktive Bumper ($e = 1{,}20$), 4 Wände ($e = 0{,}75$) & periodisches Head-Up-Display (HUD) mit $T_{\text{HUD}} = 20\,\text{ms}$.
- **Goldene Regel:** Keine Physik-Integration oder Bisektionsschleife im UI-Code-Behind; strikte Trennung von Modell, Taktkopplung und Rendering!

</div>
</div>

```csharp
// Goldene Regel im DispatcherTimer: Modell rechnet komplett autark, UI liest nur den Snapshot!
_model.Step(dt);
RenderCanvas(_model.State); UpdatePlot(_model.Telemetry);
```

---

<!-- _class: summary -->

# Zusammenfassung Kapitel 10

- **Hybrides Paradigma:** Verbindet kontinuierliche DGLn ($\dot{\mathbf{x}}_c = \mathbf{f}$) mit diskreten Ereignissen ($\mathbf{x}^+ = \mathbf{h}$) über Schaltfunktionen $z(\mathbf{x}) = 0$.
- **Tunneling-Vermeidung:** Naive Festschritte durchdringen Wände und vernichten Energie; erst Vorzeichenwechsel-Bisektion ($z_k \cdot z_{k+1} \le 0$) lokalisiert $t^* = t_k + \alpha^*\Delta t$ exakt.
- **Zeitschritt-Teilung:** Jeder getroffene Event teilt den Schritt sauber in $\Delta t_1 = \alpha^*\Delta t \to \text{Reset} \to \Delta t_2 = (1-\alpha^*)\Delta t$.
- **Hybride Taktkopplung (`SampleTime`):** `Math.Min(dt, nextHit - time)` klemmt kontinuierliche Schritte exakt auf diskrete Takte (`DiscreteSampleTime` mit `ZeroOrderHold`).
- **Synthese & VIBN:** FMI/FMU-Schnittstellen und die Goldene Architektur-Regel schließen den Bogen vom statischen LGS bis zum gekoppelten Digitalen Zwilling.

---

<!-- _class: appendix -->

### Vertiefung im Selbststudium: Anhänge A, B & C

<div class="columns top">
<div class="three">

Drei vertiefende Anhänge ergänzen dieses Kapitel zum Selbststudium und verknüpfen die Theorie mit dem `SFunctionHybrid`-Framework:

- **[Anhang A: Formalismus & S-Functions](./Folien_Anhang_A_Formalismus_und_SFunction.md)** — Bouncing-Ball-Herleitung, 5-Funktionen-Formalismus sowie `Block`- und `SampleTime`-Klassen.
- **[Anhang B: Abtastzeiten im Framework](./Folien_Anhang_B_Abtastzeiten_und_Framework.md)** — `DiscreteSampleTime`, `VariableSampleTime`, Solver-Schleifen und Event-Blöcke (`HitLowerLimit`).
- **[Anhang C: Zeno-Phänomen & Sticking-Schutz](./Folien_Anhang_C_Zeno_und_Sticking.md)** — Grenzzeit $t_\infty$, Chattering-Problem, `IsSticking`-Ruhemodus und `ApplyVerticalImpulse`-Wakeup.

</div>
<div class="one">

![](./Diagramme/SFunctionHybrid_Solver.svg)

</div>
</div>

> **Selbststudium:** Alle Folien des Hauptdecks bleiben ohne die Anhänge vollständig verständlich; die Anhänge dienen der gezielten Code- und Grenzfall-Vertiefung.

---

<!-- _class: outlook -->

![bg right:35% contain](./Illustrationen/Ausblick_Epilog.png)

### Ausblick: Synthese & Epilog (Kapitel 11)

Das gesamte Methodenspektrum steht nun zur Verfügung:

1. **Statisch (Kap. 2 & 7):** Stationäre Felder & Fachwerke via LGS.
2. **Kontinuierlich (Kap. 8):** Bewegungsgleichungen via ODE & RK4.
3. **Diskret (Kap. 9):** Stochastische Ereignisse via Queues.
4. **Hybrid (Kap. 10):** Bisektion, Taktkopplung & VIBN.

**Kapitel 11 (Epilog) vollendet den Bogen:**
- Virtuelle Inbetriebnahme (VIBN) von Sondermaschinen im industriellen Einsatz
- Co-Simulation mit FMI / FMU und Best Practices für große Projekte

---

<!-- _class: homework -->

### Hausübung Termin 10: Hybride Dynamik, Bisektion & Taktkopplung

**Stufe 1 (`1.1`–`1.4`, `HybridZeroCrossing.sln`):** `BisectionRootFinder.FindRoot`, Taktkopplung (`DiscreteSampleTime` / `ZeroOrderHold`), Plot-Vergleich & `dotnet test` ([Aufgabenblatt 10](../Uebung/Aufgabenblatt.md)).

**Stufe 2 (Wahl: Track A ODER Track B, 10 Pkt.):**

<div class="columns">
<div class="two">

#### Stufe 2 – Track A: VIBN Pneumatik (Industrie)
- **Szenario:** Pneumatikzylinder mit Taktvorschub
- Kammer-Druckdynamik ($\dot{p}_1, \dot{p}_2$)
- Anschläge mit Bisektions-Ortung ($z_{\text{links}}, z_{\text{rechts}}$)
- Endschalter & SPS-Abtasttakt ($T_{\text{SPS}} = 10\,\text{ms}$)
- Phasenportrait & Energiebilanz

</div>
<div class="two">

#### Stufe 2 – Track B: Arcade Pinball Wizard (Game)
- **Szenario:** Flipper-Kugel & 2 aktive Bumper
- Geneigtes Spielfeld ($6{,}5^\circ$): $g_{\text{eff}} = g \sin(\alpha)$
- Bisektion an 2 Bumpern ($e = 1{,}20$) & 4 Wänden
- Periodisches HUD-Update ($T_{\text{HUD}} = 20\,\text{ms}$)
- Automatischer Abschuss & Energieanalyse

</div>
</div>

> **Abgabe & Bewertung:** Im 2er-Team auf `HybridZeroCrossing.sln` (Stufe 1 + genau ein Track der Stufe 2, 10 Pkt.) inkl. Phasenportrait, Energieanalyse, `dotnet test`-Nachweis und Code-Defense im Live-Showcase.
