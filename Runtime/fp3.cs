using System;
using System.Runtime.CompilerServices;

namespace UnaPartidaMas.Valkarn.Mathematics
{
    /// <summary>
    /// 3D vector of Q16.16 fixed-point values. Mirrors Unity.Mathematics.float3 API.
    /// </summary>
    /// <remarks>
    /// Intentionally absent operators (matching Unity.Mathematics.float3 behaviour):
    /// <list type="bullet">
    ///   <item><description>
    ///     <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>, <c>&gt;=</c> — Unity.Mathematics defines these as
    ///     component-wise operators returning <c>bool3</c>. This library does not yet have a
    ///     <c>bool3</c> type, so those operators cannot be expressed with matching semantics.
    ///     Use per-component comparisons (<c>v.x &lt; w.x &amp;&amp; v.y &lt; w.y &amp;&amp; v.z &lt; w.z</c>)
    ///     until <c>bool3</c> is added.
    ///   </description></item>
    /// </list>
    /// </remarks>
    [Serializable]
    public struct fp3 : IEquatable<fp3>
    {
        public fp x, y, z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public fp3(fp x, fp y, fp z) { this.x = x; this.y = y; this.z = z; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public fp3(fp v) { x = v; y = v; z = v; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public fp3(fp2 xy, fp z) { x = xy.x; y = xy.y; this.z = z; }

        public static readonly fp3 zero    = new fp3(fp.Zero,  fp.Zero,  fp.Zero);
        public static readonly fp3 one     = new fp3(fp.One,   fp.One,   fp.One);
        public static readonly fp3 unitX   = new fp3(fp.One,   fp.Zero,  fp.Zero);
        public static readonly fp3 unitY   = new fp3(fp.Zero,  fp.One,   fp.Zero);
        public static readonly fp3 unitZ   = new fp3(fp.Zero,  fp.Zero,  fp.One);
        public static readonly fp3 up      = unitY;
        public static readonly fp3 forward = unitZ;
        public static readonly fp3 right   = unitX;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator +(fp3 a, fp3 b) => new fp3(a.x + b.x, a.y + b.y, a.z + b.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator -(fp3 a, fp3 b) => new fp3(a.x - b.x, a.y - b.y, a.z - b.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator -(fp3 a)        => new fp3(-a.x, -a.y, -a.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator *(fp3 a, fp s)  => new fp3(a.x * s, a.y * s, a.z * s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator *(fp s, fp3 a)  => new fp3(a.x * s, a.y * s, a.z * s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator *(fp3 a, fp3 b) => new fp3(a.x * b.x, a.y * b.y, a.z * b.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator /(fp3 a, fp s)  => new fp3(a.x / s, a.y / s, a.z / s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator /(fp3 a, fp3 b) => new fp3(a.x / b.x, a.y / b.y, a.z / b.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator %(fp3 a, fp s)  => new fp3(a.x % s, a.y % s, a.z % s);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator %(fp3 a, fp3 b) => new fp3(a.x % b.x, a.y % b.y, a.z % b.z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator ++(fp3 a) => new fp3(a.x + fp.One, a.y + fp.One, a.z + fp.One);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static fp3 operator --(fp3 a) => new fp3(a.x - fp.One, a.y - fp.One, a.z - fp.One);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(fp3 a, fp3 b) => a.x == b.x && a.y == b.y && a.z == b.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(fp3 a, fp3 b) => !(a == b);

        public fp2 xy => new fp2(x, y);
        public fp2 xz => new fp2(x, z);

        public bool Equals(fp3 other) => x == other.x && y == other.y && z == other.z;
        public override bool Equals(object obj) => obj is fp3 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => $"fp3({x}, {y}, {z})";

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator fp3(Unity.Mathematics.float3 v) =>
            new fp3((fp)v.x, (fp)v.y, (fp)v.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Unity.Mathematics.float3(fp3 v) =>
            new Unity.Mathematics.float3((float)v.x, (float)v.y, (float)v.z);
    }
}
