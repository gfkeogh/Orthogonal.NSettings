using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Orthogonal.NSettings
{
	/// <summary>
	/// A settings processor that uses a single XML document file as the backing storage.
	/// </summary>
	/// <remarks>
	/// <para>The XML settings processor is only suitable for use when there is a moderate
	/// number of settings which are not frequently modified. The backing file is flushed and
	/// rewritten each time a setting is modified, so a performance bottleneck may develop
	/// if large numbers of settings result in a large backing file, or if frequent settings
	/// modifications cause the file to be frequently rewritten.</para>
	/// <para>The <see cref="RegistrySettings"/> processor is more suitable when higher capacity
	/// and performance is required.</para>
	/// <para>There is no locking around the backing XML file, so it's the caller's responsibility to
	/// ensure that only one process is writing to it at a time.</para>
	/// </remarks>
	public class XmlFileSettings : BaseProcessor
	{
		XDocument doc;
		XElement groups;
		readonly string backingFilename;
		const string RootElementName = "settings";
		const string GroupsElementName = "groups";
		const string GroupElementName = "group";
		const string SettingElementName = "setting";
		const string NameAttrName = "name";

		/// <summary>
		/// In the XML processor a null group name is represented by the string "__null__" in the XML document.
		/// This is to avoid having an empty string as a group name, which would be invalid XML. Callers can use
		/// the value as a group name if they want, but the behaviour is exactly the same as specifying null.
		/// </summary>
		public const string NullGroupName = "__null__";

		/// <summary>
		/// Constructs a settings processor over a single XML document file.
		/// </summary>
		/// <param name="backingFilename">The name of the file to persist the settings as an XML document.</param>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="backingFilename"/> is null.</exception>
		public XmlFileSettings(string backingFilename)
		{
			this.backingFilename = backingFilename ?? throw new ArgumentNullException(nameof(backingFilename));
			InnerLoad();
		}

		#region Core Overrides

		protected override void SaveCore(string group, string key, object value)
		{
			if (value == null)
			{
				DeleteKeyCore(group, key);
				return;
			}
			XElement groupElem = FindGroup(group);
			if (groupElem == null)
			{
				groupElem = MakeGroup(group);
				groups.Add(groupElem);
			}
			XElement keyElem = FindKey(groupElem, key);
			if (keyElem == null)
			{
				groupElem.Add(MakeSetting(key, value));
			}
			else
			{
				keyElem.ReplaceWith(MakeSetting(key, value));
			}
			InnerSave();
		}

		protected override string GetCoreString(string group, string key, string fallback)
		{
			XElement keyElem = FindKey(group, key);
			return keyElem == null ? fallback : (string)keyElem;
		}

		protected override string[] GetCoreStrings(string group, string key, string[] fallback)
		{
			XElement keyElem = FindKey(group, key);
			if (keyElem == null) { return fallback; }
			return keyElem.Elements().Select(e =>
			{
				int len = (int)e.Attribute("length");
				if (len == -1) { return null; }
				if (len == 0) { return string.Empty; }
				return (string)e;
			}).ToArray();
		}

		protected override int[] GetCoreInts(string group, string key, int[] fallback)
		{
			XElement keyElem = FindKey(group, key);
			if (keyElem == null) { return fallback; }
			return keyElem.Elements().Select(e => (int)e).ToArray();
		}

		protected override long[] GetCoreLongs(string group, string key, long[] fallback)
		{
			XElement keyElem = FindKey(group, key);
			if (keyElem == null) { return fallback; }
			return keyElem.Elements().Select(e => (long)e).ToArray();
		}

		protected override int? GetCoreInt(string group, string key, int? fallback) => GetCore(group, key, fallback);

		protected override bool? GetCoreBool(string group, string key, bool? fallback) => GetCore(group, key, fallback);

		protected override long? GetCoreLong(string group, string key, long? fallback) => GetCore(group, key, fallback);

		protected override decimal? GetCoreDecimal(string group, string key, decimal? fallback) => GetCore(group, key, fallback);

		protected override double? GetCoreDouble(string group, string key, double? fallback) => GetCore(group, key, fallback);

		protected override float? GetCoreFloat(string group, string key, float? fallback) => GetCore(group, key, fallback);

		protected override DateTime? GetCoreDateTime(string group, string key, DateTime? fallback)
		{
			string s = GetCoreString(group, key, null);
			return DecodeDateTime(s) ?? fallback;
		}

		protected override DateTimeOffset? GetCoreDateTimeOffset(string group, string key, DateTimeOffset? fallback)
		{
			string s = GetCoreString(group, key, null);
			return DecodeDateTimeOffset(s) ?? fallback;
		}

		protected override Guid? GetCoreGuid(string group, string key, Guid? fallback) => GetCore(group, key, fallback);

		protected override byte[] GetCoreBuffer(string group, string key, byte[] fallback)
		{
			string s = GetCoreString(group, key, null);
			return DecodeBufferFromBinhex(s) ?? fallback;
		}

		protected override T GetCore<T>(string group, string key, T fallback)
		{
			string s = GetCoreString(group, key, null);
			return s == null ? fallback : (T)TypeDescriptor.GetConverter(typeof(T)).ConvertFromInvariantString(s);
		}

		protected override object GetCoreObject(string group, string key, Type type, object fallback = null)
		{
			if (type.IsArray)
			{
				XElement keyElem = FindKey(group, key);
				if (keyElem == null) { return fallback; }
				if (type == typeof(int[])) return keyElem.Elements().Select(e => (int)e).ToArray();
				if (type == typeof(long[])) return keyElem.Elements().Select(e => (long)e).ToArray();
				if (type == typeof(string[])) return keyElem.Elements().Select(e =>
				{
					int len = (int)e.Attribute("length");
					if (len == -1) { return null; }
					if (len == 0) { return string.Empty; }
					return (string)e;
				}).ToArray();
			}
			string s = GetCoreString(group, key, null);
			if (type == typeof(byte[]))
			{
				return DecodeBufferFromBinhex(s) ?? fallback;
			}
			if (type == typeof(DateTime) || type == typeof(DateTime?))
			{
				return DecodeDateTime(s) ?? fallback;
			}
			if (type == typeof(DateTimeOffset) || type == typeof(DateTimeOffset?))
			{
				return DecodeDateTimeOffset(s) ?? fallback;
			}
			return s == null ? fallback : TypeDescriptor.GetConverter(type).ConvertFromInvariantString(s);
		}

		protected override string[] ListGroupsCore()
		{
			var query = from e in groups.Elements()
						let encodedName = (string)e.Attribute(NameAttrName)
						let name = encodedName == NullGroupName ? null : encodedName
						orderby name?.ToUpperInvariant()
						select name;
			return query.ToArray();
		}

		protected override string[] ListKeysCore(string group)
		{
			XElement groupElem = FindGroup(group);
			return groupElem == null ? Array.Empty<string>() : groupElem.Elements().Select(e => (string)e.Attribute(NameAttrName)).OrderBy(e => e.ToUpperInvariant()).ToArray();
		}

		protected override bool ContainsGroupCore(string group)
		{
			return groups.Elements().Any(e => string.Compare((string)e.Attribute(NameAttrName), group, StringComparison.OrdinalIgnoreCase) == 0);
		}

		protected override bool ContainsKeyCore(string group, string key)
		{
			XElement groupElem = FindGroup(group);
			return groupElem != null && groupElem.Elements().Any(e => string.Compare((string)e.Attribute(NameAttrName), key, StringComparison.OrdinalIgnoreCase) == 0);
		}

		protected override void DeleteAllCore()
		{
			groups.RemoveAll();
			InnerSave();
		}

		protected override bool DeleteGroupCore(string group)
		{
			XElement groupElem = FindGroup(group);
			if (groupElem == null)
			{
				return false;
			}
			groupElem.Remove();
			InnerSave();
			return true;
		}

		protected override bool DeleteKeyCore(string group, string key)
		{
			XElement groupElem = FindGroup(group);
			if (groupElem == null) { return false; }
			XElement keyElem = FindKey(groupElem, key);
			if (keyElem == null) { return false; }
			keyElem.Remove();
			if (!groupElem.Elements().Any())
			{
				groupElem.Remove();
			}
			InnerSave();
			return true;
		}

		protected override IEnumerable<XElement> GetCoreExportArgumentElements()
		{
			return new XElement[]
			{
				new XElement("backingFilename", backingFilename)
			};
		}

		/// <summary>
		/// Since the backing storage is already an XML document, we can just return the
		/// group elements and it will all be shaped and formatted acceptably well.
		/// </summary>
		protected override IEnumerable<XElement> GetCoreExportElements()
		{
			return from g in groups.Elements()
				   let name = (string)g.Attribute(NameAttrName)
				   orderby name?.ToUpperInvariant()
				   select g;
		}

		protected override string CanonicalGroupCore(object plainGroup)
		{
			return plainGroup == null ? NullGroupName : Convert.ToString(plainGroup, CultureInfo.InvariantCulture);
		}

		#endregion

		#region Private

		static XElement MakeGroup(string name)
		{
			return new XElement(GroupElementName, new XAttribute(NameAttrName, name));
		}

		static XElement MakeSetting(string name, object value)
		{
			if (value is byte[] buffer)
			{
				return new XElement(SettingElementName, new XAttribute(NameAttrName, name), EncodeBufferToBinhex(buffer));
			}
			else if (value is string[] ss)
			{
				return new XElement(SettingElementName,
					new XAttribute(NameAttrName, name),
					new XAttribute("count", ss.Length),
					ss.Select(s => new XElement("string", new XAttribute("length", s == null ? -1 : s.Length), s))
				);
			}
			else if (value is int[] ints)
			{
				return new XElement(SettingElementName,
					new XAttribute(NameAttrName, name),
					new XAttribute("count", ints.Length),
					ints.Select(n => new XElement("int", n))
				);
			}
			else if (value is long[] longs)
			{
				return new XElement(SettingElementName,
					new XAttribute(NameAttrName, name),
					new XAttribute("count", longs.Length),
					longs.Select(n => new XElement("long", n))
				);
			}
			else if (value.GetType().IsArray)
			{
				throw new NotSupportedException("Put arrays of objects other than byte or string");
			}
			else if (value is DateTime dt)
			{
				return new XElement(SettingElementName, new XAttribute(NameAttrName, name), EncodeDateTime(dt));
			}
			else if (value is DateTimeOffset dto)
			{
				return new XElement(SettingElementName, new XAttribute(NameAttrName, name), EncodeDateTimeOffset(dto));
			}
			else
			{
				return new XElement(SettingElementName, new XAttribute(NameAttrName, name), TypeDescriptor.GetConverter(value).ConvertToInvariantString(value));
			}
		}

		XElement FindGroup(string group)
		{
			return groups.Elements().FirstOrDefault(e => string.Compare((string)e.Attribute(NameAttrName), CanonicalGroupCore(group), StringComparison.OrdinalIgnoreCase) == 0);
		}

		static XElement FindKey(XElement group, string key)
		{
			return group.Elements().FirstOrDefault(e => string.Compare((string)e.Attribute(NameAttrName), key, StringComparison.OrdinalIgnoreCase) == 0);
		}

		XElement FindKey(string group, string key)
		{
			var groupElem = FindGroup(group);
			if (groupElem == null) return null;
			return FindKey(groupElem, key);
		}

		void MakeNewDoc()
		{
			doc = new XDocument(new XElement(RootElementName, new XAttribute("dataEncoding", "Invariant Strings"), new XElement(GroupsElementName)));
			groups = doc.Root.Element(GroupsElementName);
		}

		void InnerLoad()
		{
			var settingsFile = new FileInfo(backingFilename);
			if (settingsFile.Exists)
			{
				try
				{
					doc = XDocument.Load(settingsFile.FullName);
					groups = doc.Root.Element(GroupsElementName);
					if (groups == null) throw new XmlException($"Missing {GroupsElementName} element");
				}
				catch (Exception ex)
				{
					// If the settings file is corrupt, we will rename it to a .corrupt extension and create a new settings file.
					// Perhaps catching and mostly swallowing a settings file load error is not a good idea. It might be better
					// to let the exception propagate and let the caller handle it. However, for historical reasons, this is how
					// it's been done, and actual corruptions have not been seen for at least 15 years.
					Debug.WriteLine($"Error loading settings from {settingsFile.FullName}: {ex.Message}");
					string badFile = settingsFile.FullName + ".corrupt";
					File.Copy(settingsFile.FullName, badFile, true);
					MakeNewDoc();
					InnerSave();
				}
			}
			else
			{
				MakeNewDoc();
				InnerSave();
			}
		}

		const string EnvElementName = "environment";
		const string EnvCountElementName = "saveCount";
		const string EnvUtcElementName = "saveUtc";
		const string EnvMacElementName = "machine";
		const string EnvAsmElementName = "assembly";

		void InnerSave()
		{
			#region -------- Maintain Environment Element --------
			int? saveCount = null;
			var envElem = doc.Root.Element(EnvElementName);
			if (envElem != null)
			{
				saveCount = (int?)envElem.Element(EnvCountElementName);
			}
			var newElem = new XElement(EnvElementName,
				new XElement(EnvCountElementName, (saveCount ?? 0) + 1),
				new XElement(EnvUtcElementName, DateTime.UtcNow),
				new XElement(EnvMacElementName, Environment.MachineName),
				new XElement(EnvAsmElementName, GetType().Assembly.FullName)
				);
			if (envElem != null)
			{
				envElem.ReplaceWith(newElem);
			}
			else
			{
				doc.Root.Add(newElem);
			}
			#endregion
			// Save through a temporary file and then replace the target file to avoid leaving a corrupt file if the process is interrupted.
			string target = Path.GetFullPath(backingFilename);
			string temp = backingFilename + ".tmp";
			try
			{
				doc.Save(temp);
				if (File.Exists(target))
				{
					File.Replace(temp, target, null);
				}
				else
				{
					File.Move(temp, target);
				}
			}
			finally
			{
				if (File.Exists(temp))
				{
					File.Delete(temp);
				}
			}
		}

		#endregion
	}
}
