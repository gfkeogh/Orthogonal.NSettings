using System;

namespace Orthogonal.NSettings.Tests;

public class TestBase
{
	readonly Random rand;

	protected TestBase()
	{
		rand = new Random();
	}

	protected RegistrySettings MakeReg()
	{
		var an = typeof(ISettingsProcessor).Assembly.GetName();
		string ver = $"{an.Version!.Major}.{an.Version.Minor}";
#if NETCOREAPP
		return new RegistrySettings("Orthogonal Programming", "NSettings-Tests-Core", ver);
#else
		return new RegistrySettings("Orthogonal Programming", "NSettings-Tests-Net", ver);
#endif
	}

#if NETCOREAPP
	protected XmlFileSettings MakeXml(string? filename = null) => new XmlFileSettings(filename ?? "NSettings-Tests-Core.xml");
#else
	protected XmlFileSettings MakeXml(string? filename = null) => new XmlFileSettings(filename ?? "NSettings-Tests-Net.xml");
#endif

	/// <summary>
	/// Adjust the following to provide constructor arguments that suit your testing environment.
	/// Comment out any processors that you don't want to test.
	/// </summary>
	protected ISettingsProcessor[] MakeProcessors()
	{
		return
		[
			MakeReg(),
			MakeXml()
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
