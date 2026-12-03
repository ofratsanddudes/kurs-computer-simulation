# Termin 07 – Track A: Portalkran-FEM-Verformung unter Wanderlast

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling  
**Studiengang:** B.Sc. Automatisierungstechnik, 5. Semester, FH OÖ Campus Wels  
**Technologie:** C# 12 / .NET 8, WPF Canvas, MathNet.Numerics 5.0 (`DenseMatrix`, `Cholesky`), System.Text.Json, rein statisch  
**Basis:** meine Hausübung Termin 03 (Stufe B – Track A, 2D-CAD Fachwerkträger-Editor)

Ein 24 m langer Fachwerkträger eines Portalkrans wird mit der direkten Steifigkeitsmethode berechnet. Datenmodell, JSON-Format, Koordinatentransformation (inkl. Zoom und Pan), Kraftpfeile und DIN-406-Bemaßung stammen aus meiner T03-Übung, die T03-Modelle (Pratt-Träger, Auslegerkran) lassen sich direkt durchrechnen. Eine Laufkatze fährt über den Obergurt. In jedem Inkrement wird die Last auf die Nachbarknoten verteilt und $\mathbf{K}_{ff}\mathbf{u}_f = \mathbf{f}_f$ per Cholesky gelöst. Danach werden Verformung, Stabkräfte, Lagerreaktionen und der Euler-Knicknachweis live im Canvas angezeigt.

---

## 1. Bedienung

| Element | Funktion |
| :--- | :--- |
| *Modell* | Portalkran 24 m (Standard), T03: Pratt-Träger, T03: Auslegerkran |
| *Laufbahn* | Laufkatze auf dem Obergurt oder hängend am Untergurt (je $x$-Spalte oberster bzw. unterster Knoten) |
| Slider *Laufkatzenlast* | Betrag der Last $F = 0 \dots 150$ kN (wirkt nach unten), Schritt 5 kN |
| *Nennlast 50 kN* / *Überlast 100 kN* | Laststufe direkt setzen |
| Slider *Position x* | Laufkatze von Hand verschieben (über die ganze Laufbahn) |
| *▶ Lastfahrt starten* | Laufkatze fährt mit 3 m/s von links nach rechts (Timer 50 ms, Schritt 0,15 m) und hält am Ende an |
| *Hüllwerte zurücksetzen* | setzt die Maximalwerte seit dem letzten Reset zurück (passiert auch bei Laststufenwechsel und Fahrtstart) |
| Slider *Überhöhung* | Verformung 1- bis 300-fach überhöht darstellen (Standard 100×) |
| *Stabkräfte beschriften* | $N$ in kN in Stabmitte ein-/ausblenden |
| Diagrammbereich unten | live: größte Durchbiegung und Knickausnutzung $\eta$ über der Laufkatzenposition, Marker an der aktuellen Position; Höhe über die Trennlinie verstellbar |
| *Kurve festhalten* / *Festgehaltene löschen* | aktuelle Kurve als gestrichelte Vergleichskurve einfrieren (z. B. 50 kN und 100 kN übereinander), bis zu 6 |
| *Diagramme als PNG speichern* / *Kranbild als PNG speichern* | Momentaufnahme in doppelter Auflösung für den Bericht (`docs/`); im Kranbild stehen Modell, F, x und Überhöhung oben links |
| Mausrad / rechte Maustaste ziehen | Zoom am Mauszeiger / Verschieben (Kamera aus T03), *Ansicht zurücksetzen* |
| *JSON Laden* / *JSON Speichern* | Tragwerk im Format meines T03-`TrussSerializer` laden bzw. speichern (in der T03-App öffenbar) |
| Statuszeile | max. Durchbiegung, max. Zug/Druck, Knicknachweis ($\eta$, Stab, $N_\text{knick}$), $\sum F_x$, $\sum F_y$, $\sum M$, Lagerkräfte, Hüllwerte |

