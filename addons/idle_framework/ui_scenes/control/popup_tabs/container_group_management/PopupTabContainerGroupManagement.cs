#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
using Godot;
using IdleFramework.Global;
using l10n = IdleFramework.Localization;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]容器编组管理弹窗标签页，用于提供容器编组的制作和管理的功能。
/// </summary>
/// <remarks>此类标签页名称的规范模板为：<c>ContainerGroupManagement</c>。</remarks>
[GlobalClass]
public partial class PopupTabContainerGroupManagement : PopupTabBase, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/popup_tabs/container_group_management/popup_tab_container_group_management.tscn");

	public TabContainer NBasicTC;
	public Label NGroupText;
	public LineEdit NGroupTypeBar;
	public Button NNewGroupButton;
	public Label NConfigText;
	public LineEdit NConfigSearch;
	public VBoxContainer NGroupButtonContainer;
	public VBoxContainer NConfigButtonContainer;
	public readonly List<PopupTabContainerGroupManagementGroupButton> NGroupButtons = [];
	public readonly List<PopupTabContainerSelectorCheckButton> NConfigButtons = [];
	public LineEdit NRenameLine;
	public Button NDeleteGroupButton;
	public Label NChooseGroupFirstTip;
	public Label NCurrentSelectedText;
	public Button NCloseButton;
	
	/// <summary>
	/// 对containersGuidsCache遍历的索引保存。
	/// </summary>
	public int containersGuidsIndexPointer;

	public override void _Notification(int what)
	{
		switch (what)
		{
			case (int)NotificationSceneInstantiated:
				NGroupText = GetNode<Label>("MC/VBC/HBC/GroupList/Text");
				NGroupText.Text = l10n.Tr("ui_scene_control.popup_tab_container_group_management.groups");
				NGroupTypeBar = GetNode<LineEdit>("MC/VBC/HBC/GroupList/TypeBar/TypeBarLineEdit");
				NGroupTypeBar.PlaceholderText = l10n.Tr("ui_scene_control.popup_tab_container_group_management.typebar_bar_placeholder_text");
				NGroupTypeBar.Connect(LineEdit.SignalName.TextSubmitted, Callable.From<string>(OnGroupTypeBarSubmitted));
				NNewGroupButton = GetNode<Button>("MC/VBC/HBC/GroupList/TypeBar/AddNewButton");
				NNewGroupButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnAddNewButtonPressed));
				NNewGroupButton.Text = l10n.Tr("ui_scene_control.popup_tab_container_group_management.new");
				NConfigText = GetNode<Label>("MC/VBC/HBC/GroupDetail/Text");
				NConfigText.Text = l10n.Tr("ui_scene_control.popup_tab_container_group_management.configuration");
				NConfigSearch = GetNode<LineEdit>("MC/VBC/HBC/GroupDetail/Search");
				NConfigSearch.PlaceholderText = l10n.Tr("ui_scene_control.popup_tab_container_group_management.search_bar_placeholder_text");
				NConfigSearch.Connect(LineEdit.SignalName.TextSubmitted, Callable.From<string>(OnConfigSearchSubmitted));
				NGroupButtonContainer = GetNode<VBoxContainer>("MC/VBC/HBC/GroupList/SC/VBC");
				NConfigButtonContainer = GetNode<VBoxContainer>("MC/VBC/HBC/GroupDetail/SC/VBC");
				NRenameLine = GetNode<LineEdit>("MC/VBC/HBC/GroupDetail/RenameLine");
				NRenameLine.Connect(LineEdit.SignalName.TextSubmitted, Callable.From<string>(OnRenameLineSubmitted));
				NDeleteGroupButton = GetNode<Button>("MC/VBC/HBC/GroupDetail/DeleteButton");
				NDeleteGroupButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnDeleteGroupButtonPressed));
				NDeleteGroupButton.Text = l10n.Tr("ui_scene_control.popup_tab_container_group_management.delete_group");
				NChooseGroupFirstTip = GetNode<Label>("MC/VBC/HBC/GroupDetail/ChooseGroupFirstTip");
				NChooseGroupFirstTip.Text = l10n.Tr("ui_scene_control.popup_tab_container_group_management.choose_group_first");
				NCurrentSelectedText = GetNode<Label>("MC/VBC/BottomBar/CurrentSelectedText");
				NCurrentSelectedText.Text = string.Format(l10n.Tr("ui_scene_control.popup_tab_container_group_management.current_selected"), "--");
				NCloseButton = GetNode<Button>("MC/VBC/BottomBar/CloseButton");
				NCloseButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnCloseButtonPressed));
				NCloseButton.Text = l10n.Tr("ui_scene_control.close", "open/close");
				break;
		}
	}

	public override void _Process(double delta)
	{
		
	}
	
	public override string GetTitleName()
	{
		return l10n.Tr("ui_scene_control.popup_tab_title.container_group_management");
	}
	
	public void OnCloseButtonPressed()
	{
		EmitSignal(PopupTabBase.SignalName.Close);
	}

	public void OnGroupTypeBarSubmitted(string text)
	{
		if (text == "")
		{
			foreach (PopupTabContainerGroupManagementGroupButton nButton in NGroupButtons) nButton.Visible = true;
			return;
		}
		foreach (PopupTabContainerGroupManagementGroupButton nButton in NGroupButtons) nButton.Visible = nButton.Text.Contains(text);
	}
	
	public void OnConfigSearchSubmitted(string text)
	{
		if (text == "")
		{
			foreach (PopupTabContainerSelectorCheckButton nButton in NConfigButtons) nButton.Visible = true;
			return;
		}
		foreach (PopupTabContainerSelectorCheckButton nButton in NConfigButtons) nButton.Visible = nButton.Text.Contains(text);
	}

	public void OnAddNewButtonPressed()
	{
		
	}

	public void OnDeleteGroupButtonPressed()
	{
		
	}

	public void OnRenameLineSubmitted(string text)
	{
		
	}
}
#endif