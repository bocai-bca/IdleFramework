using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using FileAccess = Godot.FileAccess;

namespace IdleFramework.Core;

/// <summary>
/// 存档访问，在运行时供UI场景和运行时类读写存档。提供以存档为单位级别的API，多数操作不需要访问游戏资源。
/// </summary>
public static class SaveAccess
{
	/// <summary>
	/// 任务结果枚举
	/// </summary>
	public enum WorkResult
	{
		/// <summary>
		/// 工作成功
		/// </summary>
		Success,
		/// <summary>
		/// 其他错误
		/// </summary>
		OtherError,
		/// <summary>
		/// 存档解析失败
		/// </summary>
		SaveParsingFailed,
		/// <summary>
		/// 寻找最后存档失败
		/// </summary>
		FindLatestSaveFailed,
		/// <summary>
		/// 文件系统错误
		/// </summary>
		FileSystemError,
	}
	
	/// <summary>
	/// 默认存档目录，目前的设计上不允许动态调整存档目录
	/// </summary>
	public const string DEFAULT_SAVE_DIR = "user://saves";
	/// <summary>
	/// 记录最后存档的文件名。
	/// </summary>
	public const string LATEST_SAVE_FILE_NAME = "latest_save";

	/// <summary>
	/// 当前是否正在多线程工作(如读写内存中的存档)
	/// </summary>
	public static bool IsMultiThreadWorking => !(WorkingTask == null || WorkingTask.IsCompleted);

	/// <summary>
	/// 工作线程
	/// </summary>
	public static Task<WorkResult> WorkingTask { get; private set; }

	/// <summary>
	/// 已加载的数据的辅助类。
	/// </summary>
	public static SaveDataHelper LoadedDataHelper
	{
		get;
		set
		{
			field?.death = true;
			field = value;
		}
	}

	/// <summary>
	/// 保存存档，并记录最后存档。
	/// 出于线程安全考虑，建议在所有情况下使用<c>StoreSaveForGameAsync()</c>。本方法主要供<c>SaveAccess</c>工作线程使用。
	/// </summary>
	/// <param name="saveDataHelper">要保存的存档的辅助类。</param>
	/// <param name="profileName">档案名。</param>
	/// <returns>任务结果。</returns>
	public static WorkResult StoreSaveForGame(SaveDataHelper saveDataHelper, string profileName)
	{
		string gameID = saveDataHelper.UsingGameResource.GameID;
		string fileName = $"{TimeHelper.GetUtcNowTick().ToString()}.ifs";
		string gameSavePath = DEFAULT_SAVE_DIR.PathJoin(gameID);
		string dirPath = gameSavePath.PathJoin(profileName);
		string latestSaveFilePath = gameSavePath.PathJoin(LATEST_SAVE_FILE_NAME);
		string saveFilePath = dirPath.PathJoin(fileName);
		FileAccess latestSaveFileAccess = FileAccess.Open(latestSaveFilePath, FileAccess.ModeFlags.Write);
		if (latestSaveFileAccess == null)
		{
			LogTr.Error("log.error.save_access.error_on_open_file", FileAccess.GetOpenError().ToString(), ProjectSettings.GlobalizePath(latestSaveFilePath));
			return WorkResult.FileSystemError;
		}
		Error error = DirAccess.MakeDirRecursiveAbsolute(dirPath);
		if (error != Error.Ok)
		{
			LogTr.Error("log.error.save_access.error_on_creating_dir", error.ToString(), ProjectSettings.GlobalizePath(latestSaveFilePath));
			latestSaveFileAccess.Dispose();
			return WorkResult.FileSystemError;
		}
		FileAccess saveFileAccess = FileAccess.OpenCompressed(saveFilePath, FileAccess.ModeFlags.Write);
		if (saveFileAccess == null)
		{
			LogTr.Error("log.error.save_access.error_on_open_file", FileAccess.GetOpenError().ToString(), ProjectSettings.GlobalizePath(saveFilePath));
			latestSaveFileAccess.Dispose();
			return WorkResult.FileSystemError;
		}
		string jsonText;
		lock (saveDataHelper.Lock) jsonText = saveDataHelper.UsingSaveData.ToJsonText();
		if (!saveFileAccess.StoreString(jsonText))
		{
			LogTr.Error("log.error.save_access.error_on_write_file", saveFileAccess.GetError().ToString(), ProjectSettings.GlobalizePath(saveFilePath));
			saveFileAccess.Dispose();
			latestSaveFileAccess.Dispose();
			return WorkResult.FileSystemError;
		}
		saveFileAccess.Dispose();
		if (!latestSaveFileAccess.StoreString(saveFilePath))
		{
			LogTr.Error("log.error.save_access.error_on_write_file", latestSaveFileAccess.GetError().ToString(), ProjectSettings.GlobalizePath(latestSaveFilePath));
			latestSaveFileAccess.Dispose();
			return WorkResult.FileSystemError;
		}
		latestSaveFileAccess.Dispose();
		return WorkResult.Success;
	}

