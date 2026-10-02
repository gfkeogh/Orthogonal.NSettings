using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.NSettings.Tests;

[TestClass]
public class MissingTests
{
	[TestMethod]
	public void T100_Missing()
	{
		var settings = new RegistrySettings();
		string[] ss = settings.GetStrings(null, "Nothing", []);
		Assert.IsEmpty(ss);
		long[] longs = settings.GetLongs(null, "Nothing", []);
		Assert.IsEmpty(longs);
		int[] ints = settings.GetInts(null, "Nothing", []);
		Assert.IsEmpty(ints);
	}
}
