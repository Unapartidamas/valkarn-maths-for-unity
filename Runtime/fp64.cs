using System;
using System.Runtime.CompilerServices;

namespace UnaPartidaMas.Valkarn.Mathematics
{
    /// <summary>
    /// Q31.32 signed fixed-point number. Range: ±2,147,483,647. Precision: ~2.3e-10.
    /// Use for open-world simulations or when fp (Q16.16) overflows.
    /// Multiplication uses Math.BigMul for a native 64×64→128-bit result on x64/ARM64.
    /// </summary>
    [Serializable]
    public readonly struct fp64 : IEquatable<fp64>, IComparable<fp64>
    {
        // --- Storage ----------------------------------------------------------
        public readonly long raw; // actual value = raw / 2^32

        // --- Constants --------------------------------------------------------
        public const int  FRAC_BITS = 32;
        public const long ONE_RAW   = 1L << FRAC_BITS; // 4294967296

        public static readonly fp64 Zero     = new fp64(0L);
        public static readonly fp64 One      = new fp64(ONE_RAW);
        public static readonly fp64 MinusOne = new fp64(-ONE_RAW);
        public static readonly fp64 Half     = new fp64(ONE_RAW >> 1);
        public static readonly fp64 MaxValue = new fp64(long.MaxValue);
        public static readonly fp64 MinValue = new fp64(long.MinValue);

        // π and fractions — derived in chain from QuarterPi so that range-reduction
        // identities hold exactly in integer arithmetic:
        //   Pi - HalfPi         == HalfPi    (second-quadrant fold)
        //   HalfPi - QuarterPi  == QuarterPi (octant swap)
        //   TwoPi - Pi          == Pi        (period reduction)
        //
        // QuarterPi = round(π/4 × 2^32) = round(3373259426.287…) = 3373259426
        // All others are exact integer multiples — no additional rounding error.
        public static readonly fp64 QuarterPi = new fp64(3373259426L);            // π/4 * 2^32
        public static readonly fp64 HalfPi    = new fp64(3373259426L * 2);        // π/2 * 2^32 = 6746518852
        public static readonly fp64 Pi        = new fp64(3373259426L * 4);        // π   * 2^32 = 13493037704
        public static readonly fp64 TwoPi     = new fp64(3373259426L * 8);        // 2π  * 2^32 = 26986075408

        // --- Constructor (internal raw) --------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal fp64(long raw) => this.raw = raw;

        // --- Conversions ------------------------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp64(int v)    => new fp64((long)v << FRAC_BITS);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp64(long v)   => new fp64(v << FRAC_BITS);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp64(float v)  => new fp64((long)Math.Round((double)v * ONE_RAW, MidpointRounding.AwayFromZero));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp64(double v) => new fp64((long)Math.Round(v * ONE_RAW, MidpointRounding.AwayFromZero));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp64(fp v)     => new fp64((long)v.raw << (FRAC_BITS - fp.FRAC_BITS));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int(fp64 v)    => (int)(v.raw >> FRAC_BITS);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator long(fp64 v)   => v.raw >> FRAC_BITS;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float(fp64 v)  => (float)((double)v.raw / ONE_RAW);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator double(fp64 v) => (double)v.raw / ONE_RAW;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp(fp64 v)     => new fp((int)(v.raw >> (FRAC_BITS - fp.FRAC_BITS)));

        // --- Arithmetic -------------------------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 operator +(fp64 a, fp64 b) => new fp64(a.raw + b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 operator -(fp64 a, fp64 b) => new fp64(a.raw - b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 operator -(fp64 a) => new fp64(-a.raw);

        /// <summary>
        /// 64×64→128-bit signed multiply, compatible with .NET Standard 2.0.
        /// Returns the low 64 bits and writes the high 64 bits to <paramref name="hi"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static long Mul128(long a, long b, out long hi)
        {
            bool negative = (a < 0) != (b < 0);
            // unchecked cast handles long.MinValue correctly: -MinValue overflows back to MinValue
            // whose ulong representation is exactly 2^63 — the correct magnitude.
            ulong ua = a < 0 ? unchecked((ulong)(-a)) : (ulong)a;
            ulong ub = b < 0 ? unchecked((ulong)(-b)) : (ulong)b;

            ulong aLo = ua & 0xFFFFFFFFUL;
            ulong aHi = ua >> 32;
            ulong bLo = ub & 0xFFFFFFFFUL;
            ulong bHi = ub >> 32;

            ulong ll   = aLo * bLo;
            ulong lh   = aLo * bHi;
            ulong hl   = aHi * bLo;
            ulong hh   = aHi * bHi;

            ulong mid  = (ll >> 32) + (lh & 0xFFFFFFFFUL) + (hl & 0xFFFFFFFFUL);
            ulong hiU  = hh + (lh >> 32) + (hl >> 32) + (mid >> 32);
            ulong loU  = (mid << 32) | (ll & 0xFFFFFFFFUL);

            if (negative)
            {
                loU = ~loU + 1UL;
                hiU = ~hiU + (loU == 0UL ? 1UL : 0UL);
            }

            hi = (long)hiU;
            return (long)loU;
        }

        /// <summary>
        /// Q31.32 × Q31.32 — extracts bits [95:32] from the 128-bit product.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 operator *(fp64 a, fp64 b)
        {
            long lo = Mul128(a.raw, b.raw, out long hi);
            // We need bits [95:32] of the 128-bit product: (hi << 32) | (lo >>> 32)
            ulong result = ((ulong)hi << 32) | ((ulong)lo >> 32);
            return new fp64((long)result);
        }

        /// <summary>
        /// Q31.32 ÷ Q31.32. Throws on divide-by-zero. Saturates to MaxValue/MinValue on overflow.
        ///
        /// Uses binary long-division on unsigned magnitudes (sign applied at end), identical
        /// in structure to asik/FixedMath.Net Fix64. This avoids the silent overflow that
        /// occurs when shifting q left 32 bits in the naive remainder-decomposition approach:
        ///   long q = a.raw / b.raw;  // q could be up to 2^63-1 for tiny denominators
        ///   q << FRAC_BITS           // overflows when q > 2^31
        /// </summary>
        public static fp64 operator /(fp64 a, fp64 b)
        {
            long xl = a.raw;
            long yl = b.raw;

            if (yl == 0)
                throw new DivideByZeroException();

            // Work with unsigned magnitudes; restore sign at the end.
            ulong remainder = (ulong)(xl >= 0 ? xl : -xl);
            ulong divider   = (ulong)(yl >= 0 ? yl : -yl);
            ulong quotient  = 0UL;

            // We need to produce a Q31.32 result, so we perform 33 iterations
            // (one extra for rounding): bitPos starts at FRAC_BITS + 1 = 33.
            int bitPos = FRAC_BITS + 1;

            // Fast path: if divider is divisible by 2^n, shift it away to reduce iterations.
            while ((divider & 0xF) == 0 && bitPos >= 4)
            {
                divider >>= 4;
                bitPos  -= 4;
            }

            while (remainder != 0 && bitPos >= 0)
            {
                // Count leading zeroes so we can shift remainder up as far as possible
                // without losing bits, consuming multiple zero quotient-bits at once.
                int shift = Fp64CountLeadingZeroes(remainder);
                if (shift > bitPos)
                    shift = bitPos;

                remainder <<= shift;
                bitPos    -= shift;

                ulong div = remainder / divider;
                remainder = remainder % divider;
                quotient += div << bitPos;

                // Overflow check: quotient bits spilled above bit 63.
                if ((div & ~(0xFFFFFFFFFFFFFFFFUL >> bitPos)) != 0)
                {
                    // Saturate: same sign → MaxValue, opposite sign → MinValue.
                    return ((xl ^ yl) & long.MinValue) == 0 ? MaxValue : MinValue;
                }

                remainder <<= 1;
                --bitPos;
            }

            // Round: add 1 to the guard bit, then shift it away (round-half-up).
            ++quotient;
            long result = (long)(quotient >> 1);

            // Apply sign.
            if (((xl ^ yl) & long.MinValue) != 0)
                result = -result;

            return new fp64(result);
        }

        // Counts the number of leading zero bits in a 64-bit unsigned integer.
        // Processes 4 bits at a time for speed, then refines 1 bit at a time.
        // Named with an fp64 prefix to avoid any future name collision in the struct.
        private static int Fp64CountLeadingZeroes(ulong x)
        {
            int result = 0;
            while ((x & 0xF000000000000000UL) == 0) { result += 4; x <<= 4; }
            while ((x & 0x8000000000000000UL) == 0) { result += 1; x <<= 1; }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 operator %(fp64 a, fp64 b) => new fp64(a.raw % b.raw);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 operator <<(fp64 a, int shift) => new fp64(a.raw << shift);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp64 operator >>(fp64 a, int shift) => new fp64(a.raw >> shift);

        // --- Comparison -------------------------------------------------------
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(fp64 a, fp64 b) => a.raw == b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(fp64 a, fp64 b) => a.raw != b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator  <(fp64 a, fp64 b) => a.raw  < b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator  >(fp64 a, fp64 b) => a.raw  > b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <=(fp64 a, fp64 b) => a.raw <= b.raw;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >=(fp64 a, fp64 b) => a.raw >= b.raw;

        // --- IEquatable / IComparable -----------------------------------------
        public bool Equals(fp64 other) => raw == other.raw;
        public int CompareTo(fp64 other) => raw.CompareTo(other.raw);
        public override bool Equals(object obj) => obj is fp64 other && Equals(other);
        public override int GetHashCode() => raw.GetHashCode();

        // --- String -----------------------------------------------------------
        public override string ToString() => ((double)this).ToString("G9");
        public string ToString(string format) => ((double)this).ToString(format);
    }
}
