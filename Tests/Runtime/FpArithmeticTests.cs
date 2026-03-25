using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace UnaPartidaMas.Valkarn.Mathematics.Tests
{
    public class FpArithmeticTests
    {
        // --- Basic arithmetic -------------------------------------------------

        [Test] public void Add_TwoPositive()    => Assert.AreEqual((fp)(fp)3, (fp)1 + (fp)2);
        [Test] public void Add_NegativeResult() => Assert.AreEqual((fp)(-1), (fp)2 + (fp)(-3));
        [Test] public void Sub_Basic()          => Assert.AreEqual(fp.Zero, (fp)5 - (fp)5);

        [Test]
        public void Mul_HalfByTwo()
        {
            fp result = fp.Half * (fp)2;
            Assert.AreEqual(fp.One, result);
        }

        [Test]
        public void Mul_FractionalPrecision()
        {
            // 0.1 * 10 = 1.0 — tests that fractional accumulation is correct
            fp tenth  = (fp)0.1f;
            fp result = fp.Zero;
            for (int i = 0; i < 10; i++) result = result + tenth;
            // Allow 1 LSB error from float→fp conversion of 0.1 (0.1 is not exact in Q16.16)
            Assert.LessOrEqual(System.Math.Abs(result.raw - fp.ONE_RAW), 1);
        }

        [Test]
        public void Div_FourByTwo()
        {
            fp result = (fp)4 / (fp)2;
            Assert.AreEqual((fp)2, result);
        }

        [Test]
        public void Div_OneByThree_Precision()
        {
            fp result = fp.One / (fp)3;
            double actual   = (double)result;
            double expected = 1.0 / 3.0;
            Assert.LessOrEqual(System.Math.Abs(actual - expected), 1.0 / fp.ONE_RAW);
        }

        // --- Conversion round-trips ------------------------------------------

        [Test]
        public void IntConversion_RoundTrip()
        {
            for (int v = -1000; v <= 1000; v++)
                Assert.AreEqual(v, (int)(fp)v);
        }

        [Test]
        public void FloatConversion_Precision()
        {
            float[] cases = { 0f, 1f, -1f, 0.5f, -0.5f, 3.14159f, 100.001f, -32000f };
            foreach (float f in cases)
            {
                fp v = (fp)f;
                float roundtrip = (float)v;
                Assert.LessOrEqual(System.Math.Abs(roundtrip - f), 2.0f / fp.ONE_RAW,
                    $"Round-trip failed for {f}");
            }
        }

        // --- Comparison -------------------------------------------------------

        [Test] public void Comparison_LessThan()    => Assert.IsTrue((fp)1 < (fp)2);
        [Test] public void Comparison_GreaterThan() => Assert.IsTrue((fp)2 > (fp)1);
        [Test] public void Comparison_Equal()       => Assert.IsTrue((fp)5 == (fp)5);
        [Test] public void Comparison_NotEqual()    => Assert.IsTrue((fp)1 != (fp)2);

        // --- fpmath utilities -------------------------------------------------

        [Test]
        public void Abs_Negative() => Assert.AreEqual((fp)5, fpmath.abs((fp)(-5)));

        [Test]
        public void Clamp_BelowMin() => Assert.AreEqual((fp)0, fpmath.clamp((fp)(-1), fp.Zero, fp.One));

        [Test]
        public void Clamp_AboveMax() => Assert.AreEqual(fp.One, fpmath.clamp((fp)2, fp.Zero, fp.One));

        [Test]
        public void Lerp_ZeroT() => Assert.AreEqual((fp)10, fpmath.lerp((fp)10, (fp)20, fp.Zero));

        [Test]
        public void Lerp_OneT() => Assert.AreEqual((fp)20, fpmath.lerp((fp)10, (fp)20, fp.One));

        [Test]
        public void Lerp_HalfT()
        {
            fp result = fpmath.lerp((fp)0, (fp)100, fp.Half);
            Assert.LessOrEqual(System.Math.Abs((double)result - 50.0), 0.001);
        }

        [Test]
        public void Floor_Positive() => Assert.AreEqual((fp)3, fpmath.floor((fp)3.7f));
        [Test]
        public void Floor_Negative() => Assert.AreEqual((fp)(-4), fpmath.floor((fp)(-3.2f)));
        [Test]
        public void Ceil_Positive()  => Assert.AreEqual((fp)4, fpmath.ceil((fp)3.2f));

        // --- Edge cases -------------------------------------------------------

        /// <summary>
        /// fp.MaxValue * fp.MaxValue silently wraps (no overflow check in Q16.16 mul).
        /// This test documents that behavior: the operation must not throw.
        /// </summary>
        [Test]
        public void Fp_Multiply_MaxValue_ByMaxValue_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => { var _ = fp.MaxValue * fp.MaxValue; });
        }

        [Test]
        public void Fp_Divide_ByZero_ThrowsDivideByZero()
        {
            Assert.Throws<System.DivideByZeroException>(() => { var _ = fp.One / fp.Zero; });
        }

        // --- fpmath scalar: min / max / sign / round / ceil negative ----------

        [Test] public void Min_ReturnsSmaller()     => Assert.AreEqual((fp)2,  fpmath.min((fp)2, (fp)5));
        [Test] public void Min_Equal()              => Assert.AreEqual((fp)3,  fpmath.min((fp)3, (fp)3));
        [Test] public void Max_ReturnsLarger()      => Assert.AreEqual((fp)5,  fpmath.max((fp)2, (fp)5));
        [Test] public void Max_Negative()           => Assert.AreEqual((fp)(-2), fpmath.max((fp)(-2), (fp)(-5)));

        [Test] public void Sign_Positive()          => Assert.AreEqual( 1, fpmath.sign((fp)7));
        [Test] public void Sign_Negative()          => Assert.AreEqual(-1, fpmath.sign((fp)(-3)));
        [Test] public void Sign_Zero()              => Assert.AreEqual( 0, fpmath.sign(fp.Zero));

        [Test] public void Round_HalfUp()           => Assert.AreEqual((fp)4,  fpmath.round((fp)3.5f));
        [Test] public void Round_BelowHalf()        => Assert.AreEqual((fp)3,  fpmath.round((fp)3.2f));
        [Test] public void Round_Negative()         => Assert.AreEqual((fp)(-3), fpmath.round((fp)(-3.2f)));

        [Test] public void Ceil_Negative()          => Assert.AreEqual((fp)(-3), fpmath.ceil((fp)(-3.7f)));
        [Test] public void Ceil_Exact()             => Assert.AreEqual((fp)4,  fpmath.ceil((fp)4));
    }

    public class FpSqrtTests
    {
        [Test]
        public void Sqrt_Zero() => Assert.AreEqual(fp.Zero, fpmath.sqrt(fp.Zero));

        [Test]
        public void Sqrt_One() => Assert.AreEqual(fp.One, fpmath.sqrt(fp.One));

        [Test]
        public void Sqrt_Negative_ReturnsZero() => Assert.AreEqual(fp.Zero, fpmath.sqrt((fp)(-1)));

        [Test]
        public void Sqrt_PerfectSquares()
        {
            int[] squares = { 4, 9, 16, 25, 100, 10000 };
            foreach (int s in squares)
            {
                fp result = fpmath.sqrt((fp)s);
                double expected = System.Math.Sqrt(s);
                Assert.LessOrEqual(System.Math.Abs((double)result - expected), 1.0 / fp.ONE_RAW,
                    $"sqrt({s}) failed");
            }
        }

        [Test]
        public void Sqrt_NonPerfectSquares()
        {
            double[] cases = { 2.0, 3.0, 5.0, 0.25, 0.01, 1000.5 };
            foreach (double c in cases)
            {
                fp result = fpmath.sqrt((fp)c);
                double expected = System.Math.Sqrt(c);
                // Allow 2 LSB error
                Assert.LessOrEqual(System.Math.Abs((double)result - expected), 2.0 / fp.ONE_RAW,
                    $"sqrt({c}) failed");
            }
        }
    }

    public class FpTrigTests
    {
        private const double Tolerance = 1.0 / 512.0; // ~14 bits — adequate for Q16.16

        [Test]
        public void Sin_Zero() => Assert.AreEqual(0.0, (double)fpmath.sin(fp.Zero), Tolerance);

        [Test]
        public void Sin_HalfPi() => Assert.AreEqual(1.0, (double)fpmath.sin(fp.HalfPi), Tolerance);

        [Test]
        public void Sin_Pi() => Assert.AreEqual(0.0, (double)fpmath.sin(fp.Pi), Tolerance);

        [Test]
        public void Sin_ThreeHalfPi()
        {
            fp threeHalf = fp.Pi + fp.HalfPi;
            Assert.AreEqual(-1.0, (double)fpmath.sin(threeHalf), Tolerance);
        }

        [Test]
        public void Cos_Zero() => Assert.AreEqual(1.0, (double)fpmath.cos(fp.Zero), Tolerance);

        [Test]
        public void Cos_HalfPi() => Assert.AreEqual(0.0, (double)fpmath.cos(fp.HalfPi), Tolerance);

        [Test]
        public void Cos_Pi() => Assert.AreEqual(-1.0, (double)fpmath.cos(fp.Pi), Tolerance);

        [Test]
        public void Sin_Cos_Identity()
        {
            // sin²(x) + cos²(x) = 1 for various angles
            fp[] angles = { (fp)0.1f, (fp)0.5f, (fp)1.0f, (fp)1.5f, (fp)2.0f, (fp)3.0f };
            foreach (fp a in angles)
            {
                fp s = fpmath.sin(a);
                fp c = fpmath.cos(a);
                fp sum = s * s + c * c;
                Assert.AreEqual(1.0, (double)sum, Tolerance, $"Identity failed at angle {(double)a:F3}");
            }
        }

        [Test]
        public void Sin_Symmetry_Negative()
        {
            // sin(-x) = -sin(x)
            fp x = (fp)1.23f;
            Assert.AreEqual((double)fpmath.sin(-x), -(double)fpmath.sin(x), Tolerance);
        }

        [Test]
        public void Cos_Symmetry_Even()
        {
            // cos(-x) = cos(x)
            fp x = (fp)1.23f;
            Assert.AreEqual((double)fpmath.cos(-x), (double)fpmath.cos(x), Tolerance);
        }

        [Test]
        public void Atan2_BasicQuadrants()
        {
            // Quadrant I: atan2(1,1) = π/4
            double r1 = (double)fpmath.atan2(fp.One, fp.One);
            Assert.AreEqual(System.Math.PI / 4, r1, Tolerance);

            // Positive Y axis: atan2(1,0) = π/2
            double r2 = (double)fpmath.atan2(fp.One, fp.Zero);
            Assert.AreEqual(System.Math.PI / 2, r2, Tolerance);

            // Negative X axis: atan2(0,-1) = π
            double r3 = (double)fpmath.atan2(fp.Zero, fp.MinusOne);
            Assert.AreEqual(System.Math.PI, r3, Tolerance);

            // Quadrant III: atan2(-1,-1) = -3π/4
            double r4 = (double)fpmath.atan2(fp.MinusOne, fp.MinusOne);
            Assert.AreEqual(-3 * System.Math.PI / 4, r4, Tolerance);
        }

        [Test]
        public void Atan2_AgainstReference()
        {
            (float y, float x)[] cases =
            {
                (0f, 1f), (1f, 0f), (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f),
                (0.5f, 0.866f), (3f, 4f), (-2f, 5f)
            };
            foreach (var (y, x) in cases)
            {
                double expected = System.Math.Atan2(y, x);
                double actual   = (double)fpmath.atan2((fp)y, (fp)x);
                Assert.LessOrEqual(System.Math.Abs(actual - expected), Tolerance,
                    $"atan2({y},{x}): expected {expected:F6} got {actual:F6}");
            }
        }

        // --- Edge cases -------------------------------------------------------

        [Test]
        public void Fpmath_Atan2_ZeroZero_ReturnsZero()
        {
            Assert.AreEqual(fp.Zero, fpmath.atan2(fp.Zero, fp.Zero));
        }

        [Test]
        public void Fpmath_Sin_MaxValue_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => { var _ = fpmath.sin(fp.MaxValue); });
            // Range reduction must bring result back to [-1, 1]
            fp result = fpmath.sin(fp.MaxValue);
            Assert.IsTrue(result <= fp.One);
            Assert.IsTrue(result >= -fp.One);
        }
    }

    public class Fp64ArithmeticTests
    {
        [Test]
        public void Mul_BigMul_Correctness()
        {
            // (1.5) * (2.0) = 3.0
            fp64 a = (fp64)1.5;
            fp64 b = (fp64)2.0;
            fp64 result = a * b;
            Assert.AreEqual(3.0, (double)result, 1e-9);
        }

        [Test]
        public void Sqrt_PerfectSquares()
        {
            int[] squares = { 1, 4, 9, 16, 100 };
            foreach (int s in squares)
            {
                fp64 result = fpmath.sqrt((fp64)s);
                double expected = System.Math.Sqrt(s);
                Assert.LessOrEqual(System.Math.Abs((double)result - expected), 1e-9,
                    $"fp64.sqrt({s}) failed");
            }
        }

        [Test]
        public void Fp_To_Fp64_And_Back()
        {
            fp original = (fp)123.456f;
            fp64 promoted = (fp64)original;
            fp demoted = (fp)promoted;
            Assert.AreEqual(original.raw, demoted.raw);
        }

        // --- Edge cases -------------------------------------------------------

        /// <summary>
        /// Regression test for the overflow fix in fp64 division.
        /// 1000 / 0.001 = 1,000,000 — exercises the large-quotient path.
        /// </summary>
        [Test]
        public void Fp64_Divide_LargeBySmall_NoOverflow()
        {
            fp64 large    = (fp64)1000.0;
            fp64 small    = (fp64)0.001;
            fp64 result   = large / small;
            fp64 expected = (fp64)1000000.0;
            // Allow a small raw tolerance for the Q31.32 representation of 0.001
            Assert.AreEqual(expected.raw, result.raw, delta: 1000L,
                $"Expected ~{expected.raw} but got {result.raw}");
        }

        [Test]
        public void Fp64_Divide_ByZero_ThrowsDivideByZero()
        {
            Assert.Throws<System.DivideByZeroException>(() => { var _ = (fp64)1.0 / (fp64)0.0; });
        }

        // --- fp64 addition / subtraction --------------------------------------

        [Test]
        public void Fp64_Add_TwoValues()
        {
            fp64 result = (fp64)1.5 + (fp64)2.5;
            Assert.AreEqual(4.0, (double)result, 1e-9);
        }

        [Test]
        public void Fp64_Sub_TwoValues()
        {
            fp64 result = (fp64)5.0 - (fp64)3.0;
            Assert.AreEqual(2.0, (double)result, 1e-9);
        }

        [Test]
        public void Fp64_Add_NegativeResult()
        {
            fp64 result = (fp64)1.0 + (fp64)(-3.0);
            Assert.AreEqual(-2.0, (double)result, 1e-9);
        }

        // --- fpmath fp64 utilities --------------------------------------------

        [Test] public void Fp64_Abs_Negative()  => Assert.AreEqual((double)(fp64)5.0, (double)fpmath.abs((fp64)(-5.0)), 1e-9);
        [Test] public void Fp64_Abs_Positive()  => Assert.AreEqual((double)(fp64)3.0, (double)fpmath.abs((fp64)3.0),   1e-9);

        [Test] public void Fp64_Min_Basic()     => Assert.AreEqual((double)(fp64)2.0, (double)fpmath.min((fp64)2.0, (fp64)5.0), 1e-9);
        [Test] public void Fp64_Max_Basic()     => Assert.AreEqual((double)(fp64)5.0, (double)fpmath.max((fp64)2.0, (fp64)5.0), 1e-9);

        [Test]
        public void Fp64_Clamp_BelowMin()
        {
            fp64 result = fpmath.clamp((fp64)(-1.0), fp64.Zero, fp64.One);
            Assert.AreEqual(0.0, (double)result, 1e-9);
        }

        [Test]
        public void Fp64_Clamp_AboveMax()
        {
            fp64 result = fpmath.clamp((fp64)2.0, fp64.Zero, fp64.One);
            Assert.AreEqual(1.0, (double)result, 1e-9);
        }

        [Test]
        public void Fp64_Lerp_Half()
        {
            fp64 result = fpmath.lerp((fp64)0.0, (fp64)100.0, fp64.Half);
            Assert.AreEqual(50.0, (double)result, 0.001);
        }

        /// <summary>
        /// fp64 → fp conversion for a value that exceeds fp.MaxValue (~32767).
        /// The cast truncates the integer bits silently; this test documents that
        /// the operation does not throw.
        /// </summary>
        [Test]
        public void Fp64_ToFp_LargeValue_Truncates()
        {
            fp64 large = (fp64)40000.0; // Exceeds fp range (±32,767)
            Assert.DoesNotThrow(() => { var _ = (fp)large; });
        }
    }

    public class Fp3Tests
    {
        [Test]
        public void Dot_Perpendicular_IsZero()
        {
            fp3 a = new fp3(fp.One, fp.Zero, fp.Zero);
            fp3 b = new fp3(fp.Zero, fp.One, fp.Zero);
            Assert.AreEqual(fp.Zero, fpmath.dot(a, b));
        }

        [Test]
        public void Dot_Parallel_IsLengthSq()
        {
            fp3 v = new fp3((fp)3, (fp)4, fp.Zero);
            Assert.AreEqual((fp)25, fpmath.dot(v, v));
        }

        [Test]
        public void Length_ThreeFourFive()
        {
            fp3 v = new fp3((fp)3, (fp)4, fp.Zero);
            fp len = fpmath.length(v);
            Assert.AreEqual(5.0, (double)len, 0.01);
        }

        [Test]
        public void NormalizeSafe_UnitLength()
        {
            fp3 v = new fp3((fp)3, (fp)4, fp.Zero);
            fp3 n = fpmath.normalizesafe(v);
            double len = (double)fpmath.length(n);
            Assert.AreEqual(1.0, len, 0.01);
        }

        [Test]
        public void NormalizeSafe_Zero_ReturnsDefault()
        {
            fp3 result = fpmath.normalizesafe(fp3.zero);
            Assert.AreEqual(fp3.zero, result);
        }

        [Test]
        public void Cross_UnitVectors()
        {
            fp3 cross = fpmath.cross(fp3.unitX, fp3.unitY);
            Assert.AreEqual(fp3.unitZ, cross);
        }

        [Test]
        public void UnityFloat3_ConversionRoundTrip()
        {
            var uf = new Unity.Mathematics.float3(1.5f, -2.3f, 0.7f);
            fp3 v  = (fp3)uf;
            var back = (Unity.Mathematics.float3)v;
            Assert.AreEqual(uf.x, back.x, 0.001f);
            Assert.AreEqual(uf.y, back.y, 0.001f);
            Assert.AreEqual(uf.z, back.z, 0.001f);
        }

        /// <summary>
        /// fp3 is a plain value-type struct with no managed references, so it must be
        /// blittable and therefore safe to store in a NativeArray (required for Jobs/Burst).
        /// </summary>
        [Test]
        public void Fp3_IsBlittable_CanStoreInNativeArray()
        {
            var arr = new Unity.Collections.NativeArray<fp3>(5, Unity.Collections.Allocator.Temp);
            arr[0] = new fp3(fp.One, (fp)2, (fp)3);
            arr[1] = fp3.zero;
            Assert.AreEqual(fp.One,    arr[0].x);
            Assert.AreEqual((fp)2,     arr[0].y);
            Assert.AreEqual(fp3.zero,  arr[1]);
            arr.Dispose();
        }

        [Test]
        public void LengthSq_ThreeFourZero_Is25()
        {
            fp3 v = new fp3((fp)3, (fp)4, fp.Zero);
            Assert.AreEqual((fp)25, fpmath.lengthsq(v));
        }

        [Test]
        public void Lerp_ZeroToSix_Half()
        {
            fp3 a = fp3.zero;
            fp3 b = new fp3((fp)2, (fp)4, (fp)6);
            fp3 r = fpmath.lerp(a, b, fp.Half);
            Assert.AreEqual((double)(fp)1, (double)r.x, 0.01);
            Assert.AreEqual((double)(fp)2, (double)r.y, 0.01);
            Assert.AreEqual((double)(fp)3, (double)r.z, 0.01);
        }

        [Test]
        public void Mul_ComponentWise()
        {
            var a = new fp3((fp)2, (fp)3, (fp)4);
            var b = new fp3((fp)5, (fp)6, (fp)7);
            fp3 r = a * b;
            Assert.AreEqual(new fp3((fp)10, (fp)18, (fp)28), r);
        }

        [Test]
        public void Div_ComponentWise()
        {
            var a = new fp3((fp)6, (fp)8, (fp)9);
            var b = new fp3((fp)2, (fp)4, (fp)3);
            fp3 r = a / b;
            Assert.AreEqual(new fp3((fp)3, (fp)2, (fp)3), r);
        }

        [Test]
        public void Modulo_ScalarAndComponentWise()
        {
            var v = new fp3((fp)7, (fp)8, (fp)9);
            fp3 rs = v % (fp)3;
            Assert.AreEqual(new fp3((fp)1, (fp)2, (fp)0), rs);

            var m = new fp3((fp)3, (fp)5, (fp)4);
            fp3 rc = v % m;
            Assert.AreEqual(new fp3((fp)1, (fp)3, (fp)1), rc);
        }

        [Test]
        public void Increment_Decrement()
        {
            var v = new fp3((fp)1, (fp)2, (fp)3);
            v++;
            Assert.AreEqual(new fp3((fp)2, (fp)3, (fp)4), v);
            v--;
            Assert.AreEqual(new fp3((fp)1, (fp)2, (fp)3), v);
        }
    }
}
