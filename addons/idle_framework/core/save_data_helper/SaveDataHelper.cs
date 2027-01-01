using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;

namespace IdleFramework.Core;

/// <summary>
/// 存档数据辅助器，是对<c>SaveData</c>的操作工具。提供针对单一存档中部分数据为单位的API，必须搭配游戏资源使用。
/// 除非有明确说明，否则默认本类型提供的方法是线程安全的，每个涉及存档数据的操作都会包含锁，如果想要避免因互斥锁阻塞导致的性能下降，可以考虑复制<c>SaveData</c>然后通过它创建新的<c>SaveDataHelper</c>实例，对新实例的修改不会影响到原先的实例。
/// 请避免在该<c>SaveData</c>不再可用时访问通过它创建的本类实例的方法，否则将发生空引用异常。
/// 在一般规范下，可从<c>SaveAccess.LoadedDataHelper</c>获取实例。
/// 如果有外部需要非规范地访问<c>SaveData</c>，请务必使用<c>Lock</c>。出于安全，建议若无必要不要绕过本类提供的API直接手动用锁。
/// </summary>
/// <remarks>
/// 使用同步方法时不会阻止其他线程对同步方法或异步方法的调用，此时容易发生读写冲突。同步方法是提供给互斥锁已上锁的安全场合下使用的，如果不是十分清楚自己在做什么且明确自己对同步的需要，请尽可能避免使用同步方法。
/// </remarks>
public class SaveDataHelper(GameResource targetGameResource, SaveData targetSaveData)
{
	/// <summary>
	/// 保护线程安全用的互斥锁，使用时应尽量缩小原子单元。
	/// </summary>
	/// <remarks>
	/// 自2027.1.1起，本类的Lock开始公开。从外部通过自定义的行为访问<c>SaveData</c>时，请
	/// </remarks>
	public Lock Lock { get; } = new();

	#region 使用的数据的成员 Using Data Members
	
	/// <summary>
	/// 目标游戏资源。注意，直接获取本属性时，其提供的值本身不是线程安全的。
	/// </summary>
	public GameResource UsingGameResource { get; } = targetGameResource;
	
	/// <summary>
	/// 目标存档数据。注意，直接获取本属性时，其提供的值本身不是线程安全的。
	/// </summary>
	public SaveData UsingSaveData { get; } = targetSaveData;

	#endregion
	
	#region 元数据访问 Meta Accessing
	
	/// <summary>
	/// 获取存档数据的上次更新的UTC时间刻。
	/// </summary>
	/// <returns>存档数据的<c>LastUpdateUtcTick</c>属性。</returns>
	public long GetLastUpdateUtcTick()
	{
		lock (Lock) return UsingSaveData.LastUpdateUtcTick;
	}

	/// <summary>
	/// 设置存档数据的上次更新的UTC时间刻。
	/// </summary>
	/// <param name="tick">要设置进存档数据的<c>LastUpdateUtcTick</c>属性的值。</param>
	public void SetLastUpdateUtcTick(long tick)
	{
		lock (Lock) UsingSaveData.LastUpdateUtcTick = tick;
	}
	
	#endregion

	#region 实例对象访问 InstanceObject Accessing
	
	#region 物品查询 Item Querying
	
	/// <summary>
	/// GUID到原始物品ID的缓存表。
	/// 此表不应在单个运行时生命周期中重置，因为GUID在理论上不应被重用，当一个GUID已确认被用于什么物品时，它没道理在后续变更为其他物品的实例对象的GUID。
	/// </summary>
	public Dictionary<Guid, string> GuidToItemIdCache { get; } = []; // TODO 这个表不会清除，也就是说在单个程序实例运行期间，它只会不断变大而不减少，可能影响性能

	/// <summary>
	/// (注意，本方法是间接含锁的)
	/// 通过GUID寻找拥有该GUID的实例对象所属于的物品ID。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <returns>该GUID的所有者所属于的物品ID，如果未找到则返回空字符串。</returns>
	public string QueryItemIdForGuid(Guid guid)
	{
		if (GuidToItemIdCache.TryGetValue(guid, out string result)) return result;
		foreach (string spaceId in UsingGameResource.SpaceRegistry.Keys)
		{
			if (!GetAllInstanceGuidsOfItemsInSpace(spaceId, out Dictionary<string, HashSet<Guid>> instanceItemGuids)) continue;
			foreach ((string itemId, HashSet<Guid> hashSet) in instanceItemGuids)
			{
				if (!hashSet.Contains(guid)) continue;
				GuidToItemIdCache.Add(guid, itemId);
				return itemId;
			}
		}
		return string.Empty;
	}

	/// <summary>
	/// (注意，本方法是间接含锁的)
	/// 通过GUID寻找拥有该GUID的实例对象所属于的物品ID。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="itemId">该GUID的所有者所属于的物品ID，如果未找到则为空字符串。</param>
	/// <returns>是否成功找到给定GUID的物品ID。</returns>
	public bool QueryItemIdForGuid(Guid guid, out string itemId)
	{
		if (GuidToItemIdCache.TryGetValue(guid, out itemId)) return true;
		foreach (string spaceId in UsingGameResource.SpaceRegistry.Keys)
		{
			if (!GetAllInstanceGuidsOfItemsInSpace(spaceId, out Dictionary<string, HashSet<Guid>> instanceItemGuids)) continue;
			foreach ((string instanceItemId, HashSet<Guid> hashSet) in instanceItemGuids)
			{
				if (!hashSet.Contains(guid)) continue;
				GuidToItemIdCache.Add(guid, instanceItemId);
				itemId = instanceItemId;
				return true;
			}
		}
		return false;
	}
	