	/// <summary>
	/// 保存存档，并记录最后存档。
	/// </summary>
	/// <param name="saveDataHelper">要保存的存档的辅助类。</param>
	/// <param name="profileName">档案名。</param>
	/// <returns>新启动的<c>Task&lt;WorkResult&gt;</c>实例，亦可以从<c>SaveAccess.WorkingTask</c>属性获得</returns>
	public static async Task<WorkResult> StoreSaveForGameAsync(SaveDataHelper saveDataHelper, string profileName) //含等待方法，请勿在工作线程中使用它
	{
		if (IsMultiThreadWorking) WorkingTask.Wait();
		WorkingTask = Task.Run(() => StoreSaveForGame(saveDataHelper, profileName));
		return await WorkingTask;
	}
	
	/// <summary>
	/// 加载给定游戏ID的最后存档，如果成功加载则可以通过<c>LoadedDataHelper</c>属性访问该存档，若失败则不会改动<c>LoadedDataHelper</c>。
	/// 出于线程安全考虑，建议在所有情况下使用<c>LoadLatestSaveForGameAsync()</c>。本方法主要供<c>SaveAccess</c>工作线程使用。
	/// </summary>
	/// <param name="gameResource">要加载存档的游戏资源。</param>
	/// <param name="saveDir">存档起始目录。</param>
	/// <returns>任务结果。</returns>
	public static WorkResult LoadLatestSaveForGame(GameResource gameResource, string saveDir = DEFAULT_SAVE_DIR) //工作线程方法，不要经过Safety方法而是使用lock直接访问线程保护成员
	{
		string gameID = gameResource.GameID;
		string latestSaveFilePath = DEFAULT_SAVE_DIR.PathJoin(gameID).PathJoin(LATEST_SAVE_FILE_NAME);
		if (!FileAccess.FileExists(latestSaveFilePath))
		{
			return WorkResult.FindLatestSaveFailed;
		}
		FileAccess latestSaveFileAccess = FileAccess.Open(latestSaveFilePath, FileAccess.ModeFlags.Read);
		if (latestSaveFileAccess == null)
		{
			LogTr.Error("log.error.save_access.error_on_open_file", FileAccess.GetOpenError().ToString(), ProjectSettings.GlobalizePath(latestSaveFilePath));
			return WorkResult.FileSystemError;
		}
		string latestSaveContent = latestSaveFileAccess.GetAsText();
		latestSaveFileAccess.Dispose();
		if (!latestSaveContent.IsAbsolutePath() || !FileAccess.FileExists(latestSaveContent))
		{
			LogTr.Error("log.error.save_access.latest_save_file_content_invalid");
			return WorkResult.FindLatestSaveFailed;
		}
		FileAccess saveFileAccess = FileAccess.Open(latestSaveContent, FileAccess.ModeFlags.Read);
		if (saveFileAccess == null)
		{
			LogTr.Error("log.error.save_access.error_on_open_file", FileAccess.GetOpenError().ToString(), ProjectSettings.GlobalizePath(latestSaveContent));
			return WorkResult.FileSystemError;
		}
		SaveData saveDataParsed = SaveData.ParseFromJsonText(saveFileAccess.GetAsText());
		if (saveDataParsed == null)
		{
			LogTr.Error("log.error.save_access.save_data_parser_returned_null");
			return WorkResult.SaveParsingFailed;
		}
		LoadedDataHelper = new SaveDataHelper(gameResource, saveDataParsed);
		return WorkResult.Success;
	}

	/// <summary>
	/// 启动多线程加载给定游戏资源的最后存档，作用详见<c>LoadLatestSaveForGame()</c>。
	/// 本类型的工作线程只能同时做一件事，如果<c>SaveAccess.WorkingTask</c>已在工作中，则调用此方法时会阻塞调用方线程直到工作线程完成上一轮工作。
	/// 返回值可以不await直接丢弃，后续可访问<c>SaveAccess.IsMultiThreadWorking</c>属性获悉异步工作是否完成。
	/// </summary>
	/// <param name="gameResource">要加载存档的游戏资源。</param>
	/// <param name="saveDir">存档起始目录</param>
	/// <returns>新启动的<c>Task&lt;WorkResult&gt;</c>实例，亦可以从<c>SaveAccess.WorkingTask</c>属性获得</returns>
	public static async Task<WorkResult> LoadLatestSaveForGameAsync(GameResource gameResource, string saveDir = DEFAULT_SAVE_DIR) //含等待方法，请勿在工作线程中使用它
	{
		if (IsMultiThreadWorking) WorkingTask.Wait();
		WorkingTask = Task.Run(() => LoadLatestSaveForGame(gameResource, saveDir));
		return await WorkingTask;
	}

