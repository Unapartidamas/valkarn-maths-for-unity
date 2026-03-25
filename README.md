# Valkarn Mathematics for Unity

Deterministic fixed-point math library for Unity. Complements `Unity.Mathematics` with **Q16.16** (`fp`) and **Q31.32** (`fp64`) types that produce bit-identical results on x64, ARM64, and WebGL/WASM.

## Why

`float` and `double` arithmetic is non-deterministic across platforms and compilers. For lockstep multiplayer, replays, or any simulation that must produce the same result everywhere, you need fixed-point math.

## Types

| Type | Storage | Range | Precision |
|------|---------|-------|-----------|
| `fp` | `int` (Q16.16) | ±32,767 | ~0.000015 |
| `fp64` | `long` (Q31.32) | ±2,147,483,647 | ~2.3×10⁻¹⁰ |
| `fp2` | two `fp` | — | — |
| `fp3` | three `fp` | — | — |

## Installation

Add to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.unapartidamas.valkarn.mathematics": "https://github.com/unapartidamas/valkarn-maths-for-unity.git"
  }
}
```

Or install via **Window → Package Manager → Add package from git URL**.

Requires `com.unity.burst >= 1.8.0` and `com.unity.mathematics >= 1.2.6`.

## Usage

```csharp
using UnaPartidaMas.Valkarn.Mathematics;

fp a = (fp)1.5f;
fp b = (fp)2.5f;
fp c = a + b;          // 4

fp2 pos = new fp2((fp)3, (fp)4);
fp  len = fpmath.length(pos);  // 5

fp angle = fpmath.atan2((fp)1, (fp)1);  // π/4
fp sin   = fpmath.sin(fpmath.Pi);       // 0
```

## fpmath

Static class mirroring `Unity.Mathematics.math`:

- **Arithmetic**: `abs`, `min`, `max`, `clamp`, `sign`, `lerp`, `round`, `floor`, `ceil`
- **Trigonometry**: `sin`, `cos`, `atan2` (minimax polynomial, no `System.Math`)
- **Vectors**: `dot`, `length`, `lengthsq`, `normalizesafe`, `cross`, `lerp`
- **Other**: `sqrt`, `pow2`

All functions are `[BurstCompile]`-safe — no `System.Math` calls at runtime.

## Analyzer

The package ships a Roslyn analyzer (`VM001`) that warns when `System.Math` transcendentals are called inside a `[BurstCompile]` context, and suggests `fpmath` replacements where available.

## License

MIT — see [LICENSE](LICENSE).
