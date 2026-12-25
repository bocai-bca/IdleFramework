#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
using Godot;
using IdleFramework.Core;
using IdleFramework.Global;
using l10n = IdleFramework.Localization;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]根节点
/// </summary>
[GlobalClass]
public partial class Control : UIScene, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/ui_scene_control.tscn");

	public override Vector2I WindowMinSize => new(960, 720);

	public TextureRect NTopBar_Icon;
	public Label NTopBar_GameName;
	public Button NTopBar_GameButton;
	public Button NTopBar_SaveButton;
	public Button NTopBar_PerformanceButton;
	public HBoxContainer NTopBar_PinnedItemsBar;
	public readonly Dictionary<string, PinnedItem> NPinnedItems = [];
	public VBoxContainer NMainSpace_SpaceButtons;
	public PanelContainer NMainSpace_DetailArea;
	public readonly Dictionary<string, SpaceDetailArea> NSpaceDetailAreas = [];
	public readonly Dictionary<string, SpaceButton> NSpaceButtons = [];
	public PanelContainer NPopupContainer;
	public Panel NUpdateStatusPoint;
	public Button NContainerGroupManagementButton;
	public Button NDebugMenuButton;

	/// <summary>
	/// 一个便于子节点访问的单例设计引用。
	/// </summary>
	public static Control Instance { get; set; }
	/// <summary>
	/// 一个便于子节点访问的弹窗标签页的单例设计引用。
	/// </summary>
	public static TabPopup TabPopupInstance { get; set; }
	
	public override void _Notification(int what)
	{
		switch (what)
		{
			case (int)NotificationSceneInstantiated:
				NTopBar_Icon = GetNode<TextureRect>("VBC/TopBar/VBC/Icon");
				NTopBar_GameName = GetNode<Label>("VBC/TopBar/VBC/Name");
				NTopBar_GameButton = GetNode<Button>("VBC/TopBar/VBC/GameButton");
				NTopBar_GameButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnGameButtonPressed));
				NTopBar_SaveButton = GetNode<Button>("VBC/TopBar/VBC/SaveButton");
				NTopBar_SaveButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnSaveButtonPressed));
				NTopBar_PerformanceButton = GetNode<Button>("VBC/TopBar/VBC/PerformanceButton");
				NTopBar_PerformanceButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnPerformanceButtonPressed));
				NTopBar_PinnedItemsBar = GetNode<HBoxContainer>("VBC/TopBar/VBC/PinnedItemsBar");
				NMainSpace_SpaceButtons = GetNode<VBoxContainer>("VBC/MainSpace/SideBar/SC/SpaceButtons");
				NMainSpace_DetailArea = GetNode<PanelContainer>("VBC/MainSpace/DetailArea");
				NPopupContainer = GetNode<PanelContainer>("PopupContainer");
				TabPopupInstance = GetNode<TabPopup>("PopupContainer/TabPopup");
				TabPopupInstance.Connect(TabPopup.SignalName.AddedTabs, Callable.From((string _) => OnPopupAddedTabs()));
				TabPopupInstance.Connect(TabPopup.SignalName.TabsAllClosed, Callable.From(OnPopupTabsAllClosed));
				NUpdateStatusPoint = GetNode<Panel>("VBC/BottomBar/HBC/UpdateStatusPoint");
				NContainerGroupManagementButton = GetNode<Button>("VBC/BottomBar/HBC/ContainerGroupManagementButton");
				NContainerGroupManagementButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnGroupManagementButtonPressed));
				NDebugMenuButton = GetNode<Button>("VBC/BottomBar/HBC/DebugMenu");
				NDebugMenuButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnDebugMenuButtonPressed));
				NDebugMenuButton.Visible = OS.GetCmdlineUserArgs().Contains("++debug");
				break;
			case (int)NotificationEnterTree:
				NTopBar_GameButton.Text = l10n.Tr("ui_scene_control.game");
				NTopBar_SaveButton.Text = l10n.Tr("ui_scene_control.save", "plural noun");
				NTopBar_PerformanceButton.Text = l10n.Tr("ui_scene_control.performance");
				NContainerGroupManagementButton.Text = l10n.Tr("ui_scene_control.container_group_management");
				NDebugMenuButton.Text = l10n.Tr("ui_scene_control.debug_menu");
				break;
		}
	}

	public override void _Ready()
	{
		Instance = this;
	}

	public override void _Process(double delta)
	{
		NUpdateStatusPoint.SelfModulate = new Color(NUpdateStatusPoint.SelfModulate, (float)Mathf.MoveToward(NUpdateStatusPoint.SelfModulate.A, 0.0f, delta));
	}

	public override void OnGameResourceReady()
	{
		GameResource gameResource = MotherNode.Instance.GameResource;
		NTopBar_Icon.Texture = gameResource.IconTexture;
		NTopBar_GameName.Text = l10n.Tr(gameResource.NameKey);
		foreach ((string spaceId, SpaceRegistryObject spaceRegistryObject) in gameResource.SpaceRegistry)
		{
			SpaceButton spaceButton = SpaceButton.Create();
			spaceButton.Text = l10n.Tr(spaceRegistryObject.NameKey);
			//spaceButton.SpaceID = spaceId;
			spaceButton.Icon = spaceRegistryObject.IconTexture;
			spaceButton.Pressed += () => OnSpaceButtonPressed(spaceId);
			NMainSpace_SpaceButtons.AddChild(spaceButton);
			NSpaceButtons[spaceId] = spaceButton;
			SpaceDetailArea newSpaceDetailArea = SpaceDetailArea.Create();
			newSpaceDetailArea.Name = spaceId;
			newSpaceDetailArea.SpaceId = spaceId;
			NSpaceDetailAreas[spaceId] = newSpaceDetailArea;
			NMainSpace_DetailArea.AddChild(newSpaceDetailArea);
		}
	}

	public override void OnUpdaterDone(SaveDataHelper saveDataHelper)
	{
		NUpdateStatusPoint.SelfModulate = new Color(NUpdateStatusPoint.SelfModulate);
		UpdateUIElements(saveDataHelper);
	}

	public void UpdateUIElements(SaveDataHelper saveDataHelper)
	{
		foreach ((string spaceId, SpaceDetailArea spaceDetailArea) in NSpaceDetailAreas)
		{
			spaceDetailArea.Update(saveDataHelper);
		}
		TabPopupInstance.Update(saveDataHelper);
	}

	public void OnSpaceButtonPressed(string pressedSpaceId)
	{
		foreach ((string detailAreaSpaceId, SpaceDetailArea spaceDetailArea) in NSpaceDetailAreas)
		{
			spaceDetailArea.Visible = detailAreaSpaceId == pressedSpaceId;
		}
	}

	/// <summary>
	/// 信号方法-连接到TabPopup的TabsAllClosed，当其关闭所有标签页时，隐藏PopupContainer
	/// </summary>
	public void OnPopupTabsAllClosed()
	{
		NPopupContainer.Visible = false;
	}

	/// <summary>
	/// 信号方法-连接到TabPopup的AddedTabs，当其打开新标签页时，显示PopupContainer
	/// </summary>
	public void OnPopupAddedTabs()
	{
		NPopupContainer.Visible = true;
	}

	public static void OnGroupManagementButtonPressed()
	{
		TabPopupInstance.TryOpenTabOrPullToAddIfUnexist("ContainerGroupManagement", PopupTabContainerGroupManagement.Create);
	}

	public static void OnDebugMenuButtonPressed()
	{
		TabPopupInstance.TryOpenTabOrPullToAddIfUnexist("DebugMenu", PopupTabDebugMenu.Create);
	}

	public void OnGameButtonPressed()
	{
		
	}
	
	public void OnSaveButtonPressed()
	{
		TabPopupInstance.TryOpenTabOrPullToAddIfUnexist("SaveManagement", PopupTabSaveManagement.Create);
	}

	public void OnPerformanceButtonPressed()
	{
		
	}
}
#endif