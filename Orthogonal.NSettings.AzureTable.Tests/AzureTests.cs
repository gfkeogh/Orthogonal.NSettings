using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.NSettings.AzureTable;
using Orthogonal.NSettings.Tests;

namespace Orthogonal.NSettings.AzureTable.Tests
{
	[TestClass]
	public class AzureTests
	{
		[TestMethod]
		public void Default_Group_Test()
		{
			var rand = new Random();
			var proc = MakeCleanSettings();

			// Put all types into the null group.

			proc.Put(null, "TheInt", 7837703);
			proc.Put(null, "TheLong", long.MaxValue);
			proc.Put(null, "TheShort", short.MaxValue);
			proc.Put(null, "TheDecimal", 1234.56789m);
			proc.Put(null, "TheString", "Lorem ipsum dolor sit amet, consectetur adipiscing elit.");
			proc.Put(null, "TheStrings", new string[] { "First", "Next is blank", "", "Next is null", null, "Final" });
			proc.Put(null, "TheDouble", Math.PI);
			proc.Put(null, "TheFloat", (float)Math.Sqrt(10));
			var buff = new byte[rand.Next(20, 50)];
			rand.NextBytes(buff);
			proc.Put(null, "TheBuffer", buff);
			Guid g1 = Guid.NewGuid();
			proc.Put(null, "TheGuid", g1);
			DateTime dt1 = DateTime.Now;
			proc.Put(null, "TheDate", dt1);
			DateTime dt2 = DateTime.UtcNow;
			proc.Put(null, "TheDateUtc", dt2);
			proc.Put(null, "TheOffset", dt1);
			var cc = new CustomClass()
			{
				Id = 123,
				Name = "The Name",
				Test1 = 81723984176234123L,
				Uid = Guid.NewGuid()
			};
			proc.Put(null, "TheClass", cc);

			// Count and dump the null group settings.

			string[] groups = proc.ListGroups();
			Assert.AreEqual(1, groups.Length);
			Assert.IsNull(groups[0]);
			string[] keys = proc.ListKeys(groups[0]);
			Assert.AreEqual(14, keys.Length);
			foreach (string key in keys)
			{
				Console.WriteLine("  Key " + key);
			}

			Assert.IsTrue(proc.ContainsGroup(null));
			Assert.IsFalse(proc.ContainsGroup("G123"));
			Assert.IsTrue(proc.ContainsKey(null, "TheGuid"));
			Assert.IsFalse(proc.ContainsKey(null, "lakjsdhf"));

			// Get back the null group values and compare them.

			Assert.AreEqual(7837703, proc.GetInt(null, "TheInt"));
			Assert.AreEqual(long.MaxValue, proc.GetLong(null, "TheLong"));
			Assert.AreEqual(short.MaxValue, (short)proc.GetInt(null, "TheShort"));
			Assert.AreEqual(1234.56789m, proc.GetDecimal(null, "TheDecimal"));
			Assert.AreEqual("Lorem ipsum dolor sit amet, consectetur adipiscing elit.", proc.Get(null, "TheString"));
			string[] ss = proc.GetStrings(null, "TheStrings", null);
			Assert.AreEqual(6, ss.Length);
			Assert.AreEqual("First", ss[0]);
			Assert.AreEqual("Next is blank", ss[1]);
			Assert.AreEqual("", ss[2]);
			Assert.AreEqual("Next is null", ss[3]);
			Assert.IsNull(ss[4]);
			Assert.AreEqual("Final", ss[5]);
			Assert.AreEqual(Math.PI, proc.GetDouble(null, "TheDouble"));
			Assert.AreEqual((float)Math.Sqrt(10), proc.GetFloat(null, "TheFloat"));
			Assert.AreEqual(Convert.ToBase64String(buff), Convert.ToBase64String(proc.GetBuffer(null, "TheBuffer", null)));
			Assert.AreEqual(g1, proc.GetGuid(null, "TheGuid").Value);
			Console.WriteLine("Now PUT = " + dt1.ToString("o"));
			DateTime dtget1 = proc.GetDateTime(null, "TheDate").Value;
			Console.WriteLine("Now GET = " + dtget1.ToString("o"));
			Assert.AreEqual(dt1, dtget1);
			//Console.WriteLine("Utc PUT = " + dt2.ToString("o"));
			//DateTime dtget2 = proc.GetDateTime(null, "TheDateUtc").Value;
			//Console.WriteLine("Utc GET = " + dtget2.ToString("o"));
			//Assert.AreEqual(dt2, dtget2);
			var cc2 = proc.Get<CustomClass>(null, "TheClass", null);
			Assert.AreEqual(cc.Id, cc2.Id);
			Assert.AreEqual(cc.Name, cc2.Name);
			Assert.AreEqual(cc.Test1, cc2.Test1);
			Assert.AreEqual(cc.Uid, cc2.Uid);

			Console.WriteLine(proc.Export().ToString());

		}

		[TestMethod]
		public void NumArray_Test()
		{
			var proc = MakeCleanSettings();
			const string NAKey = "NumArray";
			proc.Put(NAKey, "Int", -7837703);
			proc.Put(NAKey, "Ints", new int[] { int.MinValue, -82736424, -1, 0, 1, 123, 872637423, int.MaxValue });
			proc.Put(NAKey, "Ints0", new int[0]);
			proc.Put(NAKey, "IntsZ", null);
			proc.Put(NAKey, "Long", -234872683764234);
			proc.Put(NAKey, "Longs", new long[] { long.MinValue, -827343254256424, -1, 0, 1, 123, 87223453455637423, long.MaxValue });
			proc.Put(NAKey, "Longs0", new long[0]);
			proc.Put(NAKey, "LongsZ", null);
			string[] keys = proc.ListKeys(NAKey);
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
		}

		[TestMethod]
		public void Group_Test()
		{
			var proc = MakeCleanSettings();
			proc.Put("G1", "K1", "Something");
			proc.Put("G1", "K2", 123456);
			proc.Put("G22", "K1", Guid.NewGuid());
			proc.Put("G22", "K2", long.MinValue);
			proc.Put("G22", "K3", "Foobar");
			Assert.AreEqual(2, proc.ListGroups().Length);
			Assert.AreEqual(2, proc.ListKeys("G1").Length);
			Assert.AreEqual(3, proc.ListKeys("G22").Length);
			Console.WriteLine(proc.Export().ToString());
		}

		ISettingsProcessor MakeCleanSettings()
		{
			ISettingsProcessor proc = new AzureTableSettings(Environment.ExpandEnvironmentVariables("DefaultEndpointsProtocol=https;AccountName=%AZNAME%;AccountKey=%AZKEY%;BlobEndpoint=https://orthoprog.blob.core.windows.net/;QueueEndpoint=https://orthoprog.queue.core.windows.net/;TableEndpoint=https://orthoprog.table.core.windows.net/;FileEndpoint=https://orthoprog.file.core.windows.net/;"), "AzureTests");
			proc.DeleteAll();
			Assert.AreEqual(0, proc.ListGroups().Length);
			return proc;
		}
	}
}