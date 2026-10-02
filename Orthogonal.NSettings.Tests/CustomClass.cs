using System;
using System.ComponentModel;
using System.Globalization;

namespace Orthogonal.NSettings.Tests;

/// <summary>
/// A sample type converter for a class. The class is serialized as a comma joined string.
/// </summary>
public sealed class CustomClassConverter : TypeConverter
{
	public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
	{
		return sourceType.Equals(typeof(string));
	}

	public override object ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value)
	{
		string[] tokens = ((string)value!).Split(",".ToCharArray());
		return new CustomClass()
		{
			Id = int.Parse(tokens[0], CultureInfo.InvariantCulture),
			Uid = Guid.Parse(tokens[1]),
			Name = string.IsNullOrEmpty(tokens[2]) ? null : tokens[2],
			Test1 = string.IsNullOrEmpty(tokens[3]) ? null : long.Parse(tokens[3], CultureInfo.InvariantCulture),
		};
	}

	public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
	{
		return destinationType?.Equals(typeof(string)) == true;
	}

	public override object ConvertTo(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType)
	{
		var cc = (CustomClass)value!;
		return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", cc.Id, cc.Uid, cc.Name, cc.Test1);
	}
}

/// <summary>
/// A sample class that can be serialized by the NSettings library because it has an associated
/// type converter class.
/// </summary>
[TypeConverter(typeof(CustomClassConverter))]
public sealed class CustomClass
{
	public int Id { get; set; }
	public Guid Uid { get; set; }
	public string? Name { get; set; }
	public long? Test1 { get; set; }

	public override string ToString()
	{
		return string.Format(CultureInfo.InvariantCulture, "{0}[{1},{2},{3},{4}]", GetType().Name, Id, Uid, Name, Test1);
	}
}