	/// <summary>
	/// 获取指定游戏ID的最后的存档，如果该游戏没有最后存档则返回成功并给出null。
	/// </summary>
	/// <param name="gameID">要获取最后存档的游戏ID。</param>
	/// <param name="latestSavePath">最后存档的绝对路径，如果没有找到最后存档则为null。</param>
	/// <returns>任务结果。即使没有找到最后存档也会返回Success，仅在错误情况下会返回其他结果。</returns>
	public static WorkResult GetLatestSaveForGame(string gameID, out string latestSavePath)
	{
		latestSavePath = null;
		string profilesPath = DEFAULT_SAVE_DIR.PathJoin(gameID);
		string latestSaveFilePath = profilesPath.PathJoin(LATEST_SAVE_FILE_NAME);
		if (!DirAccess.DirExistsAbsolute(profilesPath) || !FileAccess.FileExists(latestSaveFilePath))
		{
			return WorkResult.Success;
		}
		FileAccess fileAccess = FileAccess.Open(latestSaveFilePath, FileAccess.ModeFlags.Read);
		if (fileAccess == null)
		{
			LogTr.Error("log.error.save_access.error_on_open_file", FileAccess.GetOpenError().ToString(), ProjectSettings.GlobalizePath(latestSaveFilePath));
			return WorkResult.FileSystemError;
		}
		string latestSaveContent = fileAccess.GetAsText();
		if (!latestSaveContent.IsAbsolutePath() || !FileAccess.FileExists(latestSaveContent))
		{
			return WorkResult.Success;
		}
		latestSavePath = latestSaveContent;
		return WorkResult.Success;
	}

	/// <summary>
	/// 为给定游戏ID创建存档并载入内存，新建的存档可通过<c>LoadedDatas</c>访问，但此方法不会直接向硬盘写入新存档，关于向硬盘写入存档文件详见<c>StoreSaveForGame()</c>。
	/// 出于线程安全考虑，建议在所有情况下使用<c>CreateSaveForGameAsync()</c>。
	/// </summary>
	/// <param name="gameResource">要创建存档的游戏资源。</param>
	/// <returns>任务结果，只会返回<c>SaveAccess.WorkResult.Success</c>。</returns>
	public static WorkResult CreateSaveForGame(GameResource gameResource) //工作线程方法，不要经过Safety方法而是使用lock直接访问线程保护成员
	{
		Logger.LogInfo(string.Format(Localization.Tr("log.info.save_access.creating_new_save_for_game"), gameResource.GameID));
		SaveDataHelper newHelper = new(gameResource, new SaveData());
		newHelper.InitWholeSave();
		LoadedDataHelper = newHelper;
		return WorkResult.Success;
	}

	/// <summary>
	/// 启动多线程为给定游戏ID创建存档并载入内存，新建的存档可通过<c>LoadedDatas</c>访问，但此方法不会直接向硬盘写入新存档，关于向硬盘写入存档文件详见<c>StoreSaveForGame()</c>。
	/// 本类型的工作线程只能同时做一件事，如果<c>SaveAccess.WorkingTask</c>已在工作中，则调用此方法时会阻塞调用方线程直到工作线程完成上一轮工作。
	/// 返回值可以不await直接丢弃，后续可访问<c>SaveAccess.IsMultiThreadWorking</c>属性获悉异步工作是否完成。
	/// </summary>
	/// <param name="gameResource">要创建存档的游戏资源。</param>
	/// <returns>新启动的<c>Task&lt;WorkResult&gt;</c>实例，亦可以从<c>SaveAccess.WorkingTask</c>属性获得</returns>
	public static async Task<WorkResult> CreateSaveForGameAsync(GameResource gameResource) //含等待方法，请勿在工作线程中使用它
	{
		if (IsMultiThreadWorking) WorkingTask.Wait();
		WorkingTask = Task.Run(() => CreateSaveForGame(gameResource));
		return await WorkingTask;
	}

