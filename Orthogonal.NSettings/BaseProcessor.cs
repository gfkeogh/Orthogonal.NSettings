using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace Orthogonal.NSettings
{
	/// <summary>
	/// All settings processors must derive from this class and override the abstract and virtual
	/// members as necessary to implement the actual reading and writing of settings keys and values
	/// from a backing storage type of their choice.
	/// </summary>
	public abstract class BaseProcessor : ISettingsProcessor
	{
		#region Core Abstract Methods

		// A settings processor must implement all of these abstract
		// methods using the backing storage of its choice.

		abstract protected void SaveCore(string group, string key, object value);

		abstract protected string GetCoreString(string group, string key, string fallback);

		abstract protected string[] GetCoreStrings(string group, string key, string[] fallback);

		abstract protected int[] GetCoreInts(string group, string key, int[] fallback);

		abstract protected long[] GetCoreLongs(string group, string key, long[] fallback);

		abstract protected bool? GetCoreBool(string group, string key, bool? fallback);

		abstract protected int? GetCoreInt(string group, string key, int? fallback);

		abstract protected long? GetCoreLong(string group, string key, long? fallback);

		abstract protected decimal? GetCoreDecimal(string group, string key, decimal? fallback);

		abstract protected double? GetCoreDouble(string group, string key, double? fallback);

		abstract protected float? GetCoreFloat(string group, string key, float? fallback);

		abstract protected DateTime? GetCoreDateTime(string group, string key, DateTime? fallback);

		abstract protected Guid? GetCoreGuid(string group, string key, Guid? fallback);

		abstract protected byte[] GetCoreBuffer(string group, string key, byte[] fallback);

		abstract protected T GetCore<T>(string group, string key, T fallback);

		abstract protected string[] ListGroupsCore();

		abstract protected string[] ListKeysCore(string group);

		abstract protected bool ContainsGroupCore(string group);

		abstract protected bool ContainsKeyCore(string group, string key);

		abstract protected void DeleteAllCore();

		abstract protected bool DeleteKeyCore(string group, string key);

		abstract protected bool DeleteGroupCore(string group);

		#endregion

		#region Core Virtual Methods

		/// <summary>
		/// Implementers can override this method to alter the name of the group in case it
		/// needs to be reduced to some canonical form before it is used in the backing storage.
		/// </summary>
		protected virtual string CanonicalGroupCore(object plainGroup)
		{
			return plainGroup?.ToString();
		}

		/// <summary>
		/// Implementers can override this method to alter the name of the key in case it
		/// needs to be reduced to some canonical form before it is used in the backing storage.
		/// </summary>
		protected virtual string CanonicalKeyCore(object plainKey)
		{
			return plainKey?.ToString();
		}

		/// <summary>
		/// Implementers can override this method if they can return a collection of XML elements
		/// containing information about arguments used to construct the settings processor.
		/// </summary>
		protected virtual IEnumerable<XElement> GetCoreExportArgumentElements()
		{
			return null;
		}

		/// <summary>
		/// Implementers can override this method if they support a way of exporting all settings as XML elements.
		/// All returned elements will be added under the export root element.
		/// </summary>
		protected virtual IEnumerable<XElement> GetCoreExportElements()
		{
			return null;
		}

		#endregion

		#region ISettingsProcessor Implementation (Get/Set)

		/// <exclude/>
		public void Put(object group, object key, object value)
		{
			SaveCore(CanonicalGroupCore(group), InspectKey(key), value);
		}

		/// <exclude/>
		public string Get(object group, object key)
		{
			return GetCoreString(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public string Get(object group, object key, string fallback)
		{
			return GetCoreString(CanonicalGroupCore(group), InspectKey(key), fallback);
		}

		/// <exclude/>
		public string[] GetStrings(object group, object key, string[] fallback)
		{
			return GetCoreStrings(CanonicalGroupCore(group), InspectKey(key), fallback);
		}

		/// <exclude/>
		public int[] GetInts(object group, object key, int[] fallback)
		{
			return GetCoreInts(CanonicalGroupCore(group), InspectKey(key), fallback);
		}

		/// <exclude/>
		public long[] GetLongs(object group, object key, long[] fallback)
		{
			return GetCoreLongs(CanonicalGroupCore(group), InspectKey(key), fallback);
		}

		/// <exclude/>
		public bool? GetBool(object group, object key)
		{
			return GetCoreBool(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public bool GetBool(object group, object key, bool fallback)
		{
			return GetCoreBool(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public int? GetInt(object group, object key)
		{
			return GetCoreInt(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public int GetInt(object group, object key, int fallback)
		{
			return GetCoreInt(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public long? GetLong(object group, object key)
		{
			return GetCoreLong(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public long GetLong(object group, object key, long fallback)
		{
			return GetCoreLong(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public decimal? GetDecimal(object group, object key)
		{
			return GetCoreDecimal(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public decimal GetDecimal(object group, object key, decimal fallback)
		{
			return GetCoreDecimal(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public double? GetDouble(object group, object key)
		{
			return GetCoreDouble(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public double GetDouble(object group, object key, double fallback)
		{
			return GetCoreDouble(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public float? GetFloat(object group, object key)
		{
			return GetCoreFloat(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public float GetFloat(object group, object key, float fallback)
		{
			return GetCoreFloat(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public DateTime? GetDateTime(object group, object key)
		{
			return GetCoreDateTime(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public DateTime GetDateTime(object group, object key, DateTime fallback)
		{
			return GetCoreDateTime(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public Guid? GetGuid(object group, object key)
		{
			return GetCoreGuid(CanonicalGroupCore(group), InspectKey(key), null);
		}

		/// <exclude/>
		public Guid GetGuid(object group, object key, Guid fallback)
		{
			return GetCoreGuid(CanonicalGroupCore(group), InspectKey(key), fallback).Value;
		}

		/// <exclude/>
		public byte[] GetBuffer(object group, object key, byte[] fallback)
		{
			return GetCoreBuffer(CanonicalGroupCore(group), InspectKey(key), fallback);
		}

		/// <exclude/>
		public T Get<T>(object group, object key, T fallback)
		{
			return (T)GetCore<T>(CanonicalGroupCore(group), InspectKey(key), fallback);
		}

		/// <exclude/>
		public string[] ListGroups()
		{
			return ListGroupsCore();
		}

		/// <exclude/>
		public string[] ListKeys(object group)
		{
			return ListKeysCore(CanonicalGroupCore(group));
		}

		/// <exclude/>
		public bool ContainsGroup(object group)
		{
			return ContainsGroupCore(CanonicalGroupCore(group));
		}

		/// <exclude/>
		public bool ContainsKey(object group, object key)
		{
			return ContainsKeyCore(CanonicalGroupCore(group), CanonicalKeyCore(key));
		}

		/// <exclude/>
		public bool DeleteGroup(object group)
		{
			return DeleteGroupCore(CanonicalGroupCore(group));
		}

		/// <exclude/>
		public bool DeleteKey(object group, object key)
		{
			return DeleteKeyCore(CanonicalGroupCore(group), InspectKey(key));
		}

		/// <exclude/>
		public void DeleteAll()
		{
			DeleteAllCore();
		}

		/// <exclude/>
		public XElement Export()
		{
			var argElements = GetCoreExportArgumentElements();
			var exportElements = GetCoreExportElements();
			var asm = GetType().Assembly;
			return new XElement("export",
				new XElement("processor",
					new XElement("name", GetType().Name),
					new XElement("version", asm.GetName().Version),
					new XElement("machine", Environment.MachineName),
					new XElement("userName", Environment.UserName),
					new XElement("osVersion", Environment.OSVersion),
					new XElement("utc", DateTime.UtcNow)
				),
				argElements == null ? null : new XElement("arguments", argElements),
				exportElements == null ? null : new XElement("settings", exportElements)
			);
		}

		#endregion

		#region Helper Methods

		/// <summary>
		/// A helper method for processors that need to encode buffers to binhex strings
		/// </summary>
		/// <param name="buffer">The byte[] to be encoded as a string.</param>
		/// <returns>A string containing pairs of hex digits (0-9 and a-f). Null is returned
		/// if the <paramref name="buffer"/> parameter is null.</returns>
		public static string EncodeBufferToBinhex(byte[] buffer)
		{
			if (buffer == null) { return null; }
			return BitConverter.ToString(buffer).Replace("-", "");
		}

		/// <summary>
		/// A helper method for processors that need to decode buffers from binhex strings.
		/// </summary>
		/// <param name="value">The string to be decoded back to a byte[].</param>
		/// <returns>A byte array. Null is returned if the <paramref name="value"/> parameter
		/// is null.</returns>
		public static byte[] DecodeBufferFromBinhex(string value)
		{
			if (value == null) { return null; }
			return Enumerable.Range(0, value.Length / 2).Select(i => Convert.ToByte(value.Substring(i * 2, 2), 16)).ToArray();
		}

		/// <summary>
		/// A helper method for processors that need to encode bool to int.
		/// </summary>
		/// <param name="b">The bool value to encoded as an int.</param>
		/// <returns>An int 1 or 0 corresponding to a <paramref name="b"/> parameter value of
		/// <c>true</c> and <c>false</c> respectively.</returns>
		public static int EncodeBoolToInt(bool b)
		{
			return b ? 1 : 0;
		}

		/// <summary>
		/// A helper method for processors that need to decode bool from int.
		/// </summary>
		/// <param name="i">The int value to be decoded back to a bool.</param>
		/// <returns>A bool <c>false</c> or <c>true</c> representing a <paramref name="i"/> parameter
		/// value of 0 or any other value respectively.</returns>
		public static bool DecodeBoolFromInt(int i)
		{
			return i != 0;
		}

		#endregion

		#region String Hack Members

		const string HackNullToken = "__nil__";
		const string HackJoiner = "|";

		/// <summary>
		/// A helper method that encodes items of a string array with nulls replaced by a token placeholder string.
		/// <i>Currently only used by the Registry processor.</i>
		/// </summary>
		/// <param name="value">The string array to encode.</param>
		/// <exception cref="NotSupportedException">Thrown if any string array item equals the null replacement token.</exception>
		/// <returns>A string string representing an encoded string array.</returns>
		public static string[] ToSafeStringArray(string[] value)
		{
			if (value.Any(s => s == HackNullToken))
			{
				throw new NotSupportedException(string.Format(CultureInfo.CurrentCulture, "Put a string array when any item contains the null token '{0}'", HackNullToken));
			}
			return value.Select(s => s ?? HackNullToken).ToArray();
		}

		/// <summary>
		/// A helper method that reverses the encoding of a string array performed by <see cref="ToSafeStringArray"/>.
		/// <i>Currently only used by the Registry processor.</i>
		/// </summary>
		/// <param name="value">The string array to decode.</param>
		/// <returns>A decoded string array.</returns>
		public static string[] FromSafeStringArray(string[] value)
		{
			return value.Select(s => s == HackNullToken ? null : s).ToArray();
		}

		/// <summary>
		/// A helper method that joins a string array into a single string using a reserved delimiter character and nulls
		/// replaced by a token placeholder string. Reverse processing is done by <see cref="MultiStringSplit(string)"/>.
		/// <i>Currently only used by the Azure Table processor.</i>
		/// </summary>
		/// <param name="values">The string array to join.</param>
		/// <exception cref="ArgumentException">Thrown if any string array contains the delimited character
		/// or equals the null replacement token.</exception>
		/// <returns>A single string that encodes a string array.</returns>
		public static string MultiStringJoin(string[] values)
		{
			if (values == null) return null;
			if (values.Any(v => v?.Contains(HackJoiner) == true)) throw new ArgumentException($"String array value contains the reserved join character {HackJoiner}");
			if (values.Any(v => v == HackNullToken)) throw new ArgumentException($"String array value contains the reserved null token {HackNullToken}");
			return string.Join(HackJoiner, values.Select(v => v ?? HackNullToken));
		}

		/// <summary>
		/// A helper method that splits a single string into a string array. Reverse processing is done by <see cref="MultiStringJoin(string[])"/>.
		/// <i>Currently only used by the Azure Table processor.</i>
		/// </summary>
		/// <param name="value">The string containing the encoded string array.</param>
		/// <returns>A string array decoded from an encoded string string.</returns>
		public static string[] MultiStringSplit(string value)
		{
			if (value == null) return null;
			return value.Split(HackJoiner.ToCharArray()).Select(s => s == HackNullToken ? null : s).ToArray();
		}

		#endregion

		string InspectKey(object key)
		{
			if (key == null)
			{
				throw new ArgumentNullException(nameof(key));
			}
			return CanonicalKeyCore(key);
		}
	}
}
