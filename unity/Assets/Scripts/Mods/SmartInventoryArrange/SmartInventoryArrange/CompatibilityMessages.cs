using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SmartInventoryArrange;

internal static class CompatibilityMessages
{
	private static readonly CompatText Unknown = new CompatText("未知", "unknown", "неизвестно");

	internal static readonly CompatText Heading = new CompatText("兼容性", "Compatibility", "Совместимость");

	internal static readonly CompatText CopyLabel = new CompatText("复制诊断信息", "Copy diagnostics", "Скопировать диагностику");

	internal static readonly CompatText Copied = new CompatText("已复制诊断信息。", "Diagnostics copied.", "Диагностика скопирована.");

	internal static CompatText Feature(CompatFeature feature)
	{
		return feature switch
		{
			CompatFeature.Scheduling => new CompatText("智能排列核心", "Smart Arrange core", "Ядро умной сортировки"), 
			CompatFeature.Undo => new CompatText("模组撤销", "Mod undo", "Отмена действий мода"), 
			CompatFeature.MakeRoom => new CompatText("自动腾位", "Make room", "Освобождение места"), 
			CompatFeature.AfterInsert => new CompatText("放入后自动整理", "Arrange after placing", "Сортировка после помещения"), 
			CompatFeature.AltPlacement => new CompatText("Alt 强制放置", "Alt force placement", "Принудительное размещение с Alt"), 
			CompatFeature.Menu => new CompatText("模组右键菜单", "Mod right-click menu", "Контекстное меню мода"), 
			CompatFeature.DisabledMenu => new CompatText("原版整理菜单关闭时的模组入口", "Mod entry when the vanilla sort menu is off", "Пункт мода при отключённом обычном меню сортировки"), 
			CompatFeature.SettingsInput => new CompatText("设置窗口的输入保护", "Settings input guards", "Защита ввода в настройках"), 
			CompatFeature.DragLifetime => new CompatText("拖放跟踪", "Drag tracking", "Отслеживание перетаскивания"), 
			CompatFeature.FacilityDrop => new CompatText("储物设施自动腾位", "Make room in storage fixtures", "Освобождение места в стационарных хранилищах"), 
			CompatFeature.ContentRouting => new CompatText("放入仓库时按内容选页", "Choose a tab by contents", "Выбор вкладки по содержимому"), 
			_ => Unknown, 
		};
	}

	internal static CompatText Summary(CompatDiagnostic d)
	{
		string gameVersion = d.GameVersion;
		string text = ((d.Member.Length == 0) ? d.Feature.ToString() : d.Member);
		string exceptionType = d.ExceptionType;
		switch (d.Cause)
		{
		case CompatCause.OlderGame:
			return new CompatText("游戏版本 " + gameVersion + " 缺少所需接口。请在 Steam 更新到 0.46D 或较新版本，并验证游戏文件完整性。", "Game version " + gameVersion + " lacks a required API. Update to 0.46D or newer in Steam and verify the game files.", "В версии игры " + gameVersion + " нет нужного интерфейса. Обновите игру в Steam до 0.46D или новее и проверьте целостность файлов.");
		case CompatCause.NewerGame:
			return new CompatText("游戏已更新到 " + gameVersion + "，接口「" + text + "」已变化。请等待模组更新，或在工坊反馈。", "Game version " + gameVersion + " changed the API “" + text + "”. Wait for a mod update or report it in the Workshop.", "В версии игры " + gameVersion + " изменился интерфейс «" + text + "». Дождитесь обновления мода или сообщите об этом в Мастерской.");
		case CompatCause.SameVersion:
			return new CompatText("游戏 " + gameVersion + " 的接口「" + text + "」与预期不符，文件可能损坏或被修改。请在 Steam 验证游戏文件完整性。", "Game " + gameVersion + " has an unexpected API “" + text + "”; its files may be damaged or modified. Verify the game files in Steam.", "Интерфейс «" + text + "» в игре " + gameVersion + " не совпадает с ожидаемым: файлы могли быть изменены или повреждены. Проверьте целостность файлов в Steam.");
		case CompatCause.HarmonyLibrary:
		{
			string harmonyProvider = d.HarmonyProvider;
			return (harmonyProvider != null) ? new CompatText("Harmony 库可能有版本冲突，当前库来自模组「" + harmonyProvider + "」。请检查它是否有更新，或在工坊反馈。", "A Harmony version conflict is possible; “" + harmonyProvider + "” supplies the loaded library. Check for its update or report it in the Workshop.", "Возможен конфликт версий Harmony: загруженную библиотеку поставляет мод «" + harmonyProvider + "». Проверьте обновления мода или сообщите в Мастерской.") : new CompatText("Harmony 查找接口失败，可能是库版本冲突。请检查是否有模组自带 0Harmony.dll，或在工坊反馈。", "Harmony could not resolve an API; a library version conflict is possible. Check for mods bundling 0Harmony.dll or report it in the Workshop.", "Harmony не удалось найти интерфейс: возможен конфликт версий библиотеки. Проверьте, нет ли модов со своим 0Harmony.dll, или сообщите в Мастерской.");
		}
		default:
			if (exceptionType.Length > 0)
			{
				return new CompatText("检查「" + text + "」时出错（" + exceptionType + "）。请在工坊反馈这条信息。", "The check for “" + text + "” failed (" + exceptionType + "). Share this message in the Workshop.", "Проверка «" + text + "» завершилась ошибкой (" + exceptionType + "). Сообщите об этом в Мастерской.");
			}
			return new CompatText(Feature(d.Feature).Zh + "已停用（" + text + "）。请在工坊反馈兼容性诊断信息。", Feature(d.Feature).En + " is disabled (" + text + "). Share the compatibility diagnostics in the Workshop.", Feature(d.Feature).Ru + ": функция отключена (" + text + "). Передайте данные диагностики в Мастерской.");
		}
	}

