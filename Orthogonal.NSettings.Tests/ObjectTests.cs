using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.NSettings.Tests;

[TestClass]
public class ObjectTests
{
	[TestMethod]
	public void Object_Roundtrip()
	{
		var procs = new ISettingsProcessor[]
		{
			new RegistrySettings("Orthogonal Programming", "NSettings Testing", "8.0"),
			new XmlFileSettings("NSettings Combined Tests.xml")
		};
		foreach (var proc in procs)
		{
			Console.WriteLine(proc.GetType().Name);
			proc.DeleteAll();
			Assert.AreEqual(0, proc.ListGroups().Length);
			int i = Random.Shared.Next();
			proc.Put(null, "Int", i);
			long l = Random.Shared.NextInt64();
			proc.Put(null, "Long", l);
			var g = Guid.NewGuid();
			proc.Put(null, "Guid", g);
			var b = Random.Shared.NextDouble() > 0.5;
			proc.Put(null, "Boole", b);
			var d = Random.Shared.NextDouble();
			proc.Put(null, "Double", d);
			var f = Random.Shared.NextSingle();
			proc.Put(null, "Float", f);
			var dec = (Decimal)(Random.Shared.Next(10000, 1000000) / 100.0);
			proc.Put(null, "Dec", dec);
			var s = $"The next int is {Random.Shared.Next()}";
			proc.Put(null, "String", s);
			var buff = new byte[32];
			Random.Shared.NextBytes(buff);
			proc.Put(null, "Buffer", buff);
			var ints = Enumerable.Range(0, Random.Shared.Next(1, 10)).Select(n => Random.Shared.Next()).ToArray();
			proc.Put(null, "Ints", ints);
			var longs = Enumerable.Range(0, Random.Shared.Next(2, 5)).Select(n => Random.Shared.NextInt64()).ToArray();
			proc.Put(null, "Longs", longs);
			var strings = Enumerable.Range(0, Random.Shared.Next(2, 8)).Select(n => $"Line {n + 1}").ToArray();
			proc.Put(null, "Strings", strings);
			var cc = new CustomClass() { Id = Random.Shared.Next(), Name = $"Name {Random.Shared.Next()}", Uid = Guid.NewGuid(), Test1 = Random.Shared.NextInt64() };
			proc.Put(null, "Custom", cc);
			var now = DateTime.Now;
			proc.Put(null, "DateTimeNow", now);
			var utc = DateTime.UtcNow;
			proc.Put(null, "DateTimeUtc", utc);
			var offnow = DateTimeOffset.Now;
			proc.Put(null, "OffNow", offnow);
			var offutc = DateTimeOffset.UtcNow;
			proc.Put(null, "OffUtc", offutc);

			Assert.AreEqual(i, proc.GetObject(null, "Int", typeof(int)));
			Assert.AreEqual(l, proc.GetObject(null, "Long", typeof(long)));
			Assert.AreEqual(g, proc.GetObject(null, "Guid", typeof(Guid)));
			Assert.AreEqual(b, proc.GetObject(null, "Boole", typeof(bool)));
			Assert.AreEqual(d, proc.GetObject(null, "Double", typeof(double)));
			Assert.AreEqual(f, proc.GetObject(null, "Float", typeof(float)));
			Assert.AreEqual(dec, proc.GetObject(null, "Dec", typeof(decimal)));
			Assert.AreEqual(s, proc.GetObject(null, "String", typeof(string)));
			var buff2 = (byte[])proc.GetObject(null, "Buffer", typeof(byte[]));
			Assert.AreEqual(Convert.ToBase64String(buff), Convert.ToBase64String(buff2));
			var ints2 = (int[])proc.GetObject(null, "Ints", typeof(int[]));
			Assert.AreEqual(Join(ints), Join(ints2));
			var longs2 = (long[])proc.GetObject(null, "Longs", typeof(long[]));
			Assert.AreEqual(Join(ints), Join(ints2));
			var strings2 = (string[])proc.GetObject(null, "Strings", typeof(string[]));
			Assert.AreEqual(Join(strings), Join(strings2));
			var cc2 = (CustomClass)proc.GetObject(null, "Custom", typeof(CustomClass));
			Assert.AreEqual(cc.Id, cc2.Id);
			Assert.AreEqual(cc.Name, cc2.Name);
			Assert.AreEqual(cc.Uid, cc2.Uid);
			Assert.AreEqual(cc.Test1, cc2.Test1);
			var now2 = (DateTime)proc.GetObject(null, "DateTimeNow", typeof(DateTime));
			Assert.AreEqual(now, now2);
			var now2z = (DateTime?)proc.GetObject(null, "DateTimeNow", typeof(DateTime?));
			Assert.AreEqual(now, now2z);
			var utc2 = (DateTime)proc.GetObject(null, "DateTimeUtc", typeof(DateTime));
			Assert.AreEqual(utc, utc2);
			var offnow2 = (DateTimeOffset)proc.GetObject(null, "OffNow", typeof(DateTimeOffset));
			Assert.AreEqual(offnow, offnow2);
			var offnow2z = (DateTimeOffset?)proc.GetObject(null, "OffNow", typeof(DateTimeOffset?));
			Assert.AreEqual(offnow, offnow2z);
			var offutc2 = (DateTimeOffset)proc.GetObject(null, "OffUtc", typeof(DateTimeOffset));
			Assert.AreEqual(offutc, offutc2);
		}
	}

	string Join(params object[] values) => string.Join(",", values.Select(v => v == null ? "_NIL_" : v.ToString()));
}
