#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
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
	public VBoxContainer NSaveObjectContainer;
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
	/// 当前已选择的档案名称，为null或空时表示未选择
	/// </summary>
	public string selectedProfileName;

	/// <summary>
	/// 记录当前是否要等待SaveAccess完成操作以后刷新一下。
	/// </summary>
	public bool waitingToRefresh;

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
				NSaveObjectContainer = GetNode<VBoxContainer>("MC/VBC/HSC/SavesView/VBC/SC/VBC");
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

	public override void _EnterTree()
	{
		OnRefreshButtonPressed();
	}

	public override void _Process(double delta)
	{
		if (waitingToRefresh)
		{
			if (!SaveAccess.IsMultiThreadWorking)
			{
				OnRefreshButtonPressed();
				waitingToRefresh = false;
			}
		}
	}

	public void PlaceSavesButtons()
	{
		if (string.IsNullOrEmpty(selectedProfileName))
		{
			NStoreSaveButton.Disabled = true;
			NDeleteProfileButton.Disabled = true;
			NProfileNameText.Text = "--";
			foreach (HBoxContainer saveObject in NSaveObjects)
			{
				saveObject.Visible = false;
			}
			return;
		}
		NStoreSaveButton.Disabled = false;
		NDeleteProfileButton.Disabled = false;
		NProfileNameText.Text = selectedProfileName;
		string[] savePathes = SaveAccess.GetSavesForGame(MotherNode.Instance.GameResource.GameID, selectedProfileName);
		while (NSaveObjects.Count < savePathes.Length)
		{
			HBoxContainer saveObject = SaveObject.Instantiate<HBoxContainer>();
			NSaveObjects.Add(saveObject);
			SaveObjectsMainButtonActions.Add(null);
			SaveObjectsDeleteButtonActions.Add(null);
			NSaveObjectContainer.AddChild(saveObject);
		}
		for (int i = 0; i < NSaveObjects.Count; i++)
		{
			HBoxContainer saveObject = NSaveObjects[i];
			Button saveObjectMainButton = saveObject.GetNode<Button>("MainButton");
			Button saveObjectDeleteButton = saveObject.GetNode<Button>("DeleteButton");
			if (i >= savePathes.Length)
			{
				saveObject.Visible = false;
				continue;
			}
			saveObject.Visible = true;
			string saveName = savePathes[i];
			long saveLong;
			try
			{
				saveLong = Convert.ToInt64(saveName.GetBaseName());
			}
			catch (Exception e)
			{
				LogTr.Error("log.error.ui_scene_control_popup_tab_save_management.file_name_is_not_valid_date_time_ticks", saveName, e.ToString());
				continue;
			}
			saveObjectMainButton.Text = TimeHelper.TimeToString(saveLong);
			if (SaveObjectsMainButtonActions[i] != null)
			{
				saveObjectMainButton.Pressed -= SaveObjectsMainButtonActions[i];
			}
			Action action = () => OnSaveButtonPressed(saveName);
			saveObjectMainButton.Pressed += action;
			SaveObjectsMainButtonActions[i] = action;
			if (SaveObjectsDeleteButtonActions[i] != null)
			{
				saveObjectDeleteButton.Pressed -= SaveObjectsDeleteButtonActions[i];
			}
			action = () => OnDeleteSaveButtonPressed(saveName);
			saveObjectDeleteButton.Pressed += action;
			SaveObjectsDeleteButtonActions[i] = action;
		}
	}

	public void PlaceProfileButtons()
	{
		string[] profiles = SaveAccess.GetProfilesForGame(MotherNode.Instance.GameResource.GameID);
		while (NProfileButtons.Count < profiles.Length)
		{
			Button profileButton = new();
			NProfileButtons.Add(profileButton);
			ProfileButtonsActions.Add(null);
			NProfilesContainer.AddChild(profileButton);
		}
		for (int i = 0; i < NProfileButtons.Count; i++)
		{
			Button profileButton = NProfileButtons[i];
			if (i >= profiles.Length)
			{
				profileButton.Visible = false;
				continue;
			}
			profileButton.Visible = true;
			string profileName = profiles[i];
			profileButton.Text = profileName;
			if (ProfileButtonsActions[i] != null)
			{
				profileButton.Pressed -= ProfileButtonsActions[i];
			}
			Action action = () => OnProfileButtonPressed(profileName);
			profileButton.Pressed += action;
			ProfileButtonsActions[i] = action;
		}
	}

	public void OnSaveButtonPressed(string saveName)
	{
		
	}

	public void OnDeleteSaveButtonPressed(string saveName)
	{
		
	}

	public void OnProfileButtonPressed(string profileName)
	{
		selectedProfileName = profileName;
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
		OnProfileButtonPressed(inputProfileName);
	}

	public void OnStoreSaveButtonPressed()
	{
		if (string.IsNullOrEmpty(selectedProfileName))
		{
			return;
		}
		waitingToRefresh = true;
		_ = SaveAccess.StoreSaveForGameAsync(SaveAccess.LoadedDataHelper, selectedProfileName);
	}

	public void OnDeleteProfileButtonPressed()
	{
		if (string.IsNullOrEmpty(selectedProfileName))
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
		SaveAccess.WorkResult result = SaveAccess.DeleteProfileForGame(MotherNode.Instance.GameResource.GameID, selectedProfileName);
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
		selectedProfileName = null;
		NProfileNameText.Text = "--";
		PlaceProfileButtons();
		PlaceSavesButtons();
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
		string[] profiles = SaveAccess.GetProfilesForGame(MotherNode.Instance.GameResource.GameID);
		PlaceProfileButtons();
		if (!profiles.Contains(selectedProfileName))
		{
			selectedProfileName = null;
			NProfileNameText.Text = "--";
		}
		else
		{
			PlaceSavesButtons();
		}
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
