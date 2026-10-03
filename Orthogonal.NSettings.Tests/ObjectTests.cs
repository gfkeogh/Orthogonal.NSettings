using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.NSettings.Tests;

[TestClass]
public class ObjectTests : TestBase
{
	[TestMethod]
	public void Xml_Minimal_Put()
	{
		var proc = MakeXml(@"D:\temp\testing.xml");
		proc.Put(null, "Int", 123);
		proc.Put(null, "String", "Hello, World!");
		proc.Put("Sub1", "Int2", int.MaxValue);
		proc.Put("Sub1", "Bool2", true);
	}

	[TestMethod]
	public void Xml_Minimal_Get()
	{
		var proc = MakeXml(@"D:\temp\testing.xml");
		int? i = proc.GetInt(null, "Int");
		Assert.AreEqual(123, i);
		string? s = proc.Get(null, "String");
		Assert.AreEqual("Hello, World!", s);
		i = proc.GetInt("Sub1", "Int2");
		Assert.AreEqual(int.MaxValue, i);
		bool? b = proc.GetBool("Sub1", "Bool2");
		Assert.AreEqual(true, b);
	}

	[TestMethod]
	public void Object_Roundtrip()
	{
		var rand = new Random();
		var procs = MakeProcessors();
		foreach (var proc in procs)
		{
			Console.WriteLine(proc.GetType().Name);
			proc.DeleteAll();
			Assert.AreEqual(0, proc.ListGroups().Length);
			int i = rand.Next();
			proc.Put(null, "Int", i);
			long l = RandInt64();
			proc.Put(null, "Long", l);
			var g = Guid.NewGuid();
			proc.Put(null, "Guid", g);
			var b = rand.NextDouble() > 0.5;
			proc.Put(null, "Boole", b);
			var d = rand.NextDouble();
			proc.Put(null, "Double", d);
			var f = (float)rand.NextDouble();
			proc.Put(null, "Float", f);
			var dec = (decimal)(rand.Next(10000, 1000000) / 100.0);
			proc.Put(null, "Dec", dec);
			var s = $"The next int is {rand.Next()}";
			proc.Put(null, "String", s);
			var buff = new byte[32];
			rand.NextBytes(buff);
			proc.Put(null, "Buffer", buff);
			var ints = Enumerable.Range(0, rand.Next(1, 10)).Select(n => rand.Next()).ToArray();
			proc.Put(null, "Ints", ints);
			var longs = Enumerable.Range(0, rand.Next(2, 5)).Select(n => RandInt64()).ToArray();
			proc.Put(null, "Longs", longs);
			var strings = Enumerable.Range(0, rand.Next(2, 8)).Select(n => $"Line {n + 1}").ToArray();
			proc.Put(null, "Strings", strings);
			var cc = new CustomClass() { Id = rand.Next(), Name = $"Name {rand.Next()}", Uid = Guid.NewGuid(), Test1 = RandInt64() };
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
			Assert.AreSequenceEqual(ints, ints2);
			var longs2 = (long[])proc.GetObject(null, "Longs", typeof(long[]));
			Assert.AreSequenceEqual(longs, longs2);
			var strings2 = (string[])proc.GetObject(null, "Strings", typeof(string[]));
			Assert.AreSequenceEqual(strings, strings2);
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
}