	/// <summary>
	/// <c>QueryItemIdForGuid()</c>的同步版本。
	/// 通过GUID寻找拥有该GUID的实例对象所属于的物品ID。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="itemId">该GUID的所有者所属于的物品ID，如果未找到则为空字符串。</param>
	/// <returns>是否成功找到给定GUID的物品ID。</returns>
	public bool QueryItemIdForGuidSync(Guid guid, out string itemId)
	{
		if (GuidToItemIdCache.TryGetValue(guid, out itemId)) return true;
		foreach (string spaceId in UsingGameResource.SpaceRegistry.Keys)
		{
			if (!GetAllInstanceGuidsOfItemsInSpaceSync(spaceId, out Dictionary<string, HashSet<Guid>> instanceItemGuids)) continue;
			foreach ((string instanceItemId, HashSet<Guid> hashSet) in instanceItemGuids)
			{
				if (!hashSet.Contains(guid)) continue;
				GuidToItemIdCache.Add(guid, instanceItemId);
				itemId = instanceItemId;
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// 查询是否有空间的空间容器为给定GUID，并返回符合的空间的ID。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="idOfSpaceWhichHoldGuidAsSpaceContainer">持有给定GUID的物品实例为空间容器的空间的ID，未找到时返回<c>null</c>。</param>
	/// <param name="dataOfSpaceWhichHoldGuidAsSpaceContainer">持有给定GUID的物品实例为空间容器的空间的数据，未找到时返回<c>null</c>。</param>
	/// <returns>是否成功找到以给定GUID的容器数据为空间容器GUID的空间。</returns>
	public bool QueryGuidIsSpaceContainer(Guid guid, out string idOfSpaceWhichHoldGuidAsSpaceContainer, out SpaceData dataOfSpaceWhichHoldGuidAsSpaceContainer)
	{
		lock (Lock)
		{
			foreach ((string spaceId, SpaceData spaceData) in UsingSaveData.SpaceDatas)
			{
				if (spaceData.SpaceContainerGuid != guid) continue;
				idOfSpaceWhichHoldGuidAsSpaceContainer = spaceId;
				dataOfSpaceWhichHoldGuidAsSpaceContainer = spaceData;
				return true;
			}
		}
		idOfSpaceWhichHoldGuidAsSpaceContainer = null;
		dataOfSpaceWhichHoldGuidAsSpaceContainer = null;
		return false;
	}
	
	/// <summary>
	/// <c>QueryGuidIsSpaceContainer()</c>的同步版本。查询是否有空间的空间容器为给定GUID，并返回符合的空间的ID。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="idOfSpaceWhichHoldGuidAsSpaceContainer">持有给定GUID的物品实例为空间容器的空间的ID，未找到时返回<c>null</c>。</param>
	/// <param name="dataOfSpaceWhichHoldGuidAsSpaceContainer">持有给定GUID的物品实例为空间容器的空间的数据，未找到时返回<c>null</c>。</param>
	/// <returns>是否成功找到以给定GUID的容器数据为空间容器GUID的空间。</returns>
	public bool QueryGuidIsSpaceContainerSync(Guid guid, out string idOfSpaceWhichHoldGuidAsSpaceContainer, out SpaceData dataOfSpaceWhichHoldGuidAsSpaceContainer)
	{
		foreach ((string spaceId, SpaceData spaceData) in UsingSaveData.SpaceDatas)
		{
			if (spaceData.SpaceContainerGuid != guid) continue;
			idOfSpaceWhichHoldGuidAsSpaceContainer = spaceId;
			dataOfSpaceWhichHoldGuidAsSpaceContainer = spaceData;
			return true;
		}
		idOfSpaceWhichHoldGuidAsSpaceContainer = null;
		dataOfSpaceWhichHoldGuidAsSpaceContainer = null;
		return false;
	}
	
	/// <summary>
	/// 查询是否有空间的空间工厂为给定GUID，并返回符合的空间的ID。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="idOfSpaceWhichHoldGuidAsSpaceFactory">持有给定GUID的物品实例为空间工厂的空间的ID，未找到时返回<c>null</c>。</param>
	/// <param name="dataOfSpaceWhichHoldGuidAsSpaceFactory">持有给定GUID的物品实例为空间工厂的空间的数据，未找到时返回<c>null</c>。</param>
	/// <returns>是否成功找到以给定GUID的工厂数据为空间工厂GUID的空间。</returns>
	public bool QueryGuidIsSpaceFactory(Guid guid, out string idOfSpaceWhichHoldGuidAsSpaceFactory, out SpaceData dataOfSpaceWhichHoldGuidAsSpaceFactory)
	{
		lock (Lock)
		{
			foreach ((string spaceId, SpaceData spaceData) in UsingSaveData.SpaceDatas)
			{
				if (spaceData.SpaceFactoryGuid != guid) continue;
				idOfSpaceWhichHoldGuidAsSpaceFactory = spaceId;
				dataOfSpaceWhichHoldGuidAsSpaceFactory = spaceData;
				return true;
			}
		}
		idOfSpaceWhichHoldGuidAsSpaceFactory = null;
		dataOfSpaceWhichHoldGuidAsSpaceFactory = null;
		return false;
	}
	
	/// <summary>
	/// <c>QueryGuidIsSpaceFactory()</c>的同步版本。查询是否有空间的空间工厂为给定GUID，并返回符合的空间的ID。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="idOfSpaceWhichHoldGuidAsSpaceFactory">持有给定GUID的物品实例为空间工厂的空间的ID，未找到时返回<c>null</c>。</param>
	/// <param name="dataOfSpaceWhichHoldGuidAsSpaceFactory">持有给定GUID的物品实例为空间工厂的空间的数据，未找到时返回<c>null</c>。</param>
	/// <returns>是否成功找到以给定GUID的工厂数据为空间工厂GUID的空间。</returns>
	public bool QueryGuidIsSpaceFactorySync(Guid guid, out string idOfSpaceWhichHoldGuidAsSpaceFactory, out SpaceData dataOfSpaceWhichHoldGuidAsSpaceFactory)
	{
		foreach ((string spaceId, SpaceData spaceData) in UsingSaveData.SpaceDatas)
		{
			if (spaceData.SpaceFactoryGuid != guid) continue;
			idOfSpaceWhichHoldGuidAsSpaceFactory = spaceId;
			dataOfSpaceWhichHoldGuidAsSpaceFactory = spaceData;
			return true;
		}
		idOfSpaceWhichHoldGuidAsSpaceFactory = null;
		dataOfSpaceWhichHoldGuidAsSpaceFactory = null;
		return false;
	}

	/// <summary>
	/// 同步查询特定容器数据是否是空间容器，并返回对应的空间的ID。
	/// 请注意本方法基于给定容器数据的引用，本方法不认可空间容器的复制品容器数据，这种情形时本方法不奏效。
	/// </summary>
	/// <param name="containerData">要查询的容器数据。</param>
	/// <param name="idOfSpaceWhichHoldContainerDataSpecified">持有给定容器数据为空间容器的空间的ID，未找到时返回<c>null</c>。</param>
	/// <param name="dataOfSpaceWhichHoldContainerDataSpecified">持有给定容器数据为空间容器的空间的数据，未找到时返回<c>null</c>。</param>
	/// <returns>是否成功找到以给定容器数据为空间容器GUID的空间。</returns>
	public bool QueryContainerDataIsSpaceContainerSync(ContainerData containerData, out string idOfSpaceWhichHoldContainerDataSpecified, out SpaceData dataOfSpaceWhichHoldContainerDataSpecified)
	{
		foreach ((string spaceId, SpaceData spaceData) in UsingSaveData.SpaceDatas)
		{
			if (!UsingSaveData.ContainerDatas.TryGetValue(spaceData.SpaceContainerGuid, out ContainerData containerDataGot))
			{
				LogTr.Error("log.error.save_data_helper.cannot_find_space_container_for_space_with_the_uuid", spaceId, spaceData.SpaceContainerGuid.ToString());
				continue;
			}
			if (!ReferenceEquals(containerDataGot, containerData)) continue;
			idOfSpaceWhichHoldContainerDataSpecified = spaceId;
			dataOfSpaceWhichHoldContainerDataSpecified = spaceData;
			return true;
		}
		idOfSpaceWhichHoldContainerDataSpecified = null;
		dataOfSpaceWhichHoldContainerDataSpecified = null;
		return false;
	}

	/// <summary>
	/// 通过GUID获取其对应的工厂注册表项。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="factoryRegistryObject">其对应的工厂注册表项。</param>
	/// <returns>是否成功找到。</returns>
	public bool GetFactoryRegistryObjectFromGuid(Guid guid, out FactoryRegistryObject factoryRegistryObject)
	{
		factoryRegistryObject = null;
		lock (Lock)
		{
			// 从空间工厂中寻找
			foreach ((string spaceId, SpaceData spaceData) in UsingSaveData.SpaceDatas)
			{
				if (spaceData.SpaceFactoryGuid != guid) continue;
				if (!UsingGameResource.SpaceRegistry.TryGetValue(spaceId, out SpaceRegistryObject spaceRegistryObject))
				{
					LogTr.Error("log.error.save_data_helper.failed_to_get_space_registry_object_in_game_resource_for_space_id", spaceId);
					return false;
				}
				if (spaceRegistryObject.SpaceFactory is not null)
				{
					factoryRegistryObject = spaceRegistryObject.SpaceFactory;
					return true;
				}
				LogTr.Error("log.error.save_data_helper.the_space_factory_of_space_registry_object_with_id_is_null", spaceId);
				return false;
			}
			// 从物品实例中寻找
			if (!QueryItemIdForGuidSync(guid, out string itemId)) return false;
			if (UsingGameResource.FactoryRegistry.TryGetValue(itemId, out factoryRegistryObject)) return true;
			LogTr.Error("log.error.save_data_helper.failed_to_get_factory_registry_object_in_game_resource_for_item_id", itemId);
		}
		return false;
	}
	
	/// <summary>
	/// <c>GetFactoryRegistryObjectFromGuid()</c>的同步版本。
	/// 通过GUID获取其对应的工厂注册表项。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="factoryRegistryObject">其对应的工厂注册表项。</param>
	/// <returns>是否成功找到。</returns>
	public bool GetFactoryRegistryObjectFromGuidSync(Guid guid, out FactoryRegistryObject factoryRegistryObject)
	{
		factoryRegistryObject = null;
		// 从空间工厂中寻找
		foreach ((string spaceId, SpaceData spaceData) in UsingSaveData.SpaceDatas)
		{
			if (spaceData.SpaceFactoryGuid != guid) continue;
			if (!UsingGameResource.SpaceRegistry.TryGetValue(spaceId, out SpaceRegistryObject spaceRegistryObject))
			{
				LogTr.Error("log.error.save_data_helper.failed_to_get_space_registry_object_in_game_resource_for_space_id", spaceId);
				return false;
			}
			if (spaceRegistryObject.SpaceFactory is not null)
			{
				factoryRegistryObject = spaceRegistryObject.SpaceFactory;
				return true;
			}
			LogTr.Error("log.error.save_data_helper.the_space_factory_of_space_registry_object_with_id_is_null", spaceId);
			return false;
		}
		// 从物品实例中寻找
		if (!QueryItemIdForGuidSync(guid, out string itemId)) return false;
		if (UsingGameResource.FactoryRegistry.TryGetValue(itemId, out factoryRegistryObject)) return true;
		LogTr.Error("log.error.save_data_helper.failed_to_get_factory_registry_object_in_game_resource_for_item_id", itemId);
		return false;
	}
	
	#endregion
	
	#region 名称存取 Name GetAndSet
	
	/// <summary>
	/// 通过GUID获取一个实例对象的名称，未找到时返回给定的默认名称。
	/// </summary>
	/// <param name="guid">要查找的实例对象的GUID。</param>
	/// <param name="defaultName">未找到时要返回的默认名称。</param>
	/// <returns>该实例对象的名称。</returns>
	public string GetNameForInstance(Guid guid, string defaultName = "")
	{
		lock (Lock) return UsingSaveData.InstanceNames.GetValueOrDefault(guid, defaultName);
	}

	/// <summary>
	/// 通过GUID获取一个实例对象的名称，返回成功与否。
	/// </summary>
	/// <param name="guid">要查找的实例对象的GUID。</param>
	/// <param name="name">该实例对象的名称。</param>
	/// <returns>是否成功找到对象的名称。</returns>
	public bool GetNameForInstance(Guid guid, out string name)
	{
		lock (Lock) return UsingSaveData.InstanceNames.TryGetValue(guid, out name);
	}

	/// <summary>
	/// 设置对应给定GUID的实例对象的名称，如果名称表中原本不存在对应GUID将创建。
	/// </summary>
	/// <param name="guid">要设置名称的实例对象的GUID。</param>
	/// <param name="name">要设置的名称。</param>
	public void SetNameForInstance(Guid guid, string name)
	{
		lock (Lock) UsingSaveData.InstanceNames[guid] = name;
	}
	
	#endregion
	
	#region 数据实例操作 Data Instance Operating
	
	/// <summary>
	/// 将给定实例对象添加到存档数据并返回GUID，如果不指定自定义的GUID将随机创建新的GUID。如果已有相同GUID的容器数据则会进行覆盖。
	/// </summary>
	/// <param name="containerData">要添加的容器数据。</param>
	/// <param name="guid">要使用的GUID，可以使用<c>Guid.NewGuid()</c>创建新GUID，或者不使用此项参数(保持此项参数的值为default)来自动创建新的GUID。</param>
	/// <returns>该实例物品被添加为的GUID，在不指定自定义GUID的情况下返回随机的新GUID，否则返回给定的自定义GUID。</returns>
	public Guid SetInstanceObject(ContainerData containerData, Guid guid = default)
	{
		if (guid == Guid.Empty) guid = Guid.NewGuid();
		lock (Lock) UsingSaveData.ContainerDatas[guid] = containerData;
		return guid;
	}
	
	/// <summary>
	/// 将给定实例对象添加到存档数据并返回GUID，如果不指定自定义的GUID将随机创建新的GUID。如果已有相同GUID的工厂数据则会进行覆盖。
	/// </summary>
	/// <param name="factoryData">要添加的工厂数据。</param>
	/// <param name="guid">要使用的GUID，可以使用<c>Guid.NewGuid()</c>创建新GUID，或者不使用此项参数(保持此项参数的值为default)来自动创建新的GUID。</param>
	/// <returns>该实例物品被添加为的GUID，在不指定自定义GUID的情况下返回随机的新GUID，否则返回给定的自定义GUID。</returns>
	public Guid SetInstanceObject(FactoryData factoryData, Guid guid = default)
	{
		if (guid == Guid.Empty) guid = Guid.NewGuid();
		lock (Lock) UsingSaveData.FactoryDatas[guid] = factoryData;
		return guid;
	}

	/// <summary>
	/// 将给定实例对象添加到存档数据并返回GUID，如果不指定自定义的GUID将随机创建新的GUID。如果已有相同GUID的富数据物品数据则会进行覆盖。
	/// </summary>
	/// <param name="richDataItemData">要添加的富数据物品数据。</param>
	/// <param name="guid">要使用的GUID，可以使用<c>Guid.NewGuid()</c>创建新GUID，或者不使用此项参数(保持此项参数的值为default)来自动创建新的GUID。</param>
	/// <returns>该实例物品被添加为的GUID，在不指定自定义GUID的情况下返回随机的新GUID，否则返回给定的自定义GUID。</returns>
	public Guid SetInstanceObject(RichDataItemData richDataItemData, Guid guid = default)
	{
		if (guid == Guid.Empty) guid = Guid.NewGuid();
		lock (Lock) UsingSaveData.RichDataItems[guid] = richDataItemData;
		return guid;
	}

	#endregion
	
	#endregion

	#region 空间访问 Space Accessing

	/// <summary>
	/// 获取所有空间数据的ID。
	/// 此方法暂时不推荐使用，因为可以直接通过不使用锁地访问游戏数据来获得。
	/// </summary>
	/// <returns>所有空间数据的ID。</returns>
	public HashSet<string> GetAllSpaceIds()
	{
		lock (Lock) return [..UsingSaveData.SpaceDatas.Keys];
	}
	
	/// <summary>
	/// 获取给定ID的空间的空间容器的GUID。
	/// </summary>
	/// <param name="spaceId">想要获取其空间容器的空间的ID。</param>
	/// <param name="spaceContainerGuid">获取到的空间容器GUID，如果未找到则返回<c>Guid.Empty</c>。</param>
	/// <returns>成功与否。</returns>
	public bool GetSpaceContainerGuidForSpace(string spaceId, out Guid spaceContainerGuid)
	{
		lock (Lock)
		{
			if (UsingSaveData.SpaceDatas.TryGetValue(spaceId, out SpaceData spaceData))
			{
				spaceContainerGuid = spaceData.SpaceContainerGuid;
				return true;
			}
		}
		spaceContainerGuid = Guid.Empty;
		return false;
	}
	
	/// <summary>
	/// 获取给定ID的空间的空间工厂的GUID。
	/// </summary>
	/// <param name="spaceId">想要获取其空间工厂的空间的ID。</param>
	/// <param name="spaceFactoryGuid">获取到的空间工厂GUID，如果未找到则返回<c>Guid.Empty</c>。</param>
	/// <returns>成功与否。</returns>
	/// <remarks>如果空间注册表项未定义空间工厂，在运行阶段该空间数据的工厂GUID为<c>Guid.Empty</c>，本方法在此时仍会返回<c>true</c>。</remarks>
	public bool GetSpaceFactoryGuidForSpace(string spaceId, out Guid spaceFactoryGuid)
	{
		lock (Lock)
		{
			if (UsingSaveData.SpaceDatas.TryGetValue(spaceId, out SpaceData spaceData))
			{
				spaceFactoryGuid = spaceData.SpaceFactoryGuid;
				return true;
			}
		}
		spaceFactoryGuid = Guid.Empty;
		return false;
	}

	/// <summary>
	/// 获取给定ID的空间的所有物品实例的GUID。本方法相当于获取<c>SpaceData.InstanceItemGuids</c>字典的复制品。
	/// </summary>
	/// <param name="spaceId">想要获取其空间容器的空间的ID。</param>
	/// <param name="instanceItemGuids">获取到的所有物品实例的GUID，键为物品ID，值为GUID列表，如果未找到则返回空字典。</param>
	/// <returns>成功与否，一般不太可能为<c>false</c>因为空间数据会在存档数据初始化时实例化所有空间注册表项。</returns>
	public bool GetAllInstanceGuidsOfItemsInSpace(string spaceId, out Dictionary<string, HashSet<Guid>> instanceItemGuids)
	{
		instanceItemGuids = [];
		lock (Lock)
		{
			if (!UsingSaveData.SpaceDatas.TryGetValue(spaceId, out SpaceData spaceData)) return false;
			foreach ((string itemId, HashSet<Guid> instanceGuid) in spaceData.InstanceItemGuids)
			{
				instanceItemGuids[itemId] = new HashSet<Guid>(instanceGuid);
			}
		}
		return true;
	}
	
	/// <summary>
	/// <c>GetAllInstanceGuidsOfItemsInSpace()</c>的同步版本。
	/// 获取给定ID的空间的所有物品实例的GUID。本方法相当于获取<c>SpaceData.InstanceItemGuids</c>字典的复制品。
	/// </summary>
	/// <param name="spaceId">想要获取其空间容器的空间的ID。</param>
	/// <param name="instanceItemGuids">获取到的所有物品实例的GUID，键为物品ID，值为GUID列表，如果未找到则返回空字典。</param>
	/// <returns>成功与否，一般不太可能为<c>false</c>因为空间数据会在存档数据初始化时实例化所有空间注册表项。</returns>
	public bool GetAllInstanceGuidsOfItemsInSpaceSync(string spaceId, out Dictionary<string, HashSet<Guid>> instanceItemGuids)
	{
		instanceItemGuids = [];
		if (!UsingSaveData.SpaceDatas.TryGetValue(spaceId, out SpaceData spaceData)) return false;
		foreach ((string itemId, HashSet<Guid> instanceGuid) in spaceData.InstanceItemGuids)
		{
			instanceItemGuids[itemId] = new HashSet<Guid>(instanceGuid);
		}
		return true;
	}
	
	#endregion
	
	#region 容器访问 Container Accessing
	
	#region 混合 Mixin

	/// <summary>
	/// 获取所有容器和容器编组的GUID集合。
	/// </summary>
	/// <returns>一个容纳当前所有容器和容器编组GUID的集合。</returns>
	public IReadOnlyList<Guid> GetAllGuidsForContainerMixins()
	{
		lock (Lock)
		{
			Guid[] guids = new Guid[UsingSaveData.ContainerDatas.Keys.Count + UsingSaveData.ContainerGroups.Keys.Count];
			UsingSaveData.ContainerDatas.Keys.CopyTo(guids, 0);
			UsingSaveData.ContainerGroups.Keys.CopyTo(guids, UsingSaveData.ContainerGroups.Count);
			return guids;
		}
	}
	
	/// <summary>
	/// 查找是否存在对应给定GUID的容器实例或容器编组。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <returns>是否存在对应GUID的容器实例或容器编组。</returns>
	public bool IsContainerMixinExistsForGuid(Guid guid)
	{
		lock (Lock)
		{
			return UsingSaveData.ContainerDatas.ContainsKey(guid) || UsingSaveData.ContainerGroups.ContainsKey(guid);
		}
	}
	
	/// <summary>
	/// 获取给定GUID的容器或容器编组中的所有物品数量。本方法相当于获取特定单一容器或一个容器编组中的所有嵌套容器的<c>ContainerData.ItemCounts</c>字典的复制品。
	/// 方法的时间复杂度为O(n)。
	/// 如果同时存在相同GUID的容器实例和容器编组，将只返回容器实例的物品，因为理论上不允许有相同GUID的容器实例和容器编组存在。
	/// 如果查找到的容器编组存在嵌套，则会递归进去进一步搜索物品。
	/// </summary>
	/// <param name="containerMixinGuid">要查找的容器实例或容器编组的GUID。</param>
	/// <param name="containerItems">结果字典，键为物品ID，值为对应物品的物品数量。如果未能找到给定GUID的容器实例或容器编组则返回空字典。</param>
	/// <returns>是否成功获取到对应容器实例或容器编组，如果不存在对应GUID的容器实例或容器编组则返回<c>false</c>。</returns>
	public bool GetAllItemCountsForContainerMixin(Guid containerMixinGuid, out Dictionary<string, long> containerItems)
	{
		bool gotContainerData;
		bool gotContainerGroup;
		ContainerData containerData;
		ContainerGroup containerGroup;
		//获取容器实例或容器编组，并复制
		lock (Lock)
		{
			gotContainerData = UsingSaveData.ContainerDatas.TryGetValue(containerMixinGuid, out containerData);
			if (gotContainerData) containerData = containerData.Duplicate();
			gotContainerGroup = UsingSaveData.ContainerGroups.TryGetValue(containerMixinGuid, out containerGroup);
			if (gotContainerGroup) containerGroup = containerGroup.Duplicate();
		}
		if (gotContainerData) //如果找到了容器实例
		{
			//从容器中获取所有物品并返回
			containerItems = GetAllItemCountsForContainer(containerData);
			return true;
		}
		containerItems = [];
		if (!gotContainerGroup) return false; //如果没有找到容器实例或容器编组，在这里返回为失败状态
		foreach (Guid guidContainerMixin in containerGroup.Guids) //遍历取得的容器编组的所有GUID
		{
			if (!GetAllItemCountsForContainerMixin(guidContainerMixin, out Dictionary<string, long> deepContainerItems)) continue; //如果当前GUID没有查询到容器实例或容器编组则进入下一个GUID
			foreach ((string deepItemId, long deepItemCount) in deepContainerItems) //遍历取得的深层容器物品
			{
				containerItems[deepItemId] = deepItemCount + containerItems.GetValueOrDefault(deepItemId, 0); //追加当前深层物品的数量进浅层容器物品表
			}
		}
		return true;
	}

	/// <summary>
	/// 尝试从给定GUID的容器或容器编组中消耗物品，并返回是否成功消耗要求的物品，如果给定的容器或容器编组不满足要求的物品数量则不会消耗物品。
	/// 方法的时间复杂度为O(n)，n代表给定GUID可探索到的容器或容器编组的总数。
	/// 如果查找到的容器编组存在嵌套，则会递归进去进一步搜索物品。
	/// </summary>
	/// <param name="containerMixinGuid">要遍历的容器实例或容器编组的GUID。</param>
	/// <param name="itemCountsForConsume">要消耗的物品的数量，键为物品ID(允许使用物品ID集)，值为物品数量，0或负数的物品数量不会消耗对应物品，但会要求该物品可在遍历的容器实例或容器编组中存在(库存数量大于0)。</param>
	/// <returns>是否成功消耗要求的物品数量。</returns>
	public bool TryConsumeItemsForContainerMixin(Guid containerMixinGuid, Dictionary<string, long> itemCountsForConsume)
	{
		if (itemCountsForConsume.Count == 0) return true;
		lock (Lock)
		{
			bool gotContainerData = UsingSaveData.ContainerDatas.TryGetValue(containerMixinGuid, out ContainerData containerData);
			bool gotContainerGroup = UsingSaveData.ContainerGroups.TryGetValue(containerMixinGuid, out ContainerGroup containerGroup);
			if (gotContainerData) // 分支一：如果找到了容器实例
			{
				return tryConsumeItemsForContainerSync(containerData, itemCountsForConsume);
			}
			if (!gotContainerGroup) return false; // 如果没有找到容器实例或容器编组，在这里返回为失败状态
			// 分支二：如果找到了容器编组
			return tryConsumeItemsForContainerGroupSync(containerGroup, itemCountsForConsume);
		}
	}

	/// <summary>
	/// 尝试向给定GUID的容器或容器编组中添加物品，并返回是否成功添加给定的物品，如果给定的容器物品数量溢出也将成功添加物品。
	/// 方法的时间复杂度为O(n)，n代表给定GUID可探索到的容器或容器编组的总数。
	/// 如果查找到的容器编组存在嵌套，则会递归进去进一步搜索物品。
	/// </summary>
	/// <param name="containerMixinGuid">要遍历的容器实例或容器编组的GUID。</param>
	/// <param name="itemCountsForAdd">要添加的物品的数量，键为物品ID，值为物品数量，数量为0或负数的不会执行操作。</param>
	/// <returns>是否成功添加给定的物品。存在找不到东西的情形时会返回<c>false</c>。</returns>
	public bool TryAddItemsForContainerMixin(Guid containerMixinGuid, Dictionary<string, long> itemCountsForAdd)
	{
		if (itemCountsForAdd.Count == 0) return true;
		lock (Lock)
		{
			bool gotContainerData = UsingSaveData.ContainerDatas.TryGetValue(containerMixinGuid, out _);
			bool gotContainerGroup = UsingSaveData.ContainerGroups.TryGetValue(containerMixinGuid, out ContainerGroup containerGroup);
			if (gotContainerGroup) containerGroup = containerGroup.Duplicate();
			if (gotContainerData) // 分支一：如果找到了容器实例
			{
				return TryAddItemsForContainerSync(containerMixinGuid, itemCountsForAdd, out _);
			}
			if (!gotContainerGroup) return false; // 如果没有找到容器实例或容器编组，在这里返回为失败状态
			// 分支二：如果找到了容器编组
			return TryAddItemsForContainerGroupSync(containerGroup, itemCountsForAdd, out _);
		}
	}
	
	/// <summary>
	/// <c>TryAddItemsForContainerMixin()</c>的同步版本。
	/// 尝试向给定GUID的容器或容器编组中添加物品，并返回是否成功添加给定的物品，如果给定的容器物品数量溢出也将成功添加物品。
	/// 方法的时间复杂度为O(n)，n代表给定GUID可探索到的容器或容器编组的总数。
	/// 如果查找到的容器编组存在嵌套，则会递归进去进一步搜索物品。
	/// </summary>
	/// <param name="containerMixinGuid">要遍历的容器实例或容器编组的GUID。</param>
	/// <param name="itemCountsForAdd">要添加的物品的数量，键为物品ID，值为物品数量，0或负数的物品数量不会消耗对应物品，但会要求该物品可在遍历的容器实例或容器编组中存在(库存数量大于0)。</param>
	/// <returns>是否成功添加给定的物品。存在找不到东西的情形时会返回<c>false</c>。</returns>
	public bool TryAddItemsForContainerMixinSync(Guid containerMixinGuid, Dictionary<string, long> itemCountsForAdd)
	{
		if (itemCountsForAdd.Count == 0) return true;
		bool gotContainerData = UsingSaveData.ContainerDatas.TryGetValue(containerMixinGuid, out _);
		bool gotContainerGroup = UsingSaveData.ContainerGroups.TryGetValue(containerMixinGuid, out ContainerGroup containerGroup);
		if (gotContainerGroup) containerGroup = containerGroup.Duplicate();
		if (gotContainerData) // 分支一：如果找到了容器实例
		{
			return TryAddItemsForContainerSync(containerMixinGuid, itemCountsForAdd, out _);
		}
		if (!gotContainerGroup) return false; // 如果没有找到容器实例或容器编组，在这里返回为失败状态
		// 分支二：如果找到了容器编组
		return TryAddItemsForContainerGroupSync(containerGroup, itemCountsForAdd, out _);
	}

	/// <summary>
	/// 从给定GUID的容器编组数据中获取其所涵盖的所有容器数据的GUID，这些容器数据在该容器编组的树形结构中符合叶子节点特质。
	/// </summary>
	/// <param name="containerGroupGuid">要获取内容的容器编组数据的GUID。</param>
	/// <param name="leafContainerGuids">一个记录该容器编组所涵盖的所有容器数据的GUID的列表。</param>
	/// <param name="visitedGroups">已遍历的容器编组表，用于避免循环嵌套。对于一般的外部使用，可以无视此参数，此参数为<c>null</c>时会自动创建新的集。</param>
	/// <returns>成功与否，若未找到对应容器编组则返回<c>false</c>。</returns>
	public bool GetAllLeafContainersInContainerGroup(Guid containerGroupGuid, out HashSet<Guid> leafContainerGuids, HashSet<Guid> visitedGroups = null)
	{
		visitedGroups ??= [];
		leafContainerGuids = [];
		if (!GetContainerGroupForGuid(containerGroupGuid, out ContainerGroup containerGroup)) return false;
		foreach (Guid guid in containerGroup.Guids)
		{
			if (leafContainerGuids.Contains(guid)) continue;
			bool isContainer;
			bool isContainerGroup;
			lock (Lock)
			{
				isContainer = UsingSaveData.ContainerDatas.ContainsKey(guid);
				isContainerGroup = UsingSaveData.ContainerGroups.ContainsKey(guid);
			}
			if (isContainer)
			{
				leafContainerGuids.Add(guid);
				continue;
			}
			if (!isContainerGroup) continue;
			if (!visitedGroups.Add(guid)) continue;
			if (GetAllLeafContainersInContainerGroup(guid, out HashSet<Guid> innerLeafContainerGuids, visitedGroups)) leafContainerGuids.UnionWith(innerLeafContainerGuids);
		}
		return true;
	}

	/// <summary>
	/// 从给定的容器编组数据中获取其所涵盖的所有容器数据的GUID，这些容器数据在该容器编组的树形结构中符合叶子节点特质。
	/// </summary>
	/// <param name="containerGroup">要获取内容的容器编组数据。</param>
	/// <param name="leafContainerGuids">一个记录该容器编组所涵盖的所有容器数据的GUID的列表。</param>
	/// <param name="visitedGroups">已遍历的容器编组表，用于避免循环嵌套。对于一般的外部使用，可以无视此参数，此参数为<c>null</c>时会自动创建新的集。</param>
	/// <returns>成功与否，若未找到对应容器编组则返回<c>false</c>。</returns>
	public bool GetAllLeafContainersInContainerGroup([DisallowNull]ContainerGroup containerGroup, out HashSet<Guid> leafContainerGuids, HashSet<Guid> visitedGroups = null)
	{
		visitedGroups ??= [];
		leafContainerGuids = [];
		foreach (Guid guid in containerGroup.Guids)
		{
			if (leafContainerGuids.Contains(guid)) continue;
			bool isContainer;
			bool isContainerGroup;
			lock (Lock)
			{
				isContainer = UsingSaveData.ContainerDatas.ContainsKey(guid);
				isContainerGroup = UsingSaveData.ContainerGroups.ContainsKey(guid);
			}
			if (isContainer)
			{
				leafContainerGuids.Add(guid);
				continue;
			}
			if (!isContainerGroup) continue;
			if (!visitedGroups.Add(guid)) continue;
			if (GetAllLeafContainersInContainerGroup(guid, out HashSet<Guid> innerLeafContainerGuids, visitedGroups)) leafContainerGuids.UnionWith(innerLeafContainerGuids);
		}
		return true;
	}
	
	#endregion
	
	#region 仅容器 Container Only
	
	/// <summary>
	/// 获取所有容器的GUID集合。
	/// </summary>
	/// <returns>一个容纳当前所有容器GUID的集合。</returns>
	/// <remarks>该方法返回的是副本，不会因存档数据改变而改变，也因此没有跨线程风险。</remarks>
	public IReadOnlyList<Guid> GetAllGuidsForContainers()
	{
		lock (Lock) return UsingSaveData.ContainerDatas.Keys.ToArray();
	}
	
	/// <summary>
	/// 通过GUID获取一个容器实例，可以选择是否要获取复制品。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="containerData">查找到的容器实例。</param>
	/// <param name="duplicate">是否要复制获取到的容器实例。</param>
	/// <returns>成功与否，如果没有找到则返回<c>false</c>。</returns>
	public bool GetContainerForGuid(Guid guid, [MaybeNullWhen(false)] out ContainerData containerData, bool duplicate = true)
	{
		lock (Lock)
		{
			if (!UsingSaveData.ContainerDatas.TryGetValue(guid, out containerData)) return false;
			containerData = duplicate ? containerData.Duplicate() : containerData;
		}
		return true;
	}
	
	/// <summary>
	/// GetContainerForGuid()的同步版本，不含锁。请在真正了解在做什么的时候使用。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="containerData">查找到的容器实例。</param>
	/// <param name="duplicate">是否要复制获取到的容器实例。</param>
	/// <returns>成功与否，如果没有找到则返回<c>false</c>。</returns>
	public bool GetContainerForGuidSync(Guid guid, [MaybeNullWhen(false)] out ContainerData containerData, bool duplicate = true)
	{
		if (!UsingSaveData.ContainerDatas.TryGetValue(guid, out containerData)) return false;
		containerData = duplicate ? containerData.Duplicate() : containerData;
		return true;
	}

	/// <summary>
	/// 获取给定GUID的容器中的所有物品数量。本方法相当于获取<c>ContainerData.ItemCounts</c>字典的复制品。
	/// 方法的时间复杂度为O(n)。
	/// </summary>
	/// <param name="containerGuid">要查找的容器GUID。</param>
	/// <param name="containerItems">结果字典，键为物品ID，值为对应物品的物品数量。如果未能找到给定GUID的容器实例则返回空字典。</param>
	/// <returns>是否成功获取到对应容器，如果不存在对应GUID的容器则返回<c>false</c>。</returns>
	public bool GetAllItemCountsForContainer(Guid containerGuid, out Dictionary<string, long> containerItems)
	{
		ContainerData containerData;
		lock (Lock)
		{
			if (!UsingSaveData.ContainerDatas.TryGetValue(containerGuid, out containerData))
			{
				containerItems = [];
				return false;
			}
			containerData = containerData.Duplicate();
		}
		containerItems = GetAllItemCountsForContainer(containerData);
		return true;
	}

	/// <summary>
	/// 获取给定GUID的容器中的所有物品数量。
	/// 方法的时间复杂度为O(n)。
	/// 注意，本方法非线程安全，请根据需要手动传入复制品<c>ContainerData</c>。
	/// </summary>
	/// <param name="containerData">要获取数据的容器。</param>
	/// <returns>结果字典，键为物品ID，值为对应物品的物品数量。</returns>
	public static Dictionary<string, long> GetAllItemCountsForContainer([DisallowNull] ContainerData containerData)
	{
		Dictionary<string, long> result = [];
		foreach ((string itemId, long itemCount) in containerData.ItemCounts) result[itemId] = itemCount;
		return result;
	}
	
	/// <summary>
	/// 尝试从给定GUID的容器中消耗物品，并返回是否成功消耗要求的物品，如果给定的容器不满足要求的物品数量则不会消耗物品。
	/// 方法的时间复杂度近似O(n)，n代表要求消耗的物品类型的总数。
	/// 如果给定的GUID是<c>Guid.Empty</c>，则直接取消本次操作，并返回<c>false</c>。
	/// </summary>
	/// <param name="containerGuid">要消耗物品的容器实例的GUID。</param>
	/// <param name="itemCountsForConsume">要消耗的物品的数量，键为物品ID，值为物品数量，0或负数的物品数量不会消耗对应物品，但会要求该物品可在遍历的容器实例中存在(库存数量大于0)。</param>
	/// <returns>是否成功消耗要求的物品数量。</returns>
	public bool TryConsumeItemsForContainer(Guid containerGuid, Dictionary<string, long> itemCountsForConsume)
	{
		if (containerGuid == Guid.Empty) return false;
		lock (Lock)
		{
			if (!UsingSaveData.ContainerDatas.TryGetValue(containerGuid, out ContainerData containerData)) return false;
			//检查物品是否满足
			foreach ((string requiredItemId, long requiredItemCount) in itemCountsForConsume)
			{
				if (requiredItemId.StartsWith('#'))
				{
					// 如果物品ID以#开头，意味着它是个物品ID集
					string itemIdSetId = requiredItemId[1..];
					if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
					{
						LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
						continue;
					}
					long itemsGot = idSetRegistryObject.IDs.Sum(consumeItemIdInSet => containerData.ItemCounts[consumeItemIdInSet]);
					if (itemsGot < requiredItemCount) return false;
				}
				else
				{
					// 否则，意味着它只是个物品
					if (!containerData.ItemCounts.TryGetValue(requiredItemId, out long haveItemCount)) return false;
					if (haveItemCount < requiredItemCount) return false;
				}
			}
			//消耗物品
			foreach ((string requiredItemId, long requiredItemCount) in containerData.ItemCounts)
			{
				if (requiredItemId.StartsWith('#'))
				{
					// 如果物品ID以#开头，意味着它是个物品ID集
					string itemIdSetId = requiredItemId[1..];
					if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
					{
						LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
						continue;
					}
					long itemCountForConsume = requiredItemCount;
					foreach (string consumeItemIdInSet in idSetRegistryObject.IDs)
					{
						long maxConsumeOnThis = Math.Clamp(Math.Min(itemCountForConsume, containerData.ItemCounts[consumeItemIdInSet]), 0L, long.MaxValue);
						if (maxConsumeOnThis == 0L) continue;
						long countInThisContainer = containerData.ItemCounts[consumeItemIdInSet];
						countInThisContainer -= maxConsumeOnThis;
						if (countInThisContainer <= 0L) containerData.ItemCounts.Remove(consumeItemIdInSet);
						else containerData.ItemCounts[consumeItemIdInSet] = countInThisContainer;
						itemCountForConsume -= maxConsumeOnThis;
						//清除物品实例
						if (!QueryContainerDataIsSpaceContainerSync(containerData, out _, out SpaceData spaceData)) continue;
						if (!spaceData.InstanceItemGuids.TryGetValue(requiredItemId, out HashSet<Guid> guids)) continue;
						List<Guid> guidsList = guids.ToList();
						for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
						guids.IntersectWith(guidsList.ToHashSet());
					}
				}
				else
				{
					// 否则，它是一个普通物品
					long maxConsumeOnThis = Math.Clamp(requiredItemCount, 0L, long.MaxValue); // 钳制在0及以上，防止减负数
					if (maxConsumeOnThis == 0L) continue;
					long countInThisContainer = containerData.ItemCounts[requiredItemId];
					countInThisContainer -= maxConsumeOnThis;
					if (countInThisContainer <= 0L) containerData.ItemCounts.Remove(requiredItemId);
					else containerData.ItemCounts[requiredItemId] = countInThisContainer;
					//清除物品实例
					if (!QueryContainerDataIsSpaceContainerSync(containerData, out _, out SpaceData spaceData)) continue; //如果对应叶子容器不属于空间容器，则它的物品没有对应的物品实例，所以不需要也无法进行实例清除，这种情况属于一种游戏资源的设计失误。
					if (!spaceData.InstanceItemGuids.TryGetValue(requiredItemId, out HashSet<Guid> guids)) continue;
					List<Guid> guidsList = guids.ToList();
					for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
					guids.IntersectWith(guidsList.ToHashSet());
				}
			}
		}
		return true;
	}

	/// <summary>
	/// 尝试从给定的容器数据中消耗物品，并返回是否成功消耗要求的物品，如果给定的容器数据不满足要求的物品数量则不会消耗物品。
	/// 方法的时间复杂度近似O(n)，n代表要求消耗的物品类型的总数。
	/// 本方法不会对传入的容器数据做非<c>null</c>检测，请提前做好检测。
	/// </summary>
	/// <param name="containerData">要消耗物品的容器实例。</param>
	/// <param name="itemCountsForConsume">要消耗的物品的数量，键为物品ID(允许使用物品ID集)，值为物品数量，0或负数的物品数量不会消耗对应物品，但会要求该物品可在遍历的容器实例中存在(库存数量大于0)。</param>
	/// <returns>是否成功消耗要求的物品数量。</returns>
	/// <remarks>本方法非线程安全设计，如果给定容器数据直接来自存档数据，请在外层做好互斥锁锁定。</remarks>
	private bool tryConsumeItemsForContainerSync([DisallowNull] ContainerData containerData, Dictionary<string, long> itemCountsForConsume)
	{
		//检查物品是否满足
		foreach ((string requiredItemId, long requiredItemCount) in itemCountsForConsume)
		{
			if (requiredItemId.StartsWith('#'))
			{
				// 如果物品ID以#开头，意味着它是个物品ID集
				string itemIdSetId = requiredItemId[1..];
				if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
				{
					LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
					continue;
				}
				long itemsGot = idSetRegistryObject.IDs.Sum(consumeItemIdInSet => containerData.ItemCounts[consumeItemIdInSet]);
				if (itemsGot < requiredItemCount) return false;
			}
			else
			{
				// 否则，意味着它只是个物品
				if (!containerData.ItemCounts.TryGetValue(requiredItemId, out long haveItemCount)) return false;
				if (haveItemCount < requiredItemCount) return false;
			}
		}
		//消耗物品
		foreach ((string requiredItemId, long requiredItemCount) in itemCountsForConsume)
		{
			if (requiredItemId.StartsWith('#'))
			{
				// 如果物品ID以#开头，意味着它是个物品ID集
				string itemIdSetId = requiredItemId[1..];
				if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
				{
					LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
					continue;
				}
				long itemCountForConsume = requiredItemCount;
				foreach (string consumeItemIdInSet in idSetRegistryObject.IDs)
				{
					long maxConsumeOnThis = Math.Clamp(Math.Min(itemCountForConsume, containerData.ItemCounts[consumeItemIdInSet]), 0L, long.MaxValue);
					if (maxConsumeOnThis == 0L) continue;
					long countInThisContainer = containerData.ItemCounts[consumeItemIdInSet];
					countInThisContainer -= maxConsumeOnThis;
					if (countInThisContainer <= 0L) containerData.ItemCounts.Remove(consumeItemIdInSet);
					else containerData.ItemCounts[consumeItemIdInSet] = countInThisContainer;
					itemCountForConsume -= maxConsumeOnThis;
					//清除物品实例
					if (!QueryContainerDataIsSpaceContainerSync(containerData, out _, out SpaceData spaceData)) continue;
					if (!spaceData.InstanceItemGuids.TryGetValue(requiredItemId, out HashSet<Guid> guids)) continue;
					List<Guid> guidsList = guids.ToList();
					for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
					guids.IntersectWith(guidsList.ToHashSet());
				}
			}
			else
			{
				// 否则，它是一个普通物品
				long maxConsumeOnThis = Math.Clamp(requiredItemCount, 0L, long.MaxValue); // 钳制在0及以上，防止减负数
				if (maxConsumeOnThis == 0L) continue;
				long countInThisContainer = containerData.ItemCounts[requiredItemId];
				countInThisContainer -= maxConsumeOnThis;
				if (countInThisContainer <= 0L) containerData.ItemCounts.Remove(requiredItemId);
				else containerData.ItemCounts[requiredItemId] = countInThisContainer;
				//清除物品实例
				if (!QueryContainerDataIsSpaceContainerSync(containerData, out _, out SpaceData spaceData)) continue; //如果对应叶子容器不属于空间容器，则它的物品没有对应的物品实例，所以不需要也无法进行实例清除，这种情况属于一种游戏资源的设计失误。
				if (!spaceData.InstanceItemGuids.TryGetValue(requiredItemId, out HashSet<Guid> guids)) continue;
				List<Guid> guidsList = guids.ToList();
				for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
				guids.IntersectWith(guidsList.ToHashSet());
			}
		}
		return true;
	}

	/// <summary>
	/// 尝试向给定GUID的容器中添加物品，并返回是否成功添加给定的物品，如果给定的容器物品数量溢出也将成功添加物品。
	/// 方法的时间复杂度近似O(n)，n代表要求添加的物品类型的总数。
	/// 如果给定的GUID是<c>Guid.Empty</c>，则直接取消本次操作，并返回<c>false</c>。
	/// </summary>
	/// <param name="containerGuid">要添加物品的容器实例的GUID。</param>
	/// <param name="itemCountsForAdd">要添加的物品的数量，键为物品ID，值为物品数量，0或负数的物品数量不会执行操作。</param>
	/// <param name="itemCountsOverflow">因容器容量已满而未能添加的溢出物品。</param>
	/// <returns>是否成功添加给定的物品。在找不到符合给定GUID的容器实例或无法获取该容器实例所属的物品ID或无法在注册表中寻找到物品ID的注册表项时会返回<c>false</c>。</returns>
	public bool TryAddItemsForContainer(Guid containerGuid, Dictionary<string, long> itemCountsForAdd, out Dictionary<string, long> itemCountsOverflow)
	{
		itemCountsOverflow = [];
		if (containerGuid == Guid.Empty) return false;
		if (QueryGuidIsSpaceContainer(containerGuid, out string spaceId, out SpaceData spaceData))
		{
			if (!UsingGameResource.SpaceRegistry.TryGetValue(spaceId, out SpaceRegistryObject spaceRegistryObject))
			{
				LogTr.Error("log.error.save_data_helper.failed_to_get_space_registry_object_in_game_resource_for_space_id", spaceId);
				return false;
			}
			lock (Lock)
			{
				if (!UsingSaveData.ContainerDatas.TryGetValue(containerGuid, out ContainerData containerData)) return false;
				foreach ((string addItemId, long addItemCount) in itemCountsForAdd)
				{
					long maxStackThisItem = spaceRegistryObject.ItemMaxStacks.GetCountForItem(UsingGameResource.ItemRegistry, addItemId, containerGuid);
					containerData.ItemCounts.TryAdd(addItemId, 0);
					long maxAddThisItem = maxStackThisItem - containerData.ItemCounts[addItemId];
					long itemAddCountActually = Math.Min(addItemCount, maxAddThisItem);
					// 溢出数量记录
					if (itemAddCountActually != addItemCount)
					{
						itemCountsOverflow.TryAdd(addItemId, 0L);
						itemCountsOverflow[addItemId] += addItemCount - itemAddCountActually;
					}
					//
					containerData.ItemCounts[addItemId] += itemAddCountActually;
					bool hasContainerRegistry = UsingGameResource.ContainerRegistry.TryGetValue(addItemId, out ContainerRegistryObject prefillItemContainerRegistryObject);
					bool hasFactoryRegistry = UsingGameResource.FactoryRegistry.TryGetValue(addItemId, out FactoryRegistryObject prefillItemFactoryRegistryObject);
					if (!hasContainerRegistry && !hasFactoryRegistry) continue; //从此往下可确保该物品ID至少有在容器注册表或工厂注册表中被注册成为了一种
					HashSet<Guid> prefillInstanceGuids = []; //空间容器的预装物品实例GUID表
					for (long i = 0; i < itemAddCountActually; i++) //遍历物品数量次，创建复数个实例物品实例
					{
						Guid currentInstanceGuid = Guid.NewGuid(); //创建GUID，待会儿如果容器和工厂同时有，好让它们拥有同一个GUID(而且这是必须的)
						SetNameForInstance(currentInstanceGuid, UsingGameResource.GetItemNameTranslated(addItemId) + "#" + currentInstanceGuid.ToString()[^4..]);
						if (hasContainerRegistry) //检查是否被注册为容器
						{
							//创建容器实例并添加的过程
							SetInstanceObject(InstantiateRegistryObject(prefillItemContainerRegistryObject), currentInstanceGuid);
						}
						if (hasFactoryRegistry) //检查是否被注册为工厂
						{
							//创建工厂实例并添加的过程
							FactoryData factoryData = InstantiateRegistryObject(prefillItemFactoryRegistryObject);
							factoryData.InputContainerGuid = factoryData.OutputContainerGuid = spaceData.SpaceContainerGuid;
							SetInstanceObject(factoryData, currentInstanceGuid);
						}
						prefillInstanceGuids.Add(currentInstanceGuid);
					}
					spaceData.InstanceItemGuids.TryAdd(addItemId, []);
					spaceData.InstanceItemGuids[addItemId].UnionWith(prefillInstanceGuids);
				}
			}
			return true;
		}
		if (!QueryItemIdForGuid(containerGuid, out string itemId))
		{
			Logger.LogError(string.Format(Localization.Tr("log.error.save_data_helper.failed_to_query_item_id_for_guid"), containerGuid));
			return false;
		}
		if (!UsingGameResource.ContainerRegistry.TryGetValue(itemId, out ContainerRegistryObject containerRegistryObject))
		{
			Logger.LogError(string.Format(Localization.Tr("log.error.save_data_helper.failed_to_get_container_registry_object_in_game_resource_for_item_id"), itemId));
			return false;
		}
		lock (Lock)
		{
			if (!UsingSaveData.ContainerDatas.TryGetValue(containerGuid, out ContainerData containerData)) return false;
			foreach ((string addItemId, long addItemCount) in itemCountsForAdd)
			{
				long maxStackThisItem = containerRegistryObject.ItemMaxStacks.GetCountForItem(UsingGameResource.ItemRegistry, addItemId, containerGuid);
				long maxAddThisItem = maxStackThisItem - containerData.ItemCounts[addItemId];
				containerData.ItemCounts[addItemId] += Math.Min(addItemCount, maxAddThisItem);
			}
		}
		return true;
	}

	/// <summary>
	/// 尝试向给定GUID的容器中添加物品，并返回是否成功添加给定的物品，如果给定的容器物品数量溢出也将成功添加物品。
	/// 方法的时间复杂度近似O(n)，n代表要求添加的物品类型的总数。
	/// 如果给定的GUID是<c>Guid.Empty</c>，则直接取消本次操作，并返回<c>false</c>。
	/// </summary>
	/// <param name="containerGuid">要添加物品的容器实例的GUID。</param>
	/// <param name="itemCountsForAdd">要添加的物品的数量，键为物品ID，值为物品数量，0或负数的物品数量不会执行操作。</param>
	/// <param name="itemCountsOverflow">因容器容量已满而未能添加的溢出物品。</param>
	/// <returns>是否成功添加给定的物品。在找不到符合给定GUID的容器实例或无法获取该容器实例所属的物品ID或无法在注册表中寻找到物品ID的注册表项时会返回<c>false</c>。</returns>
	/// <remarks><c>TryAddItemsForContainer()</c>的同步版本，请确保在其外部上互斥锁。</remarks>
	public bool TryAddItemsForContainerSync(Guid containerGuid, Dictionary<string, long> itemCountsForAdd, out Dictionary<string, long> itemCountsOverflow)
	{
		itemCountsOverflow = [];
		if (containerGuid == Guid.Empty) return false;
		if (QueryGuidIsSpaceContainer(containerGuid, out string spaceId, out SpaceData spaceData))
		{
			if (!UsingGameResource.SpaceRegistry.TryGetValue(spaceId, out SpaceRegistryObject spaceRegistryObject))
			{
				Logger.LogError(string.Format(Localization.Tr("log.error.save_data_helper.failed_to_get_space_registry_object_in_game_resource_for_space_id"), spaceId));
				return false;
			}
			if (!UsingSaveData.ContainerDatas.TryGetValue(containerGuid, out ContainerData containerData)) return false;
			foreach ((string addItemId, long addItemCount) in itemCountsForAdd)
			{
				if (addItemCount <= 0L) continue;
				long maxStackThisItem = spaceRegistryObject.ItemMaxStacks.GetCountForItem(UsingGameResource.ItemRegistry, addItemId, containerGuid);
				containerData.ItemCounts.TryAdd(addItemId, 0);
				long maxAddThisItem = maxStackThisItem - containerData.ItemCounts[addItemId];
				long itemAddCountActually = Math.Min(addItemCount, maxAddThisItem);
				// 溢出数量记录
				if (itemAddCountActually != addItemCount)
				{
					itemCountsOverflow.TryAdd(addItemId, 0L);
					itemCountsOverflow[addItemId] += addItemCount - itemAddCountActually;
				}
				//
				containerData.ItemCounts[addItemId] += itemAddCountActually;
				bool hasContainerRegistry = UsingGameResource.ContainerRegistry.TryGetValue(addItemId, out ContainerRegistryObject prefillItemContainerRegistryObject);
				bool hasFactoryRegistry = UsingGameResource.FactoryRegistry.TryGetValue(addItemId, out FactoryRegistryObject prefillItemFactoryRegistryObject);
				if (!hasContainerRegistry && !hasFactoryRegistry) continue; //从此往下可确保该物品ID至少有在容器注册表或工厂注册表中被注册成为了一种
				HashSet<Guid> prefillInstanceGuids = []; //空间容器的预装物品实例GUID表
				for (long i = 0; i < itemAddCountActually; i++) //遍历物品数量次，创建复数个实例物品实例
				{
					Guid currentInstanceGuid = Guid.NewGuid(); //创建GUID，待会儿如果容器和工厂同时有，好让它们拥有同一个GUID(而且这是必须的)
					SetNameForInstance(currentInstanceGuid, UsingGameResource.GetItemNameTranslated(addItemId) + "#" + currentInstanceGuid.ToString()[^4..]);
					if (hasContainerRegistry) //检查是否被注册为容器
					{
						//创建容器实例并添加的过程
						SetInstanceObject(InstantiateRegistryObject(prefillItemContainerRegistryObject), currentInstanceGuid);
					}
					if (hasFactoryRegistry) //检查是否被注册为工厂
					{
						//创建工厂实例并添加的过程
						FactoryData factoryData = InstantiateRegistryObject(prefillItemFactoryRegistryObject);
						factoryData.InputContainerGuid = factoryData.OutputContainerGuid = spaceData.SpaceContainerGuid;
						SetInstanceObject(factoryData, currentInstanceGuid);
					}
					prefillInstanceGuids.Add(currentInstanceGuid);
				}
				spaceData.InstanceItemGuids.TryAdd(addItemId, []);
				spaceData.InstanceItemGuids[addItemId].UnionWith(prefillInstanceGuids);
			}
			return true;
		}
		if (!QueryItemIdForGuid(containerGuid, out string itemId))
		{
			Logger.LogError(string.Format(Localization.Tr("log.error.save_data_helper.failed_to_query_item_id_for_guid"), containerGuid));
			return false;
		}
		if (!UsingGameResource.ContainerRegistry.TryGetValue(itemId, out ContainerRegistryObject containerRegistryObject))
		{
			Logger.LogError(string.Format(Localization.Tr("log.error.save_data_helper.failed_to_get_container_registry_object_in_game_resource_for_item_id"), itemId));
			return false;
		}
		lock (Lock)
		{
			if (!UsingSaveData.ContainerDatas.TryGetValue(containerGuid, out ContainerData containerData)) return false;
			foreach ((string addItemId, long addItemCount) in itemCountsForAdd)
			{
				long maxStackThisItem = containerRegistryObject.ItemMaxStacks.GetCountForItem(UsingGameResource.ItemRegistry, addItemId, containerGuid);
				long maxAddThisItem = maxStackThisItem - containerData.ItemCounts[addItemId];
				containerData.ItemCounts[addItemId] += Math.Min(addItemCount, maxAddThisItem);
			}
		}
		return true;
	}
	
	#endregion
	
	#region 仅容器编组 ContainerGroup Only
	
	/// <summary>
	/// 获取所有容器编组的GUID集合。
	/// </summary>
	/// <returns>一个容纳当前所有容器编组GUID的集合。</returns>
	/// <remarks>该方法返回的是副本，不会因存档数据改变而改变，也因此没有跨线程风险。</remarks>
	public IReadOnlyList<Guid> GetAllGuidsForContainerGroups()
	{
		lock (Lock) return UsingSaveData.ContainerGroups.Keys.ToArray();
	}
	
	/// <summary>
	/// 通过GUID获取一个容器编组，可以选择是否要获取复制品。
	/// </summary>
	/// <param name="guid">要查找的GUID。</param>
	/// <param name="containerGroup">查找到的容器编组。</param>
	/// <param name="duplicate">是否要复制获取到的容器编组。</param>
	/// <returns>成功与否，如果没有找到则返回<c>false</c>。</returns>
	public bool GetContainerGroupForGuid(Guid guid, [MaybeNullWhen(false)] out ContainerGroup containerGroup, bool duplicate = true)
	{
		lock (Lock)
		{
			if (!UsingSaveData.ContainerGroups.TryGetValue(guid, out containerGroup)) return false;
			containerGroup = duplicate ? containerGroup.Duplicate() : containerGroup;
		}
		return true;
	}

	/// <summary>
	/// 尝试从给定GUID的容器编组中消耗物品，并返回是否成功消耗要求的物品，如果给定的容器编组不满足要求的物品数量则不会消耗物品。
	/// 方法的时间复杂度为O(n)，n代表给定GUID可探索到的容器的总数。
	/// 如果查找到的容器编组存在嵌套，则会递归进去进一步搜索物品。
	/// </summary>
	/// <param name="containerGroupGuid">要遍历的容器编组的GUID。</param>
	/// <param name="itemCountsForConsume">要消耗的物品的数量，键为物品ID，值为物品数量，0或负数的物品数量不会消耗对应物品，但会要求该物品可在遍历的容器实例或容器编组中存在(库存数量大于0)。</param>
	/// <returns>是否成功消耗要求的物品数量。</returns>
	public bool TryConsumeItemsForContainerGroup(Guid containerGroupGuid, Dictionary<string, long> itemCountsForConsume)
	{
		if (!GetAllLeafContainersInContainerGroup(containerGroupGuid, out HashSet<Guid> leafContainerGuids)) return false;
		// 检查物品是否满足
		Dictionary<string, long> itemCountsGot = [];
		HashSet<ContainerData> leafContainers = [];
		lock (Lock)
		{
			foreach (Guid leafContainerGuid in leafContainerGuids)
			{
				if (!GetContainerForGuidSync(leafContainerGuid, out ContainerData leafContainer, false)) continue;
				leafContainers.Add(leafContainer);
				foreach (string consumeItemId in itemCountsForConsume.Keys)
				{
					itemCountsGot.TryAdd(consumeItemId, 0L);
					if (consumeItemId.StartsWith('#'))
					{
						// 如果物品ID以#开头，意味着它是个物品ID集
						string itemIdSetId = consumeItemId[1..];
						if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
						{
							LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
							continue;
						}
						foreach (string consumeItemIdInSet in idSetRegistryObject.IDs)
						{
							itemCountsGot[consumeItemId] += leafContainer.ItemCounts[consumeItemIdInSet];
						}
					}
					else
					{
						// 否则，意味着它只是个物品
						itemCountsGot[consumeItemId] += leafContainer.ItemCounts[consumeItemId];
					}
				}
			}
			if (itemCountsForConsume.Keys.Any(consumeItemId => itemCountsGot[consumeItemId] < itemCountsForConsume[consumeItemId])) return false;
			// 消耗物品
			foreach (ContainerData leafContainer in leafContainers)
			{
				foreach (string consumeItemId in itemCountsForConsume.Keys)
				{
					if (consumeItemId.StartsWith('#'))
					{
						// 如果物品ID以#开头，意味着它是个物品ID集
						string itemIdSetId = consumeItemId[1..];
						if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
						{
							LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
							continue;
						}
						foreach (string consumeItemIdInSet in idSetRegistryObject.IDs)
						{
							long maxConsumeOnThis = Math.Clamp(Math.Min(itemCountsGot[consumeItemId], leafContainer.ItemCounts[consumeItemIdInSet]), 0, long.MaxValue);
							if (maxConsumeOnThis == 0L) continue;
							long countInThisContainer = leafContainer.ItemCounts[consumeItemIdInSet];
							countInThisContainer -= maxConsumeOnThis;
							if (countInThisContainer <= 0L) leafContainer.ItemCounts.Remove(consumeItemIdInSet);
							else leafContainer.ItemCounts[consumeItemIdInSet] = countInThisContainer;
							itemCountsGot[consumeItemId] -= maxConsumeOnThis;
							//清除物品实例
							if (!QueryContainerDataIsSpaceContainerSync(leafContainer, out _, out SpaceData spaceData)) continue; //如果对应叶子容器不属于空间容器，则它的物品没有对应的物品实例，所以不需要也无法进行实例清除，这种情况属于一种游戏资源的设计失误。
							if (!spaceData.InstanceItemGuids.TryGetValue(consumeItemIdInSet, out HashSet<Guid> guids)) continue;
							List<Guid> guidsList = guids.ToList();
							for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
							guids.IntersectWith(guidsList.ToHashSet());
						}
					}
					else
					{
						// 否则，意味着它只是个物品
						long maxConsumeOnThis = Math.Clamp(Math.Min(itemCountsGot[consumeItemId], leafContainer.ItemCounts[consumeItemId]), 0, long.MaxValue);
						if (maxConsumeOnThis == 0L) continue;
						long countInThisContainer = leafContainer.ItemCounts[consumeItemId];
						countInThisContainer -= maxConsumeOnThis;
						if (countInThisContainer <= 0L) leafContainer.ItemCounts.Remove(consumeItemId);
						else leafContainer.ItemCounts[consumeItemId] = countInThisContainer;
						itemCountsGot[consumeItemId] -= maxConsumeOnThis;
						//清除物品实例
						if (!QueryContainerDataIsSpaceContainerSync(leafContainer, out _, out SpaceData spaceData)) continue; //如果对应叶子容器不属于空间容器，则它的物品没有对应的物品实例，所以不需要也无法进行实例清除，这种情况属于一种游戏资源的设计失误。
						if (!spaceData.InstanceItemGuids.TryGetValue(consumeItemId, out HashSet<Guid> guids)) continue;
						List<Guid> guidsList = guids.ToList();
						for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
						guids.IntersectWith(guidsList.ToHashSet());
					}
				}
			}
		}
		return true;
	}

	/// <summary>
	/// 尝试从给定的容器编组数据中消耗物品，并返回是否成功消耗要求的物品，如果给定的容器编组数据不满足要求的物品数量则不会消耗物品。
	/// 方法的时间复杂度近似O(n)，n代表要求消耗的物品类型的总数。
	/// 本方法不会对传入的容器编组数据做非<c>null</c>检测，请提前做好检测。
	/// </summary>
	/// <param name="containerGroup">要消耗物品的容器编组实例。</param>
	/// <param name="itemCountsForConsume">要消耗的物品的数量，键为物品ID(允许使用物品ID集)，值为物品数量，0或负数的物品数量不会消耗对应物品，但会要求该物品可在遍历的容器实例中存在(库存数量大于0)。</param>
	/// <returns>是否成功消耗要求的物品数量。</returns>
	/// <remarks>本方法非线程安全设计，如果给定容器数据直接来自存档数据，请在外层做好互斥锁锁定。</remarks>
	public bool tryConsumeItemsForContainerGroupSync([DisallowNull] ContainerGroup containerGroup, Dictionary<string, long> itemCountsForConsume)
	{
		// 检查物品是否满足
		Dictionary<string, long> itemCountsGot = []; //建个字典，记录给定容器中收集到的对应物品或物品集的总数
		HashSet<ContainerData> leafContainers = []; //给定容器编组中的所有叶子容器
		foreach (Guid leafContainerGuid in containerGroup.Guids)
		{
			if (!GetContainerForGuidSync(leafContainerGuid, out ContainerData leafContainer, false)) continue;
			leafContainers.Add(leafContainer);
			foreach (string consumeItemId in itemCountsForConsume.Keys)
			{
				itemCountsGot.TryAdd(consumeItemId, 0L);
				if (consumeItemId.StartsWith('#'))
				{
					// 如果物品ID以#开头，意味着它是个物品ID集
					string itemIdSetId = consumeItemId[1..];
					if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
					{
						LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
						continue;
					}
					foreach (string consumeItemIdInSet in idSetRegistryObject.IDs)
					{
						itemCountsGot[consumeItemId] += leafContainer.ItemCounts[consumeItemIdInSet];
					}
				}
				else
				{
					// 否则，意味着它只是个物品
					itemCountsGot[consumeItemId] += leafContainer.ItemCounts[consumeItemId];
				}
			}
		}
		// 检测是否所有收集到的相应物品的数量都满足了要求的数量，如果没有则返回并报告失败
		if (itemCountsForConsume.Keys.Any(consumeItemId => itemCountsGot[consumeItemId] < itemCountsForConsume[consumeItemId])) return false;
		// 消耗物品
		// 接下来，itemCountsGot表示还需扣除的相应物品的数量
		foreach (ContainerData leafContainer in leafContainers) //遍历所有叶子容器
		{
			foreach (string consumeItemId in itemCountsForConsume.Keys) //遍历所有要消耗的物品的ID(或者是物品集ID)
			{
				if (consumeItemId.StartsWith('#'))
				{
					// 如果物品ID以#开头，意味着它是个物品ID集
					string itemIdSetId = consumeItemId[1..];
					if (!UsingGameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
					{
						LogTr.Error("log.error.save_data_helper.failed_to_get_item_id_set_registry_object_in_game_resource_for_item_id_set_id", itemIdSetId);
						continue;
					}
					foreach (string consumeItemIdInSet in idSetRegistryObject.IDs)
					{
						long maxConsumeOnThis = Math.Clamp(Math.Min(itemCountsGot[consumeItemId], leafContainer.ItemCounts[consumeItemIdInSet]), 0, long.MaxValue);
						if (maxConsumeOnThis == 0L) continue;
						long countInThisContainer = leafContainer.ItemCounts[consumeItemIdInSet];
						countInThisContainer -= maxConsumeOnThis;
						if (countInThisContainer <= 0L) leafContainer.ItemCounts.Remove(consumeItemIdInSet);
						else leafContainer.ItemCounts[consumeItemIdInSet] = countInThisContainer;
						itemCountsGot[consumeItemId] -= maxConsumeOnThis;
						//清除物品实例
						if (!QueryContainerDataIsSpaceContainerSync(leafContainer, out _, out SpaceData spaceData)) continue; //如果对应叶子容器不属于空间容器，则它的物品没有对应的物品实例，所以不需要也无法进行实例清除，这种情况属于一种游戏资源的设计失误。
						if (!spaceData.InstanceItemGuids.TryGetValue(consumeItemIdInSet, out HashSet<Guid> guids)) continue;
						List<Guid> guidsList = guids.ToList();
						for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
						guids.IntersectWith(guidsList.ToHashSet());
					}
				}
				else
				{
					// 否则，意味着它只是个物品
					long maxConsumeOnThis = Math.Clamp(Math.Min(itemCountsGot[consumeItemId], leafContainer.ItemCounts[consumeItemId]), 0, long.MaxValue);
					if (maxConsumeOnThis == 0L) continue;
					long countInThisContainer = leafContainer.ItemCounts[consumeItemId];
					countInThisContainer -= maxConsumeOnThis;
					if (countInThisContainer <= 0L) leafContainer.ItemCounts.Remove(consumeItemId);
					else leafContainer.ItemCounts[consumeItemId] = countInThisContainer;
					itemCountsGot[consumeItemId] -= maxConsumeOnThis;
					//清除物品实例
					if (!QueryContainerDataIsSpaceContainerSync(leafContainer, out _, out SpaceData spaceData)) continue; //如果对应叶子容器不属于空间容器，则它的物品没有对应的物品实例，所以不需要也无法进行实例清除，这种情况属于一种游戏资源的设计失误。
					if (!spaceData.InstanceItemGuids.TryGetValue(consumeItemId, out HashSet<Guid> guids)) continue;
					List<Guid> guidsList = guids.ToList();
					for (int i = 0; i < maxConsumeOnThis || guidsList.Count <= 0; i++) guidsList.RemoveAt(guidsList.Count - 1);
					guids.IntersectWith(guidsList.ToHashSet());
				}
			}
		}
		return true;
	}

	/// <summary>
	/// 尝试向给定的容器编组实例中添加物品，并返回是否成功添加给定的物品，如果给定的容器实例物品数量溢出也将成功添加物品。
	/// 方法的时间复杂度近似O(n)，n代表要求添加的物品类型的总数。
	/// </summary>
	/// <param name="containerGroup">要添加物品的容器编组实例。</param>
	/// <param name="itemCountsForAdd">要添加的物品的数量，键为物品ID，值为物品数量，0或负数的物品数量不会执行操作。</param>
	/// <param name="itemCountsOverflow">因容器容量已满而未能添加的溢出物品。</param>
	/// <returns>是否成功添加给定的物品。在找不到符合给定GUID的容器实例或无法获取该容器实例所属的物品ID或无法在注册表中寻找到物品ID的注册表项时会返回<c>false</c>。</returns>
	/// <remarks>本方法非线程安全设计，如果给定容器编组数据直接来自存档数据，请在外层做好互斥锁锁定。</remarks>
	public bool TryAddItemsForContainerGroupSync([DisallowNull] ContainerGroup containerGroup, Dictionary<string, long> itemCountsForAdd, out Dictionary<string, long> itemCountsOverflow)
	{
		itemCountsOverflow = [];
		if (!GetAllLeafContainersInContainerGroup(containerGroup, out HashSet<Guid> leafContainerGuids)) return false;
		bool success = true;
		foreach (Guid leafContainerGuid in leafContainerGuids)
		{
			success = TryAddItemsForContainerSync(leafContainerGuid, itemCountsForAdd, out Dictionary<string, long> thisItemCountsOverflow) && success;
			foreach ((string overflowItemId, long overflowItemCount) in thisItemCountsOverflow)
			{
				itemCountsOverflow.TryAdd(overflowItemId, 0L);
				itemCountsOverflow[overflowItemId] += overflowItemCount;
			}
		}
		return success;
	}
	
	#endregion
	
	#endregion
	
	#region 工厂访问 Factory Accessing
	
	/// <summary>
	/// 通过GUID获取一个工厂实例，可以选择是否要获取复制品。
	/// </summary>
	/// <param name="factoryGuid">要查找的GUID。</param>
	/// <param name="factoryData">查找到的工厂实例。</param>
	/// <param name="duplicate">是否要复制获取到的工厂实例，如果读写非复制的实例可能导致线程不安全问题，除非清楚在做什么，否则一律使用复制品。</param>
	/// <returns>成功与否，如果没有找到则返回<c>false</c>。</returns>
	public bool GetFactoryForGuid(Guid factoryGuid, [MaybeNullWhen(false)] out FactoryData factoryData, bool duplicate = true)
	{
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out factoryData)) return false;
			factoryData = duplicate ? factoryData.Duplicate() : factoryData;
		}
		return true;
	}

	/// <summary>
	/// 尝试为持有特定GUID的注册为手动配方下单器的工厂实例向配方队列中添加一个配方ID，对应配方下单器数据会被强制追加相应配方ID，因此该配方是否是该配方下单器允许的范畴需要由调用方自行作出判断。
	/// </summary>
	/// <param name="factoryGuid">要添加配方进队列的工厂实例的GUID。</param>
	/// <param name="recipeId">要添加的配方ID。</param>
	/// <param name="blockIfOutOfCapacity">是否容许超出容量，如果为<c>true</c>，则本方法会额外地进行容量判断，并在超额入队时抛弃本次操作。并且额外地会在未能查找到工厂物品ID、未能获取工厂注册表项、对应工厂的配方下单器不是可存储型的情况下直接返回<c>false</c>。</param>
	/// <returns>成功与否，如果没有找到对应工厂或者存在对象未能被查找到的情况则返回<c>false</c>，若<c>blockIfOutOfCapacity</c>为<c>true</c>，则会在因超出容量而遭拒绝时返回<c>false</c>。</returns>
	public bool TryEnqueueRecipeForManualFactory(Guid factoryGuid, string recipeId, bool blockIfOutOfCapacity)
	{
		// 需要检查上限的差分
		if (blockIfOutOfCapacity)
		{
			if (!GetFactoryRegistryObjectFromGuid(factoryGuid, out FactoryRegistryObject factoryRegistryObject))
			{
				LogTr.Error("log.warning.save_data_helper.failed_to_get_factory_registry_object_for_factory_guid", factoryGuid.ToString());
				return false;
			}
			if (factoryRegistryObject.RecipeOrder is not RecipeOrderStorable recipeOrderStorable)
			{
				LogTr.Error("log.error.save_data_helper.the_recipe_order_of_factory_registry_object_of_factory_with_guid_is_not_recipe_order_storable", factoryGuid.ToString());
				return false;
			}
			lock (Lock)
			{
				if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
				long storeSize = 0;
				if (recipeOrderStorable.StoreSize is not null)
				{
					storeSize = recipeOrderStorable.StoreSize.GetNumber(factoryGuid);
				}
				if (factoryData.RecipeOrderData.DataQueueString.Count >= storeSize)
				{
					Logger.LogInfo(Localization.Tr("log.info.save_data_helper.target_recipe_order_storable_is_full"));
					return false;
				}
				factoryData.RecipeOrderData.DataQueueString.Enqueue(recipeId);
			}
			return true;
		}
		// 不需要检查上限的差分
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
			factoryData.RecipeOrderData.DataQueueString.Enqueue(recipeId);
		}
		return true;
	}

