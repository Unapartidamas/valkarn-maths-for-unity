using System;
using System.Runtime.CompilerServices;

namespace UnaPartidaMas.Valkarn.Mathematics
{
    /// <summary>
    /// 2D vector of Q16.16 fixed-point values. Mirrors Unity.Mathematics.float2 API.
    /// </summary>
    /// <remarks>
    /// Intentionally absent operators (matching Unity.Mathematics.float2 behaviour):
    /// <list type="bullet">
    ///   <item><description>
    ///     <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>, <c>&gt;=</c> — Unity.Mathematics defines these as
    ///     component-wise operators returning <c>bool2</c>. This library does not yet have a
    ///     <c>bool2</c> type, so those operators cannot be expressed with matching semantics.
    ///     Use per-component comparisons (<c>v.x &lt; w.x &amp;&amp; v.y &lt; w.y</c>) until
    ///     <c>bool2</c> is added.
    ///   </description></item>
    /// </list>
    /// </remarks>
    [Serializable]
    public struct fp2 : IEquatable<fp2>
    {
        public fp x, y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public fp2(fp x, fp y) { this.x = x; this.y = y; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public fp2(fp v) { x = v; y = v; }

        public static readonly fp2 zero  = new fp2(fp.Zero,  fp.Zero);
        public static readonly fp2 one   = new fp2(fp.One,   fp.One);
        public static readonly fp2 unitX = new fp2(fp.One,   fp.Zero);
        public static readonly fp2 unitY = new fp2(fp.Zero,  fp.One);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator +(fp2 a, fp2 b) => new fp2(a.x + b.x, a.y + b.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator -(fp2 a, fp2 b) => new fp2(a.x - b.x, a.y - b.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator -(fp2 a)        => new fp2(-a.x, -a.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator *(fp2 a, fp s)  => new fp2(a.x * s, a.y * s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator *(fp s, fp2 a)  => new fp2(a.x * s, a.y * s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator *(fp2 a, fp2 b) => new fp2(a.x * b.x, a.y * b.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator /(fp2 a, fp s)  => new fp2(a.x / s, a.y / s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator /(fp2 a, fp2 b) => new fp2(a.x / b.x, a.y / b.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator %(fp2 a, fp s)  => new fp2(a.x % s, a.y % s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator %(fp2 a, fp2 b) => new fp2(a.x % b.x, a.y % b.y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator ++(fp2 a) => new fp2(a.x + fp.One, a.y + fp.One);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp2 operator --(fp2 a) => new fp2(a.x - fp.One, a.y - fp.One);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(fp2 a, fp2 b) => a.x == b.x && a.y == b.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(fp2 a, fp2 b) => a.x != b.x || a.y != b.y;

        public bool Equals(fp2 other) => x == other.x && y == other.y;
        public override bool Equals(object obj) => obj is fp2 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(x, y);
        public override string ToString() => $"fp2({x}, {y})";

        // Conversion from Unity float2
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp2(Unity.Mathematics.float2 v) =>
            new fp2((fp)v.x, (fp)v.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Unity.Mathematics.float2(fp2 v) =>
            new Unity.Mathematics.float2((float)v.x, (float)v.y);
    }
}
