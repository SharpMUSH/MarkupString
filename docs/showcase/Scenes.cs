/// <summary>
/// The pictures the showcase pages use, drawn here so that they carry no one else's rights: four small scenes of
/// a harbour and a short clip of its lighthouse. Each is 8-bit RGBA, row by row from the top left.
/// </summary>
internal static class Scenes
{
	public const int Width = 320;
	public const int Height = 180;
	public const int ClipFrames = 48;
	public const int ClipFramesPerSecond = 12;

	private readonly record struct Rgb(double R, double G, double B)
	{
		public static Rgb Hex(int value) => new((value >> 16) & 255, (value >> 8) & 255, value & 255);

		public Rgb To(Rgb other, double share)
		{
			share = Math.Clamp(share, 0, 1);
			return new(R + (other.R - R) * share, G + (other.G - G) * share, B + (other.B - B) * share);
		}
	}

	/// <summary>The lighthouse at night. <paramref name="turn"/> runs from 0 to 1 over the clip, which loops.</summary>
	public static byte[] Lighthouse(double turn) => Draw((x, y) =>
	{
		const double lampX = 232, lampY = 58, horizon = 118;
		var angle = turn * Math.Tau;
		var sky = Rgb.Hex(0x0b1030).To(Rgb.Hex(0x4c3a78), y / horizon);
		if (y < horizon && Star(x, y)) sky = sky.To(Rgb.Hex(0xffffff), 0.55 + 0.35 * Math.Sin(angle * 2 + x));

		// The lamp turns, so the beam sweeps across and shortens as it points at or away from the reader.
		var reach = Math.Cos(angle);
		var along = (x - lampX) * Math.Sign(reach);
		var spread = 3 + along * 0.17;
		if (along > 0 && Math.Abs(reach) > 0.05)
		{
			var across = Math.Abs(y - lampY) / spread;
			var strength = Math.Clamp(1 - across, 0, 1) * Math.Clamp(1.1 - along / (260 * Math.Abs(reach)), 0, 1);
			sky = sky.To(Rgb.Hex(0xffe9a8), strength * 0.85);
		}

		var colour = sky;
		if (y >= horizon)
		{
			var depth = (y - horizon) / (Height - horizon);
			colour = Rgb.Hex(0x3b3a72).To(Rgb.Hex(0x0a1736), depth);
			var wave = Math.Sin(x * 0.09 + y * 0.55 + angle) + Math.Sin(x * 0.045 - y * 0.8 - angle * 2);
			if (wave > 1.25) colour = colour.To(Rgb.Hex(0x9fb4ee), 0.35);
			var glint = Math.Exp(-Math.Pow((x - lampX) / (9 + depth * 26), 2));
			colour = colour.To(Rgb.Hex(0xffd98a), glint * (0.22 + 0.4 * Math.Max(0, wave / 2)));
		}

		if (y > 112 + Math.Pow((x - 240) / 13.0, 2) * 0.6 && y < 142 + 4 * Math.Sin(x * 0.2)) colour = Rgb.Hex(0x15152b);
		var half = 8 + (y - 66) * 0.11;
		if (y is >= 66 and < 122 && Math.Abs(x - lampX) < half)
			colour = ((int)(y - 66) / 14 % 2 == 0 ? Rgb.Hex(0xe8e4f0) : Rgb.Hex(0xc8405a)).To(Rgb.Hex(0x1a1838), (x - lampX + half) / (half * 2.6));
		if (y is >= 50 and < 66 && Math.Abs(x - lampX) < 7) colour = Rgb.Hex(0xfff3c4);
		if (y is >= 64 and < 67 && Math.Abs(x - lampX) < 12) colour = Rgb.Hex(0x23203f);
		if (y is >= 40 and < 50 && Math.Abs(x - lampX) < (y - 38) * 0.9) colour = Rgb.Hex(0xa83248);
		var glow = Math.Exp(-(Math.Pow(x - lampX, 2) + Math.Pow(y - lampY, 2)) / 420);
		return colour.To(Rgb.Hex(0xfff0b8), glow * (0.45 + 0.35 * Math.Abs(Math.Sin(angle))));
	});

	/// <summary>A sailing boat against a low sun.</summary>
	public static byte[] Boat() => Draw((x, y) =>
	{
		const double horizon = 112;
		var colour = Rgb.Hex(0x3d2a6b).To(Rgb.Hex(0xff9d5c), Math.Pow(y / horizon, 1.4));
		if (Math.Pow(x - 92, 2) + Math.Pow(y - 92, 2) < 34 * 34) colour = Rgb.Hex(0xffe08a);
		if (y >= horizon)
		{
			colour = Rgb.Hex(0xc76a5f).To(Rgb.Hex(0x23285c), (y - horizon) / 50);
			if (Math.Abs(x - 92) < 30 - (y - horizon) * 0.2 && (int)(y / 5) % 2 == 0) colour = Rgb.Hex(0xffd58a);
		}
		if (y is > 34 and < 118 && x > 206 && x < 206 + (y - 34) * 0.62) colour = Rgb.Hex(0xfaf3e6);
		if (y is > 48 and < 118 && x < 200 && x > 200 - (y - 48) * 0.5) colour = Rgb.Hex(0xe4574f);
		if (y is > 28 and < 124 && x is >= 201 and < 205) colour = Rgb.Hex(0x3a2420);
		if (y is >= 122 and < 140 && x > 156 + (y - 122) * 1.1 && x < 266 - (y - 122) * 1.3) colour = Rgb.Hex(0x4a2a2a);
		return colour;
	});