	/// <summary>
	/// 尝试从给定GUID的工厂实例的手动配方下单器的配方队列中移除特定索引位置的配方任务。
	/// </summary>
	/// <param name="factoryGuid">要从队列移除配方的工厂实例的GUID。</param>
	/// <param name="indexOfRecipe">要移除的配方的索引，从<c>0</c>开始代表排在最后的配方，随数字增加而向前移动。例如队列状态为[A, B, C]，A将会是接下来执行的配方，此时索引<c>0</c>代表C、索引2代表A。</param>
	/// <returns>成功与否，如果没有找到对应工厂或者存在对象未能被查找到的情况则返回<c>false</c>。若给定的索引超出队列长度，则也返回<c>false</c>。</returns>
	/// <remarks>注意，本方法不会验证给定工厂是否属于手动配方下单器，而是直接对其配方下单器数据进行操作。</remarks>
	public bool TryRemoveRecipeFromQueueForManualFactory(Guid factoryGuid, int indexOfRecipe)
	{
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
			if (indexOfRecipe >= factoryData.RecipeOrderData.DataQueueString.Count) return false;
			string[] array = factoryData.RecipeOrderData.DataQueueString.ToArray();
			indexOfRecipe = array.Length - indexOfRecipe - 1;
			factoryData.RecipeOrderData.DataQueueString.Clear();
			for (int i = 0; i < array.Length; i++)
			{
				if (i == indexOfRecipe) continue;
				factoryData.RecipeOrderData.DataQueueString.Enqueue(array[i]);
			}
		}
		return true;
	}

	/// <summary>
	/// 尝试为持有特定GUID的工厂实例设置配方ID，对应工厂将被强制设置为相应ID，因此配方是否可用于对应工厂需要由调用方自行作出判断。
	/// 不会与配方下单器及其实例数据交互。
	/// 如果要设置的配方ID与原本该工厂的配方ID一致，则不会更新该工厂的数据，同时也返回<c>true</c>。
	/// </summary>
	/// <param name="factoryGuid">要设置配方的工厂实例的GUID。</param>
	/// <param name="recipeId">要设置为的配方ID。</param>
	/// <returns>成功与否，如果没有找到对应工厂则返回<c>false</c>。</returns>
	public bool TrySetRecipeForFactory(Guid factoryGuid, string recipeId)
	{
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
			return setRecipeForFactoryData(factoryGuid, factoryData, recipeId);
		}
	}

	/// <summary>
	/// 尝试使持有特定GUID的工厂实例运行其配方下单器，将会影响对应的工厂数据和对应的配方下单器数据。
	/// </summary>
	/// <param name="factoryGuid">要运行配方下单器的工厂实例的GUID。</param>
	/// <param name="cancelIfStarted">是否在对应工厂已开始的情况下取消本次操作。</param>
	/// <returns>成功与否，如果没有找到对应工厂或者存在对象未能被查找到的情况则返回<c>false</c>。</returns>
	public bool TryRunRecipeOrderForFactory(Guid factoryGuid, bool cancelIfStarted)
	{
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
			if (cancelIfStarted && factoryData.WasWorking) return true;
			if (!GetFactoryRegistryObjectFromGuidSync(factoryGuid, out FactoryRegistryObject factoryRegistryObject))
			{
				LogTr.Error("log.warning.save_data_helper.failed_to_get_factory_registry_object_for_factory_guid", factoryGuid.ToString());
				return false;
			}
			if (factoryRegistryObject.RecipeOrder is not { } recipeOrder) return false;
			string recipeId = recipeOrder.PullRecipe(factoryData.RecipeOrderData.DataListLong, factoryData.RecipeOrderData.DataQueueString);
			return string.IsNullOrEmpty(recipeId) || setRecipeForFactoryData(factoryGuid, factoryData, recipeId);
		}
	}

	/// <summary>
	/// 尝试为持有特定GUID的工厂实例设置输入容器。
	/// </summary>
	/// <param name="factoryGuid">要修改输入容器的工厂实例的GUID。</param>
	/// <param name="containerGuid">输入容器的GUID，允许提供不存在的GUID。</param>
	/// <returns>成功与否，如果没有找到对应工厂则返回<c>false</c>，而输入容器的GUID不会进行校验(允许提供不存在的GUID)。</returns>
	public bool TrySetInputContainerForFactory(Guid factoryGuid, Guid containerGuid)
	{
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
			factoryData.InputContainerGuid = containerGuid;
			return true;
		}
	}
	
	/// <summary>
	/// 尝试为持有特定GUID的工厂实例设置输出容器。
	/// </summary>
	/// <param name="factoryGuid">要修改输出容器的工厂实例的GUID。</param>
	/// <param name="containerGuid">输出容器的GUID，允许提供不存在的GUID。</param>
	/// <returns>成功与否，如果没有找到对应工厂则返回<c>false</c>，而输入容器的GUID不会进行校验(允许提供不存在的GUID)。</returns>
	public bool TrySetOutputContainerForFactory(Guid factoryGuid, Guid containerGuid)
	{
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
			factoryData.OutputContainerGuid = containerGuid;
			return true;
		}
	}
	
	/// <summary>
	/// 获取所有工厂的GUID集合。
	/// </summary>
	/// <returns>一个容纳当前所有工厂GUID的集合。</returns>
	/// <remarks>该方法返回的是副本，不会因存档数据改变而改变，也因此没有跨线程风险。</remarks>
	public ICollection<Guid> GetAllGuidsForFactories()
	{
		lock (Lock) return [..UsingSaveData.FactoryDatas.Keys];
	}

	/// <summary>
	/// 尝试取消持有特定GUID的工厂当前正在执行的订单，不会返还物品(因为不好做，配方的输入物品可能可变，如果要返还的话还得存储扣了多少)。
	/// </summary>
	/// <param name="factoryGuid">要取消订单的工厂的GUID。</param>
	/// <param name="index">要取消的订单的索引，为0时代表当前正执行的订单，为1时代表接下来一个订单，以此类推。</param>
	/// <returns>成功与否，如果没有找到对应工厂或者存在对象未能被查找到的情况则返回<c>false</c>，但即使给定索引的订单不存在也会返回<c>true</c>。</returns>
	public bool TryCancelOrderForFactory(Guid factoryGuid, int index)
	{
		lock (Lock)
		{
			if (!UsingSaveData.FactoryDatas.TryGetValue(factoryGuid, out FactoryData factoryData)) return false;
			if (index == 0)
			{
				factoryData.IngredientsConsumed = false;
				factoryData.CurrentRecipe = string.Empty;
				factoryData.RecipeWorkedTicks = 0L;
				factoryData.RecipeRequiredTicks = 0L;
				return true;
			}
			Queue<string> queue = factoryData.RecipeOrderData.DataQueueString;
			if (index >= queue.Count) return true;
			int loopCount = queue.Count;
			for (int i = 0; i < loopCount; i++)
			{
				if (i == index)
				{
					queue.Dequeue();
					continue;
				}
				queue.Enqueue(queue.Dequeue());
			}
			return true;
		}
	}

	/// <summary>
	/// 内部专用-直接给工厂数据设置配方。
	/// </summary>
	/// <param name="factoryGuid">要设置配方的工厂GUID。</param>
	/// <param name="factoryData">要设置配方的工厂数据。</param>
	/// <param name="recipeId">要设置为的配方ID。</param>
	/// <returns>是否成功设置，如果给定配方符合原本已有的配方也将返回<c>true</c>。</returns>
	private bool setRecipeForFactoryData(Guid factoryGuid, FactoryData factoryData, string recipeId)
	{
		// 设置配方
		if (recipeId == string.Empty || recipeId == factoryData.CurrentRecipe)
		{
			Logger.LogInfo(Localization.Tr("log.info.save_data_helper.canceled_to_set_recipe_for_factory_data_because_the_new_recipe_is_empty_or_same_as_original"));
			return true;
		}
		if (!UsingGameResource.RecipeRegistry.TryGetValue(recipeId, out RecipeRegistryObject recipeRegistryObject))
		{
			Logger.LogError(string.Format(Localization.Tr("log.error.save_data_helper.failed_to_get_recipe_registry_object_in_game_resource_for_recipe_id"), recipeId));
			return false;
		}
		factoryData.CurrentRecipe = recipeId;
		factoryData.RecipeStartTime = DateTime.UtcNow;
		factoryData.RecipeWorkedTicks = 0L;
		factoryData.RecipeRequiredTicks = recipeRegistryObject.RequiredSeconds.GetNumber(factoryGuid) * TimeSpan.TicksPerSecond;
		factoryData.IngredientsConsumed = false;
		return true;
	}
	
	#endregion
	
	#region 注册表项实例化 RegistryObject Instantiating
	
	/// <summary>
	/// 从注册表实例化实例物品数据。
	/// </summary>
	/// <param name="containerRegistryObject">想要实例化的容器注册表项。</param>
	/// <returns>实例化的新容器数据。</returns>
	public static ContainerData InstantiateRegistryObject(ContainerRegistryObject containerRegistryObject)
	{
		return new ContainerData();
	}

	/// <summary>
	/// 从注册表实例化实例物品数据。
	/// </summary>
	/// <param name="factoryRegistryObject">想要实例化的工厂注册表项。</param>
	/// <returns>实例化的新工厂数据。</returns>
	public static FactoryData InstantiateRegistryObject(FactoryRegistryObject factoryRegistryObject)
	{
		FactoryData result = new()
		{
			RecipeOrderData = new RecipeOrderData(),
			FactoryMode = factoryRegistryObject.IngredientRequireMode,
		};
		return result;
	}
	
	#endregion
	
	#region 存档初始化 SaveData Initializing
	
	/// <summary>
	/// 初始化整个存档，如果现有存档已有数据将不会清空，字典数据进行覆盖操作。
	/// </summary>
	public void InitWholeSave()
	{
		InitMetaData();
		InitSpaces();
	}

	/// <summary>
	/// 初始化存档的元数据部分
	/// </summary>
	public void InitMetaData()
	{
		lock (Lock)
		{
			UsingSaveData.GameID = UsingGameResource.GameID;
			UsingSaveData.GameVersion = UsingGameResource.GameVersion;
			UsingSaveData.LastUpdateUtcTick = TimeHelper.GetUtcNowTick();
		}
	}
	
	#endregion
	
	#region 空间操作 Space Operating
	
	/// <summary>
	/// 初始化空间，通过游戏资源的空间注册表为存档数据的空间表创建空间数据实例，同时创建空间容器，并添加到容器表。
	/// </summary>
	/// <remarks>本方法是间接含锁的。</remarks>
	public void InitSpaces()
	{
		foreach ((string spaceId, SpaceRegistryObject spaceRegistryObject) in UsingGameResource.SpaceRegistry)
		{
			SpaceData newSpaceData = new(); //该空间的空间数据
			ContainerData newSpaceContainerData = new(); //新空间的空间容器的容器数据
			newSpaceData.SpaceContainerGuid = SetInstanceObject(newSpaceContainerData);
			foreach ((string itemId, long itemCount) in spaceRegistryObject.PrefillItems) //设置预装物品
			{
				newSpaceContainerData.ItemCounts[itemId] = itemCount; //设置物品数量
				bool hasContainerRegistry = UsingGameResource.ContainerRegistry.TryGetValue(itemId, out ContainerRegistryObject prefillItemContainerRegistryObject);
				bool hasFactoryRegistry = UsingGameResource.FactoryRegistry.TryGetValue(itemId, out FactoryRegistryObject prefillItemFactoryRegistryObject);
				if (!hasContainerRegistry && !hasFactoryRegistry) continue; //从此往下可确保该物品ID至少有在容器注册表或工厂注册表中被注册成为了一种
				HashSet<Guid> prefillInstanceGuids = []; //空间容器的预装物品实例GUID表
				for (long i = 0; i < itemCount; i++) //遍历物品数量次，创建复数个实例物品实例
				{
					Guid currentInstanceGuid = Guid.NewGuid(); //创建GUID，待会儿如果容器和工厂同时有，好让它们拥有同一个GUID(而且这是必须的)
					SetNameForInstance(currentInstanceGuid, UsingGameResource.GetItemNameTranslated(itemId) + "#" + currentInstanceGuid.ToString()[^4..]);
					if (hasContainerRegistry) //检查是否被注册为容器
					{
						//创建容器实例并添加的过程
						SetInstanceObject(InstantiateRegistryObject(prefillItemContainerRegistryObject), currentInstanceGuid);
					}
					if (hasFactoryRegistry) //检查是否被注册为工厂
					{
						//创建工厂实例并添加的过程
						FactoryData factoryData = InstantiateRegistryObject(prefillItemFactoryRegistryObject);
						factoryData.InputContainerGuid = factoryData.OutputContainerGuid = newSpaceData.SpaceContainerGuid;
						SetInstanceObject(factoryData, currentInstanceGuid);
					}
					prefillInstanceGuids.Add(currentInstanceGuid);
				}
				newSpaceData.InstanceItemGuids[itemId] = prefillInstanceGuids;
			}
			SetNameForInstance(newSpaceData.SpaceContainerGuid, Localization.Tr("space_container")); //给空间容器实例设置名字
			if (spaceRegistryObject.SpaceFactory is { } spaceFactoryRegistryObject)
			{
				FactoryData newSpaceFactoryData = InstantiateRegistryObject(spaceFactoryRegistryObject);
				newSpaceFactoryData.InputContainerGuid = newSpaceFactoryData.OutputContainerGuid = newSpaceData.SpaceContainerGuid;
				newSpaceData.SpaceFactoryGuid = SetInstanceObject(newSpaceFactoryData);
				SetNameForInstance(newSpaceData.SpaceFactoryGuid, Localization.Tr("space_factory"));
			}
			AddSpaceData(spaceId, newSpaceData);
		}
	}

	public void AddSpaceData(string spaceId, SpaceData spaceData)
	{
		lock (Lock)
		{
			UsingSaveData.SpaceDatas[spaceId] = spaceData;
		}
	}
	
	#endregion

	/// <summary>
	/// 用于标记本辅助器已失效的bool，其他消费者应当保持适当的频率检查本变量，如果本变量为true，则代表本实例已经失效、不要再用了。
	/// 理论上谁都能设置，但标准的设置权在SaveAccess手里。
	/// </summary>
	public bool death = false;
}