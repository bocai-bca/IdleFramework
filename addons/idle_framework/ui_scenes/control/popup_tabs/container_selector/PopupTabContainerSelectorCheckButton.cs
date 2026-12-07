#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using Godot;
using IdleFramework.Core;

namespace IdleFramework.UIScenes.Control;

[GlobalClass]
public partial class PopupTabContainerSelectorCheckButton(Guid factoryGuid, Guid buttonGuid) : CheckButton
{
	/// <summary>
	/// 本按钮指代的容器GUID
	/// </summary>
	public Guid buttonGuid = buttonGuid;

	/// <summary>
	/// 本按钮负责的工厂GUID
	/// </summary>
	public Guid factoryGuid = factoryGuid;

	public void OnPressedInput()
	{
		SaveAccess.LoadedDataHelper.TrySetInputContainerForFactory(factoryGuid, ButtonPressed ? buttonGuid : Guid.Empty);
	}
	
	public void OnPressedOutput()
	{
		SaveAccess.LoadedDataHelper.TrySetOutputContainerForFactory(factoryGuid, ButtonPressed ? buttonGuid : Guid.Empty);
	}
}
#endif