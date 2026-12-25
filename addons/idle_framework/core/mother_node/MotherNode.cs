using System;
using Godot;
using l10n = IdleFramework.Localization;

namespace IdleFramework.Core;

/// <summary>
/// 主节点，本脚本需附着在一个<c>Node</c>节点上，该节点作为项目的主场景根节点。也充当运行时数据管理器的功能，托管当前游戏实例上的重要数据，如游戏资源等。
/// </summary>
[GlobalClass]
public partial class MotherNode : Node
{
	/// <summary>
	/// 状态枚举
	/// </summary>
	public enum State
	{
		/// <summary>
		/// 游戏资源就绪之前。
		/// </summary>
		BeforeGameResourceReady,
		/// <summary>
		/// 存档读取之前。此时<c>SaveAccess.LoadedDataHelper</c>不可用。
		/// </summary>
		BeforeLoadSave,
        /// <summary>
        /// 等待存档读取。此时<c>SaveAccess.LoadedDataHelper</c>不可用。
        /// </summary>
		WaitingForSaveLoading,
        /// <summary>
        /// 主运行-计时等待准备开启下一次更新
        /// </summary>
		MainRunning_WaitingUpdate,
        /// <summary>
        /// 主运行-更新中
        /// </summary>
        MainRunning_Updating,
        /// <summary>
        /// 当发生无法处理的错误时IdleFramework处于什么都不做的冻结状态，等待用户手动处理
        /// </summary>
        FreezeForUnhandlableError,
	}
	
	/// <summary>
	/// UI场景打包，指定一个<c>PackedScene</c>作为用于呈现画面和处理玩家输入的场景，该场景需要自行访问核心来获取数据。
	/// 若不知道如何实现一个功能完备的自定义UI场景，建议使用原厂UI场景
	/// </summary>
	[Export]
	public PackedScene PackedUIScene { get; set; }

	/// <summary>
	/// 游戏资源，指定一个<c>IdleFramework.GameResource</c>，作为定义游戏内容的数据源。
	/// 出于线程安全考虑，不要在运行时修改游戏资源以及其中嵌套的任何内容，游戏资源在设计上应当是只读的。
	/// 虽然在游戏启动后本属性总是可用，但推荐规范是在UI场景的脚本中使用<c>SaveAccess.LoadedDataHelper.UsingGameResource</c>访问游戏资源。
	/// </summary>
	[Export]
	public GameResource GameResource { get; set; }

	/// <summary>
	/// 单例模式的实例
	/// 会在新的本类场景实例化后被覆盖
	/// </summary>
	public static MotherNode Instance
	{
		get;
		set
		{
			if (field == null)
			{
				Logger.LogInfo("IdleFramework: Launching.");
				field = value;
				return;
			}
			if (field == value) return;
			field.QueueFree();
			field = value;
		}
	}

	/// <summary>
	/// UI场景的实例
	/// </summary>
	public UIScene UISceneInstance { get; set; }

	/// <summary>
	/// 当前状态
	/// </summary>
	public State CurrentState
	{
		get;
		set
		{
			switch (value)
			{
				case State.FreezeForUnhandlableError:
					Logger.LogError(l10n.Tr("log.error.mother_node.going_to_freeze_for_unhandlable_error"));
					break;
			}
			field = value;
		}
	} = State.BeforeGameResourceReady;

	public override void _Notification(int what)
	{
		switch (what)
		{
			case (int)NotificationSceneInstantiated:
				Instance = this;
				break;
		}
	}

	/// <summary>
	/// _Ready覆写
	/// </summary>
	public override void _Ready()
	{
		LoadRuntimeBuiltinTranslations();
		Logger.LogInfo(l10n.Tr("log.info.mother_node.ready_start"));
		if (!InitCheck(out string alertMessage))
		{
			OS.Alert(l10n.Tr("alert.context.idle_framework_launch_failed") + "\n" + alertMessage, l10n.Tr("alert.title.idle_framework_fatal"));
			GetTree().Quit();
			return;
		}
		l10n.LoadRuntimeTranslations(GameResource.Translations); //加载游戏资源提供的翻译
		if (!PlaceUIScene())
		{
			GetTree().Quit();
			return;
		}
		GetWindow().MinSize = UISceneInstance.WindowMinSize;
		LogTr.Info("log.info.mother_node.launch_completed");
		CurrentState = State.BeforeLoadSave;
		UISceneInstance.OnGameResourceReady();
	}

	/// <summary>
	/// _Process覆写
	/// </summary>
	/// <param name="delta">delta</param>
	public override void _Process(double delta)
	{
		switch (CurrentState)
		{
			case State.BeforeLoadSave:
				StateProcess_BeforeLoadSave();
				break;
			case State.WaitingForSaveLoading:
				StateProcess_WaitingForSaveLoading();
				break;
			case State.MainRunning_WaitingUpdate:
				StateProcess_MainRunning_WaitingUpdate();
				break;
			case State.MainRunning_Updating:
				StateProcess_MainRunning_Updating();
				break;
		}
	}

	/// <summary>
	/// 使更新器开启一次更新。
	/// </summary>
	public void LaunchOnceUpdate()
	{
		if (Updater.SaveDataHelperInHandle != SaveAccess.LoadedDataHelper) Updater.SaveDataHelperInHandle = SaveAccess.LoadedDataHelper;
		_ = Updater.UpdateDataAsync();
		lastUpdateTime = DateTime.UtcNow;
	}

