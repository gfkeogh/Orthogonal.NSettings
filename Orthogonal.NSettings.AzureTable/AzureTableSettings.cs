using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;

namespace Orthogonal.NSettings.AzureTable
{
	/// <summary>
	/// A settings processor that uses an Azure Table as the backing storage.
	/// </summary>
	/// <remarks>
	/// <para>A few years ago a primitive version of this class was provided with the NSettings library source,
	/// but it was removed because (at the time) it was a technical exercise which seemed to have little practical value.
	/// In the following years cloud storage has become more pervasive and efficient, so the original class was
	/// restored and modernised in case it may be available for use in live apps.</para>
	/// <para><b>Asynchony Notes</b></para>
	/// <para>For accidental historical reasons, this class does not implement Task-based asynchronous
	/// processing. The original NSettings library predates the trend to asynchrony, and since this class
	/// derives from a base class in the original library, it is contrained to override synchronous methods
	/// and have synchronous behaviour.</para>
	/// <para>In practice however, the synchronous methods in this class rarely block longer than 10ms thanks
	/// to the high performance of the Azure services. Typical applications are unlikely to suffer any noticable
	/// performance degradation while using the library.</para>
	/// </remarks>
	public class AzureTableSettings : BaseProcessor
	{
		const string PKName = "PartitionKey";
		const string DefaultGroupName = "__null__";
		readonly string azureConnectString;
		readonly string applicationName;
		readonly string tableSlug;
		readonly CloudStorageAccount account;
		readonly CloudTableClient client;
		readonly CloudTable table;

		/// <summary>
		/// Constructs a settings processor that uses an Azure Table as the backing storage.
		/// </summary>
		/// <param name="azureConnectString">An Azure account connection string.</param>
		/// <param name="applicationName">The name of the application that owns the settings. The underlying Azure
		/// table that contains the settings has a name that is derived from this parameter value. The value is a
		/// case insensitive free format string that uniquely identifies the calling application's settings.</param>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="azureConnectString"/>
		/// or <paramref name="applicationName"/> are null.</exception>
		/// <exception cref="ArgumentException">Thrown if a table name cannot be generated from the
		/// <paramref name="applicationName"/>.</exception>
		public AzureTableSettings(string azureConnectString, string applicationName)
		{
			this.azureConnectString = azureConnectString ?? throw new ArgumentNullException(nameof(azureConnectString));
			this.applicationName = applicationName ?? throw new ArgumentNullException(nameof(applicationName));
			tableSlug = Regex.Replace(applicationName, "[^a-zA-Z0-9]", "");
			if (!Regex.IsMatch(tableSlug, "^[a-z][a-z0-9]{2,62}", RegexOptions.IgnoreCase))
			{
				throw new ArgumentException($"A valid table name can not be generated from applicationName '{applicationName}'");
			}
			account = CloudStorageAccount.Parse(azureConnectString);
			client = account.CreateCloudTableClient();
			table = client.GetTableReference(tableSlug);
			if (!table.Exists())
			{
				table.Create();
			}
		}

		#region Implementation

		protected override void SaveCore(string group, string key, object value)
		{
			var op = TableOperation.Retrieve<Setting>(group, key);
			var tr = table.Execute(op);
			var row = (Setting)tr.Result;
			if (row == null)
			{
				if (value != null)
				{
					// Insert a new setting
					row = new Setting
					{
						PartitionKey = group,
						RowKey = key,
						Type = value.GetType().Name,
						Value = EncodeValue(value)
					};
					op = TableOperation.Insert(row);
					table.Execute(op);
				}
			}
			else
			{
				if (value == null)
				{
					// Delete the setting
					op = TableOperation.Delete(row);
					table.Execute(op);
				}
				else
				{
					// Update the setting
					row.Value = EncodeValue(value);
					row.Type = value.GetType().Name;
					op = TableOperation.Replace(row);
					table.Execute(op);
				}
			}
		}

		protected override string GetCoreString(string group, string key, string fallback)
		{
			var op = TableOperation.Retrieve<Setting>(group, key);
			var tr = table.Execute(op);
			var row = (Setting)tr.Result;
			return row == null ? fallback : row.Value;
		}

		protected override string[] GetCoreStrings(string group, string key, string[] fallback)
		{
			string s = GetCoreString(group, key, null);
			return MultiStringSplit(s) ?? fallback;
		}

		protected override int[] GetCoreInts(string group, string key, int[] fallback)
		{
			string concat = GetCoreString(group, key, null);
			return concat == null ? fallback : concat.Length == 0 ? Array.Empty<int>() : concat.Split(",".ToCharArray()).Select(s => int.Parse(s, NumberFormatInfo.InvariantInfo)).ToArray();
		}

		protected override long[] GetCoreLongs(string group, string key, long[] fallback)
		{
			string concat = GetCoreString(group, key, null);
			return concat == null ? fallback : concat.Length == 0 ? Array.Empty<long>() : concat.Split(",".ToCharArray()).Select(s => long.Parse(s, NumberFormatInfo.InvariantInfo)).ToArray();
		}

