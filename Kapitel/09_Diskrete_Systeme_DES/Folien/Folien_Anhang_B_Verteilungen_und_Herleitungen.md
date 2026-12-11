---
marp: true
theme: fhooe
header: 'Kapitel 9 (Anhang B): Wahrscheinlichkeitsverteilungen & Herleitungen'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 9 (Anhang B): Verteilungen & Herleitungen

Mathematische Definitionen, Dichtekurven und vollständige Herleitungen der Zufallszahlengenerierung zum Selbststudium:

- Exponentialverteilung: Dichte (PDF), Verteilungsfunktion (CDF) & Herleitung der Inversionsmethode
- Normalverteilung: Gauß-Dichte $\varphi(x)$, Verteilungsfunktion $\Phi(x)$ & Polarkoordinaten-Herleitung von Box-Muller
- Log-Normal-Verteilung: Analytische Umrechnung von Soll-Mittelwert $m$ und Varianz $v$ in $(\mu_{\ln}, \sigma_{\ln})$

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## B.1: Exponentialverteilung & Inversionsmethode

Dieser Abschnitt umfasst die folgenden Inhalte:

- Kennwerte der Exponentialverteilung ($\lambda$, $\mathbb{E}[X] = 1/\lambda$, $\mathrm{Var}[X] = 1/\lambda^2$)
- Verlauf von PDF $f(x; \lambda)$ und CDF $F(x; \lambda)$ für verschiedene Raten $\lambda$
- Schrittweise analytische Herleitung der Inversionsmethode $X = F^{-1}(U)$

---

### Exponentialverteilung: PDF $f(x; \lambda)$ & CDF $F(x; \lambda)$

Für einen Poisson-Prozess mit Rate $\lambda > 0$ gelten $f(x) = \lambda \mathrm{e}^{-\lambda x}$, $F(x) = 1 - \mathrm{e}^{-\lambda x}$ ($x \ge 0$), $\mathbb{E}[X] = 1/\lambda$ und $\mathrm{Var}[X] = 1/\lambda^2$:

![](./Diagramme/Exponential_PDF_CDF.svg)

> **Gedächtnislosigkeit:** Die Restwartezeit bis zur nächsten Ankunft hängt nicht davon ab, wie lange bereits gewartet wurde ($P(X > s+t \mid X > s) = P(X > t)$).

---

### Herleitung der Inversionsmethode für $\text{Exp}(\lambda)$

<div class="columns top">
<div class="two">

#### Allgemeines Prinzip
Besitzt $X$ eine streng monotone, stetige CDF $F_X(x)$, so ist $U = F_X(X) \sim \mathcal{U}(0, 1)$ gleichverteilt. Umgekehrt erzeugt
$$X = F_X^{-1}(U)$$
aus jeder gleichverteilten Zufallszahl $U \in (0, 1)$ eine Stichprobe mit Zielverteilung $F_X$.

</div>
<div class="two">

#### Analytische Umkehrung (3 Schritte)
1. **Gleichsetzen:** $U = 1 - \mathrm{e}^{-\lambda X}$
2. **Umstellen:** $\mathrm{e}^{-\lambda X} = 1 - U$
3. **Logarithmieren:**
   $$-\lambda X = \ln(1 - U) \implies X = -\frac{1}{\lambda}\ln(1 - U)$$

- **Numerik-Schutz:** Für $U \in [0, 1)$ liegt $1 - U$ strikt in $(0, 1]$ $\implies$ niemals $\ln(0)$!

</div>
</div>

---

![bg](./Illustrationen/Abschnitt_3.jpg)

## B.2: Normalverteilung, Box-Muller & Log-Normal

Dieser Abschnitt umfasst die folgenden Inhalte:

- Gauß-Dichte $\varphi(x; \mu, \sigma)$ und warum $\Phi(x)$ keine elementare Umkehrfunktion besitzt
- Polarkoordinaten-Herleitung der **Box-Muller-Transformation** ($Z_1, Z_2$)
- Analytische Parameterumrechnung für die **Log-Normal-Verteilung**

---

