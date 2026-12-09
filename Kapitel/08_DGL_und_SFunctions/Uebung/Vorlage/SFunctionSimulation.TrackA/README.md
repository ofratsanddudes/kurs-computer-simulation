# Termin 08 – Track A: Elektro-thermischer Servomotor, Solver-Vergleich & Derating

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling  
**Studiengang:** B.Sc. Automatisierungstechnik, 5. Semester, FH OÖ Campus Wels  
**Technologie:** C# 12 / .NET 8, WPF, ScottPlot 5.0.39, MSTest  
**Basis:** Vorlage `SFunctionSimulation` (Stufe 1) des Termins 08

Der DC-Servomotor einer CNC-Vorschubachse wird als S-Function modelliert und mit drei Integratoren gelöst: Euler (RK1), Heun (RK2) und klassisches Runge-Kutta 4. Gegenüber Stufe 1 kommt ein fünfter Zustand dazu, die Wicklungstemperatur $T_\text{Cu}$. Sie verändert den Ankerwiderstand, und ab 80 °C senkt ein thermisches Derating die zulässige Stellspannung. Das Anti-Windup Clamping arbeitet immer mit der aktuell gültigen (gederateten) Grenze. Ein Mehrstufen-Lastprofil zeigt, wie Erwärmung, Derating und Clamping zusammenspielen. Ein Benchmark misst den globalen Winkelfehler und die experimentelle Konvergenzordnung der drei Verfahren.

**Kurzfassung**
* **Stufe 1:** Euler explodiert ab etwa 50 ms Schrittweite, RK4 nicht. Anti-Windup verhindert das große Überschwingen nach einer Sättigung.
* **Track A, Solver:** Im glatten Fall gelten die Ordnungen 1 / 2 / 4. Mit Sättigung, Clamping und Derating fallen Heun und RK4 auf etwa Ordnung 1 zurück.
* **Track A, Thermik:** Derating senkt die Spitzentemperatur von 225 °C auf 140 °C. Dafür wird die Achse bei hoher Last zurückgedrückt, weil die abgesenkte Spannung nicht mehr reicht.

---

## 1. Bedienung

| Element | Funktion |
| :--- | :--- |
| *Sollwinkel w* | Zielwinkel der Motorwelle in rad (Standard 2 rad) |
| *Lastprofil* | Mehrstufen-Lastprofil 0,3 / 0,6 / 0,9 Nm (Standard), Dauerlast 0,6 Nm ab 0,5 s oder ohne Last |
| *Solver* / *Schrittweite h* / *Dauer* | Euler (RK1), Heun (RK2) oder RK4, $h$ in ms, Simulationsdauer in s |
| *Anti-Windup Clamping* | Conditional Integration ein/aus |
| *Thermisches Derating* | $u_\text{max}(T_\text{Cu})$ ein/aus (aus: immer 24 V) |
| *Vergleichsläufe einblenden* | rechnet zusätzlich θ ohne Anti-Windup (rot gestrichelt) und $T_\text{Cu}$ ohne Derating (grau gestrichelt) |
| *θ-Achse auf Sollwertbereich zoomen* | begrenzt die θ-Achse auf 0 … w (± Rand), um die Regelgüte am Sollwert zu sehen. Ohne Haken automatische Skalierung auf alle Werte |
| *Simulation starten* | rechnet alle Läufe und zeichnet die vier Zeitverläufe |
| *Plots als PNG speichern* | speichert alle Diagramme in `docs/` (1200 × 600 px) für diesen Bericht |
| Tab *Zeitverläufe* | θ(t) mit Sollwert · $u_A$ mit $\pm u_\text{max}(T_\text{Cu})$ und $x_i$ (rechte Achse) · $i_A$ mit $M_\text{last}$ (rechte Achse) · $T_\text{Cu}$ mit 80/120-°C-Linien |
| Tab *Solver-Vergleich* | Szenario wählen (glatt oder Lastprofil), Schrittweiten eingeben, *Benchmark starten*: Tabelle mit Fehler und Ordnung $p$, log-log-Diagramm |
| Statuszeile | $T_\text{Cu,max}$, Zeitpunkt $T_\text{Cu} > 80$ °C, $\max\lvert x_i\rvert$, $\theta(t_\text{end})$, Stabilität des Laufs |

Divergiert ein Lauf (NaN/Inf oder $\lvert x\rvert > 10^6$), wird er abgebrochen und die Statuszeile meldet den Zeitpunkt in Rot.

