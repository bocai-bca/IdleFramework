using System;
using Godot;
using Godot.Collections;

namespace IdleFramework.Core;

/// <summary>
/// 物品最大堆叠数提供器
/// </summary>
[GlobalClass]
public partial class ItemMaxStacksProvider : IdleFrameworkResource
{
	/// <summary>
	/// 提供器模式枚举
	/// </summary>
	public enum ProviderMode
	{
		/// <summary>
		/// 覆写模式，对数据列表中含有的物品的最大堆叠数量进行覆写，不含有的物品遵照其原本的默认值
		/// </summary>
		Overriding = 0,
		/// <summary>
		/// 仅限指定模式，对数据列表中含有的物品的最大堆叠数量进行覆写，不含有的物品返回0
		/// </summary>
		SpecifiedOnly = 1,
	}
	
	/// <summary>
	/// 提供器模式
	/// </summary>
	[Export]
	[ExportGroup("Data")]
	public ProviderMode Mode { get; set; } = ProviderMode.Overriding;

	/// <summary>
	/// 提供器的数据列表
	/// </summary>
	[Export]
	public Dictionary<string, NumberProvider> List = new();

	/// <summary>
	/// 从本提供器中根据给定物品的ID获取其堆叠数量。如果给定的物品注册表中没有注册该物品，则无论本提供器的模式如何，都将返回0
	/// </summary>
	/// <param name="itemRegistry">物品注册表</param>
	/// <param name="itemId">需要获取最大堆叠数量的物品ID</param>
	/// <param name="callerGuid">调用者容器的GUID，用于传参给数值提供器。</param>
	/// <exception cref="ArgumentOutOfRangeException">本提供器的Mode是无效值时抛出</exception>
	/// <returns>该物品的最大堆叠数量</returns>
	public long GetCountForItem(Dictionary<string, ItemRegistryObject> itemRegistry, string itemId, Guid callerGuid)
	{
		if (!itemRegistry.TryGetValue(itemId, out ItemRegistryObject itemRegistryObject)) return 0L;
		if (List.TryGetValue(itemId, out NumberProvider overrideStackNumberProvider))
		{
			return overrideStackNumberProvider.GetNumber(callerGuid);
		}
		return Mode switch
		{
			ProviderMode.Overriding => itemRegistryObject.DefaultMaxStackCount,
			ProviderMode.SpecifiedOnly => 0L,
			_ => throw new ArgumentOutOfRangeException(),
		};
	}
}