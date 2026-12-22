using Godot;
using System;

namespace BubbleDefense;

/// <summary>
/// Trigonometry that gives the same answer on every device, for anything that changes a match.
///
/// Mathf.Sin, Cos, Atan2, Pow and Exp come from each system's own maths library, and Windows and Android
/// disagree in the last bit. In co-op every phone works the match out for itself, so that bit is enough to
/// pull two games apart. These are built only from + - * / in double precision, which every device does alike.
///
/// Drawing may use Mathf. Aiming, movement, facing and where a bug may stand must use these.
/// Check with the phone check (Battle.SyncTest.cs).
/// </summary>
public static class DMath
{
	const double HalfPi = Math.PI / 2, TwoPi = Math.PI * 2;

	public static float Sin(float x) => (float)SinD(x);

	public static float Cos(float x) => (float)SinD(x + HalfPi);

	public static float Atan2(float y, float x)
	{
		double ax = Math.Abs((double)x), ay = Math.Abs((double)y);
		if (ax == 0 && ay == 0) return 0f;
		double a = ay <= ax ? AtanUnit(ay / ax) : HalfPi - AtanUnit(ax / ay);
		if (x < 0) a = Math.PI - a;
		return (float)(y < 0 ? -a : a);
	}

	/// <summary>Use in place of Vector2.Angle().</summary>
	public static float Angle(Vector2 v) => Atan2(v.Y, v.X);

	/// <summary>Use in place of Vector2.FromAngle().</summary>
	public static Vector2 FromAngle(float a) => new(Cos(a), Sin(a));

	/// <summary>Use in place of Vector2.Rotated().</summary>
	public static Vector2 Turned(Vector2 v, float a)
	{
		float c = Cos(a), s = Sin(a);
		return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
	}

	static double SinD(double x)
	{
		// Bring it to within a quarter turn of zero, where the series is accurate far past float precision.
		x -= TwoPi * Math.Floor(x / TwoPi + 0.5);
		if (x > HalfPi) x = Math.PI - x;
		else if (x < -HalfPi) x = -Math.PI - x;
		double x2 = x * x, term = x, sum = x;
		for (int n = 2; n <= 14; n += 2)
		{
			term *= -x2 / (n * (n + 1));
			sum += term;
		}
		return sum;
	}

	/// <summary>Arctangent of a number from 0 to 1.</summary>
	static double AtanUnit(double z)
	{
		const double Root3 = 1.7320508075688772, Turn15 = 0.2679491924311227, Sixth = Math.PI / 6;
		double offset = 0;
		if (z > Turn15) (z, offset) = ((z * Root3 - 1) / (Root3 + z), Sixth);
		double z2 = z * z, power = z, sum = z;
		for (int n = 3; n <= 19; n += 2)
		{
			power *= -z2;
			sum += power / n;
		}
		return offset + sum;
	}
}