---

## 2. Aufbau

```
Vorlage/
├── SFunctionSimulation/                  Stufe 1 (Vorlage, Aufgaben 1.1–1.3)
├── SFunctionSimulation.Tests/            Stufe 1, 4 Unit-Tests (Aufgabe 1.4)
├── SFunctionSimulation.TrackA/           Track A (dieses Projekt)
│   ├── Core/ISFunction.cs                S-Function-Schnittstelle (aus der Vorlage)
│   ├── Solvers/                          EulerExplicitSolver, HeunSolver (neu), RungeKutta4Solver, SolverType
│   ├── Models/PidController.cs           aus Stufe 1, neu: Überladungen mit variablen Grenzen
│   ├── Models/ThermalDerating.cs         u_max(T_Cu)
│   ├── Models/ThermalServoMotor.cs       5-Zustands-Modell (elektrisch, mechanisch, thermisch)
│   ├── Analysis/LoadProfile.cs           stückweise konstantes M_last(t)
│   ├── Analysis/SimulationRunner.cs      Simulationslauf -> SimulationTrace
│   ├── Analysis/SolverBenchmark.cs       Fehler gegen RK4-Referenz, Konvergenzordnung
│   ├── Themes/DarkTheme.xaml             Dark Mode wie in Stufe 1
│   ├── MainWindow.xaml(.cs)              Oberfläche, 4 Zeitverläufe, Solver-Vergleich, PNG-Export
│   └── docs/                             Diagramme für diesen Bericht
└── SFunctionSimulation.TrackA.Tests/     16 Unit-Tests (MSTest)
```

| Klasse | Aufgabe |
|---|---|
| `ISFunction` | `ComputeDerivatives(t, x, u)` liefert $\dot{\mathbf x} = \mathbf f(t, \mathbf x, \mathbf u)$, `ComputeOutputs(t, x, u)` liefert $\mathbf y = \mathbf g(t, \mathbf x, \mathbf u)$ |
| `EulerExplicitSolver`, `HeunSolver`, `RungeKutta4Solver` | je ein Zeitschritt, seiteneffektfrei (der übergebene Zustand wird nie verändert, es wird immer ein neues Array zurückgegeben) |
| `OdeSolver` / `SolverType` | gemeinsamer Einstieg, damit UI und Benchmark den Solver austauschen können |
| `PidController` | Regelgesetz, Sättigung, Clamping. Die Grenzen werden als Parameter übergeben, damit das Derating ohne Seiteneffekte wirkt |
| `ThermalDerating` | lineare Absenkung 24 V → 12 V zwischen 80 °C und 120 °C |
| `ThermalServoMotor` | DGL-System mit 5 Zuständen, $R_A(T_\text{Cu})$, Verlustleistung, Kühlung |
| `LoadProfile` | Laststufen mit Start, Ende, Moment und Bezeichnung |
| `SimulationRunner` / `SimulationTrace` | Zeitschleife mit Divergenzerkennung, alle Verläufe als Listen, Auswertungen ($T_\text{max}$, Grenzverletzung) |
| `SolverBenchmark` | Referenzlauf RK4 mit $h_\text{ref} = 0{,}05$ ms, $\lVert\theta_h - \theta_\text{ref}\rVert_\infty$, Ordnung $p$ |

Track A ist ein eigenes Projekt in der gemeinsamen Projektmappe `SFunctionSimulation.sln`. Stufe 1 bleibt im Projekt `SFunctionSimulation` und kann unverändert abgegeben werden.

Start: `SFunctionSimulation.TrackA` als Startprojekt.  
Tests: `dotnet test` im Ordner `Vorlage` (alle 20 Tests) bzw. `dotnet test SFunctionSimulation.TrackA.Tests`

---

## 3. Stufe 1 – Basisaufgabe