	/// <summary>
	/// 加载内置运行时翻译至本地化管理器
	/// </summary>
	public static void LoadRuntimeBuiltinTranslations()
	{
		Godot.Collections.Array<Translation> translations = [];
		foreach (string path in Pathes.RuntimeBuiltinTranslations.Values)
		{
			translations.Add(GD.Load<Translation>(path));
		}
		l10n.LoadRuntimeTranslations(translations);
		LogTr.Info("log.info.mother_node.runtime_builtin_translations_loaded");
	}
	
	/// <summary>
	/// 初始化检测，检查本主节点实例的导出属性是否都已被填写，若有为<c>null</c>的则检测不通过。还会对游戏资源进行检查，并在出现错误时报告。
	/// </summary>
	/// <param name="alertMessage">检测不通过时的警告消息，已翻译</param>
	/// <returns>检测通过与否</returns>
	public bool InitCheck(out string alertMessage)
	{
		LogTr.Info("log.info.mother_node.init_check_start");
		bool result = true;
		alertMessage = "";
		if (GameResource == null)
		{
			alertMessage += l10n.Tr("alert.context.game_resource_not_specified");
			result = false;
		}
		else
		{
			if (!GameResource.GameID.IsValidFileName())
			{
				alertMessage += l10n.Tr("alert.context.game_resource_gameid_invalid_for_file_system");
				result = false;
			}
			foreach ((string id, SpaceRegistryObject registryObject) in GameResource.SpaceRegistry)
			{
				if (registryObject != null) continue;
				alertMessage += string.Format(l10n.Tr("alert.context.space_registry_object_is_null"), id);
				result = false;
			}
			foreach ((string id, ItemRegistryObject registryObject) in GameResource.ItemRegistry)
			{
				if (registryObject != null) continue;
				alertMessage += string.Format(l10n.Tr("alert.context.item_registry_object_is_null"), id);
				result = false;
			}
			foreach ((string id, IDSetRegistryObject registryObject) in GameResource.ItemIDSetRegistry)
			{
				if (registryObject != null)
				{
					foreach (string itemId in registryObject.IDs)
					{
						if (GameResource.ItemRegistry.ContainsKey(itemId)) continue;
						alertMessage += string.Format(l10n.Tr("alert.context.item_set_contains_an_unexist_item"), id, itemId);
						result = false;
					}
					continue;
				}
				alertMessage += string.Format(l10n.Tr("alert.context.item_set_registry_object_is_null"), id);
				result = false;
			}
			foreach ((string id, RecipeRegistryObject registryObject) in GameResource.RecipeRegistry)
			{
				if (registryObject != null) continue;
				alertMessage += string.Format(l10n.Tr("alert.context.recipe_registry_object_is_null"), id);
				result = false;
			}
			foreach ((string id, ContainerRegistryObject registryObject) in GameResource.ContainerRegistry)
			{
				if (registryObject != null)
				{
					if (!GameResource.ItemRegistry.ContainsKey(id))
					{
						alertMessage += string.Format(l10n.Tr("alert.context.container_registry_object_has_no_item_registered"), id);
						result = false;
					}
					continue;
				}
				alertMessage += string.Format(l10n.Tr("alert.context.container_registry_object_is_null"), id);
				result = false;
			}
			foreach ((string id, FactoryRegistryObject registryObject) in GameResource.FactoryRegistry)
			{
				if (registryObject != null)
				{
					if (!GameResource.ItemRegistry.ContainsKey(id))
					{
						alertMessage += string.Format(l10n.Tr("alert.context.factory_registry_object_has_no_item_registered"), id);
						result = false;
					}
					continue;
				}
				alertMessage += string.Format(l10n.Tr("alert.context.factory_registry_object_is_null"), id);
				result = false;
			}
		}
		if (PackedUIScene != null) return result;
		alertMessage += l10n.Tr("alert.context.packed_ui_scene_not_specified");
		return false;
	}
	
	/// <summary>
	/// 实例化并放置UI场景，新的UI场景实例将被添加为子节点，若存在旧的UI场景将被直接<c>QueueFree()</c>
	/// </summary>
	/// <returns>成功与否</returns>
	/// <remarks>若属性<c>PackedUIScene</c>为<c>null</c>则在执行此方法时会出现空引用异常，若<c>PackedUIScene</c>未能实例化为<c>UIScene</c>场景则会直接调用<c>OS.Alert()</c></remarks>
	public bool PlaceUIScene()
	{
		if (IsInstanceValid(UISceneInstance))
		{
			UISceneInstance.QueueFree();
			Logger.LogWarning(l10n.Tr("log.warning.mother_node.placing_ui_scene_but_exist_elder"));
		}
		if (PackedUIScene.Instantiate() is not UIScene uiSceneInstance)
		{
			OS.Alert(l10n.Tr("alert.context.idle_framework_launch_failed") + "\n" + l10n.Tr("alert.context.ui_scene_instantiation_error"), l10n.Tr("alert.title.idle_framework_fatal"));
			return false;
		}
		UISceneInstance = uiSceneInstance;
		l10n.LoadRuntimeTranslations(uiSceneInstance.UISceneTranslations);
		Logger.LogInfo(l10n.Tr("log.info.mother_node.ui_scene_translations_loaded"));
		AddChild(uiSceneInstance);
		Logger.LogInfo(l10n.Tr("log.info.mother_node.added_ui_scene"));
		return true;
	}
}