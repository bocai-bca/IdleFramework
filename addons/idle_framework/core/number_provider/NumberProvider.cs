using System;
using Godot;

namespace IdleFramework.Core;

/// <summary>
/// 数值提供器的抽象基类
/// </summary>
[GlobalClass]
public abstract partial class NumberProvider : IdleFrameworkResource
{
	/// <summary>
	/// 获取值的抽象方法，需要在子类中实现。
	/// </summary>
	/// <param name="guid">调用者GUID，可以通过其让数值提供器在存档数据中追溯调用者来源，寻找上下文的复杂数据来让数值提供器能够随环境变化其输出。</param>
	/// <returns>该数值提供器本次获取提供的值。</returns>
	public abstract long GetNumber(Guid guid);

	/// <summary>
	/// 该数值提供器的返回值的预期平均数值，需要保证可在任意线程调用，返回值不会变化。
	/// 数值提供器之间可能存在嵌套，此数值也有嵌套获取的可能。
	/// </summary>
	/// <returns></returns>
	public abstract long NumberPreviewAvg { get; }

	/// <summary>
	/// 该数值提供器的返回值的预览文本，需要保证可在任意线程调用，返回值不会变化、文本简短、不依赖环境的地区语言。
	/// 数值提供器之间可能存在嵌套，此文本也有嵌套获取的可能。
	/// </summary>
	public abstract string NumberPreviewText { get; }
}