| Aufgabe | Umsetzung |
|---|---|
| 1.1 Expliziter Euler | `Solvers/EulerExplicitSolver.cs`: $\mathbf x_{k+1} = \mathbf x_k + h\,\mathbf f(t_k, \mathbf x_k, \mathbf u_k)$. Im Fenster sind Solver (Euler/RK4) und Schrittweite wählbar. Ein divergierender Lauf wird abgebrochen und rot gemeldet |
| 1.2 `PidController` | `Models/PidController.cs` mit `ComputeControl(e, eDot, xi, out uSat, out uRaw)` und `ComputeIntegratorDerivative(e, uRaw)`. `DCMotorWithAntiWindup` ruft nur noch diese Klasse auf. `Kp`, `AntiWindupEnabled` usw. bleiben als Weiterleitungen am Motor, damit die Tests der Vorlage unverändert laufen |
| 1.3 Vergleichsplot | Jeder Klick rechnet beide Varianten. Oben: θ mit Clamping (blau) und ohne Anti-Windup (rot gestrichelt). Unten: $u_A$, $u_\text{raw}$ und $x_i$ auf eigener rechter Achse, Spannungsachse auf ±48 V begrenzt, damit das Einfrieren von $x_i$ sichtbar ist |
| 1.4 Tests | eigener Test `TestEulerExplicitInstabilityAndStabilityLimit`: Euler schaukelt beim Oszillator die Energie auf (Faktor ≈ 21 000 nach 1000 Schritten), am Motor konvergiert Euler bei 45 ms und divergiert bei 55 ms, RK4 bleibt bei 55 ms stabil. `dotnet test`: 4/4 bestanden |
| zusätzlich | Dark Mode, Legenden außerhalb der Diagramme, dunkles ComboBox-Template. Überschwingen bei $w = 0$ in rad statt in % (vorher Division durch null, Anzeige „∞ %“) |

**Stabilitätsgrenze im geschlossenen Kreis.** Das Aufgabenblatt rechnet mit dem elektrischen Eigenwert $\lambda_\text{el} \approx -R_A/L_A = -40\ \text{s}^{-1}$. Das gilt für den Motor ohne Regler (genau: $-38{,}97\ \text{s}^{-1}$, $h_\text{max} = 51{,}3$ ms). Mit PID verschieben sich die Eigenwerte des linearisierten, ungesättigten Kreises auf

$$\lambda_1 = -28{,}66, \qquad \lambda_{2,3} = -4{,}79 \pm 12{,}47\,j, \qquad \lambda_4 = -1{,}96 \quad [\text{s}^{-1}]$$

Die Euler-Bedingung $\lvert 1 + h\lambda_i \rvert \le 1$ für alle $i$ ergibt dann $h_\text{max} \approx 53{,}7$ ms. Bei 55 ms divergiert Euler im Regelkreis daher nur langsam (Faktor ≈ 1,006 pro Schritt). Solange der Aktor gesättigt ist, ist der Kreis praktisch offen, und dann gilt wieder $\lambda_\text{el}$. Deshalb explodiert Euler mit Lastsprung deutlich schneller.

**Anti-Windup im Standardszenario** (w = 10 rad, 2,5 Nm, RK4, h = 0,5 ms): Die Last ist größer als das maximale Motormoment $k_m U_\text{max}/R_A = 1{,}2$ Nm, die Welle wird also auf etwa −86 rad zurückgedreht. Mit Clamping bleibt $\max\lvert x_i\rvert = 0{,}62$, ohne Clamping wächst $x_i$ auf ≈ 122. Bei $t = 4$ s steht θ mit Clamping bei ≈ 26 rad, ohne bei ≈ 41 rad.

---

## 4. Grundlagen: S-Function und Solver

Die S-Function trennt das Modell vom Integrator. Das Modell beantwortet nur die Frage „wie schnell ändert sich der Zustand gerade?“, der Solver macht daraus den Schritt $\mathbf x_k \to \mathbf x_{k+1}$.

| Verfahren | Schritt | globaler Fehler | Stabilität (reeller Eigenwert $\lambda < 0$, $z = h\lambda$) |
|---|---|---|---|
| Euler (RK1) | $\mathbf x_{k+1} = \mathbf x_k + h\,\mathbf k_1$ | $O(h)$ | $\lvert 1 + z\rvert \le 1 \Rightarrow h \le 2/\lvert\lambda\rvert$ |
| Heun (RK2) | $\mathbf x_{k+1} = \mathbf x_k + \tfrac{h}{2}(\mathbf k_1 + \mathbf k_2)$, $\ \mathbf k_2 = \mathbf f(t_k + h, \mathbf x_k + h\mathbf k_1)$ | $O(h^2)$ | $\lvert 1 + z + z^2/2\rvert \le 1 \Rightarrow h \le 2/\lvert\lambda\rvert$ |
| RK4 | $\mathbf x_{k+1} = \mathbf x_k + \tfrac{h}{6}(\mathbf k_1 + 2\mathbf k_2 + 2\mathbf k_3 + \mathbf k_4)$ | $O(h^4)$ | $\lvert R(z)\rvert \le 1 \Rightarrow h \le 2{,}785/\lvert\lambda\rvert$ |

