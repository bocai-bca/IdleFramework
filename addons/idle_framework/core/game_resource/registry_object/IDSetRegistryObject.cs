using Godot;
using Godot.Collections;

namespace IdleFramework.Core;

/// <summary>
/// 通用ID集的注册表对象，用于在游戏资源中注册ID集
/// </summary>
[GlobalClass]
public partial class IDSetRegistryObject: IdleFrameworkResource
{
	/// <summary>
	/// ID数组。
	/// </summary>
	[Export]
	public Array<string> IDs { get; set; } = [];
}