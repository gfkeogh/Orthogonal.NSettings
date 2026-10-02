using System;
using System.Drawing;
using System.Linq;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

#nullable disable
namespace Orthogonal.NSettings.Tests;

public enum TestEnum
{
	None,
	Hydrogen,
	Helium,
	Lithium,
	Beryllium,
	Boron,
	Carbon,
	Nitrogen,
	Oxygen,
	Fluorine
}

[TestClass]
public class CombinedTests
{
	[TestMethod]
	public void Full_Settings_Story()
	{
		InnerDeleteAlls(MakeProcessors());
		InnerPuts(MakeProcessors());
		InnerExports(MakeProcessors());
		InnerGetFallbacks(MakeProcessors());
		InnerGets(MakeProcessors());
		InnerDeletes(MakeProcessors());
		T300_Miscellaneous();
	}

	void T300_Miscellaneous()
	{
		var proc = new RegistrySettings();
		int i = proc.GetInt("JunkGroup", "JunkKey", 200);
		Console.WriteLine("GetInt {0} OK from registry where group and key don't exist", i);
	}

	#region Inner Test Loops

	void InnerDeleteAlls(ISettingsProcessor[] processors)
	{
		foreach (var proc in processors)
		{
			Console.WriteLine("------------- Delete All {0} -------------", proc.ToString());
			proc.DeleteAll();
			Assert.AreEqual(0, proc.ListGroups().Length);
		}
	}