Heun ist auf der reellen Achse nicht stabiler als Euler, aber deutlich genauer. RK4 kostet vier Auswertungen pro Schritt, erlaubt etwa 39 % größere Schritte und ist um Größenordnungen genauer.

---

## 5. Track A – Umsetzung

* **A.1 Verfahrensvergleich:** `HeunSolver.Step` als Prädiktor-Korrektor (Euler-Schritt als Prädiktor, Mittelwert der Steigungen am Anfang und Ende). In der Oberfläche sind alle drei Verfahren und beliebige Schrittweiten wählbar. `SolverBenchmark` rechnet eine Referenz mit RK4 und $h_\text{ref} = 0{,}05$ ms und vergleicht an den gemeinsamen Zeitpunkten $t_k = k\,h$:

  $$e(h) = \max_k \bigl\lvert \theta_h(t_k) - \theta_\text{ref}(t_k) \bigr\rvert, \qquad p = \frac{\ln\bigl(e(h_1)/e(h_2)\bigr)}{\ln(h_1/h_2)}$$

  Die Schrittweite muss dafür ein ganzzahliges Vielfaches von $h_\text{ref}$ sein, sonst wirft der Benchmark eine Exception (bzw. rundet die Eingabe im UI darauf).

* **A.2 Thermisches Modell:** Zustandsvektor

  $$\mathbf x = [\,i_A,\ \omega,\ \theta,\ x_i,\ T_\text{Cu}\,]^\top, \qquad T_\text{Cu}(0) = T_\text{Amb} = 20\ ^\circ\text{C}$$

  $$L_A\,\dot i_A = u_A - R_A(T_\text{Cu})\,i_A - k_e\,\omega, \qquad J\,\dot\omega = k_m\,i_A - d\,\omega - M_\text{last}, \qquad \dot\theta = \omega$$

  $$R_A(T_\text{Cu}) = R_{A,20}\,\bigl(1 + \alpha_\text{Cu}\,(T_\text{Cu} - 20\ ^\circ\text{C})\bigr), \qquad C_\text{th}\,\dot T_\text{Cu} = \underbrace{R_A(T_\text{Cu})\,i_A^2}_{P_V} - \frac{T_\text{Cu} - T_\text{Amb}}{R_\text{th}}$$

  mit $R_{A,20} = 2$ Ω, $\alpha_\text{Cu} = 0{,}00393\ \text{K}^{-1}$, $C_\text{th} = 1{,}5$ J/K, $R_\text{th} = 2$ K/W. Die thermische Zeitkonstante ist $\tau_\text{th} = R_\text{th} C_\text{th} = 3$ s. Bei 80 °C ist $R_A = 2{,}47$ Ω, bei 120 °C $R_A = 2{,}79$ Ω (+39 %).

* **A.3 Derating & Lastprofil:**

  $$u_\text{max}(T_\text{Cu}) = \begin{cases} 24\ \text{V} & T_\text{Cu} \le 80\ ^\circ\text{C} \\ 24\ \text{V} - 12\ \text{V}\cdot\dfrac{T_\text{Cu} - 80}{40} & 80 < T_\text{Cu} < 120\ ^\circ\text{C} \\ 12\ \text{V} & T_\text{Cu} \ge 120\ ^\circ\text{C} \end{cases}$$

  `ThermalServoMotor` übergibt $\pm u_\text{max}(T_\text{Cu})$ in **jeder** Auswertung von $\mathbf f$ an `ComputeControl` und `ComputeIntegratorDerivative`. Damit reagiert das Clamping sofort auf die abgesenkte Grenze: Ein $u_\text{raw} = 15$ V ist bei 24 V ungesättigt, bei gederateten 12 V aber gesättigt, und der Integrator bleibt stehen (Test `Clamping_UsesDeratedLimit`). Weil die Grenze aus dem Zustand berechnet wird und nicht als Feld im Regler gespeichert ist, bleibt `ComputeDerivatives` frei von Seiteneffekten. Das ist wichtig, weil RK4 $\mathbf f$ viermal an verschiedenen Zwischenzuständen auswertet.

  Mehrstufen-Lastprofil (Bearbeitungsschritte einer Vorschubachse), Sollwinkel $w = 2$ rad, Dauer 8 s:

  | Zeit | $M_\text{last}$ | Bearbeitung |
  |---|---:|---|
  | 0 – 0,5 s | 0 | Positionieren |
  | 0,5 – 1,5 s | 0,3 Nm | Schlichten |
  | 1,5 – 3,0 s | 0,6 Nm | Schruppen |
  | 3,0 – 4,0 s | 0,9 Nm | Schwerzerspanung |
  | ab 4,0 s | 0 | Last weg, Achse muss zurück auf $w$ |

  Sollwert und Laststufen sind bewusst klein gewählt. Mit $C_\text{th} = 1{,}5$ J/K heizt schon die Anfahrt auf 10 rad (≈ 12 A für etwa 0,5 s) die Wicklung in 0,5 s über 80 °C, dann sähe man vom Lastprofil nichts mehr.

