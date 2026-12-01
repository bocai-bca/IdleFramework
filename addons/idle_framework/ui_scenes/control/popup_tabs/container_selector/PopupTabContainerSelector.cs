#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using System.Collections.Generic;
using Godot;
using IdleFramework.Core;
using IdleFramework.Global;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]容器选择弹窗标签页，用于显示一个工厂的输入或输出容器的可选列表并供玩家选择切换，同时提供容器编组的制作和管理。
/// </summary>
/// <remarks>此类标签页名称的规范模板为：<c>RecipeSelector.{factoryGuid}</c>。</remarks>
[GlobalClass]
public partial class PopupTabContainerSelector : PopupTabBase, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/popup_tabs/container_selector/popup_tab_container_selector.tscn");

	public TabContainer NBasicTC;
	public Label NInputText;
	public Label NOutputText;
	public LineEdit NInputSearch;
	public LineEdit NOutputSearch;
	public VBoxContainer NInputButtonContainer;
	public VBoxContainer NOutputButtonContainer;
	public List<CheckButton> NInputButtons = [];
	public List<CheckButton> NOutputButtons = [];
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
				NBasicTC = GetNode<TabContainer>("MC/VBC/TC");
				NBasicTC.SetTabTitle(0, Localization.Tr("ui_scene_control.popup_tab_container_selector.select_container"));
				NBasicTC.SetTabTitle(1, Localization.Tr("ui_scene_control.popup_tab_container_selector.container_group_management"));
				NInputText = GetNode<Label>("MC/VBC/TC/SelectContainer/Input/Text");
				NInputText.Text = Localization.Tr("ui_scene_control.popup_tab_container_selector.input");
				NOutputText = GetNode<Label>("MC/VBC/TC/SelectContainer/Output/Text");
				NOutputText.Text = Localization.Tr("ui_scene_control.popup_tab_container_selector.output");
				NInputSearch = GetNode<LineEdit>("MC/VBC/TC/SelectContainer/Input/LineEdit");
				NInputSearch.PlaceholderText = Localization.Tr("ui_scene_control.popup_tab_container_selector.search_bar_placeholder_text");
				NInputSearch.Connect(LineEdit.SignalName.TextSubmitted, Callable.From<string>(OnInputSearchSubmitted));
				NOutputSearch = GetNode<LineEdit>("MC/VBC/TC/SelectContainer/Output/LineEdit");
				NOutputSearch.PlaceholderText = Localization.Tr("ui_scene_control.popup_tab_container_selector.search_bar_placeholder_text");
				NOutputSearch.Connect(LineEdit.SignalName.TextSubmitted, Callable.From<string>(OnOutputSearchSubmitted));
				NInputButtonContainer = GetNode<VBoxContainer>("MC/VBC/TC/SelectContainer/Input/SC/VBC");
				NOutputButtonContainer = GetNode<VBoxContainer>("MC/VBC/TC/SelectContainer/Output/SC/VBC");
				NCloseButton = GetNode<Button>("MC/VBC/CloseButton");
				NCloseButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnCloseButtonPressed));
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
		CheckButton buttonInputSide = new();
		CheckButton buttonOutputSide = new();
		buttonInputSide.ButtonGroup = inputButtonGroup;
		buttonOutputSide.ButtonGroup = outputButtonGroup;
		buttonInputSide.Text = containerName;
		buttonOutputSide.Text = containerName;
		if (factoryInputContainerGuidCache == currentContainerGuid) buttonInputSide.ButtonPressed = true;
		if (factoryOutputContainerGuidCache == currentContainerGuid) buttonOutputSide.ButtonPressed = true;
		NInputButtons.Add(buttonInputSide);
		NOutputButtons.Add(buttonOutputSide);
		NInputButtonContainer.AddChild(buttonInputSide);
		NOutputButtonContainer.AddChild(buttonOutputSide);
		containersGuidsIndexPointer++;
	}
	
	public override string GetTitleName()
	{
		return string.Format(Localization.Tr("ui_scene_control.popup_tab_title.container_selector"), SaveAccess.LoadedDataHelper.GetNameForInstance(factoryGuidCache, "ui_scene_control.lost_instance"));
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
		containersGuidsCache = SaveAccess.LoadedDataHelper.GetAllGuidsForContainerMixin();
	}
	
	public void OnCloseButtonPressed()
	{
		EmitSignal(PopupTabBase.SignalName.Close);
	}

	public void OnInputSearchSubmitted(string text)
	{
		if (text == "")
		{
			foreach (CheckButton nButton in NInputButtons) nButton.Visible = true;
			return;
		}
		foreach (CheckButton nButton in NInputButtons) nButton.Visible = nButton.Text.Contains(text);
	}
	
	public void OnOutputSearchSubmitted(string text)
	{
		if (text == "")
		{
			foreach (CheckButton nButton in NOutputButtons) nButton.Visible = true;
			return;
		}
		foreach (CheckButton nButton in NOutputButtons) nButton.Visible = nButton.Text.Contains(text);
	}
}
#endif