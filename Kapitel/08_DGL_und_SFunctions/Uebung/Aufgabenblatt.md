# Aufgabenblatt 08: Kontinuierliche Dynamik, S-Function-Architektur & Anti-Windup

**Lehrveranstaltung:** Systemsimulation / Digitaler Zwilling  
**Studiengang:** B.Sc. Automatisierungstechnik, 5. Semester  
**Institution:** Fachhochschule Oberösterreich – Campus Wels  
**Bearbeitungsform:** Zweistufige Hausübung im 2er-Team (1 Woche)

| Stufe | Richtwert | Thema / Inhalt |
| :--- | :--- | :--- |
| **Stufe 1 (Basisaufgabe)** | ca. 60 Min. | `EulerExplicitSolver.Step`, `PidController` mit Clamping & 1D-Linearschlitten auf `SFunctionSimulation.sln` |
| **Stufe 2 – Track A (Industrie)** | ca. 3–4 h *(Wahl)* | 1D-Linearschlitten & Lastprofil (Verfahrensvergleich & Konvergenzordnung) |
| **Stufe 2 – Track B (Simulation Game)** | ca. 3–4 h *(Wahl)* | 1D-Drohnen-/Lander-Höhenregelung |

> [!IMPORTANT]
> **Technische Rahmenbedingungen**
> - **Plattform & Projekt:** C# 12 / .NET 8 oder .NET 10, bereitgestellte WPF-Projektmappe `Vorlage/SFunctionSimulation.sln` (ohne zusätzliche NuGet-Pakete)
> - **Zugelassene APIs:** `ISFunction`, RK4-/Heun-/Euler-Integrator, PID-Clamping, `ScottPlot 5`, `MSTest` (`dotnet test`)
> - **Abgrenzung:** Kontinuierliche Zeitintegration im festen Zeitschritt $h$ ohne zusätzliche NuGet-Pakete


## 1. Lernziele (Intended Learning Outcomes - ILOs)

Nach erfolgreicher Bearbeitung dieser Übungseinheit sind Sie in der Lage:
1. **S-Function-Architektur anwenden:** Kontinuierliche dynamische Systeme nach dem Vorbild von MATLAB/Simulink modular in C#-Klassen mit wohldefinierten Schnittstellen (`ComputeDerivatives`, `ComputeOutputs`) zu kapseln.
2. **Einschritt- und Mehrstufen-Solver implementieren:** Expliziten Euler (RK1), Heun (RK2) und klassisches Runge-Kutta 4 (RK4) im Zustandsraum $\dot{\mathbf{x}} = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$ ohne Seiteneffekte umzusetzen und ihre Stabilitätsgrenzen zu prüfen.
3. **Aktorsättigung & Anti-Windup Clamping beherrschen:** Integrator-Windup bei physikalisch begrenzten Stellgrößen durch Conditional Integration ($e \cdot u_{\text{raw}} > 0$) mathematisch sauber zu eliminieren und bei Vorzeichenwechsel sofort freizugeben.
4. **Regelkreisdynamik quantitativ validieren:** Einschwingverhalten, Überschwingen, Störungsausregelung und Konvergenzordnung $p \in \{1, 2, 4\}$ gegen analytische Referenzwerte und per Unit-Tests (`dotnet test`) nachzuweisen.


## 2. Mathematische Grundlagen

### 2.1 S-Function Block-Architektur

In Anlehnung an MATLAB/Simulink S-Functions trennt die Architektur strikt zwischen kontinuierlichen Zuständen $\mathbf{x}$, Ableitungen $\dot{\mathbf{x}} = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$ und Ausgängen $\mathbf{y} = \mathbf{g}(t, \mathbf{x}, \mathbf{u})$:

```
┌────────────────────────────────────────────────────────────────────────┐
│ S-FUNCTION BLOCK-SCHNITTSTELLE (Core/ISFunction.cs)                    │
│                                                                        │
│                  ┌───────────────────────────────────┐                 │
│                  │ LinearSledWithAntiWindup          │                 │
│   Eingänge u ───>│                                   ├───> Ausgänge y  │
│  [w, F_stör]     │  ComputeOutputs(t, x, u)          │    [x, v, x_i,  │
│                  │  ComputeDerivatives(t, x, u)      │     u, u_raw, e]│
│                  └───────────────────────────────────┘                 │
│                                    ▲                                   │
│                                    │  x_{k+1}                          │
│                  ┌─────────────────┴─────────────────┐                 │
│                  │ ODE-Solver: RK1 / RK2 / RK4       │                 │
│                  └───────────────────────────────────┘                 │
└────────────────────────────────────────────────────────────────────────┘
```