* **A.4 Validierung:** analytischer Grenzfall $\omega_\infty = 200$ rad/s, Benchmark mit $h \in \{0{,}5;\ 2;\ 10\}$ ms, Unit-Tests für Thermik, Derating und Clamping (Abschnitt 8).

---

## 6. Ergebnisse

### Analytischer Grenzfall

Offener Kreis, $u_A = 24$ V, $R_A$ konstant, $M_\text{last} = 0$:

$$\omega_\infty = \frac{k_m\,u_A}{R_A\,d + k_m\,k_e} = \frac{0{,}1 \cdot 24}{2 \cdot 0{,}001 + 0{,}1 \cdot 0{,}1} = \frac{2{,}4}{0{,}012} = 200\ \text{rad/s}$$

RK4 mit $h = 1$ ms erreicht bei $t = 8$ s den Endwert mit einer Abweichung unter 0,02 % (Test `IdleSpeed_ConstantResistance_Reaches200RadPerSecond`). Mit temperaturabhängigem $R_A$ wäre das kein fester Wert mehr, weil der Leerlaufstrom die Wicklung leicht erwärmt.

### Mehrstufen-Lastprofil (RK4, h = 0,5 ms, Clamping und Derating aktiv)

| $t$ [s] | θ [rad] | $i_A$ [A] | $u_A$ [V] | $u_\text{max}$ [V] | $x_i$ | $T_\text{Cu}$ [°C] | Phase |
|---:|---:|---:|---:|---:|---:|---:|---|
| 1,0 | 1,86 | 2,68 | 5,95 | 24,00 | 0,169 | 39,6 | Schlichten, regelt sauber |
| 2,0 | 1,75 | 5,55 | 13,22 | 24,00 | 0,416 | 65,8 | Schruppen |
| 2,36 | 1,81 | 6,06 | 14,95 | 24,00 | 0,492 | **79,9** | Derating beginnt |
| 3,0 | 1,90 | 6,00 | 15,95 | 16,87 | 0,579 | 103,8 | knapp unter der Grenze |
| 3,2 | 0,77 | 5,86 | 14,67 | 14,67 | **0,5804** | 111,1 | gesättigt, $x_i$ eingefroren |
| 4,0 | −27,89 | 6,13 | 12,00 | 12,00 | 0,5804 | 133,4 | Achse wird zurückgedrückt |
| 4,5 | −42,17 | 4,25 | 12,00 | 12,00 | 0,5804 | **139,7** | Maximum |
| 6,0 | 11,41 | −5,19 | −12,00 | 12,00 | 0,764 | 125,1 | Rückfahrt, Clamping wieder offen |
| 8,0 | 2,21 | −0,02 | −0,42 | 15,21 | 0,169 | 109,3 | fast wieder auf $w$ |

Vergleich der Varianten (gleiches Profil):

| Clamping | Derating | $T_\text{Cu,max}$ | $T_\text{Cu} > 80$ °C ab | θ min / max [rad] | θ(8 s) | $\max\lvert x_i\rvert$ |
|:---:|:---:|---:|---:|---:|---:|---:|
| ✓ | ✓ | 139,9 °C | 2,36 s | −42,2 / 14,4 | 2,21 | 0,76 |
| – | ✓ | 140,4 °C | 2,33 s | −43,0 / **98,0** | 82,68 | **81,2** |
| ✓ | – | **224,8 °C** | 2,36 s | −7,0 / 6,2 | 2,00 | 0,76 |
| – | – | 271,3 °C | 2,33 s | −15,5 / 23,5 | −9,51 | 9,90 |

In keinem Lauf überschreitet $\lvert u_A\rvert$ die gerade gültige Grenze $u_\text{max}(T_\text{Cu})$ (geprüft in jedem Zeitschritt, Abweichung exakt 0).

