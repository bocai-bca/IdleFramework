#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System.Collections.Generic;
using Godot;
using IdleFramework.Global;
using l10n = IdleFramework.Localization;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]存档管理弹窗标签页，用于提供保存和加载存档的功能。
/// </summary>
/// <remarks>此类标签页名称的规范模板为：<c>SaveManagement</c>。</remarks>
[GlobalClass]
public partial class PopupTabSaveManagement : PopupTabBase, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/popup_tabs/save_management/popup_tab_save_management.tscn");

	public Label NFeedbackText;
	public Label NProfilesText;
	public LineEdit NProfileNewLineEdit;
	public Button NProfileNewButton;
	public VBoxContainer NProfilesContainer;
	public Label NSavesText;
	public Button NStoreSaveButton;
	public Button NNewSaveButton;
	public Button NRefreshButton;
	public Button NOpenFolderButton;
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
				NFeedbackText = GetNode<Label>("MC/VBC/BottomBar/FeedbackText");
				NProfilesText = GetNode<Label>("MC/VBC/HSC/ProfileSelect/VBC/ProfilesText");
				NProfilesText.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.profiles");
				NProfileNewLineEdit = GetNode<LineEdit>("MC/VBC/HSC/ProfileSelect/VBC/NewContainer/LineEdit");
				NProfileNewLineEdit.PlaceholderText = l10n.Tr("ui_scene_control.popup_tab_save_management.new_profile_name");
				NProfileNewButton = GetNode<Button>("MC/VBC/HSC/ProfileSelect/VBC/NewContainer/NewButton");
				NProfileNewButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnNewProfileButtonPressed));
				NProfileNewButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.new_profile");
				NProfilesContainer = GetNode<VBoxContainer>("MC/VBC/HSC/ProfileSelect/VBC/SC/VBC");
				NSavesText = GetNode<Label>("MC/VBC/HSC/SavesView/VBC/SavesText");
				NSavesText.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.saves_in_the_profile");
				NStoreSaveButton = GetNode<Button>("MC/VBC/HSC/SavesView/VBC/StoreSaveButton");
				NStoreSaveButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnStoreSaveButtonPressed));
				NStoreSaveButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.store_save_into_this_profile");
				NNewSaveButton = GetNode<Button>("MC/VBC/BottomBar/NewSaveButton");
				NNewSaveButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnNewSaveButtonPressed));
				NNewSaveButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.new_save");
				NRefreshButton = GetNode<Button>("MC/VBC/BottomBar/RefreshButton");
				NRefreshButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnRefreshButtonPressed));
				NRefreshButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.refresh");
				NOpenFolderButton = GetNode<Button>("MC/VBC/BottomBar/OpenFolderButton");
				NOpenFolderButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnOpenFolderButtonPressed));
				NOpenFolderButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.open_folder");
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
		return l10n.Tr("ui_scene_control.popup_tab_title.save_management");
	}

	public void OnNewProfileButtonPressed()
	{
		
	}

	public void OnStoreSaveButtonPressed()
	{
		
	}
	
	public void OnCloseButtonPressed() => EmitSignal(PopupTabBase.SignalName.Close);

	public void OnNewSaveButtonPressed()
	{
		
	}

	public void OnRefreshButtonPressed()
	{
		
	}

	public void OnOpenFolderButtonPressed()
	{
		
	}
}
#endif