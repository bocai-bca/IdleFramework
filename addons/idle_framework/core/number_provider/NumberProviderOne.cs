using System;
using Godot;

namespace IdleFramework.Core;

/// <summary>
/// 数值提供器-壹。
/// 固定返回1，不使用上下文。
/// </summary>
[GlobalClass]
public partial class NumberProviderOne : NumberProvider
{
	public override long GetNumber(Guid guid) => 1L;
	public override long NumberPreviewAvg => 1L;
	public override string NumberPreviewText => "1";
}