	void InnerPuts(ISettingsProcessor[] processors)
	{
		var rand = new Random();
		foreach (var proc in processors)
		{
			Console.WriteLine("------------- Puts {0} -------------", proc.ToString());

			Assert.IsFalse(proc.ContainsGroup("G1"));
			Assert.IsFalse(proc.ContainsGroup("Other Group"));
			Assert.IsFalse(proc.ContainsGroup("Group3"));
			Assert.IsFalse(proc.ContainsKey("A", "BB"));
			Assert.IsFalse(proc.ContainsKey(null, "CCC"));

			var nullex = Assert.ThrowsExactly<ArgumentNullException>(() => proc.Put(null, null, null));
			Assert.AreEqual("Value cannot be null. (Parameter 'key')", nullex.Message);
			Console.WriteLine($"\u2705 {nullex.Message}");

			nullex = Assert.ThrowsExactly<ArgumentNullException>(() => proc.Put("GroupFoo", null, "Something you'll never see"));
			Assert.AreEqual("Value cannot be null. (Parameter 'key')", nullex.Message);
			Console.WriteLine($"\u2705 {nullex.Message}");

			proc.Put("G1", "A String", "Hello World!");
			proc.Put("G1", "Multi-Strings", new string[] { "The next is blank", "", "The next is null", null, "This is the last" });
			proc.Put("G1", "Now", DateTime.Now);
			proc.Put("G1", "UtcNow", DateTime.UtcNow);
			proc.Put("G1", "PI", Math.PI);
			proc.Put("G1", "Decimal", (decimal)(1000000.0 * rand.NextDouble()));
			Assert.IsTrue(proc.ContainsGroup("G1"));
			string[] keys = proc.ListKeys("G1");
			Console.WriteLine("G1 keys = #{0} {1}", keys.Length, string.Join("+", keys));
			Assert.AreEqual(6, keys.Length);
			Assert.IsFalse(proc.ContainsKey("G1", "ASDASDASDASD"));
			Assert.IsTrue(proc.ContainsKey("G1", "PI"));

			proc.Put("Other Group", "Number", rand.Next());
			proc.Put("Other Group", "Big Number", rand.Next() * (long)rand.Next());
			proc.Put("Other Group", "Boole", true);
			proc.Put("Other Group", "Floatie", (float)rand.NextDouble() * 1000.0f);
			proc.Put("Other Group", "Doublie", rand.NextDouble() * 1000.0);
			byte[] buffer = new byte[rand.Next(20, 100)];
			rand.NextBytes(buffer);
			proc.Put("Other Group", "Buffer", buffer);
			Guid g = Guid.NewGuid();
			proc.Put("Other Group", "Unique", g);
			proc.Put("Other Group", "The Rect", new Rectangle(1, 22, 333, 4444));
			Assert.IsTrue(proc.ContainsGroup("Other Group"));
			keys = proc.ListKeys("Other Group");
			Console.WriteLine("Other Group keys = #{0} {1}", keys.Length, string.Join("+", keys));
			Assert.AreEqual(8, keys.Length);

			var cc1 = new CustomClass() { Id = rand.Next(1, 1000000), Name = "First custom class", Uid = Guid.NewGuid() };
			var cc2 = new CustomClass() { Id = rand.Next(1, 1000000), Name = "Second custom class", Uid = Guid.NewGuid(), Test1 = 917834691723234L };
			proc.Put("Group3", "foo", cc1);
			proc.Put("Group3", "bar", cc2);
			Assert.IsTrue(proc.ContainsGroup("Other Group"));
			keys = proc.ListKeys("Group3");
			Console.WriteLine("Group3 keys = #{0} {1}", keys.Length, string.Join("+", keys));
			Assert.AreEqual(2, keys.Length);

			string[] groups = proc.ListGroups();
			Console.WriteLine("Group count #{0} -> {1}", groups.Length, string.Join("+", groups.Select(x => x ?? "NULL")));
			Assert.AreEqual(3, groups.Length);

			keys = proc.ListKeys(null);
			Console.WriteLine("null keys = #{0} {1}", keys.Length, string.Join("+", keys));
			Assert.AreEqual(0, keys.Length);
			proc.Put(null, "Root String", "Put me in the root");
			proc.Put(null, "Version", GetType().Assembly.GetName().Version);
			proc.Put(null, "BigNumber", rand.Next() * (long)rand.Next());
			keys = proc.ListKeys(null);
			Console.WriteLine("null keys = #{0} {1}", keys.Length, string.Join("+", keys));
			Assert.AreEqual(3, keys.Length);
			Assert.IsTrue(proc.ContainsKey(null, "Root String"));
			Assert.IsTrue(proc.ContainsKey(null, "Version"));
			Assert.IsFalse(proc.ContainsKey(null, "AAAAAAA"));

			// Check that an enum will roundtrip.

			proc.Put("G1", "Element", TestEnum.Oxygen);
			Assert.IsTrue(proc.ContainsKey("G1", "Element"));
			var ox = proc.Get<TestEnum>("G1", "Element", TestEnum.None);
			Assert.AreEqual(TestEnum.Oxygen, ox);

			// Support for int[] and long[] was added in 2-0-2 on 27-Jul-2019

			const string NAKey = "NumArray";
			proc.Put(NAKey, "Int", -7837703);
			proc.Put(NAKey, "Ints", new int[] { int.MinValue, -82736424, -1, 0, 1, 123, 872637423, int.MaxValue });
			proc.Put(NAKey, "Ints0", new int[0]);
			proc.Put(NAKey, "IntsZ", null);
			proc.Put(NAKey, "Long", -234872683764234);
			proc.Put(NAKey, "Longs", new long[] { long.MinValue, -827343254256424, -1, 0, 1, 123, 87223453455637423, long.MaxValue });
			proc.Put(NAKey, "Longs0", new long[0]);
			proc.Put(NAKey, "LongsZ", null);
			keys = proc.ListKeys(NAKey);
			Console.WriteLine("{0} keys = #{1} {2}", NAKey, keys.Length, string.Join("+", keys));
			Assert.AreEqual(6, keys.Length);        // <-- Because the two null values are not physically saved

			Assert.AreEqual(-7837703, proc.GetInt(NAKey, "Int"));
			int[] ints = proc.GetInts(NAKey, "Ints", null);
			Assert.AreEqual(int.MinValue, ints[0]);
			Assert.AreEqual(-82736424, ints[1]);
			Assert.AreEqual(-1, ints[2]);
			Assert.AreEqual(0, ints[3]);
			Assert.AreEqual(1, ints[4]);
			Assert.AreEqual(123, ints[5]);
			Assert.AreEqual(872637423, ints[6]);
			Assert.AreEqual(int.MaxValue, ints[7]);
			Assert.AreEqual(0, proc.GetInts(NAKey, "Ints0", null).Length);
			Assert.IsNull(proc.GetInts(NAKey, "IntsZ", null));

			Assert.AreEqual(-234872683764234, proc.GetLong(NAKey, "Long"));
			long[] longs = proc.GetLongs(NAKey, "Longs", null);
			Assert.AreEqual(long.MinValue, longs[0]);
			Assert.AreEqual(-827343254256424, longs[1]);
			Assert.AreEqual(-1, longs[2]);
			Assert.AreEqual(0, longs[3]);
			Assert.AreEqual(1, longs[4]);
			Assert.AreEqual(123, longs[5]);
			Assert.AreEqual(87223453455637423, longs[6]);
			Assert.AreEqual(long.MaxValue, longs[7]);
			Assert.AreEqual(0, proc.GetLongs(NAKey, "Longs0", null).Length);
			Assert.IsNull(proc.GetLongs(NAKey, "LongsZ", null));

			groups = proc.ListGroups();
			Console.WriteLine("Group count #{0} -> {1}", groups.Length, string.Join("+", groups.Select(x => x ?? "NULL")));
			Assert.AreEqual(5, groups.Length);

			Console.WriteLine("Dump Settings");
			foreach (string group in proc.ListGroups())
			{
				Console.WriteLine($"|  GROUP {group}");
				foreach (string key in proc.ListKeys(group))
				{
					Console.WriteLine($"|  |  KEY {key}");
				}
			}
		}
	}

