using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.NSettings.Tests;

[TestClass]
public class MissingTests : TestBase
{
	[TestMethod]
	public void T100_Missing()
	{
		var settings = MakeReg("Missing");
		string[] ss = settings.GetStrings(null, "Nothing", []);
		Assert.IsEmpty(ss);
		long[] longs = settings.GetLongs(null, "Nothing", []);
		Assert.IsEmpty(longs);
		int[] ints = settings.GetInts(null, "Nothing", []);
		Assert.IsEmpty(ints);
	}
}
