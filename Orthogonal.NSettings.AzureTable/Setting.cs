using System;
using Microsoft.WindowsAzure.Storage.Table;

namespace Orthogonal.NSettings.AzureTable
{
	internal sealed class Setting : TableEntity
	{
		public string Name { get; set; }
		public string Type { get; set; }
		public string Value { get; set; }
	}
}
