using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using Azure;
using Azure.Data.Tables;

namespace Orthogonal.NSettings.AzureTable
{
	/// <summary>
	/// A settings processor that uses an Azure Table as the backing storage. For more information see the
	/// <a href="https://dev.azure.com/orthogonal/Orthogonal.NSettings" target="_blank">NSettings Wiki</a> page.
	/// </summary>
	public sealed partial class AzureTableSettings
	{
		readonly string storageConnectString;
		readonly string tableName;
		TableClient? tableClient;
		const string DateTimeSerializeFormat = "o";
		const string NullIndicator = "__null__";
		const string Delims = @",;/$*^\";

		/// <summary>
		/// Constructs a table settings processor using a specified Azure Storage Account and table name.
		/// </summary>
		/// <param name="storageConnectString">The Azure Storage Account connection string.</param>
		/// <param name="tableName">The override table name. The default name is 'Settings'.</param>
		public AzureTableSettings(string storageConnectString, string tableName = "Settings")
		{
			if (storageConnectString == null) throw new ArgumentNullException(nameof(storageConnectString));
			if (tableName == null) throw new ArgumentNullException(nameof(tableName));
			this.storageConnectString = storageConnectString;
			this.tableName = tableName;
		}

		/// <summary>
		/// Puts a value into the settings table.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <param name="value">
		/// <para>
		/// The object value to put in the setting. The value may be null.</para>
		/// <para>The object providing the setting's non-null value must be of a Type that is capable of being two-way serialized
		/// as a culture invariant string. Most .NET primitive structs and classes (int, long, Guid, etc) have type converters
		/// implicitly assigned to them to allow suitable serialization. The <c>byte[]</c> and <c>string[]</c> types do not have
		/// suitable default converters, but they are treated as special cases and converted correctly. Custom types will require
		/// a custom type converter to allow serialization. See the <c>CustomClass</c> in the test project for an example of a custom converter.</para>
		/// <para>An alternative to creating a custom type converter is to encode a problematic object to a string of XML
		/// or JSON using the appropriate .NET utility classes and put the encoded string into the setting.</para>
		/// <para>Azure Table documentation states that the size limit of a property value is 64K. It's unclear in what format
		/// the string value is stored, but if it's encoded as 2-byte Unicode then the limit for the serialized string value
		/// would be about 32K. Since application <i>settings</i> are typically small values, the limit is not expected to
		/// be a problem in practical usage scenarios.</para>
		/// </param>
		/// <returns>A Task that can be used to wait for the completion of asynchronous processing. There is no return value.</returns>
		/// <exception cref="NotSupportedException">
		/// <para>
		/// The value's Type is not capable of two-way serialization as a culture invariant string.
		/// Values can only be round-tripped as a setting if their Type is assigned a <see cref="TypeConverter"/> capable
		/// of converting the value to and from a string representation. Most .NET primitive structs and classes
		/// have implicit suitable converters, but user-defined classes will need a custom converter.</para>
		/// </exception>
		/// <exception cref="ArgumentException">
		/// <para>Thrown in the following conditions for a non-null <paramref name="value"/> parameter:</para>
		/// <para>1. The value is a string array with elements containing all of the reserved characters that can be used
		/// as delimiters in the serialized string. The value cannot be unambiguously serialized.</para>
		/// <para>2. The value is a string array with an element equal to the special indicator string "__null__".
		/// The value cannot be unambiguously serialized.</para>
		/// </exception>
		public async Task Put(object? appKey, object itemKey, object? value)
		{
			if (value == null)
			{
				await InnerDeleteSetting(appKey, itemKey).ConfigureAwait(false);
				return;
			}
			string? invariantValue;
			if (value is string s)
			{
				invariantValue = s;
			}
			else if (value is byte[] bytes)
			{
				invariantValue = Convert.ToBase64String(bytes);
			}
			else if (value is string[] ss)
			{
				var usedchars = ss.SelectMany(s => s ?? string.Empty).Distinct();
				char[] delims = Delims.Except(usedchars).ToArray();
				if (delims.Length == 0) throw new ArgumentException($"No character is available to separate the string array values.");
				if (ss.Any(s => string.Compare(s, NullIndicator, StringComparison.Ordinal) == 0)) throw new ArgumentException($"One of the string array values is the reserved value '{NullIndicator}'.");
				if (ss.Length == 0)
				{
					// This is a special case for incoming [] where a stored blank string indicates an empty array.
					invariantValue = string.Empty;
				}
				else
				{
					// The normal case is delimiter + value [ + delimiter + value ... ] where the delimiter is a character not present in any of the values.
					// An incoming [""] will be stored as delimiter + "" which is a string of length 2 and roundtrip correctly.
					invariantValue = delims[0] + string.Join(new string(delims[0], 1), ss.Select(s => s ?? NullIndicator));
				}
			}
			else if (value is DateTime dt)
			{
				invariantValue = dt.ToString(DateTimeSerializeFormat);
			}
			else if (value is DateTimeOffset dto)
			{
				invariantValue = dto.ToString(DateTimeSerializeFormat);
			}
			else
			{
				var conv = TypeDescriptor.GetConverter(value.GetType());
				if (!conv.CanConvertFrom(typeof(string)) || !conv.CanConvertTo(typeof(string))) throw new NotSupportedException($"Type {value.GetType().Name} cannot be roundtripped as a string.");
				invariantValue = conv.ConvertToInvariantString(value);
			}
			var setting = new Setting(Encode(appKey), Encode(itemKey), invariantValue, value);
			var tc = await GetSettingsTableClientAsync().ConfigureAwait(false);
			var response = await tc.UpsertEntityAsync(setting, TableUpdateMode.Replace).ConfigureAwait(false);
		}

