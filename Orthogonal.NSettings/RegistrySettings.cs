using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Orthogonal.NSettings
{
	/// <summary>
	/// A settings processor that uses the Registry as the backing storage.
	/// </summary>
	public class RegistrySettings : BaseProcessor
	{
		readonly string homePath;
		readonly string company;
		readonly string product;
		readonly string version;

		/// <summary>
		/// <para>
		/// Constructs a settings processor under a key in the <c>HKEY_CURRENT_USER</c> Registry hive.
		/// The full registry key path is constructed by joining and appending the company, product and version values
		/// to create a key that follows common naming conventions for application Registry usage.
		/// The full key path format is <c>HKEY_CURRENT_USER\Software\company\product x.y</c>
		/// where <c>x</c> and <c>y</c> are the major and minor version numbers.</para>
		/// <para>The company, product and version numbers are taken from the entry assembly's attributes,
		/// the executing assembly's attributes, or the calling assembly's attributes in that priority order.</para>
		/// </summary>
		/// <exception cref="ArgumentException">Thrown if the company, product or versions cannot be determined
		/// by examining assembly attributes.</exception>
		public RegistrySettings()
			: this(null, null, null)
		{
		}

		/// <summary>
		/// Constructs a settings processor under a key in the <c>HKEY_CURRENT_USER</c> Registry hive.
		/// The full registry key path is constructed by joining and appending the company, product and version values
		/// to create a key that follows common naming conventions for application Registry usage.
		/// The full key path format is <c>HKEY_CURRENT_USER\Software\company\product x.y</c>
		/// where <c>x</c> and <c>y</c> are the major and minor version numbers.
		/// </summary>
		/// <param name="company">The company name to be used in the first part of registry path. If null is
		/// specified then the company name is taken from the attribute of the calling assembly and then
		/// the entry assembly.</param>
		/// <param name="product">The product name to be used in the second part of registry path. If null is
		/// specified then the product name is taken from the attribute of the calling assembly and then
		/// the entry assembly.</param>
		/// <param name="version">The version name to be appended to the second part of registry path. This
		/// value must be in the format <c>major.minor</c> where the <c>major</c> and <c>minor</c> numeric
		/// values represent the major and minor product version numbers respectively. If null is
		/// specified then the version is calculated from from the version of the calling assembly and then
		/// the entry assembly.</param>
		/// <exception cref="ArgumentException">Thrown if the <paramref name="company"/> or <paramref name="product"/> arguments are
		/// null and default values cannot be found in the attributes of the calling or entry assembly.
		/// Thrown if the <paramref name="version"/> is not a pair of x.y formatted major and minor version numbers.</exception>
		public RegistrySettings(string company, string product, string version)
		{
			var asm = Assembly.GetEntryAssembly();
			if (asm == null)
			{
				asm = Assembly.GetExecutingAssembly();
				if (asm == null)
				{
					asm = Assembly.GetCallingAssembly();
				}
			}
			if (company == null)
			{
				var compattr = asm.GetCustomAttribute<AssemblyCompanyAttribute>() ?? throw new ArgumentException("The company name is not specified and a default cannot be determined from the call or entry assembly attributes");
				company = compattr.Company;
			}
			this.company = company;
			if (product == null)
			{
				var prodattr = asm.GetCustomAttribute<AssemblyProductAttribute>() ?? throw new ArgumentException("The product name is not specified and a default cannot be determined from the call or entry assembly attributes");
				product = prodattr.Product;
			}
			this.product = product;
			if (version == null)
			{
				var asmname = asm.GetName();
				version = string.Format(CultureInfo.CurrentCulture, "{0}.{1}", asmname.Version.Major, asmname.Version.Minor);
			}
			if (!Regex.IsMatch(version, @"^\d{1,4}\.\d{1,5}$"))
			{
				throw new ArgumentException("The version number is incorrectly formatted: " + version);
			}
			this.version = version;
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			// BREAKING CHANGE: From 1.1.0 the registry home key is one level shallower.
			// There was no point in having a deep 'company\product\x.y' home key,
			// it's been simplified to 'company\product x.y' so that the registry is
			// easier to browse in regedit.
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			homePath = Path.Combine("Software", company, string.Format(CultureInfo.CurrentCulture, "{0} {1}", product, version));
			using (var homeKey = MakeKey(null, true))
			{
				// This creates the home key if it doesn't already exist. The
				// class is simplified if we know the home key is always there.
			}
		}

		#region Core Overrides

		protected override void SaveCore(string group, string key, object value)
		{
			using (var groupKey = MakeKey(group, true))
			{
				if (value == null)
				{
					groupKey.DeleteValue(key, false);
					return;
				}
				if (value is string s)
				{
					groupKey.SetValue(key, s, RegistryValueKind.String);
					return;
				}
				if (value is string[] ss)
				{
					// Note that a multi-string registry kind cannot hold a null value, so
					// we have to perform a hack encode so that nulls can be round-tripped.
					groupKey.SetValue(key, ToSafeStringArray(ss), RegistryValueKind.MultiString);
					return;
				}
				if (value is int[] ints)
				{
					string concat = string.Join(",", ints.Select(n => n.ToString(NumberFormatInfo.InvariantInfo)));
					groupKey.SetValue(key, concat, RegistryValueKind.String);
					return;
				}
				if (value is long[] longs)
				{
					string concat = string.Join(",", longs.Select(n => n.ToString(NumberFormatInfo.InvariantInfo)));
					groupKey.SetValue(key, concat, RegistryValueKind.String);
					return;
				}
				if (value is int i)
				{
					groupKey.SetValue(key, i, RegistryValueKind.DWord);
					return;
				}
				if (value is long l)
				{
					groupKey.SetValue(key, l, RegistryValueKind.QWord);
					return;
				}
				if (value is bool b)
				{
					groupKey.SetValue(key, EncodeBoolToInt(b), RegistryValueKind.DWord);
					return;
				}
				if (value is byte[] buff)
				{
					groupKey.SetValue(key, buff, RegistryValueKind.Binary);
					return;
				}
				if (value is DateTime dt)
				{
					groupKey.SetValue(key, EncodeDateTime(dt), RegistryValueKind.String);
					return;
				}
				if (value is DateTimeOffset dto)
				{
					groupKey.SetValue(key, EncodeDateTimeOffset(dto), RegistryValueKind.String);
					return;
				}
				if (value is double d)
				{
					groupKey.SetValue(key, d.ToString("R", NumberFormatInfo.InvariantInfo), RegistryValueKind.String);
					return;
				}
				if (value is float f)
				{
					groupKey.SetValue(key, f.ToString("R", NumberFormatInfo.InvariantInfo), RegistryValueKind.String);
					return;
				}
				if (value is decimal dec)
				{
					groupKey.SetValue(key, dec.ToString(NumberFormatInfo.InvariantInfo), RegistryValueKind.String);
					return;
				}
				if (value.GetType().IsArray)
				{
					throw new NotSupportedException("Put arrays of objects other than byte, string, int or long");
				}
				TypeConverter conv = TypeDescriptor.GetConverter(value);
				groupKey.SetValue(key, conv.ConvertToInvariantString(value), RegistryValueKind.String);
			}
		}

		protected override string GetCoreString(string group, string key, string fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				object raw = groupKey.GetValue(key, fallback);
				return raw?.ToString();
			}
		}

		protected override string[] GetCoreStrings(string group, string key, string[] fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string[] ss = (string[])groupKey.GetValue(key, fallback);
				return ss == null ? null : FromSafeStringArray(ss);
			}
		}

		protected override int[] GetCoreInts(string group, string key, int[] fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string concat = (string)groupKey.GetValue(key, null);
				return concat == null ? fallback : concat.Length == 0 ? new int[0] : concat.Split(",".ToCharArray()).Select(s => int.Parse(s, NumberFormatInfo.InvariantInfo)).ToArray();
			}
		}

		protected override long[] GetCoreLongs(string group, string key, long[] fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string concat = (string)groupKey.GetValue(key, fallback);
				return concat == null ? fallback : concat.Length == 0 ? new long[0] : concat.Split(",".ToCharArray()).Select(s => long.Parse(s, NumberFormatInfo.InvariantInfo)).ToArray();
			}
		}

		protected override int? GetCoreInt(string group, string key, int? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				return (int?)groupKey.GetValue(key, fallback);
			}
		}

		protected override long? GetCoreLong(string group, string key, long? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				return (long?)groupKey.GetValue(key, fallback);
			}
		}

		protected override bool? GetCoreBool(string group, string key, bool? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				int? i = (int?)groupKey.GetValue(key, null);
				return i == null ? fallback : DecodeBoolFromInt(i.Value);
			}
		}

		protected override decimal? GetCoreDecimal(string group, string key, decimal? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string s = (string)groupKey.GetValue(key, null);
				return s == null ? fallback : decimal.Parse(s, NumberFormatInfo.InvariantInfo);
			}
		}

		protected override double? GetCoreDouble(string group, string key, double? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string s = (string)groupKey.GetValue(key, null);
				return s == null ? fallback : double.Parse(s, NumberFormatInfo.InvariantInfo);
			}
		}

		protected override float? GetCoreFloat(string group, string key, float? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string s = (string)groupKey.GetValue(key, null);
				return s == null ? fallback : float.Parse(s, NumberFormatInfo.InvariantInfo);
			}
		}

		protected override DateTime? GetCoreDateTime(string group, string key, DateTime? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string s = (string)groupKey.GetValue(key, null);
				return DecodeDateTime(s) ?? fallback;
			}
		}

		protected override DateTimeOffset? GetCoreDateTimeOffset(string group, string key, DateTimeOffset? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string s = (string)groupKey.GetValue(key, null);
				return DecodeDateTimeOffset(s) ?? fallback;
			}
		}

		protected override Guid? GetCoreGuid(string group, string key, Guid? fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string s = (string)groupKey.GetValue(key, null);
				return s == null ? fallback : new Guid(s);
			}
		}

		protected override byte[] GetCoreBuffer(string group, string key, byte[] fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				return (byte[])groupKey.GetValue(key, fallback);
			}
		}

		protected override T GetCore<T>(string group, string key, T fallback)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				string s = (string)groupKey.GetValue(key, null);
				if (s == null) { return fallback; }
				return (T)TypeDescriptor.GetConverter(typeof(T)).ConvertFromInvariantString(s);
			}
		}

		protected override object GetCoreObject(string group, string key, Type type, object fallback = null)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return fallback; }
				object rawval = groupKey.GetValue(key);
				if (rawval == null) { return fallback; }
				RegistryValueKind kind = groupKey.GetValueKind(key);
				if (kind == RegistryValueKind.String)
				{
					string s = (string)rawval;
					if (type.Equals(typeof(string))) return s;
					if (type.Equals(typeof(double))) return double.Parse(s, NumberFormatInfo.InvariantInfo);
					if (type.Equals(typeof(float))) return float.Parse(s, NumberFormatInfo.InvariantInfo);
					if (type.Equals(typeof(decimal))) return decimal.Parse(s, NumberFormatInfo.InvariantInfo);
					if (type.Equals(typeof(DateTime)) || type.Equals(typeof(DateTime?))) return DecodeDateTime(s);
					if (type.Equals(typeof(DateTimeOffset)) || type.Equals(typeof(DateTimeOffset?))) return DecodeDateTimeOffset(s);
					if (type.Equals(typeof(int[]))) return s.Split(',').Select(x => int.Parse(x, NumberFormatInfo.InvariantInfo)).ToArray();
					if (type.Equals(typeof(long[]))) return s.Split(',').Select(x => long.Parse(x, NumberFormatInfo.InvariantInfo)).ToArray();
					var conv = TypeDescriptor.GetConverter(type);
					return conv.ConvertFromInvariantString(s);
				}
				if (kind == RegistryValueKind.DWord)
				{
					if (type.Equals(typeof(int))) return (int)rawval;
					if (type.Equals(typeof(bool))) return DecodeBoolFromInt((int)rawval);
				}
				if (kind == RegistryValueKind.QWord)
				{
					if (type.Equals(typeof(long))) return (long)rawval;
				}
				if (kind == RegistryValueKind.MultiString)
				{
					if (type.Equals(typeof(string[]))) return (string[])rawval;
				}
				if (kind == RegistryValueKind.Binary)
				{
					if (type.Equals(typeof(byte[]))) return (byte[])rawval;
				}
				throw new NotSupportedException($"Unsupported requested type {type}, registry type {kind}, registry value {rawval.GetType().Name}");
			}
		}

		protected override string[] ListGroupsCore()
		{
			var names = new List<string>();
			using (var groupKey = MakeKey(null, false))
			{
				string[] valnames = groupKey.GetValueNames();
				if (valnames.Length > 0)
				{
					names.Add(null);
				}
				names.AddRange(groupKey.GetSubKeyNames().OrderBy(g => g.ToUpperInvariant()));
				return names.ToArray();
			}
		}

		protected override string[] ListKeysCore(string group)
		{
			using (var groupKey = MakeKey(group, false))
			{
				if (groupKey == null) { return new string[0]; }
				return groupKey.GetValueNames().OrderBy(k => k.ToUpperInvariant()).ToArray();
			}
		}

		protected override bool ContainsGroupCore(string group)
		{
			return ListGroupsCore().Contains(group);
		}

		protected override bool ContainsKeyCore(string group, string key)
		{
			return ListKeysCore(group).Contains(key);
		}

		protected override void DeleteAllCore()
		{
			using (var homeKey = MakeKey(null, true))
			{
				foreach (string name in homeKey.GetValueNames())
				{
					homeKey.DeleteValue(name);
				}
				foreach (var groupName in homeKey.GetSubKeyNames())
				{
					homeKey.DeleteSubKeyTree(groupName);
				}
			}
		}

		protected override bool DeleteGroupCore(string group)
		{
			using (var homeKey = MakeKey(null, true))
			{
				bool found = homeKey.GetSubKeyNames().Contains(group);
				if (found)
				{
					homeKey.DeleteSubKeyTree(group);
				}
				return found;
			}
		}

		protected override bool DeleteKeyCore(string group, string key)
		{
			using (var groupKey = MakeKey(group, true))
			{
				bool found = groupKey.GetValueNames().Contains(key);
				if (found)
				{
					groupKey.DeleteValue(key);
					if ((group != null) && groupKey.GetValueNames().Length == 0)
					{
						using (var parentKey = MakeKey(null, true))
						{
							parentKey.DeleteSubKey(group);
						}
					}
				}
				return found;
			}
		}

		protected override IEnumerable<XElement> GetCoreExportArgumentElements()
		{
			return new XElement[]
			{
				new XElement("company", company),
				new XElement("product", product),
				new XElement("version", version)
			};
		}

		const string ExportElementSettingName = "setting";
		const string ExportElementGroupName = "group";
		const string ExportAttrName = "name";

		protected override IEnumerable<XElement> GetCoreExportElements()
		{
			using (var key = MakeKey(null, false))
			{
				yield return new XElement(ExportElementGroupName, new XAttribute(ExportAttrName, "__null__"),
					from vname in key.GetValueNames()
					let kind = key.GetValueKind(vname)
					let val = key.GetValue(vname)
					select MakeExport(vname, kind, val)
				);
				foreach (string subname in key.GetSubKeyNames())
				{
					using (var subkey = MakeKey(subname, false))
					{
						yield return new XElement(ExportElementGroupName, new XAttribute(ExportAttrName, subname),
							from vname in subkey.GetValueNames()
							let kind = subkey.GetValueKind(vname)
							let val = subkey.GetValue(vname)
							select MakeExport(vname, kind, val)
						);
					}
				}
			}
		}

		#endregion

		#region Private Members

		static XElement MakeExport(string key, RegistryValueKind _, object value)
		{
			if (value is string[] ss)
			{
				string[] decoded = FromSafeStringArray(ss);
				return new XElement(ExportElementSettingName, new XAttribute(ExportAttrName, key), new XAttribute("count", ss.Length),
					decoded.Select(s => new XElement("string", new XAttribute("length", s == null ? -1 : s.Length), s))
				);
			}
			return new XElement(ExportElementSettingName, new XAttribute(ExportAttrName, key), value);
		}

		RegistryKey MakeKey(string group, bool writable)
		{
			string groupPath = group == null ? homePath : Path.Combine(homePath, group);
			if (writable)
			{
				return Registry.CurrentUser.CreateSubKey(groupPath);
			}
			else
			{
				return Registry.CurrentUser.OpenSubKey(groupPath, false);
			}
		}

		#endregion
	}
}