### 2.2 Einschritt- und Mehrstufen-Solver (RK1, RK2, RK4)

Für ein Anfangswertproblem $\dot{\mathbf{x}} = \mathbf{f}(t, \mathbf{x}, \mathbf{u})$ mit Zeitschritt $h = \Delta t$ lauten die drei Verfahren:

- **Expliziter Euler (RK1, global $\mathcal{O}(h)$):**
  $$\mathbf{x}_{k+1} = \mathbf{x}_k + h \cdot \mathbf{f}(t_k, \mathbf{x}_k, \mathbf{u}_k)$$
- **Verfahren von Heun (RK2, global $\mathcal{O}(h^2)$):**
  $$\mathbf{k}_1 = \mathbf{f}(t_k, \mathbf{x}_k, \mathbf{u}_k), \quad \mathbf{k}_2 = \mathbf{f}(t_k + h, \mathbf{x}_k + h\mathbf{k}_1, \mathbf{u}_k), \quad \mathbf{x}_{k+1} = \mathbf{x}_k + \frac{h}{2}(\mathbf{k}_1 + \mathbf{k}_2)$$
- **Klassisches Runge-Kutta (RK4, global $\mathcal{O}(h^4)$):**
  $$\mathbf{k}_1 = \mathbf{f}(t_k, \mathbf{x}_k, \mathbf{u}_k), \quad \mathbf{k}_2 = \mathbf{f}\left(t_k + \frac{h}{2}, \mathbf{x}_k + \frac{h}{2}\mathbf{k}_1, \mathbf{u}_k\right)$$
  $$\mathbf{k}_3 = \mathbf{f}\left(t_k + \frac{h}{2}, \mathbf{x}_k + \frac{h}{2}\mathbf{k}_2, \mathbf{u}_k\right), \quad \mathbf{k}_4 = \mathbf{f}(t_k + h, \mathbf{x}_k + h\mathbf{k}_3, \mathbf{u}_k)$$
  $$\mathbf{x}_{k+1} = \mathbf{x}_k + \frac{h}{6}\left(\mathbf{k}_1 + 2\mathbf{k}_2 + 2\mathbf{k}_3 + \mathbf{k}_4\right)$$

### 2.3 Aktorsättigung & Anti-Windup Clamping (Conditional Integration)

Reale Stellglieder (Linearmotoren, Drohnenrotoren) besitzen harte physikalische Grenzen: $u(t) \in [u_{\min}, u_{\max}]$. Ein Standard-PID-Regler berechnet zunächst die ungesättigte Rohstellgröße:

$$u_{\text{raw}}(t) = K_{\text{p}} e(t) + K_{\text{i}} x_{\text{i}}(t) + K_{\text{d}} \dot{e}(t), \quad \text{wobei } e(t) = w(t) - y(t)$$

Die reale Stellgröße am Aktor wird gesättigt:

$$u(t) = \operatorname{clamp}(u_{\text{raw}}(t), u_{\min}, u_{\max})$$

Läuft das Stellglied in die Sättigung ($u_{\text{raw}} \neq u$), wächst der I-Anteil $x_{\text{i}}$ bei naivem Integrieren unbegrenzt weiter (**Windup**). Beim **Clamping** wird die Integration des I-Anteils angehalten, wenn zwei Bedingungen gleichzeitig erfüllt sind:
1. Der Ausgang ist gesättigt: $u_{\text{raw}} > u_{\max}$ ODER $u_{\text{raw}} < u_{\min}$.
2. Regelfehler und Stellgröße treiben das System noch tiefer in die Sättigung: $e \cdot u_{\text{raw}} > 0$.

$$\frac{\mathrm{d}x_{\text{i}}}{\mathrm{d}t} = \begin{cases} 0 & \text{wenn gesättigt UND } e \cdot u_{\text{raw}} > 0 \\ e(t) & \text{sonst} \end{cases}$$


## 3. Stufe 1: Basisaufgabe (Gemeinsames Fundament auf der C#-Vorlage, Richtwert ca. 60 Min.)

### Thema: „Expliziter Euler, `PidController`-Kapselung & Anti-Windup am 1D-Linearschlitten“

Öffnen Sie die vorbereitete WPF-Solution `Vorlage/SFunctionSimulation.sln`. Sie enthält das S-Function-Interface (`Core/ISFunction.cs`), den klassischen RK4-Integrator (`Solvers/RungeKutta4Solver.cs`), das 3-Zustands-Modell des 1D-Linearschlittens (`Models/LinearSledWithAntiWindup.cs`) sowie die `ScottPlot 5`-Visualisierung in `MainWindow.xaml.cs`.

