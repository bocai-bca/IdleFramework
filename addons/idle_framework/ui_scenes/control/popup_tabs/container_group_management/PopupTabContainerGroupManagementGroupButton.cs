#if IDLE_FRAMEWORK_UISCENE_ALL || IDLE_FRAMEWORK_UISCENE_CONTROL
using System;
using Godot;

namespace IdleFramework.UIScenes.Control;

[GlobalClass]
public partial class PopupTabContainerGroupManagementGroupButton(Guid buttonGuid) : Button
{
	/// <summary>
	/// 本按钮指代的容器GUID
	/// </summary>
	public Guid buttonGuid = buttonGuid;
}
#endif