Diagramme des Standardszenarios (RK4, h = 0,5 ms; mit *Plots als PNG speichern* lassen sie sich aus der App neu erzeugen):

![Drehwinkel](docs/theta.png)
![Stellspannung und Integrator](docs/spannung_integrator.png)
![Ankerstrom und Last](docs/strom_last.png)
![Wicklungstemperatur](docs/temperatur.png)

### Solver-Benchmark (A.1 / A.4)

Referenz RK4 mit $h_\text{ref} = 0{,}05$ ms, Fehler $e = \max_k\lvert\theta_h - \theta_\text{ref}\rvert$ in rad.

**Glattes Szenario** ($w = 0{,}5$ rad, keine Last, 2 s): $u_\text{raw} \le 7{,}5$ V, also nie gesättigt, kein Clamping, kein Derating. Die rechte Seite $\mathbf f$ ist glatt.

| $h$ | Euler | $p$ | Heun | $p$ | RK4 | $p$ |
|---:|---:|---:|---:|---:|---:|---:|
| 0,5 ms | 2,25·10⁻³ | – | 4,35·10⁻⁶ | – | 2,39·10⁻¹¹ | – |
| 2 ms | 9,17·10⁻³ | 1,01 | 6,97·10⁻⁵ | 2,00 | 6,30·10⁻⁹ | 4,02 |
| 10 ms | 5,05·10⁻² | 1,06 | 1,76·10⁻³ | 2,01 | 4,61·10⁻⁶ | 4,10 |

**Mehrstufen-Lastprofil** (Abschnitt 5, 8 s, Clamping und Derating aktiv):

| $h$ | Euler | $p$ | Heun | $p$ | RK4 | $p$ |
|---:|---:|---:|---:|---:|---:|---:|
| 0,5 ms | 1,36·10⁻¹ | – | 3,05·10⁻³ | – | 4,07·10⁻³ | – |
| 2 ms | 5,69·10⁻¹ | 1,03 | 1,43·10⁻² | 1,11 | 1,05·10⁻² | 0,68 |
| 10 ms | 2,96 | 1,02 | 6,47·10⁻² | 0,94 | 2,79·10⁻² | 0,61 |

![Konvergenz glatt](docs/konvergenz_glatt.png)
![Konvergenz Lastprofil](docs/konvergenz_last.png)

Im glatten Fall sind es drei Geraden mit den Steigungen 1, 2 und 4. Im Lastprofil verlaufen Heun und RK4 flacher, RK4 sogar zackig.

---

## 7. Diskussion

**Konvergenzordnung.** Im glatten Szenario messe ich genau die Lehrbuchordnungen 1, 2 und 4. Halbiert man $h$, sinkt der Fehler bei RK4 um den Faktor 16. Mit Lastprofil brechen Heun und RK4 auf $p \approx 1$ und darunter ein, RK4 ist bei 0,5 ms sogar etwas ungenauer als Heun. Der Grund ist die rechte Seite $\mathbf f$: Sättigung und Derating haben Knicke, das Clamping schaltet $\dot x_i$ hart zwischen $e$ und $0$ um. Die Fehlerabschätzung $O(h^p)$ setzt aber voraus, dass $\mathbf f$ $p$-mal stetig differenzierbar ist. Ein Schaltzeitpunkt liegt fast nie auf dem Zeitgitter, und der Schritt über ihn hinweg verursacht einen lokalen Fehler der Größe $O(h)$. Das verschwindet nicht durch eine höhere Ordnung, sondern nur durch eine Nullstellensuche des Schaltzeitpunkts (Zero-Crossing Detection wie in Simulink). Die ist laut Vorgreif-Sperre ausdrücklich nicht erlaubt und kommt in Termin 10.

Praktische Folge: Für das Lastprofil bringt RK4 gegenüber Heun kaum etwas, kostet aber doppelt so viele Auswertungen. Euler ist dagegen bei jeder Schrittweite um etwa zwei Größenordnungen schlechter (2,96 rad Fehler bei 10 ms, das sind fast eine halbe Umdrehung).

**Stabilität und Temperatur.** Der schnellste Eigenwert der Strecke ist näherungsweise $-R_A/L_A$. Weil $R_A$ mit der Temperatur steigt, wird das System im heißen Zustand steifer:

