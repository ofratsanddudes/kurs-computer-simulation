---
marp: true
theme: fhooe
header: 'Kapitel 9 (Anhang C): Welford-Online-Varianz, Chan-Merge & TPL-Reduktion'
footer: 'Dr. Georg Hackenberg, Professor für Informatik und Industriesysteme'
paginate: true
math: mathjax
---

<!-- _class: title -->
<!-- _paginate: false -->
<!-- _header: "" -->
<!-- _footer: "" -->

![bg](./Titelbild.jpg)

# Kapitel 9 (Anhang C): Welford & Chan-Merge

Numerisch stabile Online-Statistik mit $\mathcal{O}(1)$ Speicherbedarf und verlustfreier paralleler Aggregation für große Monte-Carlo-Studien:

- Warum naive 2-Pass-Varianz und Lehrbuch-Summenformel bei $R \ge 10^6$ scheitern
- Der 1-Pass-Algorithmus von **Welford (1962)** (Brücke zu Termin 04)
- Exakte Zusammenführung von Thread-Ergebnissen über die **Chan-Merge-Formel (1979)**
- Vollständige C#-Implementierung (`ParallelWelfordAccumulator` + thread-lokales `Parallel.For`)

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## C.1: Numerisch stabile Varianz & Chan-Merge

Dieser Abschnitt umfasst die folgenden Inhalte:

- Probleme der naiven 2-Pass-Berechnung und katastrophale Auslöschung
- Rekursionsformeln von Welford (1962) für $M_k$ und $S_k$
- Parallele Fusionsformel von Chan, Golub & LeVeque (1979)

---

### Problem der naiven Varianzberechnung bei $R \ge 10^6$

<div class="columns top">
<div class="two">

#### 1. Naive 2-Pass-Varianz
- `mean = results.Average()`
- `var = results.Sum(x => (x - mean)^2) / (R - 1)`
- **Nachteile:** Alle $R = 10^7$ Messwerte belegen $80$ Megabyte (MB) RAM im Heap (Garbage-Collector-Druck) und erfordern zwei volle Speicherdurchläufe.

</div>
<div class="two">

#### 2. Lehrbuch-1-Pass-Formel (Instabil!)
$$s^2 = \frac{1}{R-1}\left(\sum_{k=1}^R x_k^2 - \frac{1}{R}\left(\sum_{k=1}^R x_k\right)^2\right)$$
- **Katastrophale Auslöschung:** Bei kleinen Streuungen um einen großen Mittelwert (z. B. $10^9 + 1$, $10^9 + 2$) löscht die Subtraktion zweier fast gleicher Riesen-Summen fast alle Gleitkomma-Mantissenbits nach Institute of Electrical and Electronics Engineers (IEEE) 754 aus (sogar $s^2 < 0$ möglich!).

</div>
</div>

---

### Welford (1962) & paralleler Chan-Merge (1979)

<div class="columns top">
<div class="two">

#### Welford 1-Pass pro Thread ($\mathcal{O}(1)$ RAM)
Für jeden neuen Wert $x_k$ ($k = 1, \dots, n$) werden Mittelwert $M_k$ und Quadratsumme $S_k = \sum (x_i - M_k)^2$ stabil nachgeführt:
$$M_k = M_{k-1} + \frac{x_k - M_{k-1}}{k}$$
$$S_k = S_{k-1} + (x_k - M_{k-1})(x_k - M_k)$$
Daraus direkt $s^2 = \frac{S_n}{n - 1}$ und $\text{SE} = \frac{s}{\sqrt{n}}$.

</div>
<div class="two">

#### Chan-Merge für zwei Threads $A$ und $B$
Zwei disjunkte Teilstichproben $(n_A, M_A, S_A)$ und $(n_B, M_B, S_B)$ fusionieren **verlustfrei** über $\delta = M_B - M_A$:
$$n = n_A + n_B$$
$$M = M_A + \delta \cdot \frac{n_B}{n}$$
$$S = S_A + S_B + \delta^2 \cdot \frac{n_A \cdot n_B}{n}$$

</div>
</div>

> **Vorteil:** Jeder Thread arbeitet komplett sperrfrei lokal; nur einmal am Thread-Ende wird per `lock` in den globalen Akkumulator gemergt!

---

![bg](./Illustrationen/Abschnitt_4.jpg)

## C.2: `ParallelWelfordAccumulator` in C#

Dieser Abschnitt umfasst die folgenden Inhalte:

- Vollständige Klasse `ParallelWelfordAccumulator` mit `Add` und `Merge`
- Einsatz in `Parallel.For` mit thread-lokalem Zustand und $95\,\%$-Konfidenzintervall

---

### Klasse `ParallelWelfordAccumulator` (`Add` & `Merge`)

<div class="columns top">
<div class="two">

<style scoped>
pre { font-size: 0.60em; line-height: 1.18; }
</style>

```csharp
public class ParallelWelfordAccumulator
{
    public long Count { get; private set; }
    public double Mean { get; private set; }
    public double M2 { get; private set; }

    public void Add(double x)
    {
        Count++;
        double delta = x - Mean;
        Mean += delta / Count;
        M2 += delta * (x - Mean);
    }

    public double Variance =>
        Count > 1 ? M2 / (Count - 1) : 0.0;
    public double StandardError =>
        Count > 0 ? Math.Sqrt(Variance / Count) : 0.0;
}
```

</div>
<div class="two">

```csharp
public void Merge(ParallelWelfordAccumulator other)
{
    if (other.Count == 0) return;
    if (Count == 0)
    {
        Count = other.Count;
        Mean = other.Mean;
        M2 = other.M2;
        return;
    }

    long newCount = Count + other.Count;
    double delta = other.Mean - Mean;
    Mean += delta * other.Count / newCount;
    M2 += other.M2 + delta * delta
        * ((double)Count * other.Count / newCount);
    Count = newCount;
}
```

</div>
</div>

> **Kernfelder:** `Add(x)` aktualisiert `Mean` und `M2` über `delta` für `Variance` und `StandardError`; `Merge(other)` fusioniert Thread-Blöcke über `delta` verlustfrei.

---

### Thread-lokale Reduktion in `Parallel.For`

<style scoped>
pre { font-size: 0.64em; line-height: 1.22; }
</style>

Vollständiges Produktionsmuster für $R = 10\,000$ parallele Replikationen ohne Heap-Sammlung (`globalAcc`, `syncLock`, `localAcc`, `baseSeed`):

```csharp
var globalAcc = new ParallelWelfordAccumulator();
object syncLock = new object();
int R = 10_000, baseSeed = 42;

Parallel.For(0, R,
    () => new ParallelWelfordAccumulator(),
    (r, _, localAcc) =>
    {
        int seed = baseSeed + r * 104729;
        var res = new QueueSystem(4.0, 5.0).Simulate(10_000.0, seed);
        localAcc.Add(res.MeanSystemTimeW);
        return localAcc;
    },
    localAcc => { lock (syncLock) { globalAcc.Merge(localAcc); } });

double ciHalf = 1.96 * globalAcc.StandardError;
Console.WriteLine($"95%-CI: {globalAcc.Mean:F4} ± {ciHalf:F4} min");
```

> **Skalierung:** Nur $1$ `lock`-Zugriff pro CPU-Kern statt pro Replikation — allokationsfrei und bitgenau reproduzierbar!
