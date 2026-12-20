using System;
using Godot;

namespace IdleFramework.Core;

/// <summary>
/// 数值提供器-立即数
/// 指定一个固定的数字，每次都返回固定的数字
/// </summary>
[GlobalClass]
public partial class NumberProviderConstant : NumberProvider
{
	/// <summary>
	/// 该立即数提供器会返回的值
	/// </summary>
	[Export]
	[ExportGroup("Data")]
	public long Number { get; set; }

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