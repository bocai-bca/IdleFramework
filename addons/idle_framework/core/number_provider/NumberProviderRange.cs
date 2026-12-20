using System;
using Godot;

namespace IdleFramework.Core;

/// <summary>
/// 数值提供器-范围随机
/// 指定一个范围，每次从中返回一个随机数字，随机平均分布
/// </summary>
[GlobalClass]
public partial class NumberProviderRange : NumberProvider
{
	/// <summary>
	/// 最小值(含)
	/// </summary>
	[Export]
	[ExportGroup("Data")]
	public long MinNumber { get; set; }
	
	/// <summary>
	/// 最大值(含)
	/// </summary>
	[Export]
	public long MaxNumber { get; set; }

	/// <summary>
	/// GetValue()的实现
	/// </summary>
	/// <returns>返回Value属性的值</returns>
	public override long GetNumber(Guid guid)
	{
		return Random.Shared.NextInt64(MinNumber, MaxNumber);
	}

	public override long NumberPreviewAvg => (MinNumber + MaxNumber) / 2L;
	public override string NumberPreviewText => MinNumber + "~" + MaxNumber;
}