```
┌────────────────────────────────────────────────────────────────────────┐
│ STUFE 1: 1D-LINEARSCHLITTEN IM ZUSTANDSRAUM (3 ZUSTÄNDE: x, v, x_i)    │
│                                                                        │
│   w(t) ──► [PidController + Clamping] ──► u in [-3 N, +3 N]            │
│                                              │                         │
│   Strecke:  m * x'' + d * x' = u - F_stör    ▼                         │
│             dx/dt = v,   dv/dt = (u - d*v - F_stör) / m                │
└────────────────────────────────────────────────────────────────────────┘
```

#### Streckenparameter & Golden Reference Numbers (5-Sekunden-Selbsttest):
- **Parameter 1D-Linearschlitten:** Masse $m = 1{,}0\,\text{kg}$, Dämpfung $d = 2{,}0\,\text{N}\cdot\text{s/m}$, Stellkraftgrenze $u_{\max} = 3{,}0\,\text{N}$ ($u \in [-3{,}0;\; +3{,}0]\,\text{N}$), PID-Werte $K_{\text{p}} = 18{,}0$, $K_{\text{i}} = 12{,}0$, $K_{\text{d}} = 4{,}5$.
- **Selbsttest-Tipp (Offener Kreis):** Bei konstanter Antriebskraft $u_0 = 3{,}0\,\text{N}$ ($F_{\text{stör}} = 0$) beträgt die mechanische Zeitkonstante $T = m/d = 0{,}5\,\text{s}$ und die stationäre Endgeschwindigkeit exakt $v_{\infty} = u_0 / d = 1{,}5\,\text{m/s}$ (bei $t = 5{,}0\,\text{s}$ erreicht RK4 bereits $1{,}4999\,\text{m/s}$). Die Dahlquist-Stabilitätsgrenze für den expliziten Euler liegt bei $h_{\max,\text{Euler}} = 2m/d = 1{,}0\,\text{s}$ (bei $h = 1{,}1\,\text{s}$ divergiert Euler nach 20 Schritten auf $v \approx -56{,}01\,\text{m/s}$, während RK4 exakt auf $1{,}5000\,\text{m/s}$ konvergiert).
- **Selbsttest-Tipp (Geschlossener Kreis, $w = 1{,}0\,\text{m}$):** Ohne Anti-Windup wächst der Integrator auf $|x_{\text{i}}|_{\max} \approx 0{,}68\,\text{m}\cdot\text{s}$ (**$+42{,}0\,\%$** Überschwingen); mit aktiviertem Clamping bleibt $|x_{\text{i}}|_{\max} \le 0{,}10\,\text{m}\cdot\text{s}$ (**$+7{,}6\,\%$** Überschwingen).

### Aufgabenstellung (auf Basis von `Vorlage/SFunctionSimulation.sln`):
**Vorbereitung – Starter-Kit untersuchen (`Vorlage/SFunctionSimulation.sln`):**
- Öffnen Sie die Solution `Vorlage/SFunctionSimulation.sln` und untersuchen Sie das S-Function-Interface (`Core/ISFunction.cs`), den klassischen RK4-Integrator (`Solvers/RungeKutta4Solver.cs`), das 3-Zustands-Modell des 1D-Linearschlittens (`Models/LinearSledWithAntiWindup.cs`) sowie die `ScottPlot`-Visualisierung in `MainWindow.xaml.cs`. Beachten Sie in `MainWindow.xaml.cs` den Initialisierungs-Guard `if (!IsLoaded || ...) return;` gegen vorzeitige WPF-Events beim Start.

1. **Aufgabe 1.1 – Expliziter Euler (`EulerExplicitSolver.Step`) & Stabilitätsgrenze testen:**
   - Erstellen Sie im Ordner `Solvers/` eine statische Klasse `EulerExplicitSolver` mit der Methode `EulerExplicitSolver.Step(ISFunction system, double t, double[] x, double[] u, double h)`:
     $$\mathbf{x}_{k+1} = \mathbf{x}_k + h \cdot \mathbf{f}(t_k, \mathbf{x}_k, \mathbf{u}_k)$$
   - Achten Sie darauf, das Eingangsarray `x` nicht in-place zu mutieren, sondern ein neues `double[]`-Array zurückzugeben.
   - Prüfen Sie die Dahlquist-Stabilitätsgrenze am offenen Linearschlitten ($h_{\max,\text{Euler}} = 1{,}0\,\text{s}$: bei $h = 1{,}1\,\text{s}$ divergiert Euler, während RK4 stabil bleibt) sowie den Energieanstieg beim ungedämpften Federpendel.
