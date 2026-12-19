// Минимальная замена математических типов UnityEngine (Vector2/3, Color, Mathf).
// Поведение сделано таким же, как в Unity (например, == у векторов сравнивает приблизительно).
using System;
using System.Globalization;

namespace UnityEngine
{
	public static class Mathf
	{
		public const float PI = MathF.PI;
		public const float Infinity = float.PositiveInfinity;
		public const float NegativeInfinity = float.NegativeInfinity;
		public const float Deg2Rad = PI / 180f;
		public const float Rad2Deg = 180f / PI;
		public const float Epsilon = float.Epsilon;

		public static float Abs(float f) => MathF.Abs(f);
		public static int Abs(int v) => v < 0 ? -v : v;

		public static float Min(float a, float b) => a < b ? a : b;
		public static int Min(int a, int b) => a < b ? a : b;
		public static float Max(float a, float b) => a > b ? a : b;
		public static int Max(int a, int b) => a > b ? a : b;

		public static float Min(params float[] values)
		{
			float m = values[0];
			for (int i = 1; i < values.Length; i++) if (values[i] < m) m = values[i];
			return m;
		}

		public static float Max(params float[] values)
		{
			float m = values[0];
			for (int i = 1; i < values.Length; i++) if (values[i] > m) m = values[i];
			return m;
		}

		public static int Min(params int[] values)
		{
			int m = values[0];
			for (int i = 1; i < values.Length; i++) if (values[i] < m) m = values[i];
			return m;
		}

		public static int Max(params int[] values)
		{
			int m = values[0];
			for (int i = 1; i < values.Length; i++) if (values[i] > m) m = values[i];
			return m;
		}

		public static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
		public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
		public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

		public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
		public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
		public static float InverseLerp(float a, float b, float value) => a != b ? Clamp01((value - a) / (b - a)) : 0f;

		// Unity: Sign(0) == 1
		public static float Sign(float f) => f >= 0f ? 1f : -1f;

		public static float Sqrt(float f) => MathF.Sqrt(f);
		public static float Pow(float f, float p) => MathF.Pow(f, p);
		public static float Exp(float f) => MathF.Exp(f);
		public static float Log(float f) => MathF.Log(f);
		public static float Log(float f, float p) => MathF.Log(f, p);
		public static float Sin(float f) => MathF.Sin(f);
		public static float Cos(float f) => MathF.Cos(f);
		public static float Tan(float f) => MathF.Tan(f);
		public static float Asin(float f) => MathF.Asin(f);
		public static float Acos(float f) => MathF.Acos(f);
		public static float Atan(float f) => MathF.Atan(f);
		public static float Atan2(float y, float x) => MathF.Atan2(y, x);

		public static float Floor(float f) => MathF.Floor(f);
		public static float Ceil(float f) => MathF.Ceiling(f);
		public static float Round(float f) => MathF.Round(f);
		public static int FloorToInt(float f) => (int)MathF.Floor(f);
		public static int CeilToInt(float f) => (int)MathF.Ceiling(f);
		public static int RoundToInt(float f) => (int)MathF.Round(f); // banker's rounding, как в Unity

		public static bool Approximately(float a, float b) => MathF.Abs(b - a) < MathF.Max(1E-06f * MathF.Max(MathF.Abs(a), MathF.Abs(b)), Epsilon * 8f);

		public static float Repeat(float t, float length) => Clamp(t - MathF.Floor(t / length) * length, 0f, length);
	}

	public struct Vector2 : IEquatable<Vector2>
	{
		public float x;
		public float y;

		public Vector2(float x, float y)
		{
			this.x = x;
			this.y = y;
		}

		public static Vector2 zero => new(0f, 0f);
		public static Vector2 one => new(1f, 1f);
		public static Vector2 up => new(0f, 1f);
		public static Vector2 down => new(0f, -1f);
		public static Vector2 left => new(-1f, 0f);
		public static Vector2 right => new(1f, 0f);

		public float this[int index]
		{
			get => index == 0 ? x : y;
			set
			{
				if (index == 0) x = value;
				else y = value;
			}
		}

		public float sqrMagnitude => x * x + y * y;
		public float magnitude => MathF.Sqrt(x * x + y * y);

		public Vector2 normalized
		{
			get
			{
				Vector2 v = new(x, y);
				v.Normalize();
				return v;
			}
		}

		public void Set(float newX, float newY)
		{
			x = newX;
			y = newY;
		}

		public void Normalize()
		{
			float mag = magnitude;
			if (mag > 1E-05f)
			{
				x /= mag;
				y /= mag;
			}
			else
			{
				x = 0;
				y = 0;
			}
		}

		public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
		public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
		public static Vector2 Lerp(Vector2 a, Vector2 b, float t)
		{
			t = Mathf.Clamp01(t);
			return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
		}