| $T_\text{Cu}$ | $R_A$ | $\lambda_\text{el}$ (exakt) | $h_\text{max,Euler}$ |
|---:|---:|---:|---:|
| 20 °C | 2,000 Ω | −38,97 s⁻¹ | 51,3 ms |
| 120 °C | 2,786 Ω | −54,99 s⁻¹ | 36,4 ms |

Eine Schrittweite, die kalt noch stabil ist, kann also im Betrieb instabil werden. Test `EulerStabilityLimit_ShrinksWithHotWinding` zeigt das mit $h = 40$ ms.

**Was das Derating leistet und was nicht.** Ohne Derating erreicht die Wicklung 225 °C, mit Derating 140 °C. Ganz unter 120 °C bleibt sie aber nicht, und das hat zwei Gründe:

1. Bei 12 V und $R_A \approx 2{,}8$ Ω kann der Motor im Stillstand nur noch $k_m \cdot 12/2{,}8 \approx 0{,}43$ Nm aufbringen. Die Schwerzerspanung mit 0,9 Nm drückt die Achse deshalb bis −42 rad zurück. Die Welle dreht rückwärts ($\omega < 0$), und die Gegenspannung $k_e\omega$ addiert sich zur Klemmenspannung: $i_A = (u_A - k_e\omega)/R_A$. Bei $t = 4$ s ist $i_A = (12 + 5{,}78)/2{,}9 = 6{,}1$ A, obwohl nur 12 V anliegen.
2. Das Derating begrenzt die **Spannung**, nicht den Strom. Eine echte Antriebsregelung würde zusätzlich den Strom begrenzen (I²t-Überwachung) oder die Achse mit einer Störmeldung stillsetzen.

Mit einer Dauerlast von 0,6 Nm zeigt sich der Zielkonflikt noch deutlicher: Ohne Derating hält die Achse die Position (θ(8 s) = 1,97 rad), aber $T_\text{Cu}$ steigt auf 246 °C und noch weiter. Mit Derating fällt $u_\text{max}$ auf 12 V, das Moment reicht nicht mehr und die Achse wird bis −195 rad weggedrückt. Das Derating schützt die Wicklung also auf Kosten der Positioniergenauigkeit.

**Thermisches Durchgehen.** Weil $R_A$ mit $T_\text{Cu}$ steigt, koppelt die Temperatur positiv auf die Verlustleistung zurück. Bei festem Strom ergibt das stationäre Gleichgewicht

$$\Delta T_\infty = \frac{R_\text{th}\,R_{A,20}\,i_A^2}{1 - R_\text{th}\,R_{A,20}\,\alpha_\text{Cu}\,i_A^2}$$

Für $R_\text{th}\,R_{A,20}\,\alpha_\text{Cu}\,i_A^2 \ge 1$, also $i_A \ge 7{,}97$ A bzw. ein gehaltenes Moment ab etwa 0,8 Nm, gibt es **kein** Gleichgewicht mehr, und die Temperatur steigt unbegrenzt. Genau hier wird das Derating notwendig.

**Anti-Windup.** Während der Sättigung bleibt $x_i$ mit Clamping exakt bei 0,5804 stehen (horizontale Linie im Spannungsdiagramm von etwa 3,1 bis 5,7 s). Sobald das Vorzeichen von $e\cdot u_\text{raw}$ wechselt, integriert der Regler wieder normal (Test `MultiStage_IntegratorFreezesDuringSaturation_ThenResumes`). Ohne Clamping läuft $x_i$ auf 81 hoch, und nach dem Lastende schießt die Achse auf 98 rad, also fast 50-mal über den Sollwinkel von 2 rad hinaus.

---

## 8. Unit-Tests