**Darstellung** im dunklen Stil der T03-App: Blau = Zug, Rot = Druck, Grau = Nullstab, Gelb/Orange blinkend = Druckstab mit $|N| \ge N_\text{knick}$, grüne Pfeile = Lagerreaktionen, roter Pfeil = Laufkatzenlast, orange Lagersymbole und hellgraue DIN-406-Maßketten wie in T03. Die Linienstärke ist $w = 2 + 3\,|N|/N_\text{max}$.

---

## 2. Aufbau

```
Vorlage/
├── TrussFemSolver/                 Stufe 1 (Vorlage, Aufgaben 1.1–1.3)
├── TrussFemSolver.Tests/           Stufe 1, 5 Unit-Tests (Aufgabe 1.4)
├── TrussFemSolver.TrackA/          Track A (dieses Projekt)
│   ├── Models/                     aus T03: TrussGeometry (+ Portalkran), TrussSerializer (JSON)
│   ├── Geometry/                   aus T03: Transform2D (Auto-Fit, Zoom, Pan), VectorArrow (Pfeile, DIN 406)
│   ├── Rendering/                  aus T03: RenderStyles, TrussRenderer (Bemaßung)
│   │                               neu: FemRenderer, ChartRenderer, ChartScale, PngExporter
│   ├── Fem/                        FEM-Kern aus der Vorlage + Euler-Knicklast + Pivot-Prüfung
│   ├── Analysis/T03Bridge.cs       T03-Modell -> JSON -> T03TrussImporter -> FEM, Wandlager-Regel
│   ├── Analysis/PortalCrane.cs     Kranmodell, Laufbahn (Ober-/Untergurt), Lastverteilung
│   ├── Analysis/CraneAnalysis.cs   Inkrement lösen, Knicknachweis, Gleichgewicht, Lastfahrt
│   ├── Analysis/TubeSection.cs     Rohrquerschnitt A, I, i
│   ├── Analysis/LoadPathCurve.cs   Kurve über der Laufkatzenposition (für die Diagramme)
│   ├── MainWindow.xaml(.cs)        Oberfläche im T03-Stil, Lastfahrt, Telemetrie
│   └── docs/                       aus der App exportierte Diagramme und Kranbilder
└── TrussFemSolver.TrackA.Tests/    22 Unit-Tests (MSTest)
```

| Klasse | Aufgabe |
|---|---|
| `TrussElement` | Stab mit $\mathbf{K}_e$, Normalkraft $N$ und Euler-Knicklast `ComputeEulerBucklingLoad(D, t)` |
| `GlobalStiffnessMatrix` | Assemblierung, Blockpartitionierung in $f$/$p$, neu: `ClearExternalForces()` für die Wanderlast |
| `CholeskySolver` | $\mathbf{K}_{ff} = \mathbf{L}\mathbf{L}^\top$ mit Pivot-Prüfung, Lagerkräfte $\mathbf{f}_p = \mathbf{K}_{pf}\mathbf{u}_f$, $\sum F_x$, $\sum F_y$ |
| `TubeSection` | Kreisrohr $D \times t$ mit $A$, $I$ und Trägheitsradius $i$ |
| `PortalCrane` | Kranmodell aus einem T03-Modell, kennt Laufbahn und T03-Knotennamen, verteilt die Last |
| `T03Bridge` | T03-Datenmodell → FEM über das T03-JSON, Wandlager-Regel |
| `CraneAnalysis` | ein Inkrement: Last verteilen → lösen → Knicknachweis → Gleichgewicht, dazu `Sweep()` für die Lastfahrt |
| `TrussGeometry`, `TrussSerializer` | aus T03: Datenmodell in Weltkoordinaten [m]/[kN] und JSON-Import/-Export |
| `Transform2D`, `VectorArrow`, `RenderStyles`, `TrussRenderer` | aus T03: Abbildung Welt → Bildschirm mit Zoom/Pan, Kraftpfeile, eingefrorene Brushes, DIN-406-Maßketten |
| `FemRenderer` | zeichnet unverformtes/verformtes System, Lager, Reaktionen und Laufkatze mit den T03-Bausteinen |
| `LoadPathCurve` | sammelt je Laststellung (x, größte Durchbiegung, $\eta_\text{max}$); gleiche Position ersetzt den alten Wert |
| `ChartRenderer`, `ChartScale` | Liniendiagramme mit WPF-Shapes (kein Zusatzpaket): Achsen mit Teilung 1/2/2,5/5·10ⁿ, Grenzlinie $\eta = 1$, Legende, Positionsmarker |
| `PngExporter` | Bildschirmbereich als PNG über `RenderTargetBitmap` (in WPF enthalten) |

