# Quiz 04 - Test 05 (Prüfungstest): Heun-Inversion, DES-Statistik & `areaUnderL`-Bug

**Test-ID:** `Test_05_Pruefung`  
**Kategorie:** `$course$/Quiz_04_Termin_10/Test_05_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q04_T05_Q1]: Heun-Verfahren (Inversion): Steigung $k_2$ und Modellparameter $a$ *(cloze, 2.0 Pkt.)*

Für das lineare Anfangswertproblem $\dot{x} = a \cdot x$ mit Startwert $x(0) = 2{,}0$ wurde ein einzelner Schritt mit dem **Verfahren von Heun (RK2)** bei Schrittweite $h = 0{,}5\,\text{s}$ durchgeführt. Dabei ergaben sich die Anfangssteigung $k_1 = -2{,}0$ sowie der korrigierte Zielwert $x_1 = 1{,}25$.

**a)** Rekonstruieren Sie die im Korrektorschritt verwendete zweite Steigung $k_2$: {1:NUMERICAL:=-1.0:0.02#Exakt! Aus 1.25 = 2.0 + (0.5/2)*(-2.0 + k2) folgt -0.75 = 0.25*(-2.0 + k2), also -3.0 = -2.0 + k2 und damit k2 = -1.0.~%50%-0.5:0.02#Teilpunkte: -0.5 entsteht durch einen Vorzeichen- oder Faktor-2-Fehler beim Umstellen der Korrektorgleichung.~%50%1.0:0.02#Teilpunkte: Betrag 1.0 ist korrekt, aber bei abklingendem System (x1 < x0) muss die Steigung k2 negativ sein.}

**b)** Welchen Zahlenwert besitzt der unbekannte Systemparameter $a$? {1:NUMERICAL:=-1.0:0.02#Richtig! Aus k1 = a * x0 = -2.0 mit x0 = 2.0 folgt direkt a = -1.0 (Gegenprobe: x_temp = 2.0 + 0.5*(-2.0) = 1.0, also k2 = -1.0 * 1.0 = -1.0).~%50%1.0:0.02#Teilpunkte: Betrag 1.0 stimmt, aber das Vorzeichen von a ist negativ, weil k1 < 0 bei positivem x0 gilt.~%50%-2.0:0.02#Teilpunkte: -2.0 ist die Steigung k1 selbst, ohne durch x0 = 2.0 zu dividieren.}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Zweite Steigung $k_2$:** $x_1 = x_0 + \frac{h}{2}(k_1 + k_2) \implies 1{,}25 = 2{,}0 + 0{,}25(-2{,}0 + k_2) \implies -3{,}0 = -2{,}0 + k_2 \implies k_2 = \mathbf{-1{,}0}$.

  * **Parameter $a$:** Aus $k_1 = a \cdot x_0$ folgt $-2{,}0 = a \cdot 2{,}0 \implies a = \mathbf{-1{,}0}$.

---

## Frage 2 [Q04_T05_Q2]: DES-Flächenintegral (Inversion): Unbekannter Systembestand $L_3$ *(numerical, 1.5 Pkt.)*

In einer diskreten Ereignissimulation über die Gesamtdauer $T = 20{,}0\,\text{s}$ wurde am Ende ein zeitlich gemittelter Bestand von $\bar{L} = 2{,}4$ gemessen. Im Teilintervall $[0;\; 4{,}0)\,\text{s}$ befanden sich konstant $L_1 = 2$ Einheiten im System, im Teilintervall $[4{,}0;\; 12{,}0)\,\text{s}$ konstant $L_2 = 3$ Einheiten. Im letzten Abschnitt $[12{,}0;\; 20{,}0]\,\text{s}$ blieb der Bestand auf einem konstanten Wert $L_3$.

Berechnen Sie den **Systembestand $L_3$** im letzten Zeitintervall.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `2.0` (± `0.05`) → 100%:** Exakt! Das Gesamtintegral beträgt 2.4 * 20 = 48.0. Davon entfallen 2*4 = 8.0 auf Abschnitt 1 und 3*8 = 24.0 auf Abschnitt 2. Es verbleiben 16.0 / 8.0 s = 2 Einheiten.
* **Wert `16.0` (± `0.1`) → 50%:** Teilpunkte: 16.0 ist die verbleibende Teilfläche (areaUnderL) für das dritte Intervall vor der Division durch dt = 8.0 s.
* **Wert `4.0` (± `0.05`) → 50%:** Teilpunkte: 4.0 entsteht, wenn man durch die Intervalllänge 4.0 s des ersten Abschnitts statt durch 8.0 s dividiert.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

1. Gesamtfläche: $\text{areaUnderL} = \bar{L} \cdot T = 2{,}4 \cdot 20{,}0 = 48{,}0$.

2. Bekannte Teilflächen: $A_1 = 2 \cdot 4{,}0 = 8{,}0$ und $A_2 = 3 \cdot (12{,}0 - 4{,}0) = 24{,}0$.

3. Restfläche und Bestand $L_3$: $A_3 = 48{,}0 - 8{,}0 - 24{,}0 = 16{,}0 \implies L_3 = \frac{16{,}0}{20{,}0 - 12{,}0} = \mathbf{2}$.

---

## Frage 3 [Q04_T05_Q3]: C#-Code-Tracing: Ereignis-Trace für Wartezeit und Systembestand *(numerical, 1.5 Pkt.)*

Verfolgen Sie die folgende diskrete Ereignisschleife mit einem einzelnen Server (`busy = false`) und einer FIFO-Warteschlange über $4$ Ereignisse:

```csharp
double clock = 0.0, areaUnderL = 0.0;
int L = 0;
bool busy = false;
var queue = new Queue<double>();
double sumWait = 0.0;
int served = 0;