	/// <summary>
	/// 获取指定游戏ID下指定档案的所有存档。
	/// </summary>
	/// <param name="gameID">要获取存档的游戏ID。</param>
	/// <param name="profileName">要获取存档的档案名。</param>
	/// <returns>该游戏ID下该档案的所有存档的路径，如果没有取得任何结果则返回空数组。顺序按照时间从临近到久远排序(可能不会总是如此)。</returns>
	public static string[] GetSavesForGame(string gameID, string profileName)
	{
		string profileDirCombined = DEFAULT_SAVE_DIR.PathJoin(gameID).PathJoin(profileName);
		if (!DirAccess.DirExistsAbsolute(profileDirCombined)) return [];
		DirAccess dirAccess = DirAccess.Open(profileDirCombined);
		if (dirAccess == null)
		{
			LogTr.Error("log.error.save_access.error_on_opening_dir", DirAccess.GetOpenError().ToString(), ProjectSettings.GlobalizePath(profileDirCombined));
			return [];
		}
		return dirAccess.GetFiles().Where(path => path.GetExtension() == "ifs").Reverse().ToArray();
	}

	/// <summary>
	/// 获取指定游戏ID的所有存档档案的名称。
	/// </summary>
	/// <param name="gameID">要获取存档档案路径的游戏ID。</param>
	/// <returns>该游戏ID的所有存档档案的路径，如果没有取得任何结果则返回空数组</returns>
	public static string[] GetProfilesForGame(string gameID)
	{
		string saveDirCombined = DEFAULT_SAVE_DIR.PathJoin(gameID);
		if (!DirAccess.DirExistsAbsolute(saveDirCombined)) return [];
		DirAccess dirAccess = DirAccess.Open(saveDirCombined);
		if (dirAccess == null)
		{
			LogTr.Error("log.error.save_access.error_on_opening_dir", DirAccess.GetOpenError().ToString(), ProjectSettings.GlobalizePath(saveDirCombined));
			return [];
		}
		return dirAccess.GetDirectories();
	}

	/// <summary>
	/// 为指定游戏ID创建新档案，本质上是为其创建文件夹。
	/// </summary>
	/// <param name="gameID">要新建档案的游戏ID。</param>
	/// <param name="profileName">新档案的名称，需要符合路径要求。</param>
	/// <returns>工作结果。</returns>
	public static WorkResult CreateProfileForGame(string gameID, string profileName)
	{
		string path = DEFAULT_SAVE_DIR.PathJoin(gameID).PathJoin(profileName);
		Error error = DirAccess.MakeDirRecursiveAbsolute(path);
		if (error != Error.Ok)
		{
			LogTr.Error("log.error.save_access.error_on_creating_dir", error.ToString(), ProjectSettings.GlobalizePath(path));
			return WorkResult.FileSystemError;
		}
		return WorkResult.Success;
	}

	/// <summary>
	/// 删除指定游戏ID的指定档案和其中的所有内容，本质上是删除其文件夹。
	/// </summary>
	/// <param name="gameID">要删除档案的游戏ID。</param>
	/// <param name="profileName">要删除的档案的名称。</param>
	/// <returns>工作结果。</returns>
	public static WorkResult DeleteProfileForGame(string gameID, string profileName)
	{
		// 这里懒得给Godot API写递归清理目录了，直接用System了。Godot啥时候通过PR-120860啊急急急急急急
		string path = ProjectSettings.GlobalizePath(DEFAULT_SAVE_DIR).PathJoin(gameID).PathJoin(profileName);
		try
		{
			Directory.Delete(path, true);
		}
		catch (UnauthorizedAccessException)
		{
			return WorkResult.FileSystemError;
		}
		catch (PathTooLongException)
		{
			return WorkResult.FileSystemError;
		}
		catch (Exception e)
		{
			LogTr.Error("log.error.save_access.exception_on_delete_profile", e.ToString());
			return WorkResult.OtherError;
		}
		return WorkResult.Success;
	}

	/// <summary>
	/// 按操作系统的文件管理器打开存档目录。
	/// </summary>
	/// <returns></returns>
	public static bool OpenExplorerToSaveDirectory()
	{
		string globalizePath = ProjectSettings.GlobalizePath(DEFAULT_SAVE_DIR);
		if (string.IsNullOrEmpty(globalizePath))
		{
			LogTr.Error("log.error.save_access.project_settings_returned_an_unusable_globalize_save_path");
			return false;
		}
		if (!Directory.Exists(globalizePath))
		{
			Directory.CreateDirectory(globalizePath);
		}
		Error error = OS.ShellShowInFileManager(globalizePath);
		if (error == Error.Ok) return true;
		LogTr.Error("log.error.save_access.os_returned_error_when_open_explorer", error.ToString());
		return false;
	}
}