		#region Getters

		/// <summary>
		/// Gets the string value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<string?> Get(object? appKey, object itemKey, string? fallback = null)
		{
			return await InnerGetRaw(appKey, itemKey).ConfigureAwait(false) ?? fallback;
		}

		/// <summary>
		/// Gets a 32-bit integer value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<int> GetInt(object? appKey, object itemKey, int fallback) => await GetInt(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable 32-bit integer value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<int?> GetInt(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return int.TryParse(invariant, NumberStyles.Integer, CultureInfo.InvariantCulture, out var num) ? num : (int?)null;
		}

		/// <summary>
		/// Gets a 64-bit integer value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<long> GetLong(object? appKey, object itemKey, long fallback) => await GetLong(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable 64-bit integer value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<long?> GetLong(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return long.TryParse(invariant, NumberStyles.Integer, CultureInfo.InvariantCulture, out var num) ? num : (long?)null;
		}

		/// <summary>
		/// Gets a double value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<double> GetDouble(object? appKey, object itemKey, double fallback) => await GetDouble(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable double value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<double?> GetDouble(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return double.TryParse(invariant, NumberStyles.Float, CultureInfo.InvariantCulture, out var num) ? num : (double?)null;
		}

		/// <summary>
		/// Gets a float value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<float> GetFloat(object? appKey, object itemKey, float fallback) => await GetFloat(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable float value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<float?> GetFloat(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return float.TryParse(invariant, NumberStyles.Float, CultureInfo.InvariantCulture, out var num) ? num : (float?)null;
		}

		/// <summary>
		/// Gets the Decimal value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<decimal> GetDecimal(object? appKey, object itemKey, decimal fallback) => await GetDecimal(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable Decimal value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<decimal?> GetDecimal(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return decimal.TryParse(invariant, NumberStyles.Number, CultureInfo.InvariantCulture, out var num) ? num : (decimal?)null;
		}

		/// <summary>
		/// Gets a bool value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<bool> GetBool(object? appKey, object itemKey, bool fallback) => await GetBool(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable bool value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<bool?> GetBool(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return bool.TryParse(invariant, out var b) ? b : (bool?)null;
		}

		/// <summary>
		/// Gets a Guid value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<Guid> GetGuid(object? appKey, object itemKey, Guid fallback) => await GetGuid(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable Guid value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<Guid?> GetGuid(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return Guid.TryParse(invariant, out var guid) ? guid : (Guid?)null;
		}

		/// <summary>
		/// Gets a DateTime value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<DateTime> GetDateTime(object? appKey, object itemKey, DateTime fallback) => await GetDateTime(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable DateTime value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<DateTime?> GetDateTime(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return DateTime.TryParseExact(invariant, DateTimeSerializeFormat, DateTimeFormatInfo.InvariantInfo, DateTimeStyles.RoundtripKind, out var dt) ? dt : (DateTime?)null;
		}

		/// <summary>
		/// Gets a DateTimeOffset value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<DateTimeOffset> GetDateTimeOffset(object? appKey, object itemKey, DateTimeOffset fallback) => await GetDateTimeOffset(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable DateTimeOffset value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<DateTimeOffset?> GetDateTimeOffset(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			return DateTimeOffset.TryParseExact(invariant, DateTimeSerializeFormat, DateTimeFormatInfo.InvariantInfo, DateTimeStyles.RoundtripKind, out var dto) ? dto : (DateTimeOffset?)null;
		}

		/// <summary>
		/// Gets a byte array value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<byte[]> GetBytes(object? appKey, object itemKey, byte[] fallback) => await GetBytes(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable byte array value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		public async Task<byte[]?> GetBytes(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			try
			{
				return Convert.FromBase64String(invariant);
			}
			catch (FormatException)
			{
				return null;
			}
		}

		/// <summary>
		/// Gets a string array value of a setting, or a default <i>fallback</i> value if the setting is not found.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		public async Task<string?[]?> GetStrings(object? appKey, object itemKey, string?[] fallback) => await GetStrings(appKey, itemKey).ConfigureAwait(false) ?? fallback;

		/// <summary>
		/// Gets a nullable string array value of a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		/// <remarks>
		/// A string array is always serialized with a delimiter character as the first character of the serialized string.
		/// The delimiter is chosen from a set of characters that are not present in any of the string array elements.
		/// If the serialized string is empty or null, then the setting is considered to be not found and null is returned.
		/// If the serialized string has only one character (the delimiter), then an empty string array is returned.
		/// Otherwise, the serialized string is split on the delimiter and each element is checked for the special reserved
		/// value "__null__" which indicates that the corresponding element in the original string array was null.
		/// The parsing code in this method should therefore be a correct inverse of the serialization code in the Put() method.
		/// </remarks>
		public async Task<string?[]?> GetStrings(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return null;
			if (invariant.Length == 0) return Array.Empty<string?>();
			char delim = invariant[0];
			string?[] parts = invariant.Substring(1).Split(delim).Select(s => s == NullIndicator ? null : s).ToArray();
			return parts;
		}

		/// <summary>
		/// <para>
		/// Gets a generic type of value of a setting, or a default <i>fallback</i> value if the setting is not found.</para>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="GenericNote"]/*'/>
		/// </summary>
		/// <typeparam name="T">The type of the value to return from the setting.</typeparam>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="FallbackParam"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns1"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="GenericRemarks"]/*'/>
		public async Task<T> GetSetting<T>(object? appKey, object itemKey, T fallback)
		{
			var (found, value) = await InnerGetGeneric<T>(appKey, itemKey).ConfigureAwait(false);
			return found ? value : fallback;
		}

		/// <summary>
		/// <para>
		/// Gets a generic type of value of a setting.</para>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="GenericNote"]/*'/>
		/// </summary>
		/// <typeparam name="T">The type of the value to return from the setting.</typeparam>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="Returns2"]/*'/>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="GenericRemarks"]/*'/>
		public async Task<T> GetSetting<T>(object? appKey, object itemKey)
		{
			var (found, value) = await InnerGetGeneric<T>(appKey, itemKey).ConfigureAwait(false);
			return found ? value : default!;
		}

		/// <summary>
		/// Gets a setting and converts it to <typeparamref name="T"/>. Found is false if the setting
		/// doesn't exist or its stored string can't be converted to <typeparamref name="T"/>.
		/// </summary>
		async Task<(bool Found, T Value)> InnerGetGeneric<T>(object? appKey, object itemKey)
		{
			string? invariant = await InnerGetRaw(appKey, itemKey).ConfigureAwait(false);
			if (invariant == null) return (false, default!);
			TypeConverter conv = TypeDescriptor.GetConverter(typeof(T));
			if (!conv.CanConvertFrom(typeof(string))) return (false, default!);
			object? result;
			try
			{
				result = conv.ConvertFromInvariantString(invariant);
			}
			catch
			{
				return (false, default!);
			}
			return result is T typed ? (true, typed) : (false, default!);
		}

		#endregion

		#region Deletes

		/// <summary>
		/// Deletes a setting.
		/// </summary>
		/// <include file='AzureDocHelp.xml' path='doc/members[@name="KeyPair"]/*'/>
		/// <returns>A Task representing the asynchronous operation. The completed Task's <c>Result</c> property contains True
		/// if the setting was deleted. False if the setting doesn't exist.</returns>
		public async Task<bool> Delete(object? appKey, object itemKey)
		{
			return await InnerDeleteSetting(appKey, itemKey).ConfigureAwait(false);
		}

		/// <summary>
		/// Deletes all setting items with a specified Application key.
		/// </summary>
		/// <param name="appKey">The application key of the group of setting items to delete. The value may be null.</param>
		/// <returns>A Task representing the asynchronous operation. The completed Task's <c>Result</c> property contains the number of settings deleted.</returns>
		public async Task<int> DeleteApplication(object? appKey)
		{
			int count = 0;
			TableClient stclient = await GetSettingsTableClientAsync().ConfigureAwait(false);
			string pk = Encode(appKey);
			var query = stclient.QueryAsync<TableEntity>(x => x.PartitionKey == pk).AsPages().ConfigureAwait(false);
			string? contoken = null;
			await foreach (var page in query)
			{
				foreach (TableEntity te in page.Values)
				{
					Response? delresp = await stclient.DeleteEntityAsync(te).ConfigureAwait(false);
					if (delresp.Status == (int)HttpStatusCode.NoContent)
					{
						++count;
					}
				}
				contoken = page.ContinuationToken;
			}
			return count;
		}

		#endregion

		#region Lists

		/// <summary>
		/// List all the distinct application key groups.
		/// </summary>
		/// <returns>A Task representing the asynchronous operation. The completed Task's <c>Result</c> property contains a string array of
		/// distinct application keys. One of the keys may be <c>null</c> the unnamed application.</returns>
		public async Task<string?[]> ListApplicationKeys()
		{
			var pkset = new HashSet<string?>();
			var selectProperties = new List<string> { "PartitionKey" };
			TableClient stclient = await GetSettingsTableClientAsync().ConfigureAwait(false);
			var query = stclient.QueryAsync<TableEntity>(select: selectProperties).AsPages().ConfigureAwait(false);
			string? contoken = null;
			await foreach (var page in query)
			{
				foreach (TableEntity te in page.Values)
				{
					pkset.Add(Decode(te.PartitionKey));
				}
				contoken = page.ContinuationToken;
			}
			return pkset.ToArray();
		}

		/// <summary>
		/// List all the item keys in an application key group.
		/// </summary>
		/// <param name="appKey">The application key group name to search for item keys. The value may be <c>null</c> to represent
		/// the unnamed application.</param>
		/// <returns>A Task representing the asynchronous operation. The completed Task's <c>Result</c> property contains a string array of
		/// setting item keys within the <paramref name="appKey"/> group.</returns>
		public async Task<string[]> ListItemKeys(object? appKey)
		{
			var list = new List<string>();
			string pk = Encode(appKey);
			await foreach (var te in WalkEntities(x => x.PartitionKey == pk).ConfigureAwait(false))
			{
				string decrk = Decode(te.RowKey)!;
				if (!list.Contains(decrk))
				{
					list.Add(decrk);
				}
			}
			return list.ToArray();
		}

		/// <summary>
		/// List all pairs of application keys and item keys.
		/// </summary>
		/// <returns>A Task representing the asynchronous operation. The completed Task's <c>Result</c> property contains an array of string
		/// arrays (also called jagged array). Each inner element is a string array of length 2, inner element[0] being the application
		/// key (which may be null) and element[1] is the item key (never null).</returns>
		public async Task<string?[][]> ListAllKeys()
		{
			var list = new List<string?[]>();
			await foreach (var te in WalkEntities(null).ConfigureAwait(false))
			{
				string? decpk = Decode(te.PartitionKey)!;
				string decrk = Decode(te.RowKey)!;
				list.Add(new string?[] { decpk, decrk });
			}
			return list.ToArray();
		}

		#endregion

		/// <summary>
		/// Exports all settings as an XML fragment.
		/// </summary>
		/// <returns>
		/// <para>
		/// A Task representing the asynchronous operation. The completed Task's <c>Result</c> property contains an <see cref="XElement"/>
		/// with child elements being the full information for each setting. The exported XML has the following shape.
		/// </para>
		/// <para>
		/// <code language="XML">
		/// &lt;export&gt;
		///   &lt;metadata&gt;
		///     elements with environment information
		///   &lt;/metadata&gt;
		///   &lt;settings&gt;
		///     &lt;setting appKey="appkey" itemKey="itemkey" type="typeName" value="invariantValue" /&gt;
		///     repeated for each setting
		///   &lt;/settings&gt;
		/// &lt;/export&gt;
		/// </code>
		/// </para>
		/// </returns>
		public async Task<XElement> ExportAsXML()
		{
			var elem = new XElement("export");
			var elemmeta = new XElement("metadata");
			elemmeta.Add(new XElement("machine", Environment.MachineName));
			elemmeta.Add(new XElement("user", Environment.UserName));
			elemmeta.Add(new XElement("utc", DateTime.UtcNow));
			string azaccount = Regex.Match(storageConnectString, @"AccountName=([^;]+)").Groups[1].Value;
			elemmeta.Add(new XElement("account", azaccount));
			elemmeta.Add(new XElement("table", tableName));
			elem.Add(elemmeta);
			var elemsets = new XElement("settings");
			elem.Add(elemsets);
			TableClient stclient = await GetSettingsTableClientAsync().ConfigureAwait(false);
			var query = stclient.QueryAsync<Setting>().AsPages();
			string? contoken = null;
			await foreach (var page in query.ConfigureAwait(false))
			{
				foreach (Setting te in page.Values)
				{
					var e = new XElement("setting",
						new XAttribute("appKey", te.PartitionKey),
						new XAttribute("itemKey", te.RowKey),
						te.TypeName == null ? null : new XAttribute("type", te.TypeName),
						te.InvariantValue == null ? null : new XAttribute("value", te.InvariantValue)
					);
					elemsets.Add(e);
				}
				contoken = page.ContinuationToken;
			}
			return elem;
		}

		#region Private Helpers

		async IAsyncEnumerable<TableEntity> WalkEntities(Expression<Func<TableEntity, bool>>? filter = null)
		{
			TableClient stclient = await GetSettingsTableClientAsync().ConfigureAwait(false);
			var query = filter == null ? stclient.QueryAsync<TableEntity>().AsPages() : stclient.QueryAsync(filter).AsPages();
			string? contoken = null;
			await foreach (var page in query.ConfigureAwait(false))
			{
				foreach (TableEntity te in page.Values)
				{
					yield return te;
				}
				contoken = page.ContinuationToken;
			}
		}

		async Task<TableClient> GetSettingsTableClientAsync()
		{
			if (tableClient == null)
			{
				var stclient = new TableServiceClient(storageConnectString);
				tableClient = stclient.GetTableClient(tableName);
				await tableClient.CreateIfNotExistsAsync().ConfigureAwait(false);
			}
			return tableClient;
		}

		async Task<string?> InnerGetRaw(object? appKey, object itemKey)
		{
			if (itemKey == null) throw new ArgumentNullException(nameof(itemKey));
			TableClient stclient = await GetSettingsTableClientAsync().ConfigureAwait(false);
			NullableResponse<Setting> result = await stclient.GetEntityIfExistsAsync<Setting>(Encode(appKey), Encode(itemKey)).ConfigureAwait(false);
			return result.HasValue ? result.Value!.InvariantValue : null;
		}

		async Task<bool> InnerDeleteSetting(object? appKey, object itemKey)
		{
			if (itemKey == null) throw new ArgumentNullException(nameof(itemKey));
			TableClient stclient = await GetSettingsTableClientAsync().ConfigureAwait(false);
			Response? r = await stclient.DeleteEntityAsync(Encode(appKey), Encode(itemKey)).ConfigureAwait(false);
			return r.Status == (int)HttpStatusCode.NoContent;
		}

		static string Encode(object? keypart)
		{
			if (keypart == null) return NullIndicator;
			return Regex.Replace(Convert.ToString(keypart, CultureInfo.InvariantCulture)!, "[\x00-\x1f\x7f-\x9f\\\\/#?%+]", m => $"+{(int)m.Value[0]:X2}");
		}

		static string? Decode(string? encodedKey)
		{
			if (encodedKey == null || encodedKey == NullIndicator) return null;
			return Regex.Replace(encodedKey, "(\\+[0-9A-F]{2})", m => ((char)(Convert.ToByte(m.Groups[0].Value.Substring(1), 16))).ToString());
		}

		#endregion
	}
}