| Test | prüft |
|---|---|
| `Heun_OneStep_MatchesHandCalculation` | $\dot x = -x$, $h = 0{,}1$: $x_1 = 0{,}905$ (Handrechnung) |
| `Solvers_HaveTheoreticalOrder_OnExponentialDecay` | Ordnung 1/2/4 an der exakten Lösung $e^{-t}$ |
| `Solvers_DoNotMutateInputState` | alle drei Solver sind seiteneffektfrei |
| `Benchmark_SmoothScenario_ShowsOrders_1_2_4` | Motor ohne Sättigung: gemessene Ordnung 1, 2, 4 (±0,15) |
| `Benchmark_LoadProfile_OrderCollapses_DueToNonSmoothRightHandSide` | mit Clamping/Derating: RK4 $p < 2$, Fehler trotzdem < 0,1 rad |
| `EulerStabilityLimit_ShrinksWithHotWinding` | $h = 40$ ms: bei 20 °C stabil, bei 120 °C divergent |
| `IdleSpeed_ConstantResistance_Reaches200RadPerSecond` | analytischer Grenzfall $\omega_\infty = 200$ rad/s bei 8 s, < 0,02 % |
| `CopperResistance_FollowsAlphaCu` | $R_A(20) = 2$ Ω, $R_A(80) = 2{,}4716$ Ω, $R_A(120) = 2{,}786$ Ω |
| `DeratingCurve_IsLinearBetween80And120` | 24 / 24 / 18 / 12 / 12 V bei 20 / 80 / 100 / 120 / 200 °C |
| `ThermalEquation_MatchesHandCalculation` | Aufheizen mit 5 A: $\dot T = 33{,}3$ K/s, Abkühlen von 60 °C: $\dot T = -13{,}3$ K/s |
| `ContinuousLoad_HeatsAbove80_AndDeratingLimitsVoltage` | Dauerlast: $T_\text{Cu} > 80$ °C, $\lvert u_A\rvert \le u_\text{max}(T_\text{Cu})$ in jedem Schritt, $u_\text{max}$ abgesenkt |
| `Derating_ReducesPeakTemperature` | Lastprofil: Derating senkt $T_\text{max}$ um mehr als 50 K |
| `Clamping_UsesDeratedLimit` | $u_\text{raw} = 15$ V: bei ±24 V wird integriert, bei ±12 V eingefroren |
| `Clamping_IsReversible_WhenErrorChangesSign` | gesättigt, aber $e\cdot u_\text{raw} < 0$: normal integrieren |
| `MultiStage_WithoutAntiWindup_IntegratorWindsUp` | ohne Clamping $x_i$ mehr als 10-mal größer und θ mehr als 5-mal stärker übergeschwungen |
| `MultiStage_IntegratorFreezesDuringSaturation_ThenResumes` | $x_i$ konstant (< 10⁻⁹) bei 3,7–3,9 s, danach wieder veränderlich |

`dotnet test`: 16/16 bestanden (zusammen mit Stufe 1: 20/20).

---

## 9. Didaktische Vorgreif-Sperre

Gemäß den Vorgaben für Termin 08:
* Nur Festschritt-Integratoren (Euler, Heun, RK4), **keine** Schrittweitensteuerung und **keine** Zero-Crossing-Wurzelsuche. Die Folgen für die Konvergenzordnung sind in Abschnitt 7 diskutiert.
* Keine diskrete Ereignissimulation (keine `PriorityQueue`, keine Ereignisliste). Das Lastprofil ist eine stückweise konstante Eingangsfunktion $M_\text{last}(t)$, die der Solver in jedem Schritt abfragt.
* Visualisierung nur mit ScottPlot 5 (wie in der Vorlage).

---

## 10. Modellannahmen und Grenzen

* **Ein thermischer Knoten:** Die ganze Wicklung hat eine Temperatur. Hotspots, Wärmeübergang ins Blechpaket und ins Gehäuse fehlen (in der Realität ein Mehrkörper-Wärmenetz mit Zeitkonstanten von Sekunden bis Minuten). $C_\text{th} = 1{,}5$ J/K ist laut Aufgabenblatt bewusst klein gewählt, damit die Erwärmung in wenigen Sekunden sichtbar wird. Eine echte Servomotorwicklung hat eher hunderte J/K.
* **$k_m$, $k_e$ temperaturunabhängig:** Bei Permanentmagnetmotoren sinkt die Magnetflussdichte mit der Temperatur, damit auch $k_m$ und $k_e$. Das ist nicht modelliert.
* **Derating nur auf die Spannung**, ohne Strombegrenzung und ohne Abschaltung bei Übertemperatur (Abschnitt 7).
* **Ideales Stellglied:** Die Spannung $u_A$ folgt dem Regler ohne Verzögerung. PWM, Totzeit und Abtastung des Reglers sind nicht modelliert, der PID ist zeitkontinuierlich.
* **D-Anteil auf den Istwert** ($\dot e = -\omega$), gilt nur für stückweise konstante Sollwerte.
* **Lastprofil mit Sprüngen:** Die Sprungzeitpunkte (0,5 / 1,5 / 3,0 / 4,0 s) liegen für alle untersuchten Schrittweiten auf dem Zeitgitter. Der Ordnungsverlust im Benchmark kommt deshalb von den zustandsabhängigen Schaltvorgängen (Sättigung, Clamping, Derating), nicht von den Lastsprüngen.
