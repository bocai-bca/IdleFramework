#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using Godot;
using IdleFramework.Core;
using IdleFramework.Global;
using l10n = IdleFramework.Localization;

namespace IdleFramework.UIScenes.Control;

/// <summary>
/// [IdleFramework内置UI场景-控件主题]物品详细信息弹窗标签页，用于显示一个物品的详细信息，如名称、图标、描述，并提供一个置顶按钮供玩家将该物品置顶。
/// </summary>
/// <remarks>此类标签页名称的规范模板为：<c>ItemIdSetDetail.{itemIdSetId}</c>。</remarks>
[GlobalClass]
public partial class PopupTabItemIdSetDetail : PopupTabBase, IClassPackedScene
{
	public static PackedScene CPS => field ??= GD.Load<PackedScene>("res://addons/idle_framework/ui_scenes/control/popup_tabs/item_id_set_detail/popup_tab_item_id_set_detail.tscn");

	public TextureRect NItemSetIcon;
	public Label NItemSetName;
	public Label NItemSetDescription;
	public Label NItemListText;
	public VBoxContainer NItemButtonContainer;
	public Button NCloseButton;

	public override void _Notification(int what)
	{
		switch ((long)what)
		{
			case NotificationSceneInstantiated:
				NItemSetIcon = GetNode<TextureRect>("MC/VBC/HBC/ItemSetIcon");
				NItemSetName = GetNode<Label>("MC/VBC/HBC/ItemSetName");
				NItemSetDescription = GetNode<Label>("MC/VBC/Content/Description/Label");
				NItemListText = GetNode<Label>("MC/VBC/Content/ItemListText");
				NItemListText.Text = l10n.Tr("ui_scene_control.popup_tab_item_id_set_detail.item_list");
				NItemButtonContainer = GetNode<VBoxContainer>("MC/VBC/Content/Items/VBC");
				NCloseButton = GetNode<Button>("MC/VBC/CloseButton");
				NCloseButton.Text = l10n.Tr("ui_scene_control.close", "open/close");
				NCloseButton.Connect(BaseButton.SignalName.Pressed, Callable.From(OnCloseButtonPressed));
				break;
		}
	}

	public void SetContentForItemIdSetId(string itemIdSetId)
	{
		GameResource gameResource = SaveAccess.LoadedDataHelper.UsingGameResource;
		if (!gameResource.ItemIDSetRegistry.TryGetValue(itemIdSetId, out IDSetRegistryObject idSetRegistryObject))
		{
			OnCloseButtonPressed();
			return;
		}
		NItemSetIcon.Texture = idSetRegistryObject.IconTexture;
		NItemSetName.Text = l10n.Tr(idSetRegistryObject.NameKey);
		NItemSetDescription.Text = l10n.Tr(idSetRegistryObject.LoreKey);
		foreach (string itemId in idSetRegistryObject.IDs)
		{
			if (!gameResource.ItemRegistry.TryGetValue(itemId, out ItemRegistryObject itemRegistryObject)) continue;
			Button button = new()
			{
				Text = l10n.Tr(itemRegistryObject.NameKey),
				Icon = itemRegistryObject.IconTexture,
				ExpandIcon = true,
				Alignment = HorizontalAlignment.Left,
			};
			button.Connect(BaseButton.SignalName.Pressed, Callable.From(() => Control.TabPopupInstance.TryOpenTabOrPullToAddIfUnexist($"ItemDetail.{itemId}", () => lTabCreator(itemId))));
			NItemButtonContainer.AddChild(button);
		}
		return;
		PopupTabItemDetail lTabCreator(string itemId)
		{
			PopupTabItemDetail popupTabItemDetail = PopupTabItemDetail.Create();
			popupTabItemDetail.SetContentForItemId(itemId);
			return popupTabItemDetail;
		}
	}

	public override string GetTitleName()
	{
		return string.Format(l10n.Tr("ui_scene_control.popup_tab_title.item_id_set_detail"), NItemSetName.Text);
	}

	public void OnCloseButtonPressed()
	{
		EmitSignal(PopupTabBase.SignalName.Close);
	}
}
#endif