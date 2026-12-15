### Termin 08: Kontinuierliche Dynamik, S-Functions & Anti-Windup
*(Vorlesungskapitel: 08 Dynamische Modelle Kontinuierlich)*

![Termin 08: Kontinuierliche Regelungsdynamik](./Banner.jpg)

Wir betrachten die kontinuierliche Dynamik im Zeitbereich. Wir adaptieren das industrielle MATLAB Simulink S-Function-Paradigma in C# (saubere Entkopplung von Ableitungsberechnung ComputeDerivatives und Ausgabe ComputeOutputs) und vergleichen das explizite Euler-Verfahren mit dem Verfahren von Heun und dem 4-stufigen Runge-Kutta-Integrator (RK4). Am anschaulichen Leitbeispiel eines geregelten 1D-Linearschlittens mit begrenzter Stellkraft koppeln wir Streckendynamik und PID-Regler zu einem 3-Zustands-System, implementieren Anti-Windup Clamping gegen Aktorsättigung und verifizieren das Systemverhalten über automatisierte Unit-Tests.

**Ablauf & Übungsaufgaben:**
* 🎤 **Showcase T07:** Zwei ausgewählte Teams präsentieren ihre FEM-Fachwerklöser und Cholesky-Berechnungen am Beamer.
* 📝 **Moodle-Quiz 3 (15 min):** Drittes summatives Quiz zu 3D-Computergrafik und Szenengraphen, Multithreading mit TPL/Amdahl sowie statischen FEM-Fachwerken und Cholesky-Zerlegung (Kapitel 05 bis 07).
* **Stufe 1 (Basisaufgabe):** Implementierung des expliziten Euler-Solvers mit Stabilitätsgrenztest gegenüber RK4, Kapselung der Klasse PidController mit Anti-Windup Clamping am 1D-Linearschlitten, Direktvergleich Mit vs. Ohne Anti-Windup im ScottPlot-Diagramm sowie automatisierte Verifikation über Unit-Tests (dotnet test).
* 🏭 **Stufe 2 – Track A (Industrie):** *1D-Linearschlitten & Lastprofil* – Verfahrensvergleich zwischen Euler, Heun und RK4 im UI, mehrstufige Sollwertsprünge mit externer Störkraft, experimentelle Konvergenzordnung sowie automatisierte Unit-Tests.
* 🎮 **Stufe 2 – Track B (Game):** *1D-Drohnen-/Lander-Höhenregelung* – Vertikale Flugdynamik mit asymmetrischer Schubbegrenzung nach oben, Höhen-PID mit Anti-Windup Clamping und Ausregelung einer vertikalen Windböe vor dem Touchdown.