Track A ist ein eigenes Projekt in der gemeinsamen Projektmappe `TrussFemSolver.sln`. Stufe 1 bleibt im Projekt `TrussFemSolver`. Die T03-Dateien sind bis auf den Namespace unverändert übernommen (jeweils mit Kopfkommentar). Ergänzt wurden nur `CreatePortalCraneTruss()`, die FEM-Farben in `RenderStyles` und `DrawDimensionChains()` ist jetzt öffentlich. Der FEM-Kern ist nach `TrussFemSolver.TrackA/Fem` kopiert (Namespace `TrussFemSolver.TrackA.Fem`), damit Stufe 1 unverändert abgegeben werden kann.

Start: `TrussFemSolver.TrackA` als Startprojekt.  
Tests: `dotnet test` im Ordner `Vorlage` (alle 27 Tests) bzw. `dotnet test TrussFemSolver.TrackA.Tests`

---

## 3. Stufe 1 – Basisaufgabe

| Aufgabe | Umsetzung |
|---|---|
| 1.1 Normalkraft | `ComputeNormalForce()`: $\Delta L = c\,(u_{x2}-u_{x1}) + s\,(u_{y2}-u_{y1})$, $\varepsilon = \Delta L/L$, $N = EA\,\varepsilon$. Dreieck: $N_1 = N_2 = -7{,}071$ kN, $N_3 = +5{,}000$ kN, $\max\lvert\sigma\rvert = 70{,}71$ MPa |
| 1.1 Canvas | `RenderCanvas()` zeichnet Festlager (volles Dreieck, Schraffur), Loselager (Rollenspur) und Wandlager (nur X fest). Rote Pfeile für Lasten, grüne für Reaktionen. Die Schleife läuft über die **Knoten**, nicht über die DOFs: So entsteht am Festlager ein Pfeil der Resultierenden $(F_x, F_y)$. Pfeile unter $10^{-6}$ kN werden nicht gezeichnet |
| 1.2 Auslegerkran | `CreateCantileverStage1Model()` mit 5 Knoten und 7 Stäben, $2N = 10 = M + r = 7 + 3$. Ergebnis: $u_{y5} = -13{,}007$ mm, $u_{x5} = -2{,}857$ mm, $F_{x1} = +20{,}00$ kN, $F_{y1} = +10{,}00$ kN, $F_{x2} = -20{,}00$ kN, Diagonalen $+14{,}14$ kN |
| 1.3 Singularität | ohne `FixDof(n1.DofX)` ist eine horizontale Starrkörperverschiebung möglich, $\mathbf{K}_{ff}$ hat einen Eigenwert 0 und ist nur positiv **semi**definit. `Cholesky()` wirft eine `ArgumentException`, `Solve()` verpackt sie in eine `InvalidOperationException`. Danach rückgängig gemacht |
| 1.4 Tests | Block in `TestStage1NormalForcesCantileverAndSingularity` einkommentiert, `dotnet test`: 5/5 bestanden |
| zusätzlich | Auto-Zoom: Die Bounding Box in `RenderCanvas()` umfasst unverformte **und** überhöht verformte Knoten. So bleibt das Fachwerk auch bei großer Last oder Überhöhung im Bild (in der Vorlage lief es bei z. B. −35 kN und 824× aus dem Fenster). Die Dropdown-Einträge für Stufe 2 verweisen auf das Projekt `TrussFemSolver.TrackA` |

---

## 4. FEM-Grundlagen

Elementsteifigkeitsmatrix eines Stabes mit $\vec n = (\cos\alpha,\ \sin\alpha)^\top$:

$$\mathbf{K}_e = \frac{EA}{L}\begin{bmatrix} \vec n\vec n^\top & -\vec n\vec n^\top \\ -\vec n\vec n^\top & \vec n\vec n^\top \end{bmatrix}$$