2. **Aufgabe 1.2 – Eigenständige Klasse `PidController` extrahieren:**
   - Aktuell sind PID-Regelgesetz und Clamping-Bedingung direkt in `LinearSledWithAntiWindup.ComputeDerivatives` einkodiert.
   - Erstellen Sie im Ordner `Models/` eine sauber gekapselte Klasse `PidController` (`Kp, Ki, Kd, UMin, UMax, AntiWindupEnabled`) mit den Methoden `ComputeControl(double e, double eDot, double xi, out double uSat, out double uRaw)` und `ComputeIntegratorDerivative(double e, double uRaw)`, und rufen Sie diese in `LinearSledWithAntiWindup` auf.
3. **Aufgabe 1.3 – Direktvergleich MIT vs. OHNE Anti-Windup im selben Diagramm:**
   - Erweitern Sie `RunSimulation()` in `MainWindow.xaml.cs` so, dass bei jedem Klick auf „Simulation starten“ **beide** Konfigurationen (`AntiWindupEnabled = true` und `AntiWindupEnabled = false`) berechnet und im oberen Plot (`PlotPosition`) direkt übereinander gezeichnet werden (Blau durchgezogen = mit Clamping, Rot gestrichelt = ohne Anti-Windup).
4. **Aufgabe 1.4 – Unit-Test-Verifikation (`SFunctionSimulation.Tests/SFunctionTests.cs` & `dotnet test`):**
   - Führen Sie im Solution-Verzeichnis `dotnet test` aus und verifizieren Sie alle drei vorbereiteten Basis-Tests in `SFunctionSimulation.Tests/SFunctionTests.cs`:
     - `TestHarmonicOscillatorEnergyConservationRK4`: Relativer Energiefehler des ungedämpften Federpendels bleibt mit RK4 über $1000$ Schritte ($10\,\text{s}$, $h = 10\,\text{ms}$) unter $10^{-4}$ ($< 0{,}01\,\%$).
     - `TestLinearSledTerminalVelocityStage1Verification`: Analytischer Selbsttest / Golden Reference der Endgeschwindigkeit $v_{\infty} = 1{,}5\,\text{m/s}$ bei $t = 5{,}0\,\text{s}$ ($< 0{,}01\,\%$ Abweichung).
     - `TestAntiWindupClampingHaltsIntegrator`: Mit aktivem Clamping bleibt $|x_{\text{i}}|_{\max} \le 0{,}12\,\text{m}\cdot\text{s}$ und liegt mindestens Faktor $5$ unter dem Fall ohne Anti-Windup.
   - Kommentieren Sie anschließend den vorbereiteten `[TestMethod]`-Test `TestEulerExplicitInstabilityAndStabilityLimit` in `SFunctionSimulation.Tests/SFunctionTests.cs` ein (bzw. vervollständigen Sie ihn) und weisen Sie via `dotnet test` nach, dass `EulerExplicitSolver.Step` beim Schwinger Energie aufschaukelt und am offenen Linearschlitten bei $h = 1{,}1\,\text{s}$ divergiert, während `RungeKutta4Solver.Step` auf $1{,}5\,\text{m/s}$ konvergiert.


## 4. Stufe 2: Vertiefungsaufgabe / Track-Ausbau (Wahlmodell: Track A ODER Track B)

> [!IMPORTANT]
> **Pick your Track (Wahlmodell – KEINE Doppelbelastung!):**  
> Wählen Sie als 2er-Team für die Hausübung **GENAU EINEN** der beiden Tracks:
> - **Track A (Industrie):** 1D-Linearschlitten & Lastprofil (Verfahrensvergleich `Euler`, `Heun`, `RK4`, Sollwertsprünge & externe Störkraft, Konvergenzordnung)
> - **Track B (Simulation Game):** 1D-Drohnen-/Lander-Höhenregelung ($m\ddot{z} = F_{\text{Schub}} - mg - d\dot{z}$, Schubbegrenzung $[0, F_{\max}]$, Höhen-PID & vertikale Windböe)
> 
> Beide Tracks bauen direkt auf der `ISFunction`-Schnittstelle und Ihrer `PidController`-Klasse aus Stufe 1 auf und besitzen exakt dieselbe Zustandsdimension (3 Zustände). Bearbeiten Sie **NUR EINEN** Track!


### Track A (Industrie): 1D-Linearschlitten & Lastprofil (Verfahrensvergleich & Konvergenzordnung)