		public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
		public static Vector2 Max(Vector2 a, Vector2 b) => new(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y));
		public static Vector2 Min(Vector2 a, Vector2 b) => new(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y));
		public static Vector2 Scale(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y);
		public static Vector2 Perpendicular(Vector2 dir) => new(-dir.y, dir.x);

		public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
		public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
		public static Vector2 operator *(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y);
		public static Vector2 operator /(Vector2 a, Vector2 b) => new(a.x / b.x, a.y / b.y);
		public static Vector2 operator -(Vector2 a) => new(-a.x, -a.y);
		public static Vector2 operator *(Vector2 a, float d) => new(a.x * d, a.y * d);
		public static Vector2 operator *(float d, Vector2 a) => new(a.x * d, a.y * d);
		public static Vector2 operator /(Vector2 a, float d) => new(a.x / d, a.y / d);

		public static bool operator ==(Vector2 lhs, Vector2 rhs)
		{
			float dx = lhs.x - rhs.x;
			float dy = lhs.y - rhs.y;
			return dx * dx + dy * dy < 9.99999944E-11f;
		}

		public static bool operator !=(Vector2 lhs, Vector2 rhs) => !(lhs == rhs);

		public static implicit operator Vector2(Vector3 v) => new(v.x, v.y);
		public static implicit operator Vector3(Vector2 v) => new(v.x, v.y, 0f);

		public override bool Equals(object other) => other is Vector2 v && Equals(v);
		public bool Equals(Vector2 other) => x == other.x && y == other.y;
		public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2);
		public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0:F1}, {1:F1})", x, y);
		public string ToString(string format) => string.Format(CultureInfo.InvariantCulture, "({0}, {1})", x.ToString(format, CultureInfo.InvariantCulture), y.ToString(format, CultureInfo.InvariantCulture));
	}

	public struct Vector3 : IEquatable<Vector3>
	{
		public float x;
		public float y;
		public float z;

		public Vector3(float x, float y, float z)
		{
			this.x = x;
			this.y = y;
			this.z = z;
		}

		public Vector3(float x, float y)
		{
			this.x = x;
			this.y = y;
			z = 0f;
		}

		public static Vector3 zero => new(0f, 0f, 0f);
		public static Vector3 one => new(1f, 1f, 1f);
		public static Vector3 up => new(0f, 1f, 0f);
		public static Vector3 down => new(0f, -1f, 0f);
		public static Vector3 left => new(-1f, 0f, 0f);
		public static Vector3 right => new(1f, 0f, 0f);
		public static Vector3 forward => new(0f, 0f, 1f);
		public static Vector3 back => new(0f, 0f, -1f);

		public float sqrMagnitude => x * x + y * y + z * z;
		public float magnitude => MathF.Sqrt(x * x + y * y + z * z);

		public Vector3 normalized
		{
			get
			{
				float mag = magnitude;
				return mag > 1E-05f ? this / mag : zero;
			}
		}

		public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
		public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
		public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
		public static Vector3 Lerp(Vector3 a, Vector3 b, float t)
		{
			t = Mathf.Clamp01(t);
			return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
		}

		public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
		public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
		public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
		public static Vector3 operator *(Vector3 a, float d) => new(a.x * d, a.y * d, a.z * d);
		public static Vector3 operator *(float d, Vector3 a) => new(a.x * d, a.y * d, a.z * d);
		public static Vector3 operator /(Vector3 a, float d) => new(a.x / d, a.y / d, a.z / d);

		public static bool operator ==(Vector3 lhs, Vector3 rhs)
		{
			float dx = lhs.x - rhs.x;
			float dy = lhs.y - rhs.y;
			float dz = lhs.z - rhs.z;
			return dx * dx + dy * dy + dz * dz < 9.99999944E-11f;
		}

		public static bool operator !=(Vector3 lhs, Vector3 rhs) => !(lhs == rhs);

		public override bool Equals(object other) => other is Vector3 v && Equals(v);
		public bool Equals(Vector3 other) => x == other.x && y == other.y && z == other.z;
		public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2);
		public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0:F1}, {1:F1}, {2:F1})", x, y, z);
	}

	public struct Vector2Int : IEquatable<Vector2Int>
	{
		public int x;
		public int y;

		public Vector2Int(int x, int y)
		{
			this.x = x;
			this.y = y;
		}

		public static Vector2Int zero => new(0, 0);
		public static Vector2Int one => new(1, 1);
		public static Vector2Int up => new(0, 1);
		public static Vector2Int down => new(0, -1);
		public static Vector2Int left => new(-1, 0);
		public static Vector2Int right => new(1, 0);

		public float magnitude => MathF.Sqrt(x * x + y * y);
		public int sqrMagnitude => x * x + y * y;

		public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new(a.x + b.x, a.y + b.y);
		public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new(a.x - b.x, a.y - b.y);
		public static Vector2Int operator *(Vector2Int a, int d) => new(a.x * d, a.y * d);
		public static Vector2Int operator -(Vector2Int a) => new(-a.x, -a.y);
		public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
		public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
		public static implicit operator Vector2(Vector2Int v) => new(v.x, v.y);

		public override bool Equals(object other) => other is Vector2Int v && Equals(v);
		public bool Equals(Vector2Int other) => x == other.x && y == other.y;
		public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2);
		public override string ToString() => $"({x}, {y})";
	}

	public struct Color : IEquatable<Color>
	{
		public float r;
		public float g;
		public float b;
		public float a;

		public Color(float r, float g, float b, float a)
		{
			this.r = r;
			this.g = g;
			this.b = b;
			this.a = a;
		}

		public Color(float r, float g, float b)
		{
			this.r = r;
			this.g = g;
			this.b = b;
			a = 1f;
		}

		public static Color red => new(1f, 0f, 0f, 1f);
		public static Color green => new(0f, 1f, 0f, 1f);
		public static Color blue => new(0f, 0f, 1f, 1f);
		public static Color white => new(1f, 1f, 1f, 1f);
		public static Color black => new(0f, 0f, 0f, 1f);
		public static Color yellow => new(1f, 0.92156863f, 0.015686275f, 1f);
		public static Color cyan => new(0f, 1f, 1f, 1f);
		public static Color magenta => new(1f, 0f, 1f, 1f);
		public static Color gray => new(0.5f, 0.5f, 0.5f, 1f);
		public static Color grey => new(0.5f, 0.5f, 0.5f, 1f);
		public static Color clear => new(0f, 0f, 0f, 0f);

		public static Color Lerp(Color a, Color b, float t)
		{
			t = Mathf.Clamp01(t);
			return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
		}

		public static Color HSVToRGB(float H, float S, float V) => HSVToRGB(H, S, V, true);

		public static Color HSVToRGB(float H, float S, float V, bool hdr)
		{
			if (!hdr) V = Mathf.Clamp01(V);

			H -= MathF.Floor(H); // wrap в [0,1)
			float h6 = H * 6f;
			int i = (int)MathF.Floor(h6) % 6;
			float f = h6 - MathF.Floor(h6);
			float p = V * (1f - S);
			float q = V * (1f - S * f);
			float t = V * (1f - S * (1f - f));

			return i switch
			{
				0 => new Color(V, t, p, 1f),
				1 => new Color(q, V, p, 1f),
				2 => new Color(p, V, t, 1f),
				3 => new Color(p, q, V, 1f),
				4 => new Color(t, p, V, 1f),
				_ => new Color(V, p, q, 1f)
			};
		}

		public static void RGBToHSV(Color rgb, out float H, out float S, out float V)
		{
			float max = MathF.Max(rgb.r, MathF.Max(rgb.g, rgb.b));
			float min = MathF.Min(rgb.r, MathF.Min(rgb.g, rgb.b));
			float delta = max - min;

			V = max;
			S = max <= 0f ? 0f : delta / max;

			if (delta <= 0f)
			{
				H = 0f;
				return;
			}

			float h;
			if (max == rgb.r) h = (rgb.g - rgb.b) / delta;
			else if (max == rgb.g) h = 2f + (rgb.b - rgb.r) / delta;
			else h = 4f + (rgb.r - rgb.g) / delta;

			h /= 6f;
			if (h < 0f) h += 1f;
			H = h;
		}

		public static Color operator +(Color a, Color b) => new(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
		public static Color operator -(Color a, Color b) => new(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a);
		public static Color operator *(Color a, Color b) => new(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
		public static Color operator *(Color a, float b) => new(a.r * b, a.g * b, a.b * b, a.a * b);
		public static Color operator *(float b, Color a) => new(a.r * b, a.g * b, a.b * b, a.a * b);
		public static Color operator /(Color a, float b) => new(a.r / b, a.g / b, a.b / b, a.a / b);

		public static bool operator ==(Color lhs, Color rhs)
		{
			float dr = lhs.r - rhs.r, dg = lhs.g - rhs.g, db = lhs.b - rhs.b, da = lhs.a - rhs.a;
			return dr * dr + dg * dg + db * db + da * da < 9.99999944E-11f;
		}

		public static bool operator !=(Color lhs, Color rhs) => !(lhs == rhs);

		public float this[int index]
		{
			get => index switch { 0 => r, 1 => g, 2 => b, _ => a };
			set
			{
				switch (index)
				{
					case 0: r = value; break;
					case 1: g = value; break;
					case 2: b = value; break;
					default: a = value; break;
				}
			}
		}

		public override bool Equals(object other) => other is Color c && Equals(c);
		public bool Equals(Color other) => r == other.r && g == other.g && b == other.b && a == other.a;
		public override int GetHashCode() => HashCode.Combine(r, g, b, a);
		public override string ToString() => string.Format(CultureInfo.InvariantCulture, "RGBA({0:F3}, {1:F3}, {2:F3}, {3:F3})", r, g, b, a);
	}

	public static class ColorUtility
	{
		// "RRGGBBAA" (без #), как в Unity
		public static string ToHtmlStringRGBA(Color color)
		{
			byte R = (byte)Math.Round(Mathf.Clamp01(color.r) * 255f);
			byte G = (byte)Math.Round(Mathf.Clamp01(color.g) * 255f);
			byte B = (byte)Math.Round(Mathf.Clamp01(color.b) * 255f);
			byte A = (byte)Math.Round(Mathf.Clamp01(color.a) * 255f);
			return $"{R:X2}{G:X2}{B:X2}{A:X2}";
		}
	}
}