		protected override bool? GetCoreBool(string group, string key, bool? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override int? GetCoreInt(string group, string key, int? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override long? GetCoreLong(string group, string key, long? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override decimal? GetCoreDecimal(string group, string key, decimal? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override double? GetCoreDouble(string group, string key, double? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override float? GetCoreFloat(string group, string key, float? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override DateTime? GetCoreDateTime(string group, string key, DateTime? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override Guid? GetCoreGuid(string group, string key, Guid? fallback)
		{
			return GetCore(group, key, fallback);
		}

		protected override byte[] GetCoreBuffer(string group, string key, byte[] fallback)
		{
			string s = GetCoreString(group, key, null);
			return s == null ? fallback : DecodeBufferFromBinhex(s);
		}

		protected override T GetCore<T>(string group, string key, T fallback)
		{
			string s = GetCoreString(group, key, null);
			return s == null ? fallback : (T)TypeDescriptor.GetConverter(typeof(T)).ConvertFromInvariantString(s);
		}

		protected override string[] ListGroupsCore()
		{
			var query = new TableQuery<Setting>();
			return table.ExecuteQuery(query)
				.Select(r => DecodeGroup(r.PartitionKey))
				.Distinct()
				.ToArray();
		}

		protected override string[] ListKeysCore(string group)
		{
			var query = new TableQuery<Setting>().Where(TableQuery.GenerateFilterCondition(PKName, QueryComparisons.Equal, group));
			return table.ExecuteQuery(query)
				.Select(r => r.RowKey)
				.ToArray();
		}

		protected override bool ContainsGroupCore(string group)
		{
			var query = new TableQuery<Setting>().Where(TableQuery.GenerateFilterCondition(PKName, QueryComparisons.Equal, group));
			return table.ExecuteQuery(query).Any();
		}

		protected override bool ContainsKeyCore(string group, string key)
		{
			var op = TableOperation.Retrieve(group, key);
			var tr = table.Execute(op);
			return tr.Result != null;
		}

		protected override void DeleteAllCore()
		{
			var tableQuery = new TableQuery<Setting>();
			// Outer grouping over the partition keys
			var partGroupQuery = from p in table.ExecuteQuery(tableQuery) group p by p.PartitionKey into g select new { PartKey = g.Key, PartRows = g };
			foreach (var partitem in partGroupQuery)
			{
				// Inner grouping into batches
				var batchQuery = from pi in partitem.PartRows.Select((r, i) => new { r, i }) group pi by pi.i / 50 into g select new { BatchIx = g.Key, BatchRows = g };
				foreach (var delgroup in batchQuery)
				{
					var batch = new TableBatchOperation();
					foreach (var delitem in delgroup.BatchRows)
					{
						var op = TableOperation.Delete(delitem.r);
						batch.Add(op);
					}
					table.ExecuteBatch(batch);
				}
			}
		}

		protected override bool DeleteKeyCore(string group, string key)
		{
			var op = TableOperation.Retrieve<Setting>(group, key);
			var tr = table.Execute(op);
			var row = (Setting)tr.Result;
			if (row == null)
			{
				return false;
			}
			op = TableOperation.Delete(row);
			_ = table.Execute(op);
			return true;
		}

		protected override bool DeleteGroupCore(string group)
		{
			var query = new TableQuery<Setting>().Where(TableQuery.GenerateFilterCondition(PKName, QueryComparisons.Equal, group));
			var rows = table.ExecuteQuery(query).ToArray();
			if (rows.Length == 0)
			{
				return false;
			}
			var batch = new TableBatchOperation();
			foreach (var row in table.ExecuteQuery(query))
			{
				var op = TableOperation.Delete(row);
				batch.Add(op);
			}
			table.ExecuteBatch(batch);
			return true;
		}

		protected override IEnumerable<XElement> GetCoreExportArgumentElements()
		{
			var m1 = Regex.Match(azureConnectString, "Key=([^;]+)");
			string safeConnect = azureConnectString.Replace(m1.Groups[1].Value, new string('#', m1.Groups[1].Length));
			return new XElement[]
			{
				new XElement("azureConnectString", safeConnect),
				new XElement("applicationName", applicationName)
			};
		}

		protected override IEnumerable<XElement> GetCoreExportElements()
		{
			var tableQuery = new TableQuery<Setting>();
			var groupQuery = from r in table.ExecuteQuery(tableQuery) group r by r.PartitionKey into g select new { Partitionkey = g.Key, GroupRows = g };
			var q = from pgroup in groupQuery
					select new XElement("group",
						new XAttribute("name", pgroup.Partitionkey),
						from row in pgroup.GroupRows
						select new XElement("setting",
							new XAttribute("name", row.RowKey), row.Value)
						);
			return q.ToArray();
		}

		protected override string CanonicalGroupCore(object plainGroup)
		{
			return plainGroup == null ? DefaultGroupName : plainGroup.ToString();
		}

		#endregion

		string EncodeValue(object value)
		{
			if (value is DateTime dt)
			{
				return dt.ToString("o");
			}
			else if (value is byte[] buff)
			{
				return EncodeBufferToBinhex(buff);
			}
			else if (value is string[] ss)
			{
				return MultiStringJoin(ss);
			}
			else if (value is int[] ints)
			{
				return string.Join(",", ints.Select(i => i.ToString(NumberFormatInfo.InvariantInfo)));
			}
			else if (value is long[] longs)
			{
				return string.Join(",", longs.Select(i => i.ToString(NumberFormatInfo.InvariantInfo)));
			}
			else if (value.GetType().IsArray)
			{
				throw new NotSupportedException("Put arrays of objects other than byte or string");
			}
			else
			{
				var converter = TypeDescriptor.GetConverter(value);
				return converter.ConvertToInvariantString(value);
			}
		}

		static string DecodeGroup(string group)
		{
			return group == DefaultGroupName ? null : group;
		}
	}
}