	void InnerExports(ISettingsProcessor[] processors)
	{
		foreach (var proc in processors)
		{
			Console.WriteLine("------------- Exports {0} -------------", proc.ToString());
			XElement elem = proc.Export();
			Console.WriteLine(elem.ToString());
		}
	}

	void InnerGetFallbacks(ISettingsProcessor[] processors)
	{
		foreach (var proc in processors)
		{
			string group = "JunkGroup";
			string key = "JunkKey";
			Assert.IsTrue(proc.GetBool(group, key, true));
			byte[] buff = Guid.NewGuid().ToByteArray();
			Assert.AreEqual(BitConverter.ToString(buff), BitConverter.ToString(proc.GetBuffer(group, key, buff)));
			DateTime dt = DateTime.Now;
			Assert.AreEqual(dt, proc.GetDateTime(group, key, dt));
			Assert.AreEqual(123.4567m, proc.GetDecimal(group, key, 123.4567m));
			Assert.AreEqual(Math.E, proc.GetDouble(group, key, Math.E));
			Assert.AreEqual(3.16227f, proc.GetFloat(group, key, 3.16227f));
			var g = Guid.NewGuid();
			Assert.AreEqual(g, proc.GetGuid(group, key, g));
			Assert.AreEqual(7837703, proc.GetInt(group, key, 7837703));
			Assert.AreEqual(81256384156364134L, proc.GetLong(group, key, 81256384156364134L));
			string[] ss = new[] { "One", null, "Three", "The last one" };
			Assert.AreSequenceEqual(ss, proc.GetStrings(group, key, ss));
			ss = proc.GetStrings(group, "ZXCZXCZXC", null);
			Assert.IsNull(ss);
			ss = proc.GetStrings(null, "ASDASDASD", null);
			Assert.IsNull(ss);
		}
	}

	void InnerGets(ISettingsProcessor[] processors)
	{
		var rand = new Random();
		foreach (var proc in processors)
		{
			Console.WriteLine("------------- Gets {0} -------------", proc.ToString());
			Assert.IsNull(proc.Get("ASD", "ZXC"));
			Assert.AreEqual("Hello World!", proc.Get("G1", "A String"));
			string[] ss = proc.GetStrings("G1", "Multi-Strings", null);
			Assert.AreEqual("The next is blank", ss[0]);
			Assert.AreEqual("", ss[1]);
			Assert.AreEqual("The next is null", ss[2]);
			Assert.IsNull(ss[3]);
			Assert.AreEqual("This is the last", ss[4]);
			Console.WriteLine("G1/Now = {0}", proc.GetDateTime("G1", "Now"));
			Console.WriteLine("G1/UtcNow = {0}", proc.GetDateTime("G1", "UtcNow"));
			Console.WriteLine("G1/PI = {0}", proc.GetDouble("G1", "PI"));
			Console.WriteLine("G1/Decimal = {0}", proc.GetDecimal("G1", "Decimal"));

			Console.WriteLine("Other Group/Number = {0}", proc.GetInt("Other Group", "Number"));
			Console.WriteLine("Other Group/Big Number = {0}", proc.GetLong("Other Group", "Big Number"));
			Console.WriteLine("Other Group/Boole = {0}", proc.GetBool("Other Group", "Boole"));
			Console.WriteLine("Other Group/Floatie = {0}", proc.GetFloat("Other Group", "Floatie"));
			Console.WriteLine("Other Group/Doublie = {0}", proc.GetDouble("Other Group", "Doublie"));
			Console.WriteLine("Other Group/Buffer = {0}", ToBinHex(proc.GetBuffer("Other Group", "Buffer", null)));
			Console.WriteLine("Other Group/Unique = {0}", proc.GetGuid("Other Group", "Unique"));

			var cc = proc.Get<CustomClass>("Group3", "xxxxxxxxx", null);
			Assert.IsNull(cc);
			cc = proc.Get<CustomClass>("Group3", "foo", null);
			Console.WriteLine(cc.ToString());
			Assert.AreEqual("First custom class", cc.Name);
			Assert.IsNull(cc.Test1);
			cc = proc.Get<CustomClass>("Group3", "bar", null);
			Console.WriteLine(cc.ToString());
			Assert.AreEqual("Second custom class", cc.Name);
			Assert.IsNotNull(cc.Test1);
			foreach (var group in proc.ListGroups())
			{
				Console.WriteLine("\u25ba Group {0}", group ?? "(NULL)");
				foreach (var name in proc.ListKeys(group))
				{
					Console.WriteLine("\u25ba   Key {0} = {1}", name, proc.Get(group, name));
				}
			}
			// Claude suggested the following type tests.
			proc.Put("T", "i", 42);
			Assert.AreEqual(42, proc.Get("T", "i", 0));
			Assert.IsNull(proc.Get<int?>("T", "missing", null));
			proc.Put("T", "b", true);
			Assert.IsTrue(proc.Get("T", "b", false));
			DateTime now = DateTime.UtcNow;
			proc.Put("T", "dt", now);
			Assert.AreEqual(now, proc.Get("T", "dt", DateTime.MinValue));
			var buf = new byte[] { 1, 2, 255 };
			proc.Put("T", "buf", buf);
			Assert.AreSequenceEqual(buf, proc.Get<byte[]>("T", "buf", null));
			ss = new[] { "a", null, "" };
			proc.Put("T", "ss", ss);
			Assert.AreSequenceEqual(ss, proc.Get<string[]>("T", "ss", null));
			proc.Put("T", "e", TestEnum.Oxygen);
			Assert.AreEqual(TestEnum.Oxygen, proc.Get("T", "e", TestEnum.None));
		}
	}

