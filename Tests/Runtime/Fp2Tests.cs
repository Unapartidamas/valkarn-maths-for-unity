using NUnit.Framework;
using Unity.Mathematics;

namespace UnaPartidaMas.Valkarn.Mathematics.Tests
{
    public class Fp2Tests
    {
        // --- Constructor -------------------------------------------------------

        [Test]
        public void Constructor_XY_StoresComponents()
        {
            var v = new fp2(fp.One, fp.Zero);
            Assert.AreEqual(fp.One,  v.x);
            Assert.AreEqual(fp.Zero, v.y);
        }

        // --- Arithmetic --------------------------------------------------------

        [Test]
        public void Add_TwoVectors()
        {
            var a = new fp2((fp)1, (fp)2);
            var b = new fp2((fp)3, (fp)4);
            fp2 result = a + b;
            Assert.AreEqual(new fp2((fp)4, (fp)6), result);
        }

        [Test]
        public void Sub_TwoVectors()
        {
            var a = new fp2((fp)3, (fp)4);
            var b = new fp2((fp)1, (fp)2);
            fp2 result = a - b;
            Assert.AreEqual(new fp2((fp)2, (fp)2), result);
        }

        [Test]
        public void Mul_VectorByScalar()
        {
            var v = new fp2((fp)1, (fp)2);
            fp2 result = v * (fp)3;
            Assert.AreEqual(new fp2((fp)3, (fp)6), result);
        }

        [Test]
        public void Div_VectorByScalar()
        {
            var v = new fp2((fp)6, (fp)4);
            fp2 result = v / (fp)2;
            Assert.AreEqual(new fp2((fp)3, (fp)2), result);
        }

        // --- Equality ----------------------------------------------------------

        [Test]
        public void Equality_SameValues_IsTrue()
        {
            Assert.IsTrue(new fp2((fp)1, (fp)2) == new fp2((fp)1, (fp)2));
        }

        [Test]
        public void Inequality_DifferentY_IsTrue()
        {
            Assert.IsTrue(new fp2((fp)1, (fp)2) != new fp2((fp)1, (fp)3));
        }

        // --- Constants ---------------------------------------------------------

        [Test]
        public void Zero_EqualsDefaultConstruction()
        {
            Assert.AreEqual(new fp2(fp.Zero, fp.Zero), fp2.zero);
        }

        // --- Conversion --------------------------------------------------------

        [Test]
        public void UnityFloat2_ConversionRoundTrip()
        {
            var uf = new Unity.Mathematics.float2(1.5f, -2.3f);
            fp2 v    = (fp2)uf;
            var back = (Unity.Mathematics.float2)v;
            Assert.AreEqual(uf.x, back.x, 0.001f);
            Assert.AreEqual(uf.y, back.y, 0.001f);
        }

        // --- Component-wise operators ------------------------------------------

        [Test]
        public void Mul_ComponentWise()
        {
            var a = new fp2((fp)2, (fp)3);
            var b = new fp2((fp)4, (fp)5);
            fp2 r = a * b;
            Assert.AreEqual(new fp2((fp)8, (fp)15), r);
        }

        [Test]
        public void Div_ComponentWise()
        {
            var a = new fp2((fp)6, (fp)9);
            var b = new fp2((fp)2, (fp)3);
            fp2 r = a / b;
            Assert.AreEqual(new fp2((fp)3, (fp)3), r);
        }

        [Test]
        public void Modulo_ScalarAndComponentWise()
        {
            var v = new fp2((fp)7, (fp)8);
            fp2 rs = v % (fp)3;
            Assert.AreEqual(new fp2((fp)1, (fp)2), rs);

            var m = new fp2((fp)3, (fp)5);
            fp2 rc = v % m;
            Assert.AreEqual(new fp2((fp)1, (fp)3), rc);
        }

        [Test]
        public void Increment_Decrement()
        {
            var v = new fp2((fp)1, (fp)2);
            v++;
            Assert.AreEqual(new fp2((fp)2, (fp)3), v);
            v--;
            Assert.AreEqual(new fp2((fp)1, (fp)2), v);
        }

        // --- Vector math -------------------------------------------------------

        [Test]
        public void Dot_Perpendicular_IsZero()
        {
            fp2 a = new fp2(fp.One, fp.Zero);
            fp2 b = new fp2(fp.Zero, fp.One);
            Assert.AreEqual(fp.Zero, fpmath.dot(a, b));
        }

        [Test]
        public void Dot_Parallel_IsLengthSq()
        {
            fp2 v = new fp2((fp)3, (fp)4);
            Assert.AreEqual((fp)25, fpmath.dot(v, v));
        }

        [Test]
        public void Length_ThreeFour_IsFive()
        {
            fp2 v = new fp2((fp)3, (fp)4);
            Assert.AreEqual(5.0, (double)fpmath.length(v), 0.01);
        }

        [Test]
        public void LengthSq_ThreeFour_Is25()
        {
            fp2 v = new fp2((fp)3, (fp)4);
            Assert.AreEqual((fp)25, fpmath.lengthsq(v));
        }

        [Test]
        public void NormalizeSafe_UnitLength()
        {
            fp2 v = new fp2((fp)3, (fp)4);
            fp2 n = fpmath.normalizesafe(v);
            Assert.AreEqual(1.0, (double)fpmath.length(n), 0.01);
        }

        [Test]
        public void NormalizeSafe_Zero_ReturnsDefault()
        {
            fp2 result = fpmath.normalizesafe(fp2.zero);
            Assert.AreEqual(fp2.zero, result);
        }

        [Test]
        public void Lerp_ZeroToFour_Half()
        {
            fp2 a = fp2.zero;
            fp2 b = new fp2((fp)2, (fp)4);
            fp2 r = fpmath.lerp(a, b, fp.Half);
            Assert.AreEqual((double)(fp)1, (double)r.x, 0.01);
            Assert.AreEqual((double)(fp)2, (double)r.y, 0.01);
        }
    }
}
