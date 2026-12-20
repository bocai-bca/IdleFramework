using System;
using Godot;

namespace IdleFramework.Core;

/// <summary>
/// 数值提供器-条件判断(暂不可用，开发中)
/// 根据条件判断结果返回特定数值提供器值
/// </summary>
[GlobalClass]
public partial class NumberProviderCondition : NumberProvider
{
	/// <summary>
	/// 该立即数提供器会返回的值
	/// </summary>
	[Export]
	[ExportGroup("Data")]
	public long Number { get; set; }
	
	/// <summary>
	/// 当条件通过时执行的数值提供器
	/// </summary>
	[Export]
	public NumberProvider True { get; set; }
	
	/// <summary>
	/// 当条件不通过时执行的数值提供器
	/// </summary>
	[Export]
	public NumberProvider False { get; set; }

	/// <summary>
	/// GetValue()的实现
	/// </summary>
	/// <returns>返回Value属性的值</returns>
	public override long GetNumber(Guid guid)
	{
		return Number;
	}

	public override long NumberPreviewAvg => Number;
	public override string NumberPreviewText => Number.ToString();
}