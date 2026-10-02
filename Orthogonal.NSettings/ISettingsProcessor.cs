using System;
using System.Xml.Linq;

namespace Orthogonal.NSettings
{
	/// <summary>
	/// This interface specifies the methods that must be implemented by any compliant settings processor.
	/// </summary>
	public interface ISettingsProcessor
	{
		/// <summary>
		/// Puts an <see cref="object"/> into the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="value">The value to be stored in the settings. Supported value types include
		/// all signed and unsigned numeric types, string, string[], byte[] and all types that have a
		/// string <see cref="System.ComponentModel.TypeConverter"/> associated with them, which includes
		/// <see cref="Guid"/>, <see cref="DateTime"/>, <see cref="TimeSpan"/> and many other commonly used types.
		/// A <c>null</c> value is permitted.
		/// For more information see: <a href="https://dev.azure.com/orthogonal/Orthogonal.NSettings" target="_blank">NSettings Wiki</a></param>
		/// <remarks><para>Putting a value with the same <paramref name="group"/> and <paramref name="key"/> as an
		/// existing setting will replace the setting value.</para>
		/// <para>Putting a null value may cause the underlying setting row or object to be physically deleted
		/// in some backing storage implementations. Calling applications need not be aware of this though, as
		/// retrieving a non-existent value behaves the same as retrieving a null value.</para>
		/// </remarks>
		void Put(object group, object key, object value);

		/// <summary>
		/// Gets a <c>string</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A <c>string</c> value or null if the setting does not exist.</returns>
		string Get(object group, object key);

		/// <summary>
		/// Gets a <c>string</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>string</c> value to be returned if the setting is not found. The value may be <c>null</c>.</param>
		/// <returns>A <c>string</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		string Get(object group, object key, string fallback);

		/// <summary>
		/// Gets a <c>string</c> array (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>string</c> array value to be returned if the setting does not exist. The value may be <c>null</c>.</param>
		/// <returns>A <c>string</c> array setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		string[] GetStrings(object group, object key, string[] fallback);

		/// <summary>
		/// Gets an <c>int</c> array (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>int</c> array value to be returned if the setting does not exist. The value may be <c>null</c>.</param>
		/// <returns>An <c>int</c> array setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		int[] GetInts(object group, object key, int[] fallback);

		/// <summary>
		/// Gets a <c>long</c> array (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>long</c> array value to be returned if the setting does not exist. The value may be <c>null</c>.</param>
		/// <returns>A <c>long</c> array setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		long[] GetLongs(object group, object key, long[] fallback);

		/// <summary>
		/// Gets a nullable <c>bool</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>bool</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		bool? GetBool(object group, object key);

		/// <summary>
		/// Gets a <c>bool</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>bool</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>bool</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		bool GetBool(object group, object key, bool fallback);

		/// <summary>
		/// Gets a nullable <c>int</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>int</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		int? GetInt(object group, object key);

		/// <summary>
		/// Gets a <c>int</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>int</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>int</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		int GetInt(object group, object key, int fallback);

		/// <summary>
		/// Gets a nullable <c>long</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>long</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		long? GetLong(object group, object key);

		/// <summary>
		/// Gets a <c>long</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>long</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>long</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		long GetLong(object group, object key, long fallback);

		/// <summary>
		/// Gets a nullable <c>decimal</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>decimal</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		decimal? GetDecimal(object group, object key);

		/// <summary>
		/// Gets a <c>decimal</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>decimal</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>decimal</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		decimal GetDecimal(object group, object key, decimal fallback);

		/// <summary>
		/// Gets a nullable <c>double</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>double</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		double? GetDouble(object group, object key);

		/// <summary>
		/// Gets a <c>double</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>double</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>double</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		double GetDouble(object group, object key, double fallback);

		/// <summary>
		/// Gets a nullable <c>float</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>float</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		float? GetFloat(object group, object key);

		/// <summary>
		/// Gets a <c>float</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>float</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>float</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		float GetFloat(object group, object key, float fallback);

		/// <summary>
		/// Gets a nullable <c>DateTime</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>DateTime</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		DateTime? GetDateTime(object group, object key);

		/// <summary>
		/// Gets a <c>DateTime</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>DateTime</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>DateTime</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		DateTime GetDateTime(object group, object key, DateTime fallback);

		/// <summary>
		/// Gets a nullable <c>DateTimeOffset</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>DateTimeOffset</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		DateTimeOffset? GetDateTimeOffset(object group, object key);

		/// <summary>
		/// Gets a <c>DateTimeOffset</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>DateTimeOffset</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>DateTimeOffset</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		DateTimeOffset GetDateTimeOffset(object group, object key, DateTimeOffset fallback);