Nach der Assemblierung wird exakt partitioniert, ohne Penalty-Werte auf der Diagonale (mit $\mathbf{u}_p = \mathbf 0$):

$$\mathbf{K}_{ff}\,\mathbf{u}_f = \mathbf{f}_f, \qquad \mathbf{f}_p = \mathbf{K}_{pf}\,\mathbf{u}_f$$

$\mathbf{K}_{ff}$ ist symmetrisch positiv definit, solange das Tragwerk kein Mechanismus ist. Deshalb reicht Cholesky ($\mathbf{L}\mathbf{L}^\top$, etwa halber Aufwand von LU). Ist das Tragwerk ein Mechanismus, schlägt die Zerlegung fehl und das Programm meldet es, statt abzustürzen.

---

## 5. Track A – Portalkran unter Wanderlast

* **A.1 Topologie & T03:** Parallelgurtträger mit $L = 24$ m, $h = 3$ m und 8 Feldern zu je 3 m. Das ergibt **18 Knoten** (U1–U9 Untergurt, O1–O9 Obergurt) und **33 Stäbe**:

  | Stäbe | Gruppe | Länge |
  |---|---|---|
  | S1–S8 | Untergurt | 3 m |
  | S9–S16 | Obergurt (Laufbahn) | 3 m |
  | S17–S25 | Pfosten | 3 m |
  | S26–S33 | Diagonalen | $3\sqrt2 = 4{,}24$ m |

  Die Diagonalen fallen zur Feldmitte hin (Pratt-Fachwerk) und sind unter Schwerlast deshalb **Zugstäbe**. Das ist günstig, weil sie als längste Stäbe die kleinste Knicklast hätten ($N_\text{knick} = 95{,}8$ kN). Gelagert ist der Träger mit einem Festlager in U1 und einem Loselager in U9. Abzählkriterium: $2N = 36 = M + r = 33 + 3$, der Träger ist also statisch bestimmt.

  Alle Stäbe sind Rohre $80 \times 5$ mm mit $E = 210$ GPa:

  $$A = \tfrac{\pi}{4}(D^2 - d^2) = 1178{,}1\ \text{mm}^2, \qquad I = \tfrac{\pi}{64}(D^4 - d^4) = 832\,031\ \text{mm}^4$$

  Der Träger wird als T03-Modell erzeugt (`TrussGeometry.CreatePortalCraneTruss()`) und läuft über dieselbe Kette wie jede T03-Datei in die FEM, siehe Abschnitt 6. Gezeichnet wird mit meiner T03-Darstellung: `Transform2D` (Auto-Fit, Y-Achse nach oben, Zoom am Mauszeiger, Pan), `VectorArrow` für alle Kraftpfeile und die DIN-406-Maßketten aus `TrussRenderer`.

* **A.2 Wanderlast:** Die Laufkatze steht bei $x$ zwischen den Obergurtknoten $k$ und $k{+}1$. Die Last wird nach dem Hebelgesetz verteilt:

  $$\xi = \frac{x - x_k}{x_{k+1} - x_k}, \qquad F_k = F\,(1-\xi), \qquad F_{k+1} = F\,\xi$$

  In jedem Inkrement werden alle Lasten gelöscht (`ClearExternalForces()`), neu verteilt und das System gelöst. Der Lastslider wählt die Laststufe (Nennbetrieb 50 kN, Überlast bis 150 kN). Die Position läuft per Slider oder automatisch als Lastfahrt.

* **A.3 Darstellung:** Blau = Zug, Rot = Druck, Linienstärke $w = 2 + 3\,|N|/N_\text{max}$. Die Verformung wird überhöht dargestellt, die Knoten sitzen bei $\vec x + s\,\vec u$. Die Laufkatze folgt der verformten Laufbahn. Lagerreaktionen erscheinen als grüne Pfeile mit Pfeilspitze, die Last als roter Pfeil.

