using System;

namespace Orthogonal.NSettings.Tests;

public class TestBase
{
#if NETCOREAPP
   	protected const string Tfm = "Core";
#else
	protected const string Tfm = "Net";
#endif
	readonly Random rand;

	protected TestBase()
	{
		rand = new Random();
	}

	protected RegistrySettings MakeReg(string suffix)
	{
		var an = typeof(ISettingsProcessor).Assembly.GetName();
		string ver = $"{an.Version!.Major}.{an.Version.Minor}";
		return new RegistrySettings("Orthogonal Programming", $"NSettings-Tests-{Tfm}-{suffix}", ver);
	}

	protected XmlFileSettings MakeXml(string suffix) => new XmlFileSettings($"NSettings-Tests-{Tfm}-{suffix}.xml");

	/// <summary>
	/// Adjust the following to provide constructor arguments that suit your testing environment.
	/// Comment out any processors that you don't want to test.
	/// </summary>
	protected ISettingsProcessor[] MakeProcessors(string suffix)
	{
		return
		[
			MakeReg(suffix),
			MakeXml(suffix)
		];
	}

	protected long RandInt64()
	{
		var buffer = new byte[8];
		rand.NextBytes(buffer);
		return BitConverter.ToInt64(buffer, 0);
	}

	protected string ToBinHex(byte[] buffer)
	{
		return string.Format("<{0}>{1}", buffer.Length, BitConverter.ToString(buffer).Replace("-", ""));
	}
}
