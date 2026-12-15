# Quiz 02 - Test 04 (Prüfungstest): Vertikales Letterboxing, Welford-Varianz & Box-Plot-IQR

**Test-ID:** `Test_04_Pruefung`  
**Kategorie:** `$course$/Quiz_02_Termin_05/Test_04_Pruefung`  
**Status:** 🔴 Prüfungstest (Klausurpool)

---

## Frage 1 [Q02_T04_Q1]: Affine 2D-Transformation: Vertikaler Letterboxing-Offset und Y-Screen-Position *(cloze, 2.0 Pkt.)*

Ein Portalkran mit der Breite $\Delta X = 25\,\text{m}$ ($x_{\min}=0\,\text{m}$, $x_{\max}=25\,\text{m}$) und der Höhe $\Delta Y = 5\,\text{m}$ ($y_{\min}=0\,\text{m}$, $y_{\max}=5\,\text{m}$) wird auf einem WPF-Canvas der Gesamthöhe $H_{\text{canvas}} = 460\,\text{px}$ mit umlaufendem Rand $\text{margin} = 30\,\text{px}$ dargestellt. Die nutzbare Zeichenfläche beträgt $W_{\text{eff}} = 500\,\text{px}$ mal $H_{\text{eff}} = 400\,\text{px}$. Der uniforme Skalierungsfaktor wurde bereits zu $s = 20\,\text{px/m}$ bestimmt.