	void InnerDeletes(ISettingsProcessor[] processors)
	{
		var rand = new Random();
		foreach (var proc in processors)
		{
			Console.WriteLine("------------- Deletes {0} -------------", proc.ToString());
			Assert.IsTrue(proc.DeleteKey("G1", "A String"));
			Assert.AreEqual(6, proc.ListKeys("G1").Length);

			Assert.IsTrue(proc.DeleteGroup("Other Group"));
			string[] groups = proc.ListGroups();
			Assert.AreEqual(5, groups.Length);

			proc.Put("G1", "PI", null);
			Assert.IsNull(proc.GetDouble("G1", "PI"));
			Assert.AreEqual(5, proc.ListKeys("G1").Length);
			proc.Put("Group3", "bar", null);
			Assert.IsNull(proc.Get<CustomClass>("Group3", "bar", null));
			Assert.AreEqual(1, proc.ListKeys("Group3").Length);

			Assert.IsTrue(proc.DeleteKey("Group3", "foo"));
			groups = proc.ListGroups();
			Assert.AreEqual(4, groups.Length);

			Assert.IsFalse(proc.DeleteKey(null, "QQQQQQQQQQQ"));
			Assert.IsTrue(proc.DeleteKey(null, "Version"));
			Assert.IsTrue(proc.DeleteKey(null, "Root String"));
			Assert.AreEqual(1, proc.ListKeys(null).Length);

			// Suggested by Claude on 2026-10-02: Deleting a key that doesn't exist should not create the group.
			Assert.IsFalse(proc.DeleteKey("PhantomGroup", "k"));
			proc.Put("PhantomGroup", "k", null);
			Assert.IsFalse(proc.ContainsGroup("PhantomGroup"));
			proc.Put("PhantomGroup", "k", 1);
			proc.Put("PhantomGroup", "k", null);
			Assert.IsFalse(proc.ContainsGroup("PhantomGroup"));
		}
	}

	#endregion

	#region Private

	/// <summary>
	/// Adjust the following to provide constructor arguments that suit your testing environment.
	/// Comment out any processors that you don't want to test.
	/// </summary>
	ISettingsProcessor[] MakeProcessors()
	{
		var an = typeof(ISettingsProcessor).Assembly.GetName();
		string ver = $"{an.Version.Major}.{an.Version.Minor}";
		return
		[
			new RegistrySettings("Orthogonal Programming", "NSettings-Tests", ver),
			new XmlFileSettings("NSettings Combined Tests.xml")
		];
	}

	string ToBinHex(byte[] buffer)
	{
		return string.Format("<{0}>{1}", buffer.Length, BitConverter.ToString(buffer).Replace("-", ""));
	}

	#endregion
}