	internal static string MemberLine(CompatDiagnostic d)
	{
		if (d.Member.Length == 0 && d.ExceptionType.Length == 0)
		{
			return "";
		}
		string text = ((d.Member.Length == 0) ? Unknown.Current : d.Member);
		return new CompatText("检查项：" + text, "Check: " + text, "Проверка: " + text).Current + ((d.ExceptionType.Length == 0) ? "" : (" · " + d.ExceptionType));
	}

	internal static string AffectedLine(CompatFeature f)
	{
		string[] array = (from x in StartupCompatibility.Affected(f)
			select Feature(x).Current).ToArray();
		if (array.Length != 0)
		{
			return new CompatText("受影响：", "Also unavailable: ", "Также недоступно: ").Current + string.Join(", ", array);
		}
		return "";
	}

	internal static string OwnersLine(CompatDiagnostic d)
	{
		if (d.Owners.Length != 0)
		{
			return new CompatText("同一位置还有这些模组的补丁：" + d.Owners + "（仅供参考）", "Other patch owners at the same target: " + d.Owners + " (for reference only)", "Другие владельцы патчей в том же месте: " + d.Owners + " (только для справки)").Current;
		}
		return "";
	}

	internal static void Show(CompatFeature feature)
	{
		CompatDiagnostic compatDiagnostic = StartupCompatibility.Diagnostic(feature);
		if ((object)compatDiagnostic != null)
		{
			CompatText compatText = Summary(compatDiagnostic);
			ArrangeFeedback.CompatibilityNotice(compatText.Zh, compatText.En, compatText.Ru);
		}
	}

	internal static string CopyText(IEnumerable<CompatDiagnostic> diagnostics)
	{
		Assembly assembly = typeof(CompatibilityMessages).Assembly;
		AssemblyInformationalVersionAttribute? customAttribute = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
		string text = ((customAttribute != null) ? customAttribute.InformationalVersion.Split('+')[0] : null) ?? assembly.GetName().Version?.ToString() ?? Unknown.Current;
		CompatDiagnostic[] array = diagnostics.ToArray();
		string text2 = ((array.Length == 0 || array[0].GameVersion.Length == 0) ? Unknown.Current : array[0].GameVersion);
		StringBuilder stringBuilder = new StringBuilder().AppendLine(Heading.Current).AppendLine(new CompatText("模组版本：" + text + " · 游戏版本：" + text2 + " · 测试版本：0.46D", "Mod version: " + text + " · Game version: " + text2 + " · Tested game: 0.46D", "Версия мода: " + text + " · Версия игры: " + text2 + " · Проверенная версия игры: 0.46D").Current);
		CompatDiagnostic[] array2 = array;
		foreach (CompatDiagnostic compatDiagnostic in array2)
		{
			stringBuilder.AppendLine($"{Feature(compatDiagnostic.Feature).Current} [{compatDiagnostic.Feature} / {compatDiagnostic.Cause}]").AppendLine(Summary(compatDiagnostic).Current);
			string text3 = MemberLine(compatDiagnostic);
			if (text3.Length > 0)
			{
				stringBuilder.AppendLine(text3);
			}
			bool flag = compatDiagnostic.ExceptionType.Length == 0;
			if (!flag)
			{
				CompatCause cause = compatDiagnostic.Cause;
				bool flag2 = (uint)cause <= 2u;
				flag = flag2;
			}
			if (flag)
			{
				stringBuilder.AppendLine(compatDiagnostic.Detail);
			}
			text3 = AffectedLine(compatDiagnostic.Feature);
			if (text3.Length > 0)
			{
				stringBuilder.AppendLine(text3);
			}
			text3 = OwnersLine(compatDiagnostic);
			if (text3.Length > 0)
			{
				stringBuilder.AppendLine(text3);
			}
		}
		return stringBuilder.ToString();
	}
}