	/// <summary>Snowy peaks over a pine wood.</summary>
	public static byte[] Peaks() => Draw((x, y) =>
	{
		var colour = Rgb.Hex(0x5fb4e8).To(Rgb.Hex(0xe6f5ff), y / 130.0);
		var far = Math.Min(28 + Math.Abs(x - 108) * 0.78, 48 + Math.Abs(x - 236) * 0.8);
		if (y > far) colour = (y < far + 20 + 7 * Math.Sin(x * 0.35) ? Rgb.Hex(0xffffff) : Rgb.Hex(0x6d7fa3)).To(Rgb.Hex(0x47557c), x > 108 && x < 185.5 || x > 236 ? 0.45 : 0);
		var tree = Math.Abs(x % 26 - 13) * 2.4 + 112 + 7 * Math.Sin(Math.Floor(x / 26.0) * 2.1);
		if (y > tree) colour = Rgb.Hex(0x1f6b52);
		var near = Math.Abs((x + 11) % 38 - 19) * 2.2 + 134 + 6 * Math.Sin(Math.Floor((x + 11) / 38.0) * 1.7);
		return y > near ? Rgb.Hex(0x0f4338) : colour;
	});

	/// <summary>A street of houses with lit windows.</summary>
	public static byte[] Street() => Draw((x, y) =>
	{
		var colour = Rgb.Hex(0x14213d).To(Rgb.Hex(0x6b4e8e), y / 150.0);
		if (Star(x, y) && y < 60) colour = Rgb.Hex(0xe8ecff);
		if (Math.Pow(x - 268, 2) + Math.Pow(y - 34, 2) < 17 * 17) colour = Rgb.Hex(0xf6f1d5);
		var house = (int)(x / 64);
		var inside = x - house * 64.0;
		int[] walls = [0xd9774f, 0x4f8fa8, 0xd6b25e, 0x9a5b86, 0x5f9c78];
		double[] tops = [82, 66, 90, 72, 84];
		var roof = tops[house] - 24 + Math.Abs(inside - 32) * 0.75;
		if (y > roof && y <= tops[house]) colour = Rgb.Hex(0x3b2440);
		if (y > tops[house]) colour = Rgb.Hex(walls[house]).To(Rgb.Hex(0x1b1735), 0.3);
		var pane = inside % 28;
		if (y > tops[house] + 12 && y < tops[house] + 34 && inside is > 6 and < 58 && pane is > 8 and < 23) colour = Rgb.Hex(0xffdf8a);
		if (y is > 128 and < 160 && inside is > 24 and < 41) colour = Rgb.Hex(0x2c1a2e);
		return y >= 160 ? Rgb.Hex(0x221d3a) : colour;
	});

	/// <summary>A picture file a browser reads: a 24-bit BMP, which needs no encoder.</summary>
	public static byte[] ToBmp(int width, int height, ReadOnlySpan<byte> rgba)
	{
		var stride = (width * 3 + 3) / 4 * 4;
		var file = new byte[54 + stride * height];
		using var writer = new BinaryWriter(new MemoryStream(file));
		writer.Write("BM"u8);
		writer.Write(file.Length);
		writer.Write(0);
		writer.Write(54);
		writer.Write(40);
		writer.Write(width);
		writer.Write(-height);
		writer.Write((short)1);
		writer.Write((short)24);
		for (var y = 0; y < height; y++)
		{
			for (var x = 0; x < width; x++)
			{
				var from = (y * width + x) * 4;
				var to = 54 + y * stride + x * 3;
				(file[to], file[to + 1], file[to + 2]) = (rgba[from + 2], rgba[from + 1], rgba[from]);
			}
		}
		return file;
	}

	private static bool Star(double x, double y) => ((int)x * 7919 + (int)y * 104729) % 997 == 3;

	/// <summary>Colours every pixel, as the mean of four points in it so that edges are smooth.</summary>
	private static byte[] Draw(Func<double, double, Rgb> colour)
	{
		var rgba = new byte[Width * Height * 4];
		Parallel.For(0, Height, y =>
		{
			for (var x = 0; x < Width; x++)
			{
				Rgb a = colour(x, y), b = colour(x + 0.5, y), c = colour(x, y + 0.5), d = colour(x + 0.5, y + 0.5);
				var at = (y * Width + x) * 4;
				rgba[at] = (byte)((a.R + b.R + c.R + d.R) / 4);
				rgba[at + 1] = (byte)((a.G + b.G + c.G + d.G) / 4);
				rgba[at + 2] = (byte)((a.B + b.B + c.B + d.B) / 4);
				rgba[at + 3] = 255;
			}
		});
		return rgba;
	}
}