* **Diagramme in der App:** Unter dem Kran zeigen zwei Diagramme live, wie sich die größte Durchbiegung und die Knickausnutzung mit der Laufkatzenposition ändern (Einflusslinien). Die Kurve wächst mit jeder Laststellung. Mit *Kurve festhalten* lassen sich mehrere Laststufen vergleichen, mit dem PNG-Export landen sie im Bericht. Die Diagramme sind selbst auf einem Canvas gezeichnet: Das Aufgabenblatt erlaubt keine zusätzlichen NuGet-Pakete wie ScottPlot. `Transform2D` aus T03 passt hier nicht, weil sie isotrop skaliert (gleicher Maßstab in x und y, richtig für Geometrie), die Diagramme aber m auf der x-Achse und mm bzw. $\eta$ auf der y-Achse haben.

* **A.4 Knicknachweis & Gleichgewicht:** Für jeden Stab wird die Euler-Knicklast (Fall 2, beidseitig gelenkig, $s_k = L$) berechnet:

  $$N_\text{knick} = \frac{\pi^2 E I}{L^2} = \frac{\pi^2 \cdot 210\,000\ \tfrac{\text{N}}{\text{mm}^2} \cdot 832\,031\ \text{mm}^4}{(3000\ \text{mm})^2} = 191{,}6\ \text{kN}$$

  Die Ausnutzung ist $\eta = |N| / N_\text{knick}$, aber nur für Druckstäbe ($N < 0$). Bei $\eta \ge 1$ blinkt der Stab gelb/orange (Timer 400 ms).

  Die Schlankheit $\lambda = L/i = 3000 / 26{,}58 = 112{,}9$ liegt über $\lambda_1 \approx 93{,}9$ (S235). Die Stäbe knicken also elastisch, und die Euler-Formel ist anwendbar.

  In jedem Inkrement werden $\sum F_x$ und $\sum F_y$ über Lasten und Lagerreaktionen geprüft (Grenze $10^{-8}$ N). Zusätzlich wird das Momentengleichgewicht um den Ursprung geprüft, $\sum M = \sum (x\,F_y - y\,F_x)$, mit Grenze $10^{-6}$ Nm.

---

## 6. Verheiratung mit meiner T03-Übung

```
TrussGeometry (T03) ──TrussSerializer.ToJson──▶ T03-JSON ──T03TrussImporter──▶ GlobalStiffnessMatrix
       ▲                                                   (IDs -> 0..N-1, kN -> N, A = Rohr 80x5)
       └──────────────── JSON Speichern (in der T03-App öffenbar) ◀──────────────────┘
```

Jedes Modell, auch der 24-m-Kran, geht diesen Weg. Damit ist gleichzeitig getestet, dass meine T03-Exportdateien direkt als FEM-Eingabe funktionieren. Die T03-Knotennamen (U1, O3, …) werden für Beschriftung und Telemetrie mitgeführt.

**Wandlager-Regel:** T03 kennt beim Loselager keine Wirkungsrichtung, der Importer der Vorlage hält es immer vertikal. Beim Auslegerkran aus T03 sitzt das Loselager O1 aber senkrecht über dem Festlager U1. Vertikal gehalten könnte sich der Träger um U1 drehen, $\mathbf{K}_{ff}$ wäre singulär. Gemeint war es in T03 anders: Laut meiner T03-README nimmt O1 die horizontale Abstützkraft an der Wand auf. `T03Bridge.ApplyWallRollerRule()` stellt deshalb ein Loselager, das genau über oder unter einem Festlager liegt, auf horizontal um. Mit den T03-Lasten (40 kN an der Spitze, 20 kN in Feldmitte) ergibt das Momentengleichgewicht um U1:

$$\sum M_{U1} = 0: \quad -4\ \text{m}\cdot R_{O1,x} - (12 \cdot 40 + 6 \cdot 20)\ \text{kNm} = 0 \;\Rightarrow\; R_{O1,x} = -150\ \text{kN}, \quad R_{U1,x} = +150\ \text{kN}, \quad R_{U1,y} = 60\ \text{kN}$$

Die FEM liefert genau diese Werte (Unit-Test).