		/// <summary>
		/// Gets a nullable <c>Guid</c> value from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A nullable <c>Guid</c> value. The return value is <c>null</c> if the setting does not exist.</returns>
		Guid? GetGuid(object group, object key);

		/// <summary>
		/// Gets a <c>Guid</c> value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>Guid</c> value to be returned if the setting does not exist.</param>
		/// <returns>A <c>Guid</c> setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		Guid GetGuid(object group, object key, Guid fallback);

		/// <summary>
		/// Gets a <c>byte</c> array value (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default <c>byte</c> array value to be returned if the setting does not exist. The value may be <c>null</c>.</param>
		/// <returns>A <c>byte</c> array setting value or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		byte[] GetBuffer(object group, object key, byte[] fallback);

		/// <summary>
		/// Gets an object of type <typeparamref name="T"/> (or <paramref name="fallback"/> default value) from the settings, uniquely identified by the <paramref name="group"/>
		/// and <paramref name="key"/> parameters.
		/// </summary>
		/// <typeparam name="T">
		/// <para>The type to be retrieved from the settings must be convertible to and from a culture neutral
		/// string representation. For more information see <see cref="Put(object, object, object)"/>.
		/// </para>
		/// <para>
		/// If type T corresponds to one of the types that already have a strongly-typed getter, then the get is silently delegated to the strongly-typed getter
		/// will be used instead of this generic method. For example, if T is <c>int</c>, then <see cref="GetInt(object, object, int)"/> will be called instead of this method.
		/// Otherwise, the type T is expected to have a <see cref="System.ComponentModel.TypeConverter"/> associated with it that can convert to and from a culture neutral string representation.
		/// </para>
		/// </typeparam>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="fallback">A default value of type <typeparamref name="T"/> to be returned if the setting does not exist. The value may
		/// be <c>null</c> if type <typeparamref name="T"/> is a reference type.</param>
		/// <returns>A setting value of type <typeparamref name="T"/> or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		T Get<T>(object group, object key, T fallback);

		/// <summary>
		/// Gets an untyped object from the settings, uniquely identified by the <paramref name="group"/> and <paramref name="key"/> parameters.
		/// This method is designed to be used when the type of the setting value is not known at compile time.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <param name="type">The type of setting to be returned.</param>
		/// <param name="fallback">A default value to be returned if the setting does not exist. The value may be <c>null</c> if <paramref name="type"/> is a reference type.</param>
		/// <returns>A setting value of type <paramref name="type"/> or the <paramref name="fallback"/> value if the setting does not exist.</returns>
		/// <exception cref="NotSupportedException">Thrown if the settings processor finds that the <paramref name="type"/> and the actual stored settings
		/// type are incompatible.</exception>
		object GetObject(object group, object key, Type type, object fallback = null);

		/// <summary>
		/// List group names. The null unnamed group will be included if any values are stored in the unnamed group.
		/// </summary>
		/// <returns>A string array of group names. One item may be null if there are any values stored in the unnamed group.</returns>
		string[] ListGroups();

		/// <summary>
		/// List setting key names in a specified group.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <returns>A non-null string array of key names. The array will be empty if the <paramref name="group"/> does not exist.</returns>
		string[] ListKeys(object group);

		/// <summary>
		/// Determines if a group exists.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <returns>A <c>bool</c> flag indicating if the <paramref name="group"/> exists in the settings.</returns>
		bool ContainsGroup(object group);

		/// <summary>
		/// Determines if a setting key exists in a group.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>A <c>bool</c> flag indicating if the <paramref name="group"/> and child <paramref name="key"/> exist in the settings.
		/// False is returned if the <paramref name="group"/> does not exist.</returns>
		bool ContainsKey(object group, object key);

		/// <summary>
		/// Deletes all groups and the setting keys they contain.
		/// </summary>
		void DeleteAll();

		/// <summary>
		/// Deletes a group and all the setting keys it contains.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <returns>True if the <paramref name="group"/> existed and was deleted, false otherwise.</returns>
		bool DeleteGroup(object group);

		/// <summary>
		/// Deletes a setting key from a group.
		/// </summary>
		/// <include file='DocHelp.xml' path='doc/members[@name="GroupParam"]/*'/>
		/// <include file='DocHelp.xml' path='doc/members[@name="KeyParam"]/*'/>
		/// <returns>True if the <paramref name="key"/> existed and was deleted, false otherwise.</returns>
		bool DeleteKey(object group, object key);

		/// <summary>
		/// Exports all settings to an <see cref="XElement"/> that is shaped to represent the structure
		/// of the settings backing storage.
		/// </summary>
		/// <returns>An <see cref="XElement"/> object.</returns>
		XElement Export();
	}
}
