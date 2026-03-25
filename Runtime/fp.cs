using System;
using System.Runtime.CompilerServices;
using Unity.Burst;

namespace UnaPartidaMas.Valkarn.Mathematics
{
    /// <summary>
    /// Q16.16 signed fixed-point number. Range: ±32,767. Precision: ~0.000015 (1/65536).
    /// Bit-identical arithmetic on x64, ARM64, and WASM — use for simulation state that
    /// must stay in sync across platforms (lockstep, replays, server-authoritative checks).
    ///
    /// Complement to Unity.Mathematics float/float2/float3: convert to float at the
    /// rendering boundary, keep fp in the simulation layer.
    /// </summary>
    [Serializable]
    public readonly struct fp : IEquatable<fp>, IComparable<fp>
    {
        // --- Storage ----------------------------------------------------------
        public readonly int raw; // actual value = raw / 65536

        // --- Constants --------------------------------------------------------
        public const int   FRAC_BITS = 16;
        public const int   ONE_RAW   = 1 << FRAC_BITS; // 65536
        public const int   FRAC_MASK = ONE_RAW - 1;    // 0x0000FFFF

        public static readonly fp Zero     = new fp(0);
        public static readonly fp One      = new fp(ONE_RAW);
        public static readonly fp MinusOne = new fp(-ONE_RAW);
        public static readonly fp Half     = new fp(ONE_RAW >> 1);
        public static readonly fp MaxValue = new fp(int.MaxValue);
        public static readonly fp MinValue = new fp(int.MinValue);

        // π and fractions — derived in chain from QuarterPi so that range-reduction
        // identities hold exactly in integer arithmetic:
        //   Pi - HalfPi    == HalfPi    (used by sin/cos second-quadrant fold)
        //   HalfPi - QuarterPi == QuarterPi (used by sin/cos octant swap)
        //   TwoPi == 2 * Pi              (used by modulo period reduction)
        //
        // QuarterPi = round(π/4 * 65536) = 51472  (error: +0.15 LSB — best single rounding)
        // All others are exact integer multiples — no additional rounding error.
        public static readonly fp QuarterPi = new fp(51472);            // π/4 * 65536 ≈ 51471.85 → 51472
        public static readonly fp HalfPi    = new fp(51472 * 2);        // π/2 = 102944
        public static readonly fp Pi        = new fp(51472 * 4);        // π   = 205888
        public static readonly fp TwoPi     = new fp(51472 * 8);        // 2π  = 411776

        // --- Constructor (internal raw) --------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal fp(int raw) => this.raw = raw;

        // --- Conversions ------------------------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp(int v)    => new fp(v << FRAC_BITS);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp(float v)  => new fp((int)Math.Round((double)v * ONE_RAW, MidpointRounding.AwayFromZero));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp(double v) => new fp((int)Math.Round(v * ONE_RAW, MidpointRounding.AwayFromZero));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int(fp v)    => v.raw >> FRAC_BITS;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float(fp v)  => (float)v.raw / ONE_RAW;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator double(fp v) => (double)v.raw / ONE_RAW;

        // --- Arithmetic -------------------------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator +(fp a, fp b) => new fp(a.raw + b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator -(fp a, fp b) => new fp(a.raw - b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator -(fp a) => new fp(-a.raw);

        /// <summary>Q16.16 × Q16.16 → Q16.16 via 64-bit intermediate. No overflow check.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator *(fp a, fp b) =>
            new fp((int)(((long)a.raw * b.raw) >> FRAC_BITS));

        /// <summary>Q16.16 ÷ Q16.16 → Q16.16. Throws on divide-by-zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator /(fp a, fp b) =>
            new fp((int)(((long)a.raw << FRAC_BITS) / b.raw));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator %(fp a, fp b) => new fp(a.raw % b.raw);

        // --- Shifts (multiply/divide by powers of 2 without intermediate) -----
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator <<(fp a, int shift) => new fp(a.raw << shift);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp operator >>(fp a, int shift) => new fp(a.raw >> shift);

        // --- Comparison -------------------------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(fp a, fp b) => a.raw == b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(fp a, fp b) => a.raw != b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator  <(fp a, fp b) => a.raw  < b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator  >(fp a, fp b) => a.raw  > b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <=(fp a, fp b) => a.raw <= b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >=(fp a, fp b) => a.raw >= b.raw;

        // --- IEquatable / IComparable -----------------------------------------
        public bool Equals(fp other) => raw == other.raw;
        public int CompareTo(fp other) => raw.CompareTo(other.raw);
        public override bool Equals(object obj) => obj is fp other && Equals(other);
        public override int GetHashCode() => raw;

        // --- String -----------------------------------------------------------
        public override string ToString() => ((double)this).ToString("G6");
        public string ToString(string format) => ((double)this).ToString(format);
    }
}
