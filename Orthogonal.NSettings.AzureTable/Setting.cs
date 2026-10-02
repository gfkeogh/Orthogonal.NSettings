using System;
using Azure;
using Azure.Data.Tables;

namespace Orthogonal.NSettings.AzureTable
{
	/// <summary>
	/// The internal representation of a setting as an Azure Table entity row.
	/// </summary>
	sealed class Setting : ITableEntity
	{
#pragma warning disable CS8618 // This constructor is required for Azure table serialization.
		public Setting()
#pragma warning restore CS8618
		{
		}

		public Setting(string appKey, string itemKey, string? invariantValue, object? value)
		{
			PartitionKey = appKey;
			RowKey = itemKey;
			InvariantValue = invariantValue;
			TypeName = value?.GetType().FullName;
		}

		public string PartitionKey { get; set; }

		public string RowKey { get; set; }

		public string? TypeName { get; set; }

		public string? InvariantValue { get; set; }

		public DateTimeOffset? Timestamp { get; set; }

		public ETag ETag { get; set; }
	}
}
