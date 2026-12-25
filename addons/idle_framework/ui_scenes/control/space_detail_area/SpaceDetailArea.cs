#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IdleFramework.Core;
using IdleFramework.Global;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]空间详细区域容器，在详细区域面板(DetailArea)显示的代表一个空间的所有内容的面板
/// </summary>
[GlobalClass]
public partial class SpaceDetailArea : ScrollContainer, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/space_detail_area/space_detail_area.tscn");

	public VBoxContainer NContentContainer;
	public Button NExpandAllButton;
	public Button NFoldAllButton;
	public ContainerItemContainer NSpaceContainerItemContainer;
	public FactoryItemContainer NSpaceFactoryItemContainer;
	public readonly Dictionary<Guid, FactoryItemContainer> NFactoryItemContainers = [];
	public readonly Dictionary<Guid, ContainerItemContainer> NContainerItemContainers = [];

	/// <summary>
	/// 对应的空间ID
	/// </summary>
	public string SpaceId { get; set; }
	
	public override void _Notification(int what)
	{
		switch ((long)what)
		{
			case NotificationSceneInstantiated:
				NContentContainer = GetNode<VBoxContainer>("VBC/ContentContainer");
				NExpandAllButton = GetNode<Button>("VBC/ButtonBar/ExpandAllButton");
				NExpandAllButton.Text = Localization.Tr("ui_scene_control.expand_all");
				NExpandAllButton.Pressed += ExpandAllContent;
				NFoldAllButton = GetNode<Button>("VBC/ButtonBar/FoldAllButton");
				NFoldAllButton.Text = Localization.Tr("ui_scene_control.fold_all");
				NFoldAllButton.Pressed += FoldAllContent;
				break;
		}
	}
	
	/// <summary>
	/// 更新详细区域容器。
	/// </summary>
	/// <param name="saveDataHelper">要使用的存档数据辅助器。</param>
	public void Update(SaveDataHelper saveDataHelper)
	{
		CollectAndPlaceElements(saveDataHelper);
		if (IsInstanceValid(NSpaceContainerItemContainer)) NSpaceContainerItemContainer.Update(saveDataHelper);
		HashSet<Guid> invalidGuids = [];
		foreach ((Guid guid, ContainerItemContainer containerItemContainer) in NContainerItemContainers)
		{
			if (IsInstanceValid(containerItemContainer))
			{
				containerItemContainer.Update(saveDataHelper);
				continue;
			}
			invalidGuids.Add(guid);
		}
		foreach ((Guid guid, FactoryItemContainer factoryItemContainer) in NFactoryItemContainers)
		{
			if (IsInstanceValid(factoryItemContainer))
			{
				factoryItemContainer.Update(saveDataHelper);
				continue;
			}
			invalidGuids.Add(guid);
		}
		foreach (Guid guid in invalidGuids)
		{
			NContainerItemContainers.Remove(guid);
			NFactoryItemContainers.Remove(guid);
		}
		if (IsInstanceValid(NSpaceFactoryItemContainer)) NSpaceFactoryItemContainer.Update(saveDataHelper);
	}

	/// <summary>
	/// 折叠所有内容容器。
	/// </summary>
	public void FoldAllContent()
	{
		foreach (ContainerItemContainer containerItemContainer in NContainerItemContainers.Values) containerItemContainer.Fold();
		foreach (FactoryItemContainer factoryItemContainer in NFactoryItemContainers.Values) factoryItemContainer.Fold();
		if (IsInstanceValid(NSpaceContainerItemContainer)) NSpaceContainerItemContainer.Fold();
		if (IsInstanceValid(NSpaceFactoryItemContainer)) NSpaceFactoryItemContainer.Fold();
	}

	/// <summary>
	/// 展开所有内容容器。
	/// </summary>
	public void ExpandAllContent()
	{
		foreach (ContainerItemContainer containerItemContainer in NContainerItemContainers.Values) containerItemContainer.Expand();
		foreach (FactoryItemContainer factoryItemContainer in NFactoryItemContainers.Values) factoryItemContainer.Expand();
		if (IsInstanceValid(NSpaceContainerItemContainer)) NSpaceContainerItemContainer.Expand();
		if (IsInstanceValid(NSpaceFactoryItemContainer)) NSpaceFactoryItemContainer.Expand();
	}

	/// <summary>
	/// 收集并放置元素，从存档数据中寻找目前场景中不存在的内容并添加进去。
	/// </summary>
	/// <param name="saveDataHelper">要使用的存档数据辅助器。</param>
	public void CollectAndPlaceElements(SaveDataHelper saveDataHelper)
	{
		if (!saveDataHelper.GetAllInstanceGuidsOfItemsInSpace(SpaceId, out Dictionary<string, HashSet<Guid>> instanceItemGuids))
		{
			Logger.LogError(Localization.Tr("log.error.ui_scene_control_space_detail_area.failed_to_get_all_instance_guids_for_space_id_owned"));
			return;
		}
		GameResource gameResource = saveDataHelper.UsingGameResource;
		string spaceNameTranslated = gameResource.GetSpaceNameTranslated(SpaceId);
		if (!IsInstanceValid(NSpaceContainerItemContainer) && saveDataHelper.GetSpaceContainerGuidForSpace(SpaceId, out Guid spaceContainerGuid))
		{
			ContainerItemContainer spaceContainerItemContainer = ContainerItemContainer.Create();
			spaceContainerItemContainer.ContainerGuid = spaceContainerGuid;
			spaceContainerItemContainer.Name = new StringName("SpaceContainer");
			saveDataHelper.SetNameForInstance(spaceContainerGuid, string.Format(Localization.Tr("ui_scene_control.space_container_name"), spaceNameTranslated));
			NSpaceContainerItemContainer = spaceContainerItemContainer;
			NContentContainer.AddChild(spaceContainerItemContainer);
			spaceContainerItemContainer.FullyUpdate(saveDataHelper);
		}
		if (!IsInstanceValid(NSpaceFactoryItemContainer) && saveDataHelper.GetSpaceFactoryGuidForSpace(SpaceId, out Guid spaceFactoryGuid) && spaceFactoryGuid != Guid.Empty)
		{
			FactoryItemContainer factoryItemContainer = FactoryItemContainer.Create();
			factoryItemContainer.FactoryGuid = spaceFactoryGuid;
			factoryItemContainer.Name = new StringName("SpaceFactory");
			saveDataHelper.SetNameForInstance(spaceFactoryGuid, string.Format(Localization.Tr("ui_scene_control.space_factory_name"), spaceNameTranslated));
			NSpaceFactoryItemContainer = factoryItemContainer;
			NContentContainer.AddChild(factoryItemContainer);
			factoryItemContainer.FullyUpdate(saveDataHelper);
		}
		foreach ((string itemId, HashSet<Guid> itemGuids) in instanceItemGuids)
		{
			if (gameResource.IsFactory(itemId))
			{
				foreach (Guid itemGuid in itemGuids.Where(itemGuid => !NFactoryItemContainers.ContainsKey(itemGuid)))
				{
					Logger.LogInfo(Localization.Tr("log.info.ui_scene_control_space_detail_area.adding_factory_item_container_instance"));
					FactoryItemContainer factoryItemContainer = FactoryItemContainer.Create();
					factoryItemContainer.FactoryGuid = itemGuid;
					NFactoryItemContainers[itemGuid] = factoryItemContainer;
					NContentContainer.AddChild(factoryItemContainer);
					factoryItemContainer.FullyUpdate(saveDataHelper);
				}
			}
			if (gameResource.IsContainer(itemId))
			{
				foreach (Guid itemGuid in itemGuids.Where(itemGuid => !NContainerItemContainers.ContainsKey(itemGuid)))
				{
					Logger.LogInfo(Localization.Tr("log.info.ui_scene_control_space_detail_area.adding_container_item_container_instance"));
					ContainerItemContainer containerItemContainer = ContainerItemContainer.Create();
					containerItemContainer.ContainerGuid = itemGuid;
					NContainerItemContainers[itemGuid] = containerItemContainer;
					NContentContainer.AddChild(containerItemContainer);
					containerItemContainer.FullyUpdate(saveDataHelper);
				}
			}
		}
	}
}
#endif