#### Industrieller Kontext:
Ein geregelter Linearantrieb in einer Bestückungs- oder Verpackungsanlage fährt wiederholt ein definiertes Bewegungsprofil mit Sollwertsprüngen und wechselnden Bearbeitungskräften ab. Um Rechenzeit in der SPS/Simulation zu sparen, soll die Schrittweite $h$ möglichst groß gewählt werden, ohne die Genauigkeit zu verlieren. Sie erweitern die Vorlage um das **Heun-Verfahren (RK2)**, implementieren ein realistisches **Lastprofil** und vermessen die experimentelle Konvergenzordnung $p \in \{1, 2, 4\}$.

```
┌──────────────────────────────────────────────────────────────────────────────────┐
│ TRACK A: 1D-LINEARSCHLITTEN MIT LASTPROFIL & VERFAHRENSVERGLEICH                 │
│                                                                                  │
│   w(t) ─► [PidController + Clamping] ─► u in [-3 N, +3 N] ─► [1D-Linearschlitten]│
│                                                                   ▲              │
│   Lastprofil: w(t) = 0 -> 1.0 m -> 0.4 m   &   F_stör(t) ─────────┘              │
│   Solver:     Euler (RK1)  vs.  Heun (RK2)  vs.  Runge-Kutta (RK4)               │
└──────────────────────────────────────────────────────────────────────────────────┘
```

#### Aufgabenstellung Track A:

1. **Arbeitspaket A.1 – Verfahren von Heun (`HeunSolver.cs`) & UI-Auswahl:**
   - Implementieren Sie im Ordner `Solvers/` die statische Klasse `HeunSolver` mit dem 2-stufigen Verfahren von Heun (RK2):
     $$\mathbf{k}_1 = \mathbf{f}(t_k, \mathbf{x}_k, \mathbf{u}_k), \quad \mathbf{k}_2 = \mathbf{f}(t_k + h, \mathbf{x}_k + h\mathbf{k}_1, \mathbf{u}_k), \quad \mathbf{x}_{k+1} = \mathbf{x}_k + \frac{h}{2}(\mathbf{k}_1 + \mathbf{k}_2)$$
   - Ergänzen Sie im WPF-UI (`MainWindow.xaml` / `MainWindow.xaml.cs`) eine Auswahl für den Integrator (`Euler RK1`, `Heun RK2`, `Runge-Kutta RK4`) sowie die Schrittweite $h$ (z. B. $1\,\text{ms}, 10\,\text{ms}, 20\,\text{ms}, 40\,\text{ms}$) – achten Sie bei `ComboBox`/`Slider`-Events auf den `IsLoaded`-Guard!
2. **Arbeitspaket A.2 – Mehrstufiges Lastprofil (Sollwertsprünge & externe Störkraft):**
   - Erweitern Sie `RunSimulation()` um ein umschaltbares Lastprofil über $t \in [0;\; 8{,}0]\,\text{s}$:
     - $t \in [0;\; 3{,}0)\,\text{s}$: Vorwärtshub auf $w = 1{,}0\,\text{m}$ ohne Störkraft ($F_{\text{stör}} = 0\,\text{N}$).
     - $t \in [3{,}0;\; 4{,}5]\,\text{s}$: Externe Bearbeitungskraft $F_{\text{stör}} = +2{,}0\,\text{N}$ bei gehaltenem Sollwert $w = 1{,}0\,\text{m}$.
     - $t \in [5{,}0;\; 8{,}0]\,\text{s}$: Rücksprung auf $w = 0{,}4\,\text{m}$ ($F_{\text{stör}} = 0\,\text{N}$).
   - Prüfen Sie das Zusammenspiel von Anti-Windup Clamping und sofortiger Integrator-Freigabe beim Vorzeichenwechsel ($e \cdot u_{\text{raw}} < 0$) beim Rücksprung auf $w = 0{,}4\,\text{m}$.
