#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using Godot;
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

	public FoldableContainer NSaveDataView_FC;
	public Button NSaveDataView_ScanButton;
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
				NSaveDataView_FC = GetNode<FoldableContainer>("MC/VBC/SC/VBC/SaveDataView");
				NSaveDataView_FC.Title = l10n.Tr("ui_scene_control.popup_tab_debug_menu.save_data_view");
				NSaveDataView_ScanButton = GetNode<Button>("MC/VBC/SC/VBC/SaveDataView/VBC/ScanButton");
				NSaveDataView_ScanButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnSaveDataView_ScanButtonPressed));
				NSaveDataView_ScanButton.Text = l10n.Tr("ui_scene_control.popup_tab_debug_menu.save_data_view_scan");
				NCloseButton = GetNode<Button>("MC/VBC/BottomBar/CloseButton");
				NCloseButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnCloseButtonPressed));
				NCloseButton.Text = l10n.Tr("ui_scene_control.close", "open/close");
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
}
#endif