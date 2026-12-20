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
	/// ID集名称翻译键
	/// </summary>
	[Export]
	[ExportGroup("Assets")]
	public string NameKey { get; set; } = "";
	
	/// <summary>
	/// 物品描述翻译键
	/// </summary>
	[Export]
	public string LoreKey { get; set; } = "";
	
	/// <summary>
	/// 图标纹理图
	/// </summary>
	[Export]
	public Texture2D IconTexture { get; set; }
	
	/// <summary>
	/// ID数组。
	/// </summary>
	[Export]
	[ExportGroup("Data")]
	public Array<string> IDs { get; set; } = [];
}