**Numerisch singuläre Matrix:** Ohne die Regel wirft `Cholesky()` beim Auslegerkran *keine* Exception. Exakt wäre ein Pivot 0, durch Rundungsfehler bleibt er aber bei etwa $10^{-16}$ relativ und die Verschiebungen explodieren ohne Meldung. Der Track-A-Solver prüft deshalb nach der Zerlegung jeden Pivot:

$$\frac{L_{ii}^2}{\max_j K_{jj}} \ge 10^{-10}$$

Die Modelle liegen bei $6\cdot10^{-3}$ bis $5\cdot10^{-2}$, der Mechanismus bei $8\cdot10^{-17}$. Die Schwelle trennt also sicher. Unterschreitet ein Pivot die Schwelle, meldet die App „K_ff nicht positiv definit (Mechanismus)“ statt falsche Ergebnisse zu zeigen.

**T03-Modelle unter der Laufkatze (50 kN, Rohr 80 × 5):**

| Modell | Stellung | $u_\text{max}$ | max. Zug / Druck | maßgebender Druckstab |
|---|---|---:|---:|---|
| Pratt-Träger 12 m | $x = 6$ m (Obergurt) | 4,19 mm | 47,2 / −47,2 kN | S11 (U1→O2, 4,72 m): $N_\text{knick} = 77{,}5$ kN, $\eta = 0{,}61$ |
| Auslegerkran 12 m | Spitze $x = 12$ m (Unter- oder Obergurt) | 31,1–31,3 mm | 142,7 / −150,0 kN | S1 (Untergurt an der Wand): $\eta = 0{,}78$ |

Beim Pratt-Träger aus T03 steigt die Enddiagonale zur Mitte hin an und wird deshalb gedrückt. Als längster Stab hat sie die kleinste Knicklast und knickt bei 100 kN Überlast ($\eta = 1{,}22$). Beim 24-m-Kran fallen die Diagonalen zur Mitte hin und sind gezogen, dort entscheidet der Obergurt.

---

## 7. Ergebnisse

### Laststellungen (symmetrisch, daher nur $x = 0 \dots 12$ m)

| $x$ [m] | $u_\text{max}$ 50 kN | max. Zug / Druck 50 kN [kN] | $\eta_\text{max}$ 50 kN | $u_\text{max}$ 100 kN | $\eta_\text{max}$ 100 kN |
|---:|---:|---:|---:|---:|---:|
| 0 | 0,61 mm | 0,0 / −50,0 | 0,26 (S17) | 1,21 mm | 0,52 |
| 3 | 6,76 mm | 61,9 / −43,8 | 0,23 (S9) | 13,51 mm | 0,46 |
| 6 | 12,37 mm | 75,0 / −75,0 | 0,39 (S10) | 24,75 mm | 0,78 |
| 9 | 16,25 mm | 93,8 / −93,8 | 0,49 (S11) | 32,50 mm | 0,98 |
| 12 | 18,59 mm | 75,0 / **−100,0** | 0,52 (S12/S13) | 37,17 mm | **1,04** |

* **Nennbetrieb 50 kN:** Der größte Druck tritt im Obergurt neben der Feldmitte auf. Er ist $|N_\text{max}| = 100$ kN, genau wie mit dem Ersatzbalken gerechnet: $M = FL/4 = 300$ kNm und $N = M/h = 100$ kN. Mit $\eta_\text{max} = 0{,}52$ ist der Träger auf der ganzen Fahrt knicksicher.
* **Überlast 100 kN:** In Feldmitte wird $|N| = 200\ \text{kN} > 191{,}6$ kN, S12 und S13 knicken. Das passiert aber nur, solange die Laufkatze ungefähr zwischen $x = 11{,}5$ und $12{,}5$ m steht (Auflösung 0,25 m). Bei $x = 9$ m liegt $\eta$ mit 0,98 knapp darunter.
* **150 kN:** Der kritische Bereich wächst auf etwa $5{,}25 \dots 18{,}75$ m.
* **Lagerkräfte:** Sie folgen dem Hebelgesetz, $A_y = F(1 - x/L)$ und $B_y = F\,x/L$, eine Horizontalreaktion gibt es nicht (Unit-Test für jede Position).
* **Gleichgewicht:** Über alle 291 Laststellungen der Lastfahrt (0,25-m-Schritte, 50/100/150 kN) bleiben $|\sum F_x|$ und $|\sum F_y|$ unter $10^{-9}$ N und $|\sum M|$ unter $10^{-8}$ Nm. Das liegt im Rahmen der Maschinengenauigkeit bei Kräften der Größenordnung $10^5$ N.

