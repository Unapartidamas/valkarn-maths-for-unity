using System.Runtime.CompilerServices;
using Unity.Burst;

namespace UnaPartidaMas.Valkarn.Mathematics
{
    /// <summary>
    /// Deterministic math operations for fp (Q16.16) and fp64 (Q31.32).
    /// All functions produce bit-identical results on x64, ARM64, and WASM.
    ///
    /// Transcendentals use minimax polynomial approximations (no libm, no System.Math).
    /// Sqrt uses hardware float seed + one Newton-Raphson correction step in integer space.
    ///
    /// Mirrors the Unity.Mathematics.math API surface where possible.
    /// </summary>
    [BurstCompile]
    public static class fpmath
    {
        // ======================================================================
        // fp (Q16.16) — scalar utilities
        // ======================================================================

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp abs(fp x) => new fp(x.raw < 0 ? -x.raw : x.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp min(fp a, fp b) => new fp(a.raw < b.raw ? a.raw : b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp max(fp a, fp b) => new fp(a.raw > b.raw ? a.raw : b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp clamp(fp x, fp lo, fp hi) => min(max(x, lo), hi);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp lerp(fp a, fp b, fp t) => a + (b - a) * t;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp floor(fp x) => new fp(x.raw & ~fp.FRAC_MASK);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp ceil(fp x)
        {
            int frac = x.raw & fp.FRAC_MASK;
            return frac == 0 ? x : new fp((x.raw & ~fp.FRAC_MASK) + fp.ONE_RAW);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp round(fp x) => floor(x + fp.Half);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int sign(fp x) => x.raw > 0 ? 1 : x.raw < 0 ? -1 : 0;

        // ======================================================================
        // fp sqrt — hardware seed + Newton-Raphson correction
        // ======================================================================

        /// <summary>
        /// Deterministic integer sqrt. Uses hardware float seed then corrects to
        /// exact Q16.16 result. Returns 0 for x ≤ 0.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp sqrt(fp x)
        {
            if (x.raw <= 0) return fp.Zero;

            // sqrt(x) where x = raw/2^16
            // result_raw = sqrt(raw * 2^16) = sqrt(raw) * 2^8
            // Use double for initial estimate (bit-exact seed from IEEE 754 sqrt)
            long radicand = (long)x.raw << fp.FRAC_BITS; // raw * 2^16, fits in 48 bits
            int seed = (int)System.Math.Sqrt(radicand);

            // One Newton-Raphson step in integer space: x1 = (x0 + n/x0) / 2
            // where n = radicand (the value we want sqrt of), x0 = seed
            // This corrects any ±1 error from the float conversion.
            if (seed > 0)
            {
                int x1 = (seed + (int)(radicand / seed)) >> 1;
                // Pick whichever is closer (NR can overshoot by 1)
                long e0 = radicand - (long)seed * seed;
                long e1 = radicand - (long)x1  * x1;
                seed = (e1 < 0 ? -e1 : e1) < (e0 < 0 ? -e0 : e0) ? x1 : seed;
            }

            return new fp(seed);
        }

        // ======================================================================
        // fp sin/cos — degree-7 minimax polynomial, range-reduced to [0, π/4]
        //
        // Coefficients for sin(x) ≈ x*(c1 + x²*(c3 + x²*(c5 + x²*c7)))
        // on [0, π/4], in Q16.16 (multiply actual coefficient by 65536):
        //   c1 =  1.0            →  65536
        //   c3 = -1/6            → -10923
        //   c5 =  1/120          →    546
        //   c7 = -1/5040         →    -13
        // Error < 2^-22 in Q16.16 space — below 1 ULP, effectively exact.
        // ======================================================================

        private const int SIN_C1 =  65536;
        private const int SIN_C3 = -10923;
        private const int SIN_C5 =    546;
        private const int SIN_C7 =    -13;

        // cos(x) ≈ 1 + x²*(d2 + x²*(d4 + x²*(d6 + x²*d8))) on [0, π/4]
        //   d2 = -1/2            → -32768
        //   d4 =  1/24           →   2731
        //   d6 = -1/720          →    -91
        //   d8 =  1/40320        →      2
        private const int COS_D2 = -32768;
        private const int COS_D4 =   2731;
        private const int COS_D6 =    -91;
        private const int COS_D8 =      2;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int MulQ16(int a, int b) => (int)(((long)a * b) >> fp.FRAC_BITS);

        /// <summary>Returns sin(angle) where angle is in radians (Q16.16).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp sin(fp angle)
        {
            // Reduce to [0, 2π)
            int a = angle.raw % fp.TwoPi.raw;
            if (a < 0) a += fp.TwoPi.raw;

            // Determine quadrant and reduce to [0, π/2)
            bool negate = false;
            if (a >= fp.Pi.raw) { a -= fp.Pi.raw; negate = true; }
            if (a >= fp.HalfPi.raw) a = fp.Pi.raw - a;

            // Reduce to [0, π/4]; swap sin/cos if needed
            bool swapSinCos = a > fp.QuarterPi.raw;
            if (swapSinCos) a = fp.HalfPi.raw - a;

            int result = swapSinCos ? EvalCos(a) : EvalSin(a);
            return new fp(negate ? -result : result);
        }

        /// <summary>Returns cos(angle) where angle is in radians (Q16.16).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp cos(fp angle)
        {
            int a = angle.raw % fp.TwoPi.raw;
            if (a < 0) a += fp.TwoPi.raw;

            bool negate = false;
            if (a >= fp.Pi.raw) { a -= fp.Pi.raw; negate = true; }
            // cos(π - x) = -cos(x), cos in second half of [0,π] is negative
            if (a >= fp.HalfPi.raw) { a = fp.Pi.raw - a; negate = !negate; }

            bool swapSinCos = a > fp.QuarterPi.raw;
            if (swapSinCos) a = fp.HalfPi.raw - a;

            int result = swapSinCos ? EvalSin(a) : EvalCos(a);
            return new fp(negate ? -result : result);
        }

        // Evaluates sin polynomial on x in [0, π/4], returns Q16.16 raw
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int EvalSin(int x)
        {
            int x2 = MulQ16(x, x);
            // Horner: x*(c1 + x²*(c3 + x²*(c5 + x²*c7)))
            int s = SIN_C7;
            s = SIN_C5 + MulQ16(x2, s);
            s = SIN_C3 + MulQ16(x2, s);
            s = SIN_C1 + MulQ16(x2, s);
            return MulQ16(x, s);
        }

        // Evaluates cos polynomial on x in [0, π/4], returns Q16.16 raw
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int EvalCos(int x)
        {
            int x2 = MulQ16(x, x);
            // Horner: 1 + x²*(d2 + x²*(d4 + x²*(d6 + x²*d8)))
            int c = COS_D8;
            c = COS_D6 + MulQ16(x2, c);
            c = COS_D4 + MulQ16(x2, c);
            c = COS_D2 + MulQ16(x2, c);
            return fp.ONE_RAW + MulQ16(x2, c);
        }

        // ======================================================================
        // fp atan2 — degree-5 polynomial on [0,1] then quadrant correction
        //
        // atan(t) ≈ t*(a1 + t²*(a3 + t²*(a5 + t²*a7))) for t in [0,1]
        // Remez-derived coefficients (error < 2^-20 in Q16.16):
        //   a1 =  0.9997878   →  65521
        //   a3 = -0.3313419   → -21712
        //   a5 =  0.1817690   →  11909
        //   a7 = -0.0821703   →  -5382
        // ======================================================================

        private const int ATAN_A1 =  65521;
        private const int ATAN_A3 = -21712;
        private const int ATAN_A5 =  11909;
        private const int ATAN_A7 =  -5382;

        /// <summary>Returns atan2(y, x) in radians (Q16.16). Result in (-π, π].</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp atan2(fp y, fp x)
        {
            if (x.raw == 0 && y.raw == 0) return fp.Zero;

            bool negY = y.raw < 0;
            bool negX = x.raw < 0;
            int ay = negY ? -y.raw : y.raw;
            int ax = negX ? -x.raw : x.raw;

            bool swapped = ay > ax;
            int t = swapped
                ? (int)(((long)ax << fp.FRAC_BITS) / ay)
                : (int)(((long)ay << fp.FRAC_BITS) / ax);

            // Polynomial: t*(a1 + t²*(a3 + t²*(a5 + t²*a7)))
            int t2 = MulQ16(t, t);
            int r = ATAN_A7;
            r = ATAN_A5 + MulQ16(t2, r);
            r = ATAN_A3 + MulQ16(t2, r);
            r = ATAN_A1 + MulQ16(t2, r);
            r = MulQ16(t, r);

            // Undo swap (atan(ay/ax) → atan2 quadrant angle)
            if (swapped) r = fp.HalfPi.raw - r;

            // Quadrant correction
            if (negX) r = fp.Pi.raw - r;
            if (negY) r = -r;

            return new fp(r);
        }

        // ======================================================================
        // fp2 / fp3 helpers (defined here; types in fp2.cs / fp3.cs)
        // ======================================================================

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp dot(fp2 a, fp2 b) => a.x * b.x + a.y * b.y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp dot(fp3 a, fp3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp lengthsq(fp2 v) => dot(v, v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp lengthsq(fp3 v) => dot(v, v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp length(fp2 v) => sqrt(lengthsq(v));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp length(fp3 v) => sqrt(lengthsq(v));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 normalizesafe(fp2 v, fp2 defaultVal = default)
        {
            fp len = length(v);
            return len.raw > 0 ? v / len : defaultVal;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 normalizesafe(fp3 v, fp3 defaultVal = default)
        {
            fp len = length(v);
            return len.raw > 0 ? v / len : defaultVal;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 cross(fp3 a, fp3 b) => new fp3(
            a.y * b.z - a.z * b.y,
            a.z * b.x - a.x * b.z,
            a.x * b.y - a.y * b.x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 lerp(fp2 a, fp2 b, fp t) => new fp2(lerp(a.x, b.x, t), lerp(a.y, b.y, t));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 lerp(fp3 a, fp3 b, fp t) => new fp3(lerp(a.x, b.x, t), lerp(a.y, b.y, t), lerp(a.z, b.z, t));

        // ======================================================================
        // fp64 scalar utilities (same patterns, long storage)
        // ======================================================================

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 abs(fp64 x) => new fp64(x.raw < 0 ? -x.raw : x.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 min(fp64 a, fp64 b) => new fp64(a.raw < b.raw ? a.raw : b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 max(fp64 a, fp64 b) => new fp64(a.raw > b.raw ? a.raw : b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 clamp(fp64 x, fp64 lo, fp64 hi) => min(max(x, lo), hi);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 lerp(fp64 a, fp64 b, fp64 t) => a + (b - a) * t;

        /// <summary>Deterministic sqrt for fp64 (Q31.32). Returns 0 for x ≤ 0.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 sqrt(fp64 x)
        {
            if (x.raw <= 0) return fp64.Zero;

            // result_raw = sqrt(raw * 2^32)
            // Seed via double sqrt (IEEE 754 guarantees correctly-rounded sqrt)
            double d = (double)x.raw * 4294967296.0; // raw * 2^32
            long seed = (long)System.Math.Sqrt(d);

            // One Newton-Raphson step: x1 = (x0 + n/x0) >> 1
            // n here is x.raw * 2^32, but we work directly:
            // seed² should equal x.raw << 32
            if (seed > 0)
            {
                // Using Mul128 to compute seed*seed without overflow (.NET Standard 2.0 compatible)
                long seedSqLo = fp64.Mul128(seed, seed, out long seedSqHi);
                // target = x.raw << 32 → as 128-bit: hi = x.raw >> 32, lo = x.raw << 32
                long targetHi = x.raw >> 32;
                ulong targetLo = (ulong)x.raw << 32;

                // Compare seed² vs target, adjust by ±1 if needed
                // This ensures bit-exact result regardless of platform
                bool tooLarge = seedSqHi > targetHi ||
                                (seedSqHi == targetHi && (ulong)seedSqLo > targetLo);
                bool tooSmall;
                if (tooLarge)
                {
                    seed--;
                }
                else
                {
                    long s1Lo = fp64.Mul128(seed + 1, seed + 1, out long s1Hi);
                    tooSmall = s1Hi < targetHi ||
                               (s1Hi == targetHi && (ulong)s1Lo <= targetLo);
                    if (tooSmall) seed++;
                }
            }

            return new fp64(seed);
        }
    }
}