**a)** Berechnen Sie den gesamten vertikalen Randabstand $\text{offset}_Y$ (in $\text{px}$) vom unteren Canvas-Rand bis zur Bauteilunterkante $y_{\min}=0\,\text{m}$ (inklusive `margin` und vertikaler Letterboxing-Zentrierung): {1:NUMERICAL:=180:0.5#Exakt! Belegte Höhe = 5 * 20 = 100 px; Freiraum = 400 - 100 = 300 px; offset_Y = 30 + 300/2 = 180 px.~%50%150:0.5#Teilpunkte: 150 px ist nur der halbe Freiraum (400-100)/2 ohne den unteren Rand margin = 30 px.}

**b)** Berechnen Sie die vertikale Bildschirmkoordinate $Y_{\text{screen}}$ (in $\text{px}$) für die Laufkatze auf Höhe $y = 4{,}0\,\text{m}$ unter Beachtung der WPF-Y-Inversion: {1:NUMERICAL:=200:0.5#Richtig! Y_screen = 460 - (180 + 4.0 * 20) = 460 - 260 = 200 px.~%50%260:0.5#Teilpunkte: 260 px ist der Abstand vom unteren Rand ohne Y-Inversion (460 - 260 = 200 px).}


**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:**

  * **Belegte Höhe:** $H_{\text{used}} = \Delta Y \cdot s = 5\,\text{m} \cdot 20\,\text{px/m} = 100\,\text{px}$.

  * **Vertikaler Offset:** $\text{offset}_Y = \text{margin} + \frac{H_{\text{eff}} - H_{\text{used}}}{2} = 30 + \frac{400 - 100}{2} = 180\,\text{px}$.

  * **Y-Screen mit Inversion:** $Y_{\text{screen}} = H_{\text{canvas}} - (\text{offset}_Y + y \cdot s) = 460 - (180 + 80) = 200\,\text{px}$.

---

## Frage 2 [Q02_T04_Q2]: Welford-Online-Algorithmus: Empirische Stichprobenvarianz aus M2 berechnen *(numerical, 1.5 Pkt.)*

Nach $k = 9$ Kraftmessungen an einer Hydraulikpresse enthält das Welford-Statistikobjekt den laufenden Mittelwert $\mu_9 = 45{,}0\,\text{kN}$ sowie die kumulierte Abweichungsquadratsumme $M_{2,9} = 72{,}0\,\text{kN}^2$.

Berechnen Sie die erwartungstreue empirische Stichprobenvarianz $s^2$ (in $\text{kN}^2$) dieser Messreihe.

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `9` (± `0.05`) → 100%:** Exakt! Mit Bessel-Korrektur gilt s^2 = M2 / (k - 1) = 72.0 / (9 - 1) = 72.0 / 8 = 9.0 kN^2.
* **Wert `8` (± `0.05`) → 50%:** Teilpunkte: Sie haben durch k = 9 (Populationsvarianz) statt durch k - 1 = 8 (erwartungstreue Stichprobenvarianz) geteilt.
* **Wert `3` (± `0.05`) → 50%:** Teilpunkte: 3.0 kN ist die Standardabweichung s = sqrt(9), gefragt war aber die Varianz s^2 = 9.0 kN^2.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:** Für die erwartungstreue Stichprobenvarianz gilt $s^2 = \frac{M_{2,k}}{k - 1} = \frac{72{,}0}{9 - 1} = 9{,}0\,\text{kN}^2$.

---

## Frage 3 [Q02_T04_Q3]: C#-Code-Tracing: Zeitachse bei `Signal` über `XOffset` und `Period` *(numerical, 1.5 Pkt.)*

Für eine äquidistante Messreihe mit `Add.Signal(ys)` in ScottPlot 5 werden Startzeitpunkt und Abtastschrittweite (in Sekunden) konfiguriert:

```csharp
double xOffset = 2.0;   // Startzeit t0 in s
double period = 0.005;  // Abtastintervall dt in s (200 Hz)
int index = 400;        // Sample-Index im Array ys
double timestamp = xOffset + index * period;
```

Welchen numerischen Wert (in $\text{s}$) erhält `timestamp`?

**Automatische Bewertung & Teilpunkte (`numerical`):**
* **Wert `4.0` (± `0.01`) → 100%:** Richtig! timestamp = 2.0 + 400 * 0.005 = 2.0 + 2.0 = 4.0 s.
* **Wert `2.0` (± `0.01`) → 50%:** Teilpunkte: Sie haben die verstrichene Zeitspanne index * period = 2.0 s berechnet, aber den Startzeitpunkt xOffset = 2.0 s vergessen.

**Musterherleitung & Gesamt-Feedback:**

**Musterherleitung:** Bei `Add.Signal` berechnet sich die X-Koordinate in $\mathcal{O}(1)$ ohne separates X-Array als $t_i = \text{XOffset} + i \cdot \text{Period} = 2{,}0 + 400 \cdot 0{,}005 = 4{,}0\,\text{s}$.

---

## Frage 4 [Q02_T04_Q4]: C#-Code-Lückentext: Allokationsfreier Ringpuffer (Circular Buffer) – Einfügen & Überschreiben *(gapselect, 1.0 Pkt.)*

Vervollständigen Sie die Methode `Push(double val)` eines allokationsfreien Ringpuffers fester Kapazität `Capacity`, der bei vollem Puffer das älteste Element am Index `_head` überschreibt:

```csharp
public void Push(double val)
{
    int writeIdx = (_head + _count) % [[1]];
    _buffer[writeIdx] = val;
    if (_count < Capacity)
        [[2]]++;
    else
        _head = (_head + 1) % [[3]];
}
```

**Dropdown-Optionen (`gapselect`):**
* `[[1]]` (Gruppe 1): `Capacity`
* `[[2]]` (Gruppe 2): `_count`
* `[[3]]` (Gruppe 3): `Capacity`
* `[[4]]` (Gruppe 1): `_count`
* `[[5]]` (Gruppe 1): `_head`
* `[[6]]` (Gruppe 2): `_head`
* `[[7]]` (Gruppe 2): `writeIdx`
* `[[8]]` (Gruppe 3): `_count`
* `[[9]]` (Gruppe 3): `writeIdx`

**Musterherleitung & Gesamt-Feedback:**

**Erklärung:** Der Schreibindex wickelt sich mittels Modulo `Capacity` um das Array-Ende. Solange der Puffer noch nicht voll ist, wächst `_count`; sobald `_count == Capacity` erreicht ist, wandert der Lesezeiger `_head` mit Modulo `Capacity` um eins weiter.

---

## Frage 5 [Q02_T04_Q5]: Pipeline-Reihenfolge: Numerisch stabiler Einzelschritt im Welford-Online-Algorithmus *(ddwtos, 1.0 Pkt.)*

Bringen Sie die **vier Rechenschritte des Welford-Online-Algorithmus** beim Eintreffen eines neuen Messwerts $x_k$ in die zwingend erforderliche Ausführungsreihenfolge:

**Schritt 1:** [[1]] (Stichprobenumfang erhöhen und Differenz zum bisherigen Mittelwert bilden)  

**Schritt 2:** [[2]] (Laufenden Mittelwert anteilig mit dem neuen Stichprobenumfang korrigieren)  

**Schritt 3:** [[3]] (Differenz des Messwerts zum bereits aktualisierten neuen Mittelwert bestimmen)  

**Schritt 4:** [[4]] (Produkt aus alter und neuer Differenz zur Quadratsumme addieren)

**Drag-and-Drop-Bausteine (`ddwtos`):**
* `[[1]]` (Gruppe 1): `k = k + 1 und Delta_1 = x_k - mu_{k-1}`
* `[[2]]` (Gruppe 1): `mu_k = mu_{k-1} + Delta_1 / k`
* `[[3]]` (Gruppe 1): `Delta_2 = x_k - mu_k`
* `[[4]]` (Gruppe 1): `M2_k = M2_{k-1} + Delta_1 * Delta_2`
* `[[5]]` (Gruppe 1): `M2_k = M2_{k-1} + x_k * x_k - mu_k * mu_k`
* `[[6]]` (Gruppe 1): `mu_k = (mu_{k-1} + x_k) / 2.0`

**Musterherleitung & Gesamt-Feedback:**

**Welford-Reihenfolge:** Entscheidend ist, dass $\Delta_1$ vor dem Mittelwert-Update und $\Delta_2$ *nach* dem Mittelwert-Update berechnet wird, damit $\Delta_1 \cdot \Delta_2$ exakt die neue Quadratsumme liefert.

---

## Frage 6 [Q02_T04_Q6]: Koordinatentransformation: Warum anisotrope Skalierung (sx != sy) in CAD-Zeichnungen verboten ist *(multichoice, 1.0 Pkt.)*

Was passiert geometrisch mit einer technischen 2D-Konstruktionszeichnung, wenn man beim Anpassen an ein breitformatiges WPF-Canvas die horizontale Skalierung $s_x = W_{\text{eff}} / \Delta X$ und die vertikale Skalierung $s_y = H_{\text{eff}} / \Delta Y$ getrennt ohne Minimumbildung anwendet ($s_x \neq s_y$)?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Kreise entarten zu Ellipsen, rechte Winkel zwischen Stäben und Maßhilfslinien gehen verloren und schräge Stablängen werden richtungsabhängig verzerrt.
  * *Feedback:* Richtig! Nur eine uniforme Skalierung (s_x = s_y = min) ist winkeltreu (konform) und erhält das Verhältnis aller Längen unabhängig von der Orientierung.
* [ ] (0%) Die Bauteilgeometrie wird zwar proportional gestaucht, rechte Winkel zwischen Stäben bleiben bei einer affinen Skalierung aber stets erhalten.
  * *Feedback:* Falsch. Nur eine uniforme Skalierung (sx == sy) ist winkeltreu; unterschiedliche Maßstäbe verzerren alle schrägen Winkel im Bauteil.
* [ ] (0%) Die Koordinatenachsen werden korrekt skaliert, jedoch verschiebt sich der Bauteil-Ursprung automatisch aus dem sichtbaren Bereich des Canvas heraus.
  * *Feedback:* Falsch. Der Ursprung bleibt durch die Offsets sichtbar, aber die geometrischen Proportionen und Winkel werden richtungsabhängig verzerrt.
* [ ] (0%) Horizontale und vertikale Stäbe werden korrekt dargestellt, aber die Pfeilspitzen im Screen Space verlieren ihre konstante Pixelgröße.
  * *Feedback:* Falsch. Da Pfeilspitzen erst nach der Transformation im Screen Space konstruiert werden, behalten sie ihre Pixelgröße, während die Stäbe selbst verzerrt werden.

**Musterherleitung & Gesamt-Feedback:**

**Geometrisches Prinzip:** Technische Zeichnungen erfordern Winkeltreue. Wenn $s_x \neq s_y$ ist, steht ein im World Space konstruierter Normalenvektor im Screen Space nicht mehr senkrecht auf dem Stab!

---

## Frage 7 [Q02_T04_Q7]: C#-Bug-Diagnose: Speicherleck durch Canvas.Children.Add ohne Clear im Render-Loop *(multichoice, 1.0 Pkt.)*

In einer dynamischen Kinematik-Simulation wird die Methode `DrawMechanism()` 60-mal pro Sekunde vom `CompositionTarget.Rendering`-Event aufgerufen. Nach zwei Minuten wird das Programm extrem träge und belegt mehrere Gigabyte RAM:

```csharp
void DrawMechanism() {
    foreach (var bar in _bars) {
        var line = new Line { X1 = bar.X1, Y1 = bar.Y1, X2 = bar.X2, Y2 = bar.Y2, Stroke = _pen };
        SimCanvas.Children.Add(line);
    }
}
```

Was ist die Ursache für diesen Speicher- und Performance-Einbruch?

**Antwortoptionen (Single-Choice):**
* [x] **(100%)** Es fehlt SimCanvas.Children.Clear() vor der Schleife, sodass in jedem Frame neue Line-Objekte über die alten gestapelt werden und der Visual Tree endlos wächst.
  * *Feedback:* Exakt! Im Retained Mode von WPF bleiben alle hinzugefügten Kinder dauerhaft im Speicher und werden in jedem Frame mitgerendert, bis man sie entfernt oder wiederverwendet.
* [ ] (0%) Das Zuweisen des statischen Feldes _pen an tausende Line-Objekte verhindert die Freigabe durch den Garbage Collector und blockiert den UI-Thread.
  * *Feedback:* Falsch. Ein geteiltes, eingefrorenes Brush/Pen-Objekt ist sogar Best Practice; das Problem ist, dass die Line-Objekte selbst nie aus Children entfernt werden.
* [ ] (0%) Das Event CompositionTarget.Rendering wird rekursiv durch jedes Hinzufügen eines Kindes zu SimCanvas.Children erneut ausgelöst (Endlosschleife).
  * *Feedback:* Falsch. CompositionTarget.Rendering feuert synchron zum Frame-Takt (z. B. 60 Hz); die Verlangsamung entsteht durch den unbegrenzt wachsenden Visual Tree.
* [ ] (0%) Durch das direkte Ändern von SimCanvas.Children außerhalb eines Dispatcher.Invoke-Blocks entsteht ein Speicherleck in der WPF-Renderpipeline.
  * *Feedback:* Falsch. CompositionTarget.Rendering läuft bereits auf dem UI-Thread; das Speicherleck entsteht allein dadurch, dass alte Linien nicht gelöscht werden.

**Musterherleitung & Gesamt-Feedback:**

**Lösung:** Entweder ruft man zu Beginn von `DrawMechanism()` `SimCanvas.Children.Clear()` auf, oder – noch besser – man legt die `Line`-Instanzen einmalig an und aktualisiert im Renderloop nur deren Koordinaten `X1, Y1, X2, Y2`.

---

## Frage 8 [Q02_T04_Q8]: Systemanalyse: ScottPlot 5 DataStreamer-Darstellungsmodi (Wipe vs. Scroll) *(multichoice, 1.0 Pkt.)*

Welche **zwei** Aussagen beschreiben die Funktionsweise des `DataStreamer` in **ScottPlot 5** bei der Echtzeit-Visualisierung kontinuierlicher Sensorsignale korrekt?

**Antwortoptionen (Multiple-Select):**
* [x] **(50%)** Im Wipe-Modus (EKG-Ansicht) wandert ein Schreibzeiger von links nach rechts durch das feste Array und überschreibt zyklisch die ältesten Messwerte vor einer kleinen Lücke.
  * *Feedback:* Richtig! Wie bei einem medizinischen Patientenmonitor bleibt die Kurve an Ort und Stelle stehen, während der Cursor die ältesten Daten überschreibt.
* [x] **(50%)** Da der DataStreamer intern ein vorallokiertes Array fester Länge wiederverwendet, löst das Hinzufügen neuer Messwerte via Add() keine Heap-Allokationen aus.
  * *Feedback:* Richtig! Durch die feste Puffergröße arbeitet DataStreamer.Add() in O(1) ohne Garbage-Collector-Belastung.
* [ ] (-50%) Der DataStreamer vergrößert sein internes Array bei jedem Aufruf von Add() automatisch auf das Doppelte, um sämtliche historischen Daten seit Programmstart zu sichern.
  * *Feedback:* Falsch. Das beschreibt den wachsenden DataLogger, nicht den auf eine feste Fensterbreite begrenzten DataStreamer.
* [ ] (-50%) Für jeden neuen Messwert im DataStreamer muss ein vollständiger Zeitstempel vom Typ DateTime übergeben werden, da äquidistante Abtastung nicht unterstützt wird.
  * *Feedback:* Falsch. DataStreamer arbeitet gerade mit äquidistanter Abtastung (Period) und nimmt über Add(double value) reine Y-Werte entgegen.

**Musterherleitung & Gesamt-Feedback:**

**Zusammenfassung:** `DataStreamer` nutzt einen festen Ringpuffer für die letzten $N$ Samples und bietet die Ansichten `ViewWipeRight()` (stehende Kurve mit Überschreib-Cursor) sowie `ViewScrollLeft()` (durchlaufendes Band).

---
