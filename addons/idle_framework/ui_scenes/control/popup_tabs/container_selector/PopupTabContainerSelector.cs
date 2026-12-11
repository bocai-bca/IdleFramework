#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
using Godot;
using IdleFramework.Core;
using IdleFramework.Global;
using l10n = IdleFramework.Localization;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]容器选择弹窗标签页，用于显示一个工厂的输入或输出容器的可选列表并供玩家选择切换。
/// </summary>
/// <remarks>此类标签页名称的规范模板为：<c>RecipeSelector.{factoryGuid}</c>。</remarks>
[GlobalClass]
public partial class PopupTabContainerSelector : PopupTabBase, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/popup_tabs/container_selector/popup_tab_container_selector.tscn");

	public Label NInputText;
	public Label NOutputText;
	public LineEdit NInputSearch;
	public LineEdit NOutputSearch;
	public VBoxContainer NInputButtonContainer;
	public VBoxContainer NOutputButtonContainer;
	public readonly List<PopupTabContainerSelectorCheckButton> NInputButtons = [];
	public readonly List<PopupTabContainerSelectorCheckButton> NOutputButtons = [];
	public Button NCloseButton;
	
	/// <summary>
	/// 对对应工厂GUID的缓存，用于读写数据。需要由创建本类实例的对象负责赋值，否则实例将无法正常运作
	/// </summary>
	public Guid factoryGuidCache;
	
	/// <summary>
	/// 对对应工厂输入容器GUID的缓存，用于在创建按钮时直接激活对应按钮。
	/// </summary>
	public Guid factoryInputContainerGuidCache;
	
	/// <summary>
	/// 对对应工厂输出容器GUID的缓存，用于在创建按钮时直接激活对应按钮。
	/// </summary>
	public Guid factoryOutputContainerGuidCache;
	
	/// <summary>
	/// 输入侧按钮编组
	/// </summary>
	public ButtonGroup inputButtonGroup = new();
	
	/// <summary>
	/// 输出侧按钮编组
	/// </summary>
	public ButtonGroup outputButtonGroup = new();
	
	/// <summary>
	/// 对所有存在的容器和容器编组的GUID的缓存，用于在长时间中逐渐创建按钮。
	/// </summary>
	public IReadOnlyList<Guid> containersGuidsCache;
	
	/// <summary>
	/// 对containersGuidsCache遍历的索引保存。
	/// </summary>
	public int containersGuidsIndexPointer;

	public override void _Notification(int what)
	{
		switch ((long)what)
		{
			case NotificationSceneInstantiated:
				NInputText = GetNode<Label>("MC/VBC/SelectContainer/Input/Text");
				NInputText.Text = l10n.Tr("ui_scene_control.popup_tab_container_selector.input");
				NOutputText = GetNode<Label>("MC/VBC/SelectContainer/Output/Text");
				NOutputText.Text = l10n.Tr("ui_scene_control.popup_tab_container_selector.output");
				NInputSearch = GetNode<LineEdit>("MC/VBC/SelectContainer/Input/Search");
				NInputSearch.PlaceholderText = l10n.Tr("ui_scene_control.popup_tab_container_selector.search_bar_placeholder_text");
				NInputSearch.Connect(LineEdit.SignalName.TextSubmitted, Callable.From<string>(OnInputSearchSubmitted));
				NOutputSearch = GetNode<LineEdit>("MC/VBC/SelectContainer/Output/Search");
				NOutputSearch.PlaceholderText = l10n.Tr("ui_scene_control.popup_tab_container_selector.search_bar_placeholder_text");
				NOutputSearch.Connect(LineEdit.SignalName.TextSubmitted, Callable.From<string>(OnOutputSearchSubmitted));
				NInputButtonContainer = GetNode<VBoxContainer>("MC/VBC/SelectContainer/Input/SC/VBC");
				NOutputButtonContainer = GetNode<VBoxContainer>("MC/VBC/SelectContainer/Output/SC/VBC");
				NCloseButton = GetNode<Button>("MC/VBC/CloseButton");
				NCloseButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnCloseButtonPressed));
				NCloseButton.Text = l10n.Tr("ui_scene_control.close", "open/close");
				break;
		}
	}

	public override void _Process(double delta)
	{
		if (containersGuidsIndexPointer >= containersGuidsCache.Count || containersGuidsCache.Count <= 0) return;
		Guid currentContainerGuid = containersGuidsCache[containersGuidsIndexPointer];
		if (!SaveAccess.LoadedDataHelper.GetNameForInstance(currentContainerGuid, out string containerName))
		{
			LogTr.Error("log.error.ui_scene_control_popup_tab_container_selector.failed_to_get_name_for_instance_with_guid", currentContainerGuid.ToString());
			return;
		}
		PopupTabContainerSelectorCheckButton checkButtonInputSide = new(factoryGuidCache, currentContainerGuid);
		PopupTabContainerSelectorCheckButton checkButtonOutputSide = new(factoryGuidCache, currentContainerGuid);
		checkButtonInputSide.ButtonGroup = inputButtonGroup;
		checkButtonOutputSide.ButtonGroup = outputButtonGroup;
		checkButtonInputSide.Text = containerName;
		checkButtonOutputSide.Text = containerName;
		if (factoryInputContainerGuidCache == currentContainerGuid) checkButtonInputSide.ButtonPressed = true;
		if (factoryOutputContainerGuidCache == currentContainerGuid) checkButtonOutputSide.ButtonPressed = true;
		NInputButtons.Add(checkButtonInputSide);
		NOutputButtons.Add(checkButtonOutputSide);
		NInputButtonContainer.AddChild(checkButtonInputSide);
		NOutputButtonContainer.AddChild(checkButtonOutputSide);
		checkButtonInputSide.Connect(BaseButton.SignalName.Pressed, Callable.From(checkButtonInputSide.OnPressedInput));
		checkButtonOutputSide.Connect(BaseButton.SignalName.Pressed, Callable.From(checkButtonInputSide.OnPressedOutput));
		containersGuidsIndexPointer++;
	}
	
	public override string GetTitleName()
	{
		return string.Format(l10n.Tr("ui_scene_control.popup_tab_title.container_selector"), SaveAccess.LoadedDataHelper.GetNameForInstance(factoryGuidCache, "ui_scene_control.lost_instance"));
	}

	public void SetContentForFactoryGuid(Guid factoryGuid)
	{
		if (!SaveAccess.LoadedDataHelper.GetFactoryForGuid(factoryGuid, out FactoryData factoryData))
		{
			OnCloseButtonPressed();
			return;
		}
		factoryInputContainerGuidCache = factoryData.InputContainerGuid;
		factoryOutputContainerGuidCache = factoryData.OutputContainerGuid;
		factoryGuidCache = factoryGuid;
		containersGuidsCache = SaveAccess.LoadedDataHelper.GetAllGuidsForContainerMixins();
	}
	
	public void OnCloseButtonPressed()
	{
		EmitSignal(PopupTabBase.SignalName.Close);
	}

	public void OnInputSearchSubmitted(string text)
	{
		if (text == "")
		{
			foreach (PopupTabContainerSelectorCheckButton nButton in NInputButtons) nButton.Visible = true;
			return;
		}
		foreach (PopupTabContainerSelectorCheckButton nButton in NInputButtons) nButton.Visible = nButton.Text.Contains(text);
	}
	
	public void OnOutputSearchSubmitted(string text)
	{
		if (text == "")
		{
			foreach (PopupTabContainerSelectorCheckButton nButton in NOutputButtons) nButton.Visible = true;
			return;
		}
		foreach (PopupTabContainerSelectorCheckButton nButton in NOutputButtons) nButton.Visible = nButton.Text.Contains(text);
	}
}
#endif