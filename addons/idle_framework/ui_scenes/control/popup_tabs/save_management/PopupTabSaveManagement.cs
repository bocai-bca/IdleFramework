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
	public static PackedScene SaveObject => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/popup_tabs/save_management/save_object.tscn");
	
	public const byte ConfirmNewSave = 1;
	public const byte ConfirmDeleteProfile = 2;
	public static readonly Color FeedbackColorInfo = new(1f, 1f, 1f);
	public static readonly Color FeedbackColorWarning = new(1f, 1f, 0f);
	public static readonly Color FeedbackColorError = new(1f, 0f, 0f);
	
	public Label NFeedbackText;
	public Label NProfilesText;
	public LineEdit NProfileNewLineEdit;
	public Button NProfileNewButton;
	public VBoxContainer NProfilesContainer;
	public Label NProfileNameText;
	public Button NStoreSaveButton;
	public Button NDeleteProfileButton;
	public Button NNewSaveButton;
	public Button NRefreshButton;
	public Button NOpenFolderButton;
	public Button NCloseButton;
	public readonly List<Button> NProfileButtons = [];
	public readonly List<Action> ProfileButtonsActions = [];
	public readonly List<HBoxContainer> NSaveObjects = [];
	public readonly List<Action> SaveObjectsMainButtonActions = [];
	public readonly List<Action> SaveObjectsDeleteButtonActions = [];
	
	/// <summary>
	/// 对containersGuidsCache遍历的索引保存。
	/// </summary>
	public int containersGuidsIndexPointer;

	/// <summary>
	/// 记录当前确认情况的标志
	/// </summary>
	public byte confirmFlag;

	/// <summary>
	/// 当前已选择的档案路径，为null或空时表示未选择
	/// </summary>
	public string selectedProfilePath;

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
				NProfileNameText = GetNode<Label>("MC/VBC/HSC/SavesView/VBC/ProfileName");
				NProfileNameText.Text = "--";
				NStoreSaveButton = GetNode<Button>("MC/VBC/HSC/SavesView/VBC/StoreSaveButton");
				NStoreSaveButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnStoreSaveButtonPressed));
				NStoreSaveButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.store_save");
				NDeleteProfileButton = GetNode<Button>("MC/VBC/HSC/SavesView/VBC/DeleteProfileButton");
				NDeleteProfileButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnDeleteProfileButtonPressed));
				NDeleteProfileButton.Text = l10n.Tr("ui_scene_control.popup_tab_save_management.delete_profile");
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

	public void PlaceSavesButtons()
	{
		if (string.IsNullOrEmpty(selectedProfilePath))
		{
			NNewSaveButton.Disabled = true;
			NDeleteProfileButton.Disabled = true;
			NProfileNameText.Text = "--";
			return;
		}
		NNewSaveButton.Disabled = false;
		NDeleteProfileButton.Disabled = false;
		NProfileNameText.Text = Path.GetFileName(selectedProfilePath);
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
			if (i >= profilePathes.Length)
			{
				profileButton.Visible = false;
				continue;
			}
			profileButton.Visible = true;
			string profilePath = profilePathes[i];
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
		selectedProfilePath = profilePath;
		PlaceSavesButtons();
	}

	public void OnNewProfileButtonPressed()
	{
		string inputProfileName = NProfileNewLineEdit.Text;
		if (!inputProfileName.IsValidFileName())
		{
			FeedbackError(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_profile_name_contains_invalid_chars"));
			return;
		}
		string gameID = MotherNode.Instance.GameResource.GameID;
		SaveAccess.WorkResult result = SaveAccess.CreateProfileForGame(gameID, inputProfileName);
		switch (result)
		{
			case SaveAccess.WorkResult.Success:
				FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_new_profile_successfully"));
				break;
			case SaveAccess.WorkResult.FileSystemError:
				FeedbackError(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_file_system_error"));
				return;
			default:
				FeedbackError(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_new_profile_failed_cause_unknown"));
				return;
		}
		PlaceProfileButtons();
		OnProfileButtonPressed(ProjectSettings.GlobalizePath(SaveAccess.DEFAULT_SAVE_DIR).PathJoin(gameID).PathJoin(inputProfileName));
	}

	public void OnStoreSaveButtonPressed()
	{
		
	}

	public void OnDeleteProfileButtonPressed()
	{
		if (string.IsNullOrEmpty(selectedProfilePath))
		{
			FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_select_profile_first"));
			return;
		}
		if (confirmFlag != ConfirmDeleteProfile)
		{
			confirmFlag = ConfirmDeleteProfile;
			FeedbackWarning(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_confirm_delete_profile"));
			return;
		}
		SaveAccess.WorkResult result = SaveAccess.DeleteProfileForGame(MotherNode.Instance.GameResource.GameID, Path.GetFileName(selectedProfilePath));
		switch (result)
		{
			case SaveAccess.WorkResult.Success:
				FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_new_profile_successfully"));
				break;
			case SaveAccess.WorkResult.FileSystemError:
				FeedbackError(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_file_system_error"));
				return;
			default:
				FeedbackError(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_new_profile_failed_cause_unknown"));
				return;
		}
		confirmFlag = 0;
		selectedProfilePath = null;
		PlaceProfileButtons();
		FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_delete_profile_successfully"));
	}
	
	public void OnCloseButtonPressed() => EmitSignal(PopupTabBase.SignalName.Close);

	public void OnNewSaveButtonPressed()
	{
		if (confirmFlag != ConfirmNewSave)
		{
			confirmFlag = ConfirmNewSave;
			FeedbackWarning(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_confirm_new_save"));
			return;
		}
		confirmFlag = 0;
		SaveAccess.CreateSaveForGame(MotherNode.Instance.GameResource); // 注意，此处是故意同步的，为了拿到新的SaveDataHelper，然后第一时间把UI场景更新成新实例的样子，不然旧UI元素的数据全都是旧实例的，用户这个时候手快去乱点会出问题。
		FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_new_save_successfully"));
		Control.Instance.UpdateUIElements(SaveAccess.LoadedDataHelper);
	}

	public void OnRefreshButtonPressed()
	{
		confirmFlag = 0;
		selectedProfilePath = null;
		PlaceProfileButtons();
		FeedbackInfo(l10n.Tr("ui_scene_control.popup_tab_save_management.feedback_refreshed"));
	}

	public void OnOpenFolderButtonPressed()
	{
		confirmFlag = 0;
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