3. **Arbeitspaket A.3 – Konvergenzordnung $p \in \{1, 2, 4\}$ quantitativ bestimmen:**
   - Bestimmen Sie den globalen Positionsfehler $|x_h(t_{\text{end}}) - x_{\text{ref}}(t_{\text{end}})|$ für `EulerExplicitSolver`, `HeunSolver` und `RungeKutta4Solver` bei $h \in \{40;\; 20;\; 10\}\,\text{ms}$ gegenüber einer hochauflösenden RK4-Referenz ($h_{\text{ref}} = 0{,}1\,\text{ms}$) für einen **glatten** (ungesättigten) Sprung $w = 0{,}1\,\text{m}$ bis $t_{\text{end}} = 1{,}0\,\text{s}$.
   - **Selbsttest-Tipp (Golden Reference für $w = 0{,}1\,\text{m}, t_{\text{end}} = 1{,}0\,\mathrm{s}$):** Bei Halbierung von $h = 0{,}04\,\text{s} \to 0{,}02\,\text{s} \to 0{,}01\,\text{s}$ sinkt der Fehler bei Euler um Faktor $\approx 2$ ($3{,}50\cdot 10^{-3} \to 1{,}71\cdot 10^{-3} \to 8{,}44\cdot 10^{-4}$), bei Heun um Faktor $\approx 4$ ($1{,}45\cdot 10^{-4} \to 3{,}59\cdot 10^{-5} \to 8{,}92\cdot 10^{-6}$) und bei RK4 um Faktor $\approx 16$ ($9{,}32\cdot 10^{-8} \to 5{,}16\cdot 10^{-9} \to 3{,}03\cdot 10^{-10}$).
4. **Arbeitspaket A.4 – Unit-Tests (`dotnet test`) & Ergebnisbericht (`README.md`):**
   - Ergänzen Sie in `SFunctionSimulation.Tests/SFunctionTests.cs` automatisierte Unit-Tests für `HeunSolver.Step` (Fehlerreduktion $\ge 3{,}5\times$ bei Halbierung von $h$) sowie für die Störkraftausregelung beim Lastprofil.
   - Dokumentieren Sie die Fehler- und Konvergenztabelle ($p \approx 1, 2, 4$) sowie die Kurvenverläufe aus `ScottPlot` kurz und präzise in einer `README.md` im Projektordner.


### Track B (Simulation Game): 1D-Drohnen-/Lander-Höhenregelung

#### Game-Kontext:
In einem 2D-/3D-Simulationsspiel soll eine autonome Lieferdrohne bzw. ein Mondlander präzise auf eine Zielhöhe $z_{\text{soll}}$ steigen, einer plötzlichen vertikalen Windböe trotzen und sicher schweben oder landen. Da die Rotoren nur nach oben Schub erzeugen können ($F_{\text{Schub}} \in [0, F_{\max}]$) und bei starkem Abwind in die Sättigung laufen, entscheidet korrektes Anti-Windup Clamping über sanften Schwebeflug oder unkontrolliertes Hochschießen nach der Böe.

```
┌────────────────────────────────────────────────────────────────────────┐
│ TRACK B: 1D-DROHNEN-/LANDER-HÖHENREGELUNG (3 ZUSTÄNDE: z, v_z, x_i)    │
│                                                                        │
│         ▲  F_Schub in [0, 25 N]   (Rotorschub nur nach oben!)          │
│         │                                                              │
│      [Drohne]  m = 1.5 kg,  d = 0.5 N*s/m                              │
│         │  │                                                           │
│         ▼  ▼  m * g = 14.715 N   +   F_wind (vertikale Windböe)        │
└────────────────────────────────────────────────────────────────────────┘
```

#### Aufgabenstellung Track B:

1. **Arbeitspaket B.1 – Vertikale Flugdynamik als `ISFunction` (`Models/DroneLanderModel.cs`):**
   - Implementieren Sie im Ordner `Models/` die Klasse `DroneLanderModel : ISFunction` mit exakt **3 kontinuierlichen Zuständen**: $\mathbf{x} = \begin{bmatrix} z & v_z & x_{\text{i}} \end{bmatrix}^\top$ (Höhe $z$ in $\text{m}$, Vertikalgeschwindigkeit $v_z$ in $\text{m/s}$, PID-Integrator $x_{\text{i}}$ in $\text{m}\cdot\text{s}$) und 2 Eingängen $\mathbf{u} = \begin{bmatrix} z_{\text{soll}} & F_{\text{wind}} \end{bmatrix}^\top$.
   - Bewegungsgleichung unter Gravitation ($g = 9{,}81\,\text{m/s}^2$), Luftwiderstand ($d = 0{,}5\,\text{N}\cdot\text{s/m}$), Masse ($m = 1{,}5\,\text{kg}$) und vertikaler Windkraft $F_{\text{wind}}$:
     $$\dot{z} = v_z, \quad \dot{v}_z = \frac{F_{\text{Schub}} - m g - d v_z + F_{\text{wind}}}{m}$$
