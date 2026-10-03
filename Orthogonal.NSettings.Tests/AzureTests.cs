using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.NSettings.AzureTable;

namespace Orthogonal.NSettings.Tests;

public enum FooOptions
{
	None,
	Explode,
	Implode
}

[TestClass]
public class AzureTests : TestBase
{
	public TestContext TestContext { get; set; }
	readonly IConfiguration config;
	readonly Random rand;
	const string AppKey = "App1";
#pragma warning disable CS8618 // The test context is created by the test framework.
	public AzureTests()
#pragma warning restore CS8618
	{
		rand = new Random();
		config = new ConfigurationBuilder()
			.AddJsonFile("appsettings.json")
			.AddUserSecrets("Orthogonal.NSettings.Tests")
			.Build();
	}

	[TestMethod]
	public async Task T100_Long_Story()
	{
		string connect = config["Testing:StorageConnect"]!;
		var az = new AzureTableSettings(connect, $"Settings1{Tfm}");

		// ┌──────────────────────────────────────────┐
		// │  Put all value types.                    │
		// └──────────────────────────────────────────┘

		string s = $"This is a string value at {DateTime.Now}";
		await az.Put(AppKey, "TheString", s);
		string su = "Meet at the Café with Greek ΑΒΓΔ";
		await az.Put(AppKey, "TheStringUnicode", su);
		int i = rand.Next();
		await az.Put(null, "TheInt", i);
		long l = DateTime.Now.Ticks;
		await az.Put(null, "TheLong", l);
		var dec = 1234.5678m;
		await az.Put(null, "TheDecimal", dec);
		var dt = DateTime.Now;
		await az.Put(AppKey, "TheDateTime", dt);
		var dtu = DateTime.UtcNow;
		await az.Put(AppKey, "TheDateTimeUtc", dtu);
		var dto = DateTimeOffset.Now;
		await az.Put(AppKey, "TheDateTimeOffset", dto);
		var dtou = DateTimeOffset.UtcNow;
		await az.Put(AppKey, "TheDateTimeOffsetUtc", dtou);
		var g = Guid.NewGuid();
		await az.Put(AppKey, "TheGuid", g);
		var b = rand.NextDouble() > 0.5;
		await az.Put(null, "TheBool", b);
		var buff = Guid.NewGuid().ToByteArray();
		await az.Put(AppKey, "TheBytes", buff);
		string?[] ss = ["One", "Two,;/", "", "Four", null, "Six", "Meet at the Café", "Greek ΑΒΓΔ"];
		await az.Put(AppKey, "TheStrings", ss);
		var cc = new CustomClass()
		{
			Id = rand.Next(1000, 10000),
			Name = $"Name {rand.Next()}",
			Test1 = DateTime.Now.Ticks,
			Uid = Guid.NewGuid()
		};
		await az.Put(AppKey, "TheCustomClass", cc);
		var en = FooOptions.Explode;
		await az.Put(AppKey, "TheEnum", en);

		// ┌──────────────────────────────────────────┐
		// │  Get them all back again.                │
		// └──────────────────────────────────────────┘

		string? s2 = await az.Get(AppKey, "TheString");
		Assert.AreEqual(s, s2);
		s2 = await az.Get(AppKey, "TheStringX");
		Assert.IsNull(s2);
		s2 = await az.Get(AppKey, "TheStringX", "Fallback");
		Assert.AreEqual("Fallback", s2);

		string? su2 = await az.Get(AppKey, "TheStringUnicode");
		Assert.AreEqual(su, su2);

		int? i2 = await az.GetInt(null, "TheInt");
		Assert.AreEqual(i, i2);
		i2 = await az.GetInt(null, "TheIntX");
		Assert.IsNull(i2);
		i2 = await az.GetInt(null, "TheIntX", 7837703);
		Assert.AreEqual(7837703, i2);

		long? l2 = await az.GetLong(null, "TheLong");
		Assert.AreEqual(l, l2);
		l2 = await az.GetLong(null, "TheLongX");
		Assert.IsNull(l2);
		l2 = await az.GetLong(null, "TheLongX", 12673498172938167L);
		Assert.AreEqual(12673498172938167L, l2);

		decimal? dec2 = await az.GetDecimal(null, "TheDecimal");
		Assert.AreEqual(dec, dec2);
		dec2 = await az.GetDecimal(null, "TheDecimalX");
		Assert.IsNull(dec2);
		dec2 = await az.GetDecimal(null, "TheDecimalX", 9876.54m);
		Assert.AreEqual(9876.54m, dec2);

		DateTime? dt2 = await az.GetDateTime(AppKey, "TheDateTime");
		Assert.AreEqual(dt, dt2);
		dt2 = await az.GetDateTime(AppKey, "TheDateTimeX");
		Assert.IsNull(dt2);
		var dt3 = DateTime.Now.AddSeconds(123456);
		dt2 = await az.GetDateTime(AppKey, "TheDateTimeX", dt3);
		Assert.AreEqual(dt3, dt2);

		DateTime? dtu2 = await az.GetDateTime(AppKey, "TheDateTimeUtc");
		Assert.AreEqual(dtu, dtu2);
		dtu2 = await az.GetDateTime(AppKey, "TheDateTimeUtcX");
		Assert.IsNull(dtu2);
		var dtu3 = DateTime.Now.AddSeconds(123456);
		dtu2 = await az.GetDateTime(AppKey, "TheDateTimeUtcX", dtu3);
		Assert.AreEqual(dtu3, dtu2);

		DateTimeOffset? dto2 = await az.GetDateTimeOffset(AppKey, "TheDateTimeOffset");
		Assert.AreEqual(dto, dto2);
		dto2 = await az.GetDateTimeOffset(AppKey, "TheDateTimeOffsetX");
		Assert.IsNull(dto2);
		var dto3 = DateTimeOffset.Now.AddSeconds(123456);
		dto2 = await az.GetDateTimeOffset(AppKey, "TheDateTimeOffsetX", dto3);
		Assert.AreEqual(dto3, dto2);

		DateTimeOffset? dtou2 = await az.GetDateTimeOffset(AppKey, "TheDateTimeOffsetUtc");
		Assert.AreEqual(dtou, dtou2);

		Guid? g2 = await az.GetGuid(AppKey, "TheGuid");
		Assert.AreEqual(g, g2);
		g2 = await az.GetGuid(AppKey, "TheGuidX");
		Assert.IsNull(g2);
		g2 = await az.GetGuid(AppKey, "TheGuidX", Guid.Empty);
		Assert.AreEqual(Guid.Empty, g2);

		bool? b2 = await az.GetBool(null, "TheBool");
		Assert.AreEqual(b, b2);
		b2 = await az.GetBool(null, "TheBoolX");
		Assert.IsNull(b2);
		b2 = await az.GetBool(null, "TheBoolX", true);
		Assert.IsTrue(b2);

		byte[]? buff2 = await az.GetBytes(AppKey, "TheBytes");
		Assert.IsNotNull(buff2);
		Assert.IsTrue(buff.SequenceEqual(buff2));
		buff2 = await az.GetBytes(AppKey, "TheBytesX");
		Assert.IsNull(buff2);
		var buff3 = new byte[10];
		buff2 = await az.GetBytes(AppKey, "TheBytesX", buff3);
		Assert.AreEqual(buff3.Length, buff2.Length);
		Assert.IsTrue(buff2.All(b => b == 0));

		string?[]? ss2 = await az.GetStrings(AppKey, "TheStrings");
		Assert.AreEqual(ss.Length, ss2?.Length);
		Assert.IsTrue(Enumerable.Range(0, ss.Length).All(i => ss[i] == ss2?[i]));
		ss2 = await az.GetStrings(AppKey, "TheStringsX");
		Assert.IsNull(ss2);
		ss2 = await az.GetStrings(AppKey, "TheStringsX", ["Hello", "", null]);
		Assert.IsNotNull(ss2);
		Assert.AreEqual(3, ss2.Length);
		Assert.AreEqual("Hello", ss2[0]);
		Assert.AreEqual("", ss2[1]);
		Assert.IsNull(ss2[2]);

		var cc2 = await az.GetSetting<CustomClass>(AppKey, "TheCustomClass");
		Assert.IsNotNull(cc2);
		Assert.AreEqual(cc.Id, cc2.Id);
		Assert.AreEqual(cc.Name, cc2.Name);
		Assert.AreEqual(cc.Test1, cc2.Test1);
		Assert.AreEqual(cc.Uid, cc2.Uid);
		cc2 = await az.GetSetting<CustomClass>(AppKey, "TheCustomClassX");
		Assert.IsNull(cc2);
		cc2 = await az.GetSetting<CustomClass>(AppKey, "TheCustomClassX", new CustomClass());
		Assert.IsNotNull(cc2);
		Assert.AreEqual(0, cc2.Id);
		Assert.IsNull(cc2.Name);
		Assert.IsNull(cc2.Test1);
		Assert.AreEqual(Guid.Empty, cc2.Uid);

		FooOptions? en2 = await az.GetSetting<FooOptions?>(AppKey, "TheEnum");
		Assert.AreEqual(en, en2);
		en2 = await az.GetSetting<FooOptions?>(AppKey, "TheEnumX");
		Assert.IsNull(en2);
		// Note that getting a non-null enum returns value zero, which may or may not correspond to a defined enum value.
		// In this case, None=0 so we get a meaningful default value.
		en2 = await az.GetSetting<FooOptions>(AppKey, "TheEnumX");
		Assert.AreEqual(FooOptions.None, en2);
		en2 = await az.GetSetting<FooOptions?>(AppKey, "TheEnumX", FooOptions.Implode);
		Assert.AreEqual(FooOptions.Implode, en2);

		// ┌──────────────────────────────────────────┐
		// │  Try weird edge cases.                   │
		// └──────────────────────────────────────────┘

		s2 = await az.Get(AppKey, "TheDateTime");
		TestContext.WriteLine($"TheDateTime as string 🠊 {s2}");
		s2 = await az.Get(AppKey, "TheBytes");
		TestContext.WriteLine($"TheBytes as string 🠊 {s2}");
		s2 = await az.Get(AppKey, "TheStrings");
		TestContext.WriteLine($"TheStrings as string 🠊 {s2}");
		s2 = await az.Get(AppKey, "TheCustomClass");
		TestContext.WriteLine($"TheCustomClass as string 🠊 {s2}");

		i2 = await az.GetInt(null, "TheLong");
		Assert.IsNull(i2);

		buff2 = await az.GetBytes(AppKey, "TheDateTimeOffset");
		Assert.IsNull(buff2);

		l2 = await az.GetLong(AppKey, "TheDateTime");
		Assert.IsNull(l2);

		// ┌──────────────────────────────────────────┐
		// │  List keys.                              │
		// └──────────────────────────────────────────┘

		string?[] appkeys = await az.ListApplicationKeys();
		TestContext.WriteLine($"App count = {appkeys.Length}");
		Assert.AreEqual(2, appkeys.Length);
		foreach (string? key in appkeys)
		{
			TestContext.WriteLine($"|  {(key ?? "NULL")}");
			foreach (string ik in await az.ListItemKeys(key))
			{
				TestContext.WriteLine($"|  |  {ik}");
			}
		}
		async Task ListAll()
		{
			foreach (string?[] tup in await az.ListAllKeys())
			{
				TestContext.WriteLine($"> {(tup[0] ?? "NULL"),-8} | {tup[1]}");
			}
		}
		await ListAll();

		var elem = await az.ExportAsXML();
		TestContext.WriteLine(elem.ToString());

		// ┌──────────────────────────────────────────┐
		// │  Deletes.                                │
		// └──────────────────────────────────────────┘

		bool deleted = await az.Delete(AppKey, "TheDateTimeOffsetUtc");
		Assert.IsTrue(deleted);
		deleted = await az.Delete(AppKey, "TheDateTimeOffsetUtc");
		Assert.IsFalse(deleted);

		int count = await az.DeleteApplication(AppKey);
		TestContext.WriteLine($"{AppKey} deleted count = {count}");
		await ListAll();
		count = await az.DeleteApplication(null);
		TestContext.WriteLine($"NULL deleted count = {count}");
		await ListAll();
	}

	[TestMethod]
	public async Task T200_Claude_Tests()
	{
		string connect = config["Testing:StorageConnect"]!;
		var az = new AzureTableSettings(connect, $"Settings2{Tfm}");
		Assert.AreEqual(42, await az.GetSetting<int>(AppKey, "NoSuchKey", 42));
		await az.Put(AppKey, "NotAnInt", "abc");
		Assert.AreEqual(42, await az.GetSetting<int>(AppKey, "NotAnInt", 42));
		Assert.AreEqual(0, await az.GetSetting<int>(AppKey, "NotAnInt"));
		Assert.AreEqual(FooOptions.Implode, await az.GetSetting<FooOptions>(AppKey, "NoSuchKey", FooOptions.Implode));
		await az.DeleteApplication(AppKey);
	}
}