### Hüllkurven der Lastfahrt

Exportiert aus der App mit *Diagramme als PNG speichern*: Die Lastfahrten bei 50 und 100 kN sind mit *Kurve festhalten* eingefroren (gestrichelt), 150 kN ist die aktuelle Kurve (durchgezogen, Marker an der Laufkatzenposition beim Export). Links die größte Durchbiegung, rechts die Knickausnutzung über der Laufkatzenposition. Die Knicke in den Kurven liegen an den Obergurtknoten (alle 3 m), weil sich dort die Lastverteilung ändert. Die 50-kN-Kurve bleibt überall unter $\eta = 1$. Die 100-kN-Kurve erreicht die Knickgrenze nur in Feldmitte, die 150-kN-Kurve liegt etwa zwischen 5 und 19 m darüber.

![Lastfahrt – Hüllkurven](docs/lastfahrt_huellkurven.png)

### Verformung in Feldmitte

Exportiert aus der App mit *Kranbild als PNG speichern*, Laufkatze bei $x = 12$ m. Laststufe und Überhöhungsfaktor stehen jeweils oben links im Bild. Bei 100 kN blinken die Obergurtstäbe S12 und S13 neben der Laufkatze (gelb/orange, $|N| = 200 \ge 191{,}6$ kN). Bei 150 kN kommen S11 und S14 dazu, mit $|N| = 225$ kN.

![Verformung 50 kN](docs/verformung_50kN.png)

![Verformung 100 kN](docs/verformung_100kN.png)

![Verformung 150 kN](docs/verformung_150kN.png)

Der Obergurt wird gedrückt (rot), der Untergurt gezogen (blau), die Diagonalen sind gleichmäßig gezogen: $\tfrac{F}{2}\sqrt2$, also 35,4 kN bei 50 kN und 70,7 kN bei 100 kN. Die äußeren Untergurtstäbe S1 und S8 sind Nullstäbe. Der Pfosten unter der Laufkatze (O5–U5) trägt die volle Last, weil sich darunter die beiden Diagonalen treffen.

---

## 8. Unit-Tests