2. **Arbeitspaket B.2 – Asymmetrische Schubbegrenzung & Höhen-PID (`PidController`):**
   - Nutzen Sie Ihre gekapselte `PidController`-Klasse aus Stufe 1 mit $K_{\text{p}} = 15{,}0$, $K_{\text{i}} = 8{,}0$, $K_{\text{d}} = 8{,}0$ und **asymmetrischer Schubbegrenzung** $F_{\text{Schub}} \in [0{,}0;\; 25{,}0]\,\text{N}$ (Rotoren können nicht nach unten drücken).
   - **Selbsttest-Tipp (Schwebegleichgewicht):** Im stationären Schwebeflug ($v_z = 0, F_{\text{wind}} = 0, e = 0$) muss der Integrator exakt die Gewichtskraft kompensieren: $F_{\text{hover}} = m g = 14{,}715\,\text{N} \implies x_{\text{i},\infty} = \frac{m g}{K_{\text{i}}} \approx 1{,}839\,\text{m}\cdot\text{s}$.
3. **Arbeitspaket B.3 – Störungs-Challenge: Vertikale Windböe & Touchdown-Profil:**
   - Simulieren Sie mit `RungeKutta4Solver` ($h = 2\,\text{ms}$, $t_{\text{end}} = 10{,}0\,\text{s}$, Start am Boden $z(0) = 0\,\text{m}, v_z(0) = 0\,\text{m/s}$) den Aufstieg auf Sollhöhe $z_{\text{soll}} = 10{,}0\,\text{m}$.
   - Bei $t \in [4{,}0;\; 5{,}5]\,\text{s}$ wirkt eine vertikale Abwind-Böe $F_{\text{wind}} = -8{,}0\,\text{N}$ (für eine noch härtere Sättigungs-Challenge testen Sie zusätzlich $-12{,}0\,\text{N}$ sowie einen abschließenden Touchdown-Sollwert $z_{\text{soll}} = 0{,}5\,\text{m}$ ab $t = 7{,}0\,\text{s}$).
   - **Selbsttest-Tipp (Golden Reference bei $F_{\text{wind}} = -8{,}0\,\text{N}$):** Mit Anti-Windup beträgt das maximale Überschwingen nur $z_{\max} = 10{,}31\,\text{m}$ (**$+3{,}1\,\%$**, $|x_{\text{i}}|_{\max} = 2{,}48\,\text{m}\cdot\text{s}$); ohne Anti-Windup schießt die Drohne auf $z_{\max} = 14{,}86\,\text{m}$ (**$+48{,}6\,\%$**, $|x_{\text{i}}|_{\max} = 12{,}26\,\text{m}\cdot\text{s}$)!
4. **Arbeitspaket B.4 – WPF-Visualisierung, Unit-Tests (`dotnet test`) & Spielbericht:**
   - Ergänzen Sie in `MainWindow.xaml` / `MainWindow.xaml.cs` einen Modus-Umschalter zwischen `Stufe 1: 1D-Linearschlitten` und `Stufe 2 (Track B): 1D-Drohne/Lander` (achten Sie auf den `IsLoaded`-Guard!) und stellen Sie Höhe $z(t)$ (MIT vs. OHNE Anti-Windup), Schubkraft $F_{\text{Schub}}(t)$ und Integrator $x_{\text{i}}(t)$ im `ScottPlot`-Dashboard dar.
   - Ergänzen Sie in `SFunctionSimulation.Tests/SFunctionTests.cs` einen automatisierten Unit-Test (`dotnet test`), der den stationären Schwebeschub $F_{\text{hover}} = 14{,}715\,\text{N}$ sowie die Reduktion des Überschwingens durch Anti-Windup ($z_{\max,\text{AW}} < 10{,}5\,\text{m}$ vs. $z_{\max,\text{noAW}} > 14{,}0\,\text{m}$) verifiziert, und dokumentieren Sie Ihre Ergebnisse in einer `README.md`.


## 5. Akzeptanzkriterien & Bewertungsrubrik (10 Punkte)

Für die volle Punktzahl (10 Punkte) müssen folgende Kriterien erfüllt sein:

| Kriterium | Punkte | Beschreibung |
| :--- | :---: | :--- |
| **S-Function & ODE-Solver** | 3 P. | Korrekte Implementierung von `EulerExplicitSolver.Step` (Stufe 1) sowie sauberer, seiteneffektfreier Einsatz von `ISFunction` und RK4. |
| **PID-Kapselung & Anti-Windup Clamping** | 3 P. | Eigenständige Klasse `PidController` mit Conditional Integration ($e \cdot u_{\text{raw}} > 0$) und sofortiger Freigabe bei Vorzeichenwechsel sowie Overlay-Vergleich in `MainWindow`. |
| **Erweiterte Domänenmodellierung & Plots** | 2 P. | **Track A:** `HeunSolver`, mehrstufiges Lastprofil (Sollwertsprünge + Störkraft) & Konvergenztabelle in `ScottPlot 5`.<br>**Track B:** `DroneLanderModel` ($m\ddot{z} = F_{\text{Schub}} - mg - d\dot{z}$), Schubbegrenzung $[0, F_{\max}]$ & Windböen-Vergleich in `ScottPlot 5`. |
| **Numerische Validierung & Unit-Tests** | 2 P. | Grüne `dotnet test`-Suite (inkl. `TestEulerExplicitInstabilityAndStabilityLimit` und Track-A/B-Tests), Golden-Reference-Abgleich & knappe `README.md`-Auswertung. |
| **Gesamt** | **10 P.** | **100 % der Übungseinheit** |