// Typ: "A" = Arrival, "D" = Departure
(double t, string type)[] events = {
    (0.0, "A"), (2.0, "A"), (4.0, "D"), (8.0, "D")
};

foreach (var ev in events)
{
    areaUnderL += L * (ev.t - clock);
    clock = ev.t;
    if (ev.type == "A")
    {
        L++;
        if (!busy) { busy = true; }
        else { queue.Enqueue(ev.t); }
    }
    else
    {
        L--;
        served++;
        if (queue.Count > 0) { sumWait += clock - queue.Dequeue(); }
        else { busy = false; }
    }
}
double result = (areaUnderL / clock) + (sumWait / served);
```

Welchen exakten numerischen Wert besitzt `result` nach der Schleife?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `2.25` (± `0.02`) → 100%:** Richtig! areaUnderL = 0 + 1*2 + 2*2 + 1*4 = 10.0, also meanL = 10/8 = 1.25. Die zweite Einheit wartet von t=2 bis t=4 (sumWait = 2.0 bei 2 Bedienungen -> meanW_q = 1.0). Summe = 2.25.
* **Wert `3.25` (± `0.02`) → 50%:** Teilpunkte: 3.25 entsteht, wenn sumWait = 2.0 nur durch 1 statt durch served = 2 geteilt wird (1.25 + 2.0 = 3.25).
* **Wert `1.25` (± `0.02`) → 50%:** Teilpunkte: 1.25 ist lediglich der zeitlich gemittelte Bestand areaUnderL / clock ohne den Wartezeitanteil sumWait / served.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **`t = 0.0` (A):** $\text{areaUnderL} = 0$, $L = 1$, Server wird belegt (`busy = true`).

  * **`t = 2.0` (A):** $\text{areaUnderL} = 0 + 1 \cdot 2{,}0 = 2{,}0$, $L = 2$, zweite Einheit geht in die Queue (`2.0`).

  * **`t = 4.0` (D):** $\text{areaUnderL} = 2{,}0 + 2 \cdot 2{,}0 = 6{,}0$, $L = 1$, `served = 1`, Wartende rückt nach: `sumWait = 4.0 - 2.0 = 2.0`.

  * **`t = 8.0` (D):** $\text{areaUnderL} = 6{,}0 + 1 \cdot 4{,}0 = 10{,}0$, $L = 0$, `served = 2`, `busy = false`.

  * **Ergebnis:** $\text{result} = \frac{10{,}0}{8{,}0} + \frac{2{,}0}{2} = 1{,}25 + 1{,}0 = \mathbf{2{,}25}$.

---

## Frage 4 [Q04_T05_Q4]: C#-Code-Lückentext: Signal-Wiring im S-Function-`Model` *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie den C#-Code, mit dem die Blöcke `ConstantBlock`, `GainBlock` und `IntegrateBlock` im `Model` registriert und in Reihe verdrahtet werden:

```csharp
Block c = new ConstantBlock("Constant1", 1.0);
Block g = new GainBlock("Gain1", 2.0);
Block i = new IntegrateBlock("Integrate1", 0.0);

model.[[1]](c);
model.AddBlock(g);
model.AddBlock(i);

model.[[2]](c, 0, g, 0);
model.AddConnection(g, [[3]], i, 0);
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `AddBlock`
* `[[2]]` (Gruppe 2): `AddConnection`
* `[[3]]` (Gruppe 3): `0`
* `[[4]]` (Gruppe 1): `AddConnection`
* `[[5]]` (Gruppe 1): `InitializeStates`
* `[[6]]` (Gruppe 2): `AddBlock`
* `[[7]]` (Gruppe 2): `CalculateOutputs`
* `[[8]]` (Gruppe 3): `1`
* `[[9]]` (Gruppe 3): `-1`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** `model.AddBlock(...)` registriert die Bausteine im Modell, und `model.AddConnection(quelle, quellPort, ziel, zielPort)` verdrahtet jeweils Ausgangsport `0` mit Eingangsport `0`.

---

## Frage 5 [Q04_T05_Q5]: Konzept-Zuordnung: Fehlerbilder in Kapitel 08 & 09 *(matching, 1.0 Pkt.)*

Ordnen Sie den vier beobachteten Simulations- und Code-Fehlern jeweils die zutreffende Ursache aus Kapitel 08 und 09 zu (beachten Sie zwei Überhang-Distraktoren).

**Zuordnungspaare & Überhang-Distraktoren (`matching`):**
* Amplitude eines ungedämpften Federpendels wächst bei Euler exponentiell an $\to$ **Fehlende Energieerhaltung des expliziten Euler-Verfahrens**
* Regler bleibt nach Erreichen des Sollwerts lange am Anschlag hängen und schwingt stark über $\to$ **Integrator-Windup durch fehlendes Anti-Windup Clamping**
* Parallele `Parallel.For`-Monte-Carlo-Studie liefert sporadisch lauter Nullen $\to$ **Race Condition durch gemeinsam genutzte `Random`-Instanz**
* Blockmodell meldet vor dem ersten Zeitschritt fehlende Auswertungsreihenfolge $\to$ **Algebraische Schleife ohne Zustandsspeicher im Zyklus**
* *(Überhang-Distraktor)* $\to$ Zu kleine Primzahl-Schrittweite im deterministischen Seed
* *(Überhang-Distraktor)* $\to$ Verwendung von `PriorityQueue` statt `List` für die FEL

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Energiezuwachs beim Pendel entsteht durch expliziten Euler; langes Nachlaufen aus der Sättigung durch Integrator-Windup; Nullen in `Parallel.For` durch korruptes `System.Random`; fehlende Auswertungsreihenfolge durch algebraische Schleifen.

---

## Frage 6 [Q04_T05_Q6]: Stochastik in DES: Log-Normalverteilung vs. Normalverteilung *(multichoice, 1.0 Pkt.)*

Warum werden manuelle Bedienzeiten in einer diskreten Ereignissimulation bevorzugt mit der **Log-Normalverteilung** statt einer unverschobenen **Normalverteilung** modelliert?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Die Log-Normalverteilung garantiert strikt positive Bedienzeiten und bildet rechtsschiefe Ausreißer realistisch ab.
  * *Feedback:* Exakt! Da $\exp(\mu_{\ln} + \sigma_{\ln} Z) > 0$ für jedes $Z \in \mathbb{R}$ gilt, sind negative Bedienzeiten ausgeschlossen und seltene Verzögerungen abbildbar.
* [ ] (0%) Die Normalverteilung besitzt keinen definierten Mittelwert und kann daher in Little's Gesetz nicht verwendet werden.
  * *Feedback:* Falsch. Eine Normalverteilung hat sehr wohl den wohldefinierten Erwartungswert $\mu$; ihr Problem für Bedienzeiten sind mögliche negative Werte.
* [ ] (0%) Die Log-Normalverteilung liefert immer exakt konstante Bedienzeiten ohne Varianz, wodurch Warteschlangen kürzer bleiben.
  * *Feedback:* Falsch. Eine konstante Bedienzeit wäre deterministisch ($M/D/1$); die Log-Normalverteilung besitzt Varianz und vergrößert durch Rechtsschiefe sogar die Queue.
* [ ] (0%) Mit der Log-Normalverteilung lässt sich die Future Event List ohne `PriorityQueue` rein linear in einem Array sortieren.
  * *Feedback:* Falsch. Die Wahl der Wahrscheinlichkeitsverteilung beeinflusst die erzeugten Zeitdauern, ändert aber nichts an der FEL-Datenstruktur.

**Musterherleitung & Gesamt-Feedback:**

**Begründung:** Bedienzeiten müssen aus Kausalitätsgründen strikt positiv sein ($\tau > 0$). Eine Normalverteilung kann negative Werte ziehen, während $X = \exp(\mu_{\ln} + \sigma_{\ln} Z)$ stets positiv und typisch rechtsschief ist.

---

## Frage 7 [Q04_T05_Q7]: C#-Code-Diagnose: Fehlerhafte Bestandsstatistik in DES *(multichoice, 1.0 Pkt.)*

In einer diskreten Ereignissimulation weicht der berechnete zeitlich gemittelte Bestand `meanL` systematisch von Little's Gesetz ab:

```csharp
double dt = ev.Time - clock;
L += ev.DeltaL;
areaUnderL += L * dt;
clock = ev.Time;
```

Welcher konkrete Fehler in dieser Ereignisbehandlung verfälscht das Integral `areaUnderL`?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** `L` wird vor der Flächenberechnung verändert, sodass der neue Bestand über das bereits vergangene Intervall `dt` integriert wird.
  * *Feedback:* Richtig! Während des vergangenen Intervalls `dt` lag noch der *alte* Bestand `L` vor; `areaUnderL += L * dt` muss daher zwingend vor `L += ev.DeltaL` stehen.
* [ ] (0%) Die Zeitdifferenz `dt` muss als `clock - ev.Time` gebildet werden, damit Abgänge den Flächeninhalt entsprechend reduzieren.
  * *Feedback:* Falsch. Die Zeitdifferenz `dt = ev.Time - clock` ist stets positiv (`dt >= 0`); Abgänge verringern nicht die Fläche, sondern senken `L` für das folgende Intervall.
* [ ] (0%) Die Variable `L` darf bei einem `Departure`-Ereignis nicht dekrementiert werden, solange `areaUnderL` positiv ist.
  * *Feedback:* Falsch. Bei jedem `Departure` verlässt eine Einheit das System, sodass `L` korrekt um `1` sinkt (`DeltaL = -1`).
* [ ] (0%) Das Produkt `L * dt` muss in jedem Ereignisschritt durch `ev.Time` geteilt werden, bevor es aufsummiert wird.
  * *Feedback:* Falsch. Die Division durch die gesamte Simulationsdauer erfolgt erst ein einziges Mal am Ende der Simulation (`areaUnderL / clock`).

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Während des Zeitintervalls $[t_{\text{alt}}, t_{\text{neu}})$ war der Zustand vor dem Ereignis aktiv. Daher gilt immer: zuerst `areaUnderL += L * dt;`, erst danach `L += ev.DeltaL;` und `clock = ev.Time;`.

---

## Frage 8 [Q04_T05_Q8]: Systemanalyse: Expliziter Euler, Impliziter Euler & Euler-Cromer (Kapitel 08) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen zum Vergleich von Explizitem Euler, Implizitem Euler und Euler-Cromer sind fachlich zutreffend?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Der implizite Euler liest die Steigung am Zielpunkt $(t_{k+1}, \mathbf{x}_{k+1})$ ab und führt bei nichtlinearen Systemen auf ein Gleichungssystem.
  * *Feedback:* Richtig! Da $\mathbf{x}_{k+1}$ auf beiden Seiten der Gleichung steht, muss beim impliziten Euler in jedem Schritt aufgelöst bzw. iteriert werden.
* [x] **(50%)** Beim Euler-Cromer-Verfahren wird im mechanischen System zuerst die Geschwindigkeit aktualisiert und anschließend direkt für die Position genutzt.
  * *Feedback:* Richtig! Dieser Zeilentausch (`v_next` vor `x_next`) macht das Verfahren symplektisch und verhindert Energieexplosionen am Federpendel.
* [ ] (-50%) Der explizite Euler besitzt die globale Konvergenzordnung zwei und halbiert seinen Fehler bei Verdopplung der Zeitschrittweite.
  * *Feedback:* Falsch. Der explizite Euler hat lediglich Ordnung $p = 1$: Eine Halbierung von $h$ halbiert den globalen Fehler, eine Verdopplung verdoppelt ihn.
* [ ] (-50%) Das implizite Euler-Verfahren wird bei zunehmender Steifigkeit einer Differentialgleichung schneller instabil als der explizite Euler.
  * *Feedback:* Falsch. Genau umgekehrt ist der implizite Euler A-stabil und bleibt auch bei steifen Systemen und großen Schrittweiten stabil.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** Der implizite Euler wertet am Zielpunkt aus und bleibt bei steifen Systemen stabil; Euler-Cromer tauscht beim mechanischen Schwinger die Update-Reihenfolge (`v` vor `x`) zur Energieerhaltung.