| Test | prüft |
|---|---|
| `TubeSection_80x5_GoldenReference` | $A = 1178{,}1$ mm², $I = 832\,031$ mm⁴ |
| `EulerBucklingLoad_Tube80x5_L3m_Is191_6kN` | $N_\text{knick} = 191{,}6$ kN, doppelte Länge → ¼ |
| `DefaultCrane_Topology_IsStaticallyDeterminate` | 18 Knoten, 33 Stäbe, $2N = M + r$ |
| `TrolleyLoad_IsDistributedByLeverRule` | Hebelgesetz, alte Last gelöscht, Begrenzung auf die Laufbahn |
| `NominalLoad_MidSpan_ChordForce100kN_AndSafe` | $\lvert N_\text{max}\rvert = 100$ kN, $\eta = 0{,}52$, kein Knicken |
| `Overload_MidSpan_TriggersEulerBuckling` | $N = -200$ kN, Knicken nur bei Druckstäben |
| `Reactions_FollowLeverRule_ForEveryPosition` | $A_y$, $B_y$ für $x = 0 \dots 24$ m |
| `Sweep_SatisfiesEquilibriumAtEveryIncrement` | $\sum F_x$, $\sum F_y < 10^{-8}$ N und $\sum M < 10^{-6}$ Nm in jedem Schritt |
| `Deflection_IsMirrorSymmetric_AndMaximalAtMidSpan` | Spiegelsymmetrie (deckt Indexfehler in der Assemblierung auf) |
| `PrattDiagonals_AreInTension_UnderGravityLoad` | Diagonalen $+35{,}36$ kN |
| `RemovingDiagonal_CreatesMechanism_CholeskyThrows` | Stab entfernt → Mechanismus → `InvalidOperationException` |
| `T03Import_UsesTopNodesAsTrack_AndDropsJsonLoads` | T03-JSON → Laufbahn, Querschnitt, JSON-Lasten verworfen |
| `DefaultCrane_IsBuiltFromT03Model_WithT03NodeNames` | Standardkran läuft über das T03-Modell, Namen U1/O5 |
| `T03JsonRoundTrip_PortalCrane_KeepsTopologyAndSupports` | `TrussSerializer` speichert und lädt den Kran verlustfrei |
| `T03PrattTruss_FromMyHomework_SymmetricLoads` | Pratt-Träger aus T03 mit seinen Lasten: $A_y = B_y = 35$ kN |
| `T03CantileverCrane_VerticalRollerAtWall_IsMechanism` | Auslegerkran ohne Wandlager-Regel → Pivot-Prüfung meldet Mechanismus |
| `T03CantileverCrane_WallRoller_ReactionsMatchMomentEquilibrium` | $R_{O1,x} = -150$ kN, $R_{U1,x} = +150$ kN, $R_{U1,y} = 60$ kN |
| `TrackSide_Bottom_UsesLowerChord_EvenForSlopedTopChord` | Laufbahn Ober-/Untergurt auch bei geneigtem Obergurt |
| `ChartScale_NiceSteps_And_Ticks` | Achsenteilung 1/2/2,5/5·10ⁿ, Aufrunden auf den nächsten Tick |
| `LoadPathCurve_SamePositionReplaces_PointsSortedByX` | Hin- und Herschieben ergibt keine doppelten Punkte |
| `LoadPathCurve_Snapshot_IsIndependentCopy` | festgehaltene Kurve bleibt beim Zurücksetzen erhalten |
| `LoadPathCurve_FromSweep_PeaksAtMidSpan` | Maximum 18,59 mm bei x = 12 m, $\eta_\text{max} = 0{,}52$ |

---

## 9. Didaktische Vorgreif-Sperre

Gemäß den Vorgaben für Termin 07:
* Rein **statische** Gleichungslösung. Die Lastfahrt ist eine Folge von Gleichgewichtszuständen ohne Masse, Dämpfung oder Zeitintegration.
* Lösung nur über `MathNet.Numerics` (`DenseMatrix`, `Cholesky`), keine zusätzlichen NuGet-Pakete.
* Lagerbedingungen über Blockpartitionierung, **keine** Penalty-Methode und kein Überschreiben von Zeilen mit 1 und 0.

---

## 10. Modellannahmen und Grenzen

* **Theorie 1. Ordnung:** Gleichgewicht am unverformten System, kleine Verschiebungen. Das ist zulässig, weil $u_\text{max}/L < 1/600$ bei Nennlast. Die überhöhte Darstellung ist nur Visualisierung.
* **Ideales Fachwerk:** gelenkige Knoten, nur Normalkräfte. Biegung im Obergurt durch die Laufkatze zwischen zwei Knoten wird nicht erfasst, weil die Last nur auf die Knoten verteilt wird.
* **Knicknachweis nach Euler** mit Knicklänge = Stablänge und ohne Sicherheitsbeiwerte oder Imperfektionen. Ein normgerechter Nachweis (Eurocode 3, Knickspannungslinien) würde deutlich früher versagen. Ausgeknickte Stäbe bleiben im Modell, die Steifigkeit wird nicht reduziert (kein Nachbeulverhalten).
* **Laufkatze als Einzellast**, ohne Eigengewicht des Trägers, ohne dynamischen Zuschlag beim Anfahren und Bremsen.
* **Spannung:** $\sigma = N/A$ erreicht bei 100 kN Überlast 170 MPa und bleibt damit unter der Streckgrenze von S235 (235 MPa). Maßgebend ist hier das Knicken, nicht das Fließen. Erst bei 150 kN (255 MPa) würde der Obergurt zusätzlich fließen. Das wird nicht geprüft, weil der Werkstoff linear-elastisch angenommen ist.
