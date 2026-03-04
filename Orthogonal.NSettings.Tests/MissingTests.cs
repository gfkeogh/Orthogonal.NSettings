using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.NSettings.AzureTable;

namespace Orthogonal.NSettings.Tests;

[TestClass]
public class MissingTests
{
	public TestContext TestContext { get; set; }

	[TestMethod]
	public async Task T100_Missing()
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