## 6. Online-Recherche-Box

Nutzen Sie zur Vorbereitung und Vertiefung folgende Quellen:

- **Offizielle Dokumentation:**
  - [Wikipedia: Runge–Kutta methods (RK4)](https://en.wikipedia.org/wiki/Runge%E2%80%93Kutta_methods)
  - [Wikipedia: Integral windup & Anti-Windup Strategies](https://en.wikipedia.org/wiki/Integral_windup)
  - [MathWorks: Anti-Windup Control in PID Controllers](https://de.mathworks.com/help/simulink/slref/pidcontroller.html)
- **Gezielte englische Suchbegriffe:**
  - `Runge Kutta 4 Heun Euler implementation C# state vector ODE`
  - `PID conditional integration clamping anti-windup algorithm`
  - `1D vertical drone altitude PID controller thrust saturation`
  - `numerical ODE convergence order empirical verification`


## 7. Vibe-Coding Prompting-Tipps

Falls Sie KI-Assistenten verwenden, beachten Sie folgende Vorgaben zur Vermeidung typischer KI-Fehler:

> [!TIP]
> **Prompt-Vorlage 1: Thread-sicherer und seiteneffektfreier ODE-Solver**  
> *„Schreibe mir eine statische Methode `Step(ISFunction system, double t, double[] x, double[] u, double h)` für das explizite Euler- bzw. Heun-Verfahren in C#. Die Methode darf das übergebene Array `x` NICHT direkt mutieren, sondern muss ein neues `double[]`-Array zurückgeben, um Seiteneffekte in Mehrstufen-Verfahren und Tests zu verhindern.“*

> [!WARNING]
> **Prompt-Vorlage 2: Exakte Anti-Windup Clamping-Bedingung**  
> *„Implementiere die Klasse `PidController` mit Clamping in C#. Achtung: Der I-Zustand darf NUR DANN eingefroren werden (`dxi_dt = 0`), wenn die Stellgröße saturiert ist (`uRaw > UMax || uRaw < UMin`) UND der Regelfehler $e$ das gleiche Vorzeichen wie die Rohstellgröße $u_{\text{raw}}$ hat ($e \cdot u_{\text{raw}} > 0$). Sobald $e \cdot u_{\text{raw}} < 0$ gilt, MUSS der I-Anteil wieder normal integriert werden!“*


## 8. 🔍 Leitfragen für den Live-Showcase & Code-Defense (Säule 2b)

Beim wöchentlichen Live-Showcase am Beamer prüfen wir die vorgeführten Lösungen anhand folgender Kernfragen und Stresstests:

1. **Windup-Verhalten im Diagramm:** Schießt der I-Anteil $x_{\text{i}}$ beim Sollwertsprung oder während der Störkraft/Windböe unkontrolliert hoch (`0,68 m·s` bzw. `12,26 m·s`), oder friert er bei aktiver Sättigung sofort auf einer horizontalen Linie ein?
2. **Vorzeichen-Freigabe des Clamping:** Was passiert am Linearschlitten bzw. an der Drohne, wenn man die Bedingung `e * uRaw > 0` weglässt und nur `if (isSaturated) dxi_dt = 0;` schreibt?
3. **Echte Zustandsdimension & Solver-Ordnung:** Warum besitzt sowohl der geregelte 1D-Linearschlitten als auch die 1D-Drohne genau **3** kontinuierliche Zustände, und wie weist man die Konvergenzordnung $p \in \{1, 2, 4\}$ (Track A) bzw. den stationären Schwebeschub $F_{\text{hover}} = mg$ (Track B) quantitativ nach?
4. **Live-Stresstest am Beamer:** Was geschieht beim Deaktivieren von `AntiWindupEnabled` im UI oder beim Vergrößern der Schrittweite $h$ über die Stabilitätsgrenze des expliziten Euler-Verfahrens hinaus?