### Normalverteilung: Gauß-Dichte $\varphi(x)$ & CDF $\Phi(x)$

Für $X \sim \mathcal{N}(\mu, \sigma^2)$ gilt $\varphi(x) = \frac{1}{\sigma\sqrt{2\pi}}\exp\!\left(-\frac{(x-\mu)^2}{2\sigma^2}\right)$ — die CDF $\Phi(x) = \int_{-\infty}^x \varphi(t)\,\mathrm{d}t$ ist nicht elementar invertierbar:

![](./Diagramme/Normal_PDF_CDF.svg)

> **Konsequenz:** Weil $\Phi^{-1}(U)$ keine geschlossene Elementarformel besitzt, erzeugen wir ein unabhängiges Standardnormal-Paar über Polarkoordinaten (**Box-Muller**)!

---

### Herleitung der Box-Muller-Transformation (Polarkoordinaten)

<div class="columns top">
<div class="two">

#### 1. Radiale Symmetrie in 2D
Zwei unabhängige Standardnormalverteilte $Z_1, Z_2 \sim \mathcal{N}(0, 1)$ besitzen die rotationssymmetrische Verbunddichte:
$$f(z_1, z_2) = \frac{1}{2\pi}\exp\!\left(-\frac{z_1^2 + z_2^2}{2}\right)$$
Wechsel in Polarkoordinaten ($R^2 = Z_1^2 + Z_2^2$, Winkel $\Theta$):
$$Z_1 = R\cos\Theta, \qquad Z_2 = R\sin\Theta$$

</div>
<div class="two">

#### 2. Inversion in Polarkoordinaten
- **Radiusquadrat:** $R^2 \sim \text{Exp}(\lambda = \frac{1}{2}) \implies R^2 = -2\ln(U_1) \implies R = \sqrt{-2\ln U_1}$ mit $U_1 \in (0, 1]$.
- **Winkel:** $\Theta \sim \mathcal{U}(0, 2\pi) \implies \Theta = 2\pi U_2$ mit $U_2 \in [0, 1)$.
- **Ergebnis (ein unabhängiges Paar):**
  $$Z_1 = \sqrt{-2\ln U_1}\cos(2\pi U_2)$$
  $$Z_2 = \sqrt{-2\ln U_1}\sin(2\pi U_2)$$

</div>
</div>

---

### Log-Normal-Verteilung: Parameterumrechnung & C#-Referenz

<div class="columns top">
<div class="two">

#### Gegeben: Soll-Mittelwert $m > 0$ & Varianz $v = s^2$
Eine Zufallsvariable $X$ ist log-normalverteilt ($X \sim \text{LogNormal}(\mu_{\ln}, \sigma_{\ln})$), wenn $\ln(X) \sim \mathcal{N}(\mu_{\ln}, \sigma_{\ln}^2)$ gilt:
$$\sigma_{\ln}^2 = \ln\!\left(1 + \frac{s^2}{m^2}\right), \qquad \sigma_{\ln} = \sqrt{\sigma_{\ln}^2}$$
$$\mu_{\ln} = \ln(m) - \frac{1}{2}\sigma_{\ln}^2$$
$$X = \exp(\mu_{\ln} + \sigma_{\ln} Z) > 0$$

</div>
<div class="two">

#### Konkretes Zahlenbeispiel (Aufgabe 1.2)
- Gegeben in der Laborvorlage: $m = 1/\mu = 0{,}20\,\mathrm{min}$, Streuung $s = 0{,}40\,\mathrm{min}$ ($s/m = 2{,}0$).
- $\sigma_{\ln}^2 = \ln(1 + 2{,}0^2) = \ln(5) \approx \mathbf{1{,}6094} \implies \sigma_{\ln} \approx \mathbf{1{,}2686}$.
- $\mu_{\ln} = \ln(0{,}20) - 0{,}5 \cdot 1{,}6094 \approx \mathbf{-2{,}4141}$.
- Trotz unverändertem Mittelwert $m = 0{,}20\,\mathrm{min}$ treten vereinzelt lange Bedienzeiten $> 2\,\mathrm{min}$ auf und erzeugen Stauwellen!

</div>
</div>
