#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
using Godot;
using IdleFramework.Core;
using IdleFramework.Global;
using l10n = IdleFramework.Localization;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]调试菜单弹窗标签页，用于提供调试相关的功能。
/// </summary>
/// <remarks>此类标签页名称的规范模板为：<c>DebugMenu</c>。</remarks>
[GlobalClass]
public partial class PopupTabDebugMenu : PopupTabBase, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/popup_tabs/debug_menu/popup_tab_debug_menu.tscn");

	/// <summary>
	/// 反馈文本颜色-标准
	/// </summary>
	public readonly Color feedbackTextColorNormal = new(1f, 1f, 1f);
	/// <summary>
	/// 反馈文本颜色-警告
	/// </summary>
	public readonly Color feedbackTextColorWarning = new(1f, 1f, 0f);
	/// <summary>
	/// 反馈文本颜色-错误
	/// </summary>
	public readonly Color feedbackTextColorError = new(1f, 0f, 0f);
	
	public FoldableContainer NSaveDataView_FC;
	public Button NSaveDataView_ScanButton;
	public FoldableContainer NContainerEdit_FC;
	public Label NContainerEdit_TargetText;
	public OptionButton NContainerEdit_TargetOptionButton;
	public Button NContainerEdit_RefreshButton;
	public LineEdit NContainerEdit_ItemId;
	public SpinBox NContainerEdit_ItemCount;
	public Button NContainerEdit_AddButton;
	public Label NFeedbackText;
	public Button NCloseButton;
	
	/// <summary>
	/// 对containersGuidsCache遍历的索引保存。
	/// </summary>
	public int containersGuidsIndexPointer;

	/// <summary>
	/// 用于ContainerEdit的目标容器GUID列表缓存。
	/// </summary>
	public IReadOnlyList<Guid> containerEditTargetsCache;

	public override void _Notification(int what)
	{
		switch (what)
		{
			case (int)NotificationSceneInstantiated:
				NSaveDataView_FC = GetNode<FoldableContainer>("MC/VBC/SC/VBC/SaveDataView");
				NSaveDataView_FC.Title = l10n.Tr("ui_scene_control.popup_tab_debug_menu.save_data_view");
				NSaveDataView_ScanButton = GetNode<Button>("MC/VBC/SC/VBC/SaveDataView/VBC/ScanButton");
				NSaveDataView_ScanButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnSaveDataView_ScanButtonPressed));
				NSaveDataView_ScanButton.Text = l10n.Tr("ui_scene_control.popup_tab_debug_menu.save_data_view_scan");
				NContainerEdit_FC = GetNode<FoldableContainer>("MC/VBC/SC/VBC/ContainerEdit");
				NContainerEdit_FC.Title = l10n.Tr("ui_scene_control.popup_tab_debug_menu.container_edit");
				NContainerEdit_TargetText = GetNode<Label>("MC/VBC/SC/VBC/ContainerEdit/VBC/SelectContainer/TargetText");
				NContainerEdit_TargetText.Text = l10n.Tr("ui_scene_control.popup_tab_debug_menu.container_edit_target_container");
				NContainerEdit_TargetOptionButton = GetNode<OptionButton>("MC/VBC/SC/VBC/ContainerEdit/VBC/SelectContainer/Target");
				NContainerEdit_RefreshButton = GetNode<Button>("MC/VBC/SC/VBC/ContainerEdit/VBC/SelectContainer/Refresh");
				NContainerEdit_RefreshButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnContainerEdit_RefreshButtonPressed));
				NContainerEdit_RefreshButton.Text = l10n.Tr("ui_scene_control.popup_tab_debug_menu.container_edit_refresh");
				NContainerEdit_ItemId = GetNode<LineEdit>("MC/VBC/SC/VBC/ContainerEdit/VBC/AddItem/ItemId");
				NContainerEdit_ItemId.PlaceholderText = l10n.Tr("ui_scene_control.popup_tab_debug_menu.container_edit_item_id");
				NContainerEdit_ItemCount = GetNode<SpinBox>("MC/VBC/SC/VBC/ContainerEdit/VBC/AddItem/ItemCount");
				NContainerEdit_AddButton = GetNode<Button>("MC/VBC/SC/VBC/ContainerEdit/VBC/AddItem/AddButton");
				NContainerEdit_AddButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnContainerEdit_AddButtonPressed));
				NContainerEdit_AddButton.Text = l10n.Tr("ui_scene_control.popup_tab_debug_menu.container_edit_add");
				NFeedbackText = GetNode<Label>("MC/VBC/BottomBar/FeedbackText");
				NCloseButton = GetNode<Button>("MC/VBC/BottomBar/CloseButton");
				NCloseButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnCloseButtonPressed));
				NCloseButton.Text = l10n.Tr("ui_scene_control.close", "open/close");
				break;
			case (int)NotificationEnterTree:
				OnContainerEdit_RefreshButtonPressed();
				NFeedbackText.Text = null;
				break;
		}
	}
	
	public override string GetTitleName()
	{
		return l10n.Tr("ui_scene_control.popup_tab_title.debug_menu");
	}
	
	public void OnCloseButtonPressed() => EmitSignal(PopupTabBase.SignalName.Close);

	public void OnSaveDataView_ScanButtonPressed()
	{
		
	}

	public void OnContainerEdit_AddButtonPressed()
	{
		SaveDataHelper helper = SaveAccess.LoadedDataHelper;
		string itemId = NContainerEdit_ItemId.Text;
		long itemCount = Convert.ToInt64(NContainerEdit_ItemCount.Value);
		if (string.IsNullOrEmpty(itemId))
		{
			NFeedbackText.Text = l10n.Tr("ui_scene_control.popup_tab_debug_menu.feedback_text_container_edit_item_id_is_empty");
			NFeedbackText.Modulate = feedbackTextColorError;
			return;
		}
		if (!helper.UsingGameResource.ItemRegistry.TryGetValue(itemId, out ItemRegistryObject itemRegistryObject))
		{
			NFeedbackText.Text = string.Format(l10n.Tr("ui_scene_control.popup_tab_debug_menu.feedback_text_container_edit_item_id_is_not_exist"), itemId);
			NFeedbackText.Modulate = feedbackTextColorError;
			return;
		}
		Dictionary<string, long> itemCountsForAdd = new(){{itemId, itemCount}};
		if (!helper.TryAddItemsForContainer(containerEditTargetsCache[NContainerEdit_TargetOptionButton.Selected], itemCountsForAdd, out _))
		{
			NFeedbackText.Text = l10n.Tr("ui_scene_control.popup_tab_debug_menu.feedback_text_container_edit_false_on_add_item");
			NFeedbackText.Modulate = feedbackTextColorError;
			return;
		}
		NFeedbackText.Text = string.Format(l10n.Tr("ui_scene_control.popup_tab_debug_menu.feedback_text_container_edit_success_to_add_item"), helper.UsingGameResource.GetItemNameTranslated(itemId), itemCount);
		NFeedbackText.Modulate = feedbackTextColorNormal;
	}

	public void OnContainerEdit_RefreshButtonPressed()
	{
		SaveDataHelper helper = SaveAccess.LoadedDataHelper;
		containerEditTargetsCache = helper.GetAllGuidsForContainers();
		NContainerEdit_TargetOptionButton.ItemCount = containerEditTargetsCache.Count;
		for (int i = 0; i < containerEditTargetsCache.Count; i++)
		{
			Guid thisGuid = containerEditTargetsCache[i];
			NContainerEdit_TargetOptionButton.SetItemText(i, helper.GetNameForInstance(thisGuid, thisGuid.ToString()));
		}
		NContainerEdit_TargetOptionButton.Selected = 0;
		NFeedbackText.Text = string.Format(l10n.Tr("ui_scene_control.popup_tab_debug_menu.feedback_text_container_edit_refresh"), containerEditTargetsCache.Count);
		NFeedbackText.Modulate = feedbackTextColorNormal;
	}
}
#endif