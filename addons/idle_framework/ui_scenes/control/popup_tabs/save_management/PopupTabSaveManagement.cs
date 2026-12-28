#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using IdleFramework.Core;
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

	public const byte ConfirmNewSave = 0b_00000001;
	public static readonly Color FeedbackColorInfo = new(1f, 1f, 1f);
	public static readonly Color FeedbackColorWarning = new(1f, 1f, 0f);
	public static readonly Color FeedbackColorError = new(1f, 0f, 0f);
	
	public Label NFeedbackText;
	public Label NProfilesText;
	public LineEdit NProfileNewLineEdit;
	public Button NProfileNewButton;
	public VBoxContainer NProfilesContainer;
	public Label NSavesText;
	public Button NStoreSaveButton;
	public Button NDeleteAllButton;
	public Button NNewSaveButton;
	public Button NRefreshButton;
	public Button NOpenFolderButton;
	public Button NCloseButton;
	public readonly List<Button> NProfileButtons = [];
	public readonly List<Action> ProfileButtonsActions = [];
	
	/// <summary>
	/// 对containersGuidsCache遍历的索引保存。
	/// </summary>
	public int containersGuidsIndexPointer;

	/// <summary>
	/// 记录当前确认情况的位标志
	/// </summary>
	public byte confirmBitFlag;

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
				NStoreSaveButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.store_save");
				NDeleteAllButton = GetNode<Button>("MC/VBC/HSC/SavesView/VBC/DeleteAllButton");
				NDeleteAllButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnDeleteAllButtonPressed));
				NDeleteAllButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.delete_all");
				NDeleteAllButton.TooltipText = l10n.Tr("ui_scene_control.popup_tab_save_management.delete_all_tooltip");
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

	public void PlaceProfileButtons()
	{
		string[] profilePathes = SaveAccess.GetProfilePathesForGame(MotherNode.Instance.GameResource.GameID);
		while (NProfileButtons.Count < profilePathes.Length)
		{
			Button profileButton = new();
			NProfileButtons.Add(profileButton);
			ProfileButtonsActions.Add(null);
			NProfilesContainer.AddChild(profileButton);
		}
		for (int i = 0; i < NProfileButtons.Count; i++)
		{
			Button profileButton = NProfileButtons[i];
			string profilePath = profilePathes[i];
			if (i >= profilePathes.Length)
			{
				profileButton.Visible = false;
				continue;
			}
			profileButton.Text = Path.GetFileName(profilePath);
			if (ProfileButtonsActions[i] != null)
			{
				profileButton.Pressed -= ProfileButtonsActions[i];
			}
			Action action = () => OnProfileButtonPressed(profilePath);
			profileButton.Pressed += action;
			ProfileButtonsActions[i] = action;
		}
	}

	public void OnProfileButtonPressed(string profilePath)
	{
		
	}

	public void OnNewProfileButtonPressed()
	{
		
	}

	public void OnStoreSaveButtonPressed()
	{
		
	}

	public void OnDeleteAllButtonPressed()
	{
		
	}
	
	public void OnCloseButtonPressed() => EmitSignal(PopupTabBase.SignalName.Close);

	public void OnNewSaveButtonPressed()
	{
		if (confirmBitFlag != ConfirmNewSave)
		{
			confirmBitFlag = ConfirmNewSave;
			FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_confirm_new_save"));
			return;
		}
		confirmBitFlag = 0;
		SaveAccess.CreateSaveForGame(MotherNode.Instance.GameResource); // 注意，此处是故意同步的，为了拿到新的SaveDataHelper，然后第一时间把UI场景更新成新实例的样子，不然旧UI元素的数据全都是旧实例的，用户这个时候手快去乱点会出问题。
		Control.Instance.UpdateUIElements(SaveAccess.LoadedDataHelper);
		FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_new_save_successfully"));
	}

	public void OnRefreshButtonPressed()
	{
		confirmBitFlag = 0;
	}

	public void OnOpenFolderButtonPressed()
	{
		confirmBitFlag = 0;
		if (SaveAccess.OpenExplorerToSaveDirectory()) FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_open_folder_successfully"));
		else FeedbackError(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_error_on_open_folder"));
	}

	public void FeedbackInfo(string text)
	{
		NFeedbackText.Text = text;
		NFeedbackText.SelfModulate = FeedbackColorInfo;
	}
	
	public void FeedbackWarning(string text)
	{
		NFeedbackText.Text = text;
		NFeedbackText.SelfModulate = FeedbackColorWarning;
	}
	
	public void FeedbackError(string text)
	{
		NFeedbackText.Text = text;
		NFeedbackText.SelfModulate = FeedbackColorError;
	}
	public override string GetTitleName() => l10n.Tr("ui_scene_control.popup_tab_title.save_management");
}
#endif
