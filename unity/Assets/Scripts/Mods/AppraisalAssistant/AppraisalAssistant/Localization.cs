using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AppraisalAssistant;

internal static class Localization
{
	private sealed class Template
	{
		internal string Key;

		internal Regex Pattern;
	}

	internal static readonly string[] Choices = new string[9] { "auto", "zh-CN", "en", "ja", "de", "fr", "es", "ru", "pl" };

	internal static readonly string[] OtherLocales = new string[6] { "de", "es", "fr", "ja", "pl", "ru" };

	private static readonly Dictionary<string, string[]> Translations = MakeTranslations();

	private static readonly Dictionary<string, string> NativeKeys = MakeNativeKeys();

	private static readonly Dictionary<string, string> NativeCache = new Dictionary<string, string>();

	private static readonly List<Template> Templates = MakeTemplates();

	private static Func<string, string, string, string> nativeReader;

	internal static string Normalize(string code)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return "en";
		}
		code = code.Trim().Replace('_', '-').ToLowerInvariant();
		switch (code)
		{
		case "zh":
		case "zh-cn":
		case "zh-hans":
		case "zh-hans-cn":
			return "zh";
		default:
		{
			string[] otherLocales = OtherLocales;
			foreach (string text in otherLocales)
			{
				if (code == text || code.StartsWith(text + "-", StringComparison.Ordinal))
				{
					return text;
				}
			}
			return "en";
		}
		}
	}

	internal static void BindNative(Func<string, string, string, string> reader)
	{
		nativeReader = reader;
	}

	internal static void ResetNative()
	{
		nativeReader = null;
		NativeCache.Clear();
	}

	internal static string Native(string locale, string table, string key)
	{
		if (nativeReader == null)
		{
			return null;
		}
		locale = Normalize(locale);
		string key2 = locale + "/" + table + "/" + key;
		if (NativeCache.TryGetValue(key2, out var value))
		{
			return value;
		}
		try
		{
			string text = nativeReader(locale, table, key);
			if (string.IsNullOrWhiteSpace(text) || text == key || text.IndexOf("No translation found", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return null;
			}
			NativeCache[key2] = text;
			return text;
		}
		catch
		{
			return null;
		}
	}

	internal static string Pick(string locale, string chinese, string english)
	{
		locale = Normalize(locale);
		if (english == null)
		{
			return null;
		}
		if (NativeKeys.TryGetValue(english, out var value))
		{
			List<string> list = new List<string>();
			string[] array = value.Split('+');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split('/');
				bool flag = array2[1].EndsWith("~", StringComparison.Ordinal);
				string text = Native(locale, array2[0], array2[1].TrimEnd('~'));
				if (text == null)
				{
					list.Clear();
					break;
				}
				if (flag)
				{
					text = Regex.Replace(text, "\\s*[（(][+-]\\d+[^)）]*[)）]\\s*$", "");
				}
				list.Add(text.Trim());
			}
			if (list.Count > 0)
			{
				return string.Join("\n", list);
			}
		}
		if (!(locale == "zh"))
		{
			return Translate(locale, english);
		}
		return chinese;
	}

	internal static string Translate(string locale, string english)
	{
		locale = Normalize(locale);
		if (english == null || locale == "en" || locale == "zh")
		{
			return english;
		}
		int num = Array.IndexOf(OtherLocales, locale);
		if (num < 0)
		{
			return english;
		}
		if (Translations.TryGetValue(english, out var value))
		{
			return value[num];
		}
		foreach (Template template in Templates)
		{
			Match match = template.Pattern.Match(english);
			if (match.Success)
			{
				object[] array = new object[match.Groups.Count - 1];
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = match.Groups[i + 1].Value;
				}
				if (template.Key.StartsWith("{0} ", StringComparison.Ordinal) && array.Length != 0 && ((string)array[0] == "Company name" || (string)array[0] == "Product name"))
				{
					array[0] = Translate(locale, (string)array[0]);
				}
				if (template.Key == "Outfit mismatch: identified as “{0}”, but wearing {1}.")
				{
					array[1] = Translate(locale, (string)array[1]);
				}
				return string.Format(CultureInfo.InvariantCulture, Translations[template.Key][num], array);
			}
		}
		return english;
	}

	private static List<Template> MakeTemplates()
	{
		List<Template> list = new List<Template>();
		foreach (string key in Translations.Keys)
		{
			if (key.Contains("{0}"))
			{
				string text = Regex.Escape(key);
				for (int i = 0; i < 4; i++)
				{
					text = text.Replace(Regex.Escape("{" + i + "}"), "(.*?)");
				}
				list.Add(new Template
				{
					Key = key,
					Pattern = new Regex("\\A" + text + "\\z", RegexOptions.CultureInvariant)
				});
			}
		}
		return list;
	}

	private static Dictionary<string, string[]> MakeTranslations()
	{
		Dictionary<string, string[]> dictionary = new Dictionary<string, string[]>();
		dictionary["Augmented: "] = new string[6] { "Aug: ", "Ciberaumentado: ", "Aug : ", "AI人間：", "Augmentowany: ", "Аугмент: " };
		dictionary["    Wanted: "] = new string[6] { "    Gesucht: ", "    En busca: ", "    Recherché : ", "    指名手配：", "    Poszukiwany: ", "    В розыске: " };
		dictionary[", "] = new string[6] { ", ", ", ", ", ", "、", ", ", ", " };
		dictionary["."] = new string[6] { ".", ".", ".", "。", ".", "." };
		dictionary["Language"] = new string[6] { "Sprache", "Idioma", "Langue", "言語", "Język", "Язык" };
		dictionary["Show Appraisal Assistant"] = new string[6] { "Appraisal Assistant anzeigen", "Mostrar Appraisal Assistant", "Afficher Appraisal Assistant", "鑑定アシスタントを表示", "Pokaż Asystenta wyceny", "Показывать помощника оценки" };
		dictionary["Authenticity check"] = new string[6] { "Echtheitsprüfung", "Comprobar autenticidad", "Vérification d’authenticité", "真贋鑑定", "Sprawdzanie autentyczności", "Проверка подлинности" };
		dictionary["Correct value"] = new string[6] { "Tatsächlicher Wert", "Valor real", "Valeur réelle", "実際の価値", "Rzeczywista wartość", "Истинная стоимость" };
		dictionary["Value appraisal"] = new string[6] { "Wertschätzung", "Tasación", "Estimation", "価値鑑定", "Wycena", "Оценка стоимости" };
		dictionary["Augmented alert"] = new string[6] { "Warnung vor Augmentierten", "Alerta de ciberaumentado", "Alerte d’Aug", "AI人間の警告", "Ostrzeżenie o Ulepszonym", "Предупреждение об аугменте" };
		dictionary["Wanted alert"] = new string[6] { "Fahndungswarnung", "Alerta de fugitivo", "Alerte de personne recherchée", "指名手配の警告", "Ostrzeżenie o poszukiwanym", "Предупреждение о розыске" };
		dictionary["Wine berry quality display"] = new string[6] { "Blühbeerenqualität anzeigen", "Mostrar calidad de bayaúva", "Afficher la qualité du floraisin", "ブルームベリーの品質表示", "Pokaż jakość KwiatoGód", "Качество цветоягод" };
		dictionary["Authenticity explanations"] = new string[6] { "Erklärungen zur Echtheit", "Explicaciones de autenticidad", "Explications d’authenticité", "真贋の詳細解説", "Objaśnienia autentyczności", "Объяснение подлинности" };
		dictionary["Value breakdown"] = new string[6] { "Wertaufschlüsselung", "Desglose del valor", "Détail de la valeur", "価値の内訳", "Składniki wartości", "Расчёт стоимости" };
		dictionary["Augmented explanations"] = new string[6] { "Erklärungen zu Augmentierten", "Explicaciones de ciberciberaumentados", "Explications sur les Augs", "AI人間の詳細解説", "Objaśnienia Ulepszonych", "Признаки аугментов" };
		dictionary["Enable Fill estimate"] = new string[6] { "Schätzwert eintragen aktivieren", "Activar Rellenar tasación", "Activer Remplir l’estimation", "推定額の入力を有効化", "Włącz wpisywanie wyceny", "Включить ввод оценки" };
		dictionary["Show pressure value"] = new string[6] { "Druckwert anzeigen", "Mostrar nivel de presión", "Afficher le niveau de pression", "圧力値を表示", "Pokaż poziom presji", "Показывать уровень давления" };
		dictionary["Show brewing quality value"] = new string[6] { "Braubeitrag anzeigen", "Mostrar aporte a la fermentación", "Afficher la contribution à la vinification", "醸造品質値を表示", "Pokaż wkład w jakość wina", "Показывать вклад в качество вина" };
		dictionary["Window size: 0 small / 1 normal / 2 large"] = new string[6] { "Fenstergröße: 0 klein / 1 normal / 2 groß", "Ventana: 0 pequeña / 1 normal / 2 grande", "Fenêtre : 0 petite / 1 normale / 2 grande", "ウィンドウサイズ：0 小 / 1 標準 / 2 大", "Okno: 0 małe / 1 normalne / 2 duże", "Размер окна: 0 малый / 1 обычный / 2 большой" };
		dictionary["Inspector"] = new string[6] { "Appraisal Assistant", "Asistente de tasación", "Assistant d’évaluation", "鑑定アシスタント", "Asystent wyceny", "Помощник оценки" };
		dictionary["Inspector Settings"] = new string[6] { "Einstellungen", "Ajustes de tasación", "Paramètres d’évaluation", "鑑定設定", "Ustawienia wyceny", "Настройки помощника" };
		dictionary["Authenticity check - Details"] = new string[6] { "Echtheitsprüfung – Details", "Autenticidad: detalles", "Authenticité – Détails", "真贋鑑定・詳細設定", "Autentyczność – szczegóły", "Подлинность — подробности" };
		dictionary["Value appraisal - Details"] = new string[6] { "Wertschätzung – Details", "Tasación: detalles", "Estimation – Détails", "価値鑑定・詳細設定", "Wycena – szczegóły", "Оценка — подробности" };
		dictionary["Augmented alert - Details"] = new string[6] { "Warnung vor Augmentierten – Details", "Alerta de ciberaumentado: detalles", "Alerte d’Aug – Détails", "AI人間の警告・詳細設定", "Ulepszeni – szczegóły", "Аугменты — подробности" };
		dictionary["Wine berry quality - Details"] = new string[6] { "Blühbeerenqualität – Details", "Calidad de bayaúva: detalles", "Qualité du floraisin – Détails", "ブルームベリーの品質・詳細設定", "Jakość KwiatoGód – szczegóły", "Качество цветоягод — подробности" };
		dictionary["Explanation mode"] = new string[6] { "Erklärungsmodus", "Modo de explicación", "Mode d’explication", "解説モード", "Tryb objaśnień", "Режим пояснений" };
		dictionary["Details…"] = new string[6] { "Details…", "Detalles…", "Détails…", "詳細設定…", "Szczegóły…", "Подробности…" };
		dictionary["Feedback"] = new string[6] { "Feedback", "Comentarios", "Signaler", "問題を報告", "Zgłoś problem", "Сообщить" };
		dictionary["Support author"] = new string[6] { "Unterstützen", "Apoyar al autor", "Soutenir", "作者を支援", "Wesprzyj autora", "Поддержать" };
		dictionary["Open the feedback form in your browser"] = new string[6] { "Feedbackformular im Browser öffnen", "Abrir formulario de comentarios en el navegador", "Ouvrir le formulaire de commentaires dans le navigateur", "ブラウザーで報告フォームを開く", "Otwórz formularz zgłoszenia w przeglądarce", "Открыть форму обратной связи в браузере" };
		dictionary["Open the author's Afdian page in your browser"] = new string[6] { "Afdian-Seite des Autors im Browser öffnen", "Abrir la página de Afdian del autor", "Ouvrir la page Afdian de l’auteur", "ブラウザーで作者のAfdianページを開く", "Otwórz stronę Afdian autora w przeglądarce", "Открыть страницу автора на Afdian в браузере" };
		dictionary["True value"] = new string[6] { "Tatsächlicher Wert", "Valor real", "Valeur réelle", "実際の価値", "Rzeczywista wartość", "Истинная стоимость" };
		dictionary["Starting value"] = new string[6] { "Grundwert", "Valor base", "Valeur de base", "基本価値", "Wartość bazowa", "Базовая стоимость" };
		dictionary["Subtotal"] = new string[6] { "Zwischensumme", "Subtotal", "Sous-total", "小計", "Suma częściowa", "Промежуточный итог" };
		dictionary["Minimum value ("] = new string[6] { "Mindestwert (", "Valor mínimo (", "Valeur minimale (", "最低価値（", "Wartość minimalna (", "Минимальная стоимость (" };
		dictionary[")"] = new string[6] { ")", ")", ")", "）", ")", ")" };
		dictionary["Show calculation"] = new string[6] { "Berechnung anzeigen", "Ver cálculo", "Afficher le calcul", "計算過程を表示", "Pokaż obliczenia", "Показать расчёт" };
		dictionary["Hide calculation"] = new string[6] { "Berechnung ausblenden", "Ocultar cálculo", "Masquer le calcul", "計算過程を閉じる", "Ukryj obliczenia", "Скрыть расчёт" };
		dictionary["Fill estimate"] = new string[6] { "Schätzwert eintragen", "Rellenar tasación", "Remplir l’estimation", "推定額を入力", "Wpisz wycenę", "Ввести оценку" };
		dictionary["Fill the estimate with the true value, then submit it yourself"] = new string[6] { "Tatsächlichen Wert eintragen; selbst bestätigen", "Rellenar con el valor real; debes enviarlo tú", "Insérer la valeur réelle ; validez vous-même", "実際の価値を入力します。提出は手動で行ってください", "Wpisz rzeczywistą wartość; zatwierdź samodzielnie", "Ввести истинную стоимость; подтвердите самостоятельно" };
		dictionary["Available when the appraisal service input is open"] = new string[6] { "Verfügbar, wenn das Bewertungsfeld offen ist", "Disponible al abrir el campo de tasación", "Disponible lorsque le champ d’estimation est ouvert", "鑑定サービスの入力欄が開いているときに使用可能", "Dostępne przy otwartym polu wyceny", "Доступно при открытом поле оценки" };
		dictionary["Calculation details pending verification"] = new string[6] { "Berechnungsdetails noch ungeprüft", "Detalles del cálculo pendientes de verificar", "Détails du calcul à vérifier", "計算の詳細は未検証です", "Szczegóły obliczeń wymagają weryfikacji", "Детали расчёта ещё не проверены" };
		dictionary["The appraisal value is temporarily unavailable."] = new string[6] { "Der Schätzwert ist derzeit nicht verfügbar.", "La tasación no está disponible temporalmente.", "L’estimation est temporairement indisponible.", "現在、鑑定額を読み取れません。", "Wycena jest chwilowo niedostępna.", "Оценка временно недоступна." };
		dictionary["The current appraisal rules have not been verified."] = new string[6] { "Die aktuellen Bewertungsregeln sind ungeprüft.", "Las reglas de tasación actuales no están verificadas.", "Les règles d’estimation actuelles ne sont pas vérifiées.", "現在の鑑定ルールは未検証です。", "Obecne reguły wyceny nie zostały zweryfikowane.", "Текущие правила оценки ещё не проверены." };
		dictionary["This appraisal type is not supported yet."] = new string[6] { "Diese Bewertungsart wird noch nicht unterstützt.", "Este tipo de tasación aún no es compatible.", "Ce type d’estimation n’est pas encore pris en charge.", "この品目の鑑定にはまだ対応していません。", "Ten rodzaj wyceny nie jest jeszcze obsługiwany.", "Этот вид оценки пока не поддерживается." };
		dictionary["This game build needs support. Please update Appraisal Assistant."] = new string[6] { "Diese Spielversion benötigt eine Anpassung. Bitte Appraisal Assistant aktualisieren.", "Esta versión del juego necesita adaptación. Actualiza Appraisal Assistant.", "Cette version du jeu nécessite une adaptation. Mettez Appraisal Assistant à jour.", "このゲーム版への対応が必要です。鑑定アシスタントを更新してください。", "Ta wersja gry wymaga dostosowania. Zaktualizuj Asystenta wyceny.", "Для этой версии игры нужна адаптация. Обновите помощник оценки." };
		dictionary["Item: "] = new string[6] { "Gegenstand: ", "Objeto: ", "Objet : ", "アイテム：", "Przedmiot: ", "Предмет: " };
		dictionary["Checks:"] = new string[6] { "Prüfpunkte:", "Comprobaciones:", "Vérifications :", "確認項目：", "Sprawdzane cechy:", "Проверки:" };
		dictionary["Checks: unknown"] = new string[6] { "Prüfpunkte: unbekannt", "Comprobaciones: desconocidas", "Vérifications : inconnues", "確認項目：不明", "Sprawdzane cechy: nieznane", "Проверки: неизвестно" };
		dictionary[" (unavailable)"] = new string[6] { " (nicht verfügbar)", " (no disponible)", " (indisponible)", "（未取得）", " (niedostępne)", " (недоступно)" };
		dictionary["Unknown"] = new string[6] { "Unbekannt", "Desconocido", "Inconnu", "不明", "Nieznane", "Неизвестно" };
		dictionary["Not applicable"] = new string[6] { "Nicht zutreffend", "No aplicable", "Sans objet", "対象外", "Nie dotyczy", "Неприменимо" };
		dictionary["Unusable"] = new string[6] { "Unbrauchbar", "Inutilizable", "Inutilisable", "使用不可", "Niezdatne do użytku", "Непригодно" };
		dictionary["Dried"] = new string[6] { "Vertrocknet", "Seco", "Desséché", "乾燥", "Wysuszone", "Высохшие" };
		dictionary["Quality: "] = new string[6] { "Qualität: ", "Calidad: ", "Qualité : ", "品質：", "Jakość: ", "Качество: " };
		dictionary["Brewing quality value: "] = new string[6] { "Braubeitrag: ", "Aporte a la fermentación: ", "Contribution à la vinification : ", "醸造品質値：", "Wkład w jakość wina: ", "Вклад в качество вина: " };
		dictionary[" · Brewing contribution "] = new string[6] { " · Braubeitrag ", " · Aporte a la fermentación ", " · Contribution à la vinification ", "・醸造への寄与 ", " · Wkład w jakość wina ", " · Вклад в качество вина " };
		dictionary["Yes"] = new string[6] { "Ja", "Sí", "Oui", "はい", "Tak", "Да" };
		dictionary["No"] = new string[6] { "Nein", "No", "Non", "いいえ", "Nie", "Нет" };
		dictionary["Name: "] = new string[6] { "Name: ", "Nombre: ", "Nom : ", "名前：", "Imię: ", "Имя: " };
		dictionary["Bounty: $"] = new string[6] { "Kopfgeld: $", "Recompensa: $", "Prime : $", "懸賞金：$", "Nagroda: $", "Награда: $" };
		dictionary["Faction: "] = new string[6] { "Fraktion: ", "Facción: ", "Faction : ", "勢力：", "Frakcja: ", "Фракция: " };
		dictionary["Faction reputation: "] = new string[6] { "Fraktionsruf: ", "Reputación con la facción: ", "Réputation de faction : ", "勢力の評判：", "Reputacja frakcji: ", "Репутация фракции: " };
		dictionary["After report: "] = new string[6] { "Nach Meldung: ", "Tras denunciar: ", "Après signalement : ", "通報後：", "Po zgłoszeniu: ", "После доноса: " };
		dictionary["Report reputation preview: unknown"] = new string[6] { "Ruf nach Meldung: unbekannt", "Reputación tras denunciar: desconocida", "Réputation après signalement : inconnue", "通報後の評判：不明", "Reputacja po zgłoszeniu: nieznana", "Репутация после доноса: неизвестно" };
		dictionary["Report reputation: no faction record"] = new string[6] { "Ruf nach Meldung: keine Fraktionsdaten", "Reputación: sin datos de facción", "Réputation : aucune donnée de faction", "通報後の評判：勢力データなし", "Reputacja: brak danych frakcji", "Репутация: нет данных фракции" };
		dictionary["Augmented reports use a separate flow"] = new string[6] { "Aug-Meldungen werden gesondert behandelt", "Las denuncias de ciberciberaumentados siguen otro proceso", "Les signalements d’Augs suivent une procédure distincte", "AI人間の通報は別の処理になります", "Zgłoszenia Ulepszonych mają osobną procedurę", "Донос на аугмента обрабатывается отдельно" };
		dictionary["WANTED"] = new string[6] { "GESUCHT", "SE BUSCA", "RECHERCHÉ", "指名手配", "POSZUKIWANY", "В РОЗЫСКЕ" };
		dictionary["Wanted status: unknown"] = new string[6] { "Fahndungsstatus: unbekannt", "Estado de búsqueda: desconocido", "Statut de recherche : inconnu", "指名手配状況：不明", "Status poszukiwania: nieznany", "Статус розыска: неизвестно" };
		dictionary["No customer at the counter"] = new string[6] { "Kein Kunde am Tresen", "No hay cliente en el mostrador", "Aucun client au comptoir", "カウンターに客がいません", "Brak klienta przy ladzie", "У прилавка нет клиента" };
		dictionary["Inspect an item with the magnifier"] = new string[6] { "Gegenstand mit der Lupe untersuchen", "Examina un objeto con la lupa", "Examinez un objet avec la loupe", "虫眼鏡でアイテムを調べてください", "Zbadaj przedmiot lupą", "Осмотрите предмет с помощью лупы" };
		dictionary["Value Appraisal · "] = new string[6] { "Wertschätzung · ", "Tasación · ", "Estimation · ", "価値鑑定・", "Wycena · ", "Оценка · " };
		dictionary["Value Appraisal"] = new string[6] { "Wertschätzung", "Tasación", "Estimation", "価値鑑定", "Wycena", "Оценка" };
		dictionary["Augmented identity: unknown"] = new string[6] { "Aug-Identität: unbekannt", "Identidad de ciberaumentado: desconocida", "Identité d’Aug : inconnue", "AI人間かどうか：不明", "Tożsamość Ulepszonego: nieznana", "Принадлежность к аугментам: неизвестно" };
		dictionary["Augmented pressure: "] = new string[6] { "Druck der Augmentierten: ", "Presión de ciberciberaumentados: ", "Pression des Augs : ", "AI人間の圧力：", "Presja Ulepszonych: ", "Давление аугментов: " };
		dictionary["Detection evidence:"] = new string[6] { "Erkannte Hinweise:", "Indicios detectados:", "Indices observés :", "検出の根拠：", "Zaobserwowane poszlaki:", "Обнаруженные признаки:" };
		dictionary["No obvious clue verified so far; identity is confirmed by the game's internal verdict."] = new string[6] { "Bisher kein eindeutiger Hinweis bestätigt; die Identität beruht auf dem Spielurteil.", "Aún no se han verificado indicios evidentes; la identidad procede del veredicto del juego.", "Aucun indice évident vérifié ; l’identité est confirmée par le verdict du jeu.", "明確な異常はまだ確認できません。正体はゲーム内の判定に基づいています。", "Nie potwierdzono wyraźnych poszlak; tożsamość wynika z werdyktu gry.", "Явных признаков пока не подтверждено; личность определена самой игрой." };
		dictionary["Client idle animation is disabled; movement clues cannot be observed."] = new string[6] { "Kundenanimationen sind deaktiviert; Bewegungshinweise sind nicht erkennbar.", "Las animaciones del cliente están desactivadas; no se pueden observar sus movimientos.", "L’animation du client est désactivée ; ses mouvements ne peuvent pas être observés.", "客の待機アニメーションが無効のため、動作の特徴を観察できません。", "Animacje klienta są wyłączone; nie można obserwować ruchów.", "Анимация клиента отключена; двигательные признаки недоступны." };
		dictionary["Waiting for the client to reach the counter."] = new string[6] { "Warte auf den Kunden am Tresen.", "Esperando a que el cliente llegue al mostrador.", "En attente du client au comptoir.", "客がカウンターに到着するのを待っています。", "Oczekiwanie na klienta przy ladzie.", "Ожидание клиента у прилавка." };
		dictionary["Waiting for the client to reach the counter before checking visible clues."] = new string[6] { "Sichtbare Hinweise werden nach Ankunft am Tresen geprüft.", "Se comprobarán los indicios visibles cuando llegue al mostrador.", "Les indices visibles seront vérifiés à son arrivée au comptoir.", "客が到着してから、見える特徴を確認します。", "Widoczne poszlaki zostaną sprawdzone po podejściu klienta do lady.", "Видимые признаки будут проверены после прибытия клиента к прилавку." };
		dictionary["Some appearance or movement data could not be verified."] = new string[6] { "Einige Aussehens- oder Bewegungsdaten konnten nicht geprüft werden.", "No se pudieron verificar algunos datos de aspecto o movimiento.", "Certaines données d’apparence ou de mouvement n’ont pas pu être vérifiées.", "外見または動作の一部を確認できませんでした。", "Nie udało się sprawdzić części danych wyglądu lub ruchu.", "Часть данных о внешности или движениях не удалось проверить." };
		dictionary["Clues are unavailable; the identity verdict is unchanged."] = new string[6] { "Hinweise sind nicht verfügbar; das Identitätsurteil bleibt bestehen.", "Indicios no disponibles; el veredicto de identidad no cambia.", "Indices indisponibles ; le verdict d’identité reste inchangé.", "手掛かりを取得できません。正体の判定には影響しません。", "Poszlaki niedostępne; werdykt tożsamości pozostaje bez zmian.", "Признаки недоступны; определение личности не изменилось." };
		dictionary["Not yet reliably verified: "] = new string[6] { "Noch nicht zuverlässig geprüft: ", "Aún no verificado con fiabilidad: ", "Pas encore vérifié de façon fiable : ", "未確認の項目：", "Jeszcze niezweryfikowane: ", "Ещё не удалось надёжно проверить: " };
		dictionary["movement"] = new string[6] { "Bewegung", "movimiento", "mouvements", "動作", "ruch", "движения" };
		dictionary["appearance"] = new string[6] { "Aussehen", "aspecto", "apparence", "外見", "wygląd", "внешность" };
		dictionary["identity/outfit"] = new string[6] { "Identität/Kleidung", "identidad/ropa", "identité/tenue", "身元と服装", "tożsamość/strój", "личность/одежда" };
		dictionary["dialogue"] = new string[6] { "Dialog", "diálogo", "dialogue", "台詞", "dialog", "реплики" };
		dictionary["With no further changes, killing this client will lead to augmented extinction."] = new string[6] { "Ohne weitere Änderungen führt das Töten dieses Kunden zum Aussterben der Augmentierten.", "Sin más cambios, matar a este cliente llevará a la extinción de los ciberciberaumentados.", "Sans autre changement, tuer ce client mènera à l’extinction des Augs.", "他に変化がなければ、この客を倒すとAI人間の絶滅につながります。", "Bez innych zmian zabicie tego klienta doprowadzi do wyginięcia Ulepszonych.", "Если больше ничего не изменится, убийство этого клиента приведёт к вымиранию аугментов." };
		dictionary["Unless pressure falls, releasing this client will trigger an augmented outbreak on the next day."] = new string[6] { "Sinkt der Druck nicht, löst das Freilassen dieses Kunden am nächsten Tag einen Aug-Ausbruch aus.", "Si la presión no baja, dejar ir a este cliente provocará un brote de ciberciberaumentados al día siguiente.", "Si la pression ne baisse pas, libérer ce client déclenchera une invasion d’Augs le lendemain.", "圧力が下がらない場合、この客を逃すと翌日にAI人間の氾濫が起きます。", "Jeśli presja nie spadnie, wypuszczenie klienta wywoła następnego dnia inwazję Ulepszonych.", "Если давление не снизится, отпуск этого клиента вызовет нашествие аугментов на следующий день." };
		dictionary["Right-click magnifier opens settings"] = new string[6] { "Rechtsklick auf die Lupe öffnet Einstellungen", "Clic derecho en la lupa abre los ajustes", "Clic droit sur la loupe pour ouvrir les paramètres", "虫眼鏡の右クリックで設定を開く", "Prawy przycisk na lupie otwiera ustawienia", "Правый щелчок по лупе открывает настройки" };
		dictionary["How to enable it again"] = new string[6] { "Erneut aktivieren", "Cómo volver a activarlo", "Comment réactiver cette option", "再び有効にする方法", "Jak włączyć ponownie", "Как включить снова" };
		dictionary["After disabling this option, right-clicking the magnifier will no longer open Appraisal Assistant settings."] = new string[6] { "Nach dem Deaktivieren öffnet ein Rechtsklick auf die Lupe nicht mehr die Einstellungen von Appraisal Assistant.", "Al desactivar esta opción, hacer clic derecho en la lupa ya no abrirá los ajustes de Appraisal Assistant.", "Une fois cette option désactivée, un clic droit sur la loupe n’ouvrira plus les paramètres d’Appraisal Assistant.", "無効にすると、虫眼鏡を右クリックしても鑑定アシスタントの設定は開かなくなります。", "Po wyłączeniu tej opcji prawy przycisk na lupie nie będzie już otwierać ustawień Appraisal Assistant.", "После отключения этой опции правый щелчок по лупе больше не будет открывать настройки Appraisal Assistant." };
		dictionary["To enable it again, return to {0}, open {1}, find {2}, click its settings gear, and enable “{3}”."] = new string[6] { "Zum erneuten Aktivieren kehre zu {0} zurück, öffne {1}, suche {2}, klicke auf das Einstellungszahnrad und aktiviere „{3}“.", "Para volver a activarlo, regresa a {0}, abre {1}, busca {2}, pulsa su engranaje de ajustes y activa «{3}».", "Pour réactiver cette option, revenez à {0}, ouvrez {1}, trouvez {2}, cliquez sur sa roue dentée et activez « {3} ».", "再び有効にするには、{0}に戻り、「{1}」で「{2}」を探して設定の歯車をクリックし、「{3}」を有効にしてください。", "Aby włączyć ponownie, wróć do {0}, otwórz {1}, znajdź {2}, kliknij koło zębate ustawień i włącz „{3}”.", "Чтобы включить снова, вернитесь в {0}, откройте {1}, найдите {2}, нажмите шестерёнку настроек и включите «{3}»." };
		dictionary["Got it"] = new string[6] { "Verstanden", "Entendido", "Compris", "わかりました", "Rozumiem", "Понятно" };
		dictionary["Appraisal Assistant"] = new string[6] { "Appraisal Assistant", "Appraisal Assistant", "Appraisal Assistant", "Appraisal Assistant", "Appraisal Assistant", "Appraisal Assistant" };
		dictionary["Mods"] = new string[6] { "Mods", "Modificaciones", "Mods", "MOD", "Modyfikacje", "Модификаторы" };
		dictionary["Main Menu"] = new string[6] { "Hauptmenü", "Menú principal", "Menu principal", "メインメニュー", "Menu główne", "Главное меню" };
		dictionary["Enable Fill and submit estimate"] = new string[6] { "Schätzwert eintragen und absenden aktivieren", "Activar Rellenar y enviar tasación", "Activer Remplir et envoyer l’estimation", "推定額の入力と提出を有効化", "Włącz wpisywanie i zatwierdzanie wyceny", "Включить ввод и отправку оценки" };
		dictionary["Fill and submit"] = new string[6] { "Eintragen und absenden", "Rellenar y enviar", "Remplir et envoyer", "入力して提出", "Wpisz i zatwierdź", "Ввести и отправить" };
		dictionary["Fill the true value and immediately submit this appraisal"] = new string[6] { "Den tatsächlichen Wert eintragen und diese Schätzung sofort absenden", "Rellenar el valor real y enviar esta tasación inmediatamente", "Remplir la valeur réelle et envoyer immédiatement cette estimation", "実際の価値を入力し、この鑑定額を直ちに提出します", "Wpisz rzeczywistą wartość i natychmiast zatwierdź tę wycenę", "Ввести истинную стоимость и сразу отправить эту оценку" };
		dictionary["Appraisal submission is currently unavailable"] = new string[6] { "Das Absenden der Schätzung ist derzeit nicht verfügbar", "El envío de la tasación no está disponible actualmente", "L’envoi de l’estimation est actuellement indisponible", "現在、鑑定額を提出できません", "Zatwierdzenie wyceny jest obecnie niedostępne", "Отправка оценки сейчас недоступна" };
		dictionary["The game flags this check; the specific cause is pending verification."] = new string[6] { "Das Spiel meldet einen Fehler; die genaue Ursache ist ungeprüft.", "El juego marca un defecto; la causa concreta está por verificar.", "Le jeu signale une anomalie ; sa cause précise reste à vérifier.", "ゲームはこの項目を異常と判定していますが、具体的な原因は未確認です。", "Gra wskazuje nieprawidłowość; dokładna przyczyna wymaga weryfikacji.", "Игра отмечает дефект; конкретная причина ещё не проверена." };
		dictionary["This check could not be read."] = new string[6] { "Dieser Prüfpunkt konnte nicht gelesen werden.", "No se pudo leer esta comprobación.", "Cette vérification n’a pas pu être lue.", "この項目の判定を読み取れません。", "Nie udało się odczytać tego wyniku.", "Не удалось прочитать результат этой проверки." };
		dictionary["Explanation: green is normal; orange means expired and red means spent. Neither is usable."] = new string[6] { "Grün ist normal; Orange bedeutet abgelaufen, Rot leer. Beide sind unbrauchbar.", "Verde: normal; naranja: caducado; rojo: vacío. Los dos últimos son inutilizables.", "Vert : normal ; orange : périmé ; rouge : vide. Les deux derniers sont inutilisables.", "緑は正常、オレンジは期限切れ、赤は空です。後者2つは使用できません。", "Zielony: normalny; pomarańczowy: przeterminowany; czerwony: pusty. Dwa ostatnie są niezdatne do użycia.", "Зелёный — норма, оранжевый — просрочен, красный — пуст. В двух последних случаях использовать нельзя." };
		dictionary["Explanation: company {0}; product {1}. Both names must be complete, with matching spelling and font."] = new string[6] { "Firma: {0}; Produkt: {1}. Beide Namen müssen vollständig sein; Schreibweise und Schrift müssen stimmen.", "Empresa: {0}; producto: {1}. Ambos nombres deben estar completos, con ortografía y fuente correctas.", "Entreprise : {0} ; produit : {1}. Les deux noms doivent être complets, avec l’orthographe et la police correctes.", "会社名：{0}、製品名：{1}。名称が揃い、綴りと書体が見本と一致する必要があります。", "Firma: {0}; produkt: {1}. Obie nazwy muszą być kompletne, z poprawną pisownią i czcionką.", "Компания: {0}; продукт: {1}. Оба названия должны быть полными, с верным написанием и шрифтом." };
		dictionary["Explanation: the logo design and orientation must match the genuine example."] = new string[6] { "Design und Ausrichtung des Logos müssen dem Original entsprechen.", "El diseño y la orientación del logotipo deben coincidir con el original.", "Le dessin et l’orientation du logo doivent correspondre à l’original.", "ロゴの図柄と向きが正規品の見本と一致する必要があります。", "Wzór i orientacja logo muszą odpowiadać oryginałowi.", "Рисунок и ориентация логотипа должны соответствовать подлинному образцу." };
		dictionary["Explanation: the logo must be present and match the genuine example."] = new string[6] { "Das Logo muss vorhanden sein und dem Original entsprechen.", "El logotipo debe estar presente y coincidir con el original.", "Le logo doit être présent et correspondre à l’original.", "ロゴがあり、正規品の見本と一致する必要があります。", "Logo musi być obecne i zgodne z oryginałem.", "Логотип должен присутствовать и соответствовать подлинному образцу." };
		dictionary["Explanation: the main color must match the correct-color swatch."] = new string[6] { "Die Hauptfarbe muss der korrekten Farbkarte entsprechen.", "El color principal debe coincidir con la muestra correcta.", "La couleur principale doit correspondre au nuancier correct.", "本体の色が正しい色見本と一致する必要があります。", "Główny kolor musi odpowiadać właściwemu wzornikowi.", "Основной цвет должен совпадать с правильным образцом." };
		dictionary["Explanation: the package must match the genuine example. This sample's box issue may be a color difference."] = new string[6] { "Die Verpackung muss dem Original entsprechen. Der Verpackungsfehler kann eine Farbabweichung sein.", "El envase debe coincidir con el original. El defecto de esta caja puede ser una diferencia de color.", "L’emballage doit correspondre à l’original. Le défaut de boîte peut être une différence de couleur.", "包装が正規品の見本と一致する必要があります。この試料では色の違いも包装の異常に含まれます。", "Opakowanie musi odpowiadać oryginałowi. W tym przypadku wada pudełka może być różnicą koloru.", "Упаковка должна соответствовать образцу. Дефект коробки может выражаться в отличии цвета." };
		dictionary["The indicator is orange: the injector has expired."] = new string[6] { "Die Anzeige ist orange: Der Injektor ist abgelaufen.", "El indicador es naranja: el inyector ha caducado.", "Le voyant est orange : l’injecteur est périmé.", "表示灯がオレンジ色です。注射器は期限切れです。", "Wskaźnik jest pomarańczowy: wstrzykiwacz jest przeterminowany.", "Индикатор оранжевый: инъектор просрочен." };
		dictionary["The indicator is red: the injector is spent."] = new string[6] { "Die Anzeige ist rot: Der Injektor ist leer.", "El indicador es rojo: el inyector está vacío.", "Le voyant est rouge : l’injecteur est vide.", "表示灯が赤色です。注射器は空です。", "Wskaźnik jest czerwony: wstrzykiwacz jest pusty.", "Индикатор красный: инъектор пуст." };
		dictionary["The body has a visible crack."] = new string[6] { "Das Gehäuse hat einen sichtbaren Riss.", "El cuerpo tiene una grieta visible.", "Le corps présente une fissure visible.", "本体に目立つひび割れがあります。", "Korpus ma widoczne pęknięcie.", "На корпусе видимая трещина." };
		dictionary["The bottom of the body is damaged."] = new string[6] { "Der Gehäuseboden ist beschädigt.", "La parte inferior del cuerpo está dañada.", "Le bas du corps est endommagé.", "本体の底が破損しています。", "Spód korpusu jest uszkodzony.", "Нижняя часть корпуса повреждена." };
		dictionary["The upper edge of the body is chipped."] = new string[6] { "Der obere Gehäuserand ist abgesplittert.", "El borde superior del cuerpo está astillado.", "Le bord supérieur du corps est ébréché.", "本体の上縁が欠けています。", "Górna krawędź korpusu jest wyszczerbiona.", "Верхний край корпуса имеет скол." };
		dictionary["The body has an incorrect yellow-green tint."] = new string[6] { "Das Gehäuse hat einen falschen gelbgrünen Farbton.", "El cuerpo tiene un tono amarillo verdoso incorrecto.", "Le corps a une teinte jaune-vert incorrecte.", "本体が標準と異なる黄緑色です。", "Korpus ma nieprawidłowy żółtozielony odcień.", "Корпус имеет неверный жёлто-зелёный оттенок." };
		dictionary["The body has an incorrect blue-cyan tint."] = new string[6] { "Das Gehäuse hat einen falschen blaugrünen Farbton.", "El cuerpo tiene un tono azul cian incorrecto.", "Le corps a une teinte bleu-cyan incorrecte.", "本体が標準と異なる青緑色です。", "Korpus ma nieprawidłowy niebieskozielony odcień.", "Корпус имеет неверный сине-голубой оттенок." };
		dictionary["{0} could not be read; details pending verification."] = new string[6] { "{0} konnte nicht gelesen werden; Details ungeprüft.", "No se pudo leer {0}; detalles por verificar.", "{0} illisible ; détails à vérifier.", "{0}を読み取れません。詳細は未確認です。", "Nie udało się odczytać: {0}; szczegóły do weryfikacji.", "Не удалось прочитать {0}; детали ещё не проверены." };
		dictionary["{0} is missing."] = new string[6] { "{0} fehlt.", "Falta {0}.", "{0} est absent.", "{0}がありません。", "Brak: {0}.", "Отсутствует {0}." };
		dictionary["{0} is \"{1}\": spelling or wording does not match."] = new string[6] { "{0} lautet „{1}“: Schreibweise oder Inhalt falsch.", "{0} dice «{1}»: la ortografía o el contenido no coincide.", "{0} : « {1} » ; orthographe ou contenu incorrect.", "{0}は「{1}」です。綴りまたは内容が一致しません。", "{0}: „{1}”; błędna pisownia lub treść.", "{0}: «{1}»; неверное написание или содержание." };
		dictionary["Company name"] = new string[6] { "Firmenname", "Nombre de empresa", "Nom de l’entreprise", "会社名", "Nazwa firmy", "Название компании" };
		dictionary["Product name"] = new string[6] { "Produktname", "Nombre de producto", "Nom du produit", "製品名", "Nazwa produktu", "Название продукта" };
		dictionary["The serial number is missing."] = new string[6] { "Die Seriennummer fehlt.", "Falta el número de serie.", "Le numéro de série est absent.", "シリアル番号がありません。", "Brak numeru seryjnego.", "Серийный номер отсутствует." };
		dictionary["Serial \"{0}\" has {1} characters; seven are required."] = new string[6] { "Seriennummer „{0}“ hat {1} Zeichen; sieben sind erforderlich.", "El número de serie «{0}» tiene {1} caracteres; debe tener siete.", "Le numéro « {0} » contient {1} caractères ; sept sont requis.", "シリアル番号「{0}」は{1}桁です。7桁である必要があります。", "Numer „{0}” ma {1} znaków; wymagane jest siedem.", "Серийный номер «{0}» содержит {1} знаков; требуется семь." };
		dictionary["Serial \"{0}\" contains non-digit characters."] = new string[6] { "Seriennummer „{0}“ enthält Nichtziffern.", "El número de serie «{0}» contiene caracteres no numéricos.", "Le numéro « {0} » contient des caractères non numériques.", "シリアル番号「{0}」に数字以外が含まれています。", "Numer „{0}” zawiera znaki inne niż cyfry.", "Серийный номер «{0}» содержит нецифровые знаки." };
		dictionary["Serial \"{0}\" is outside the valid range."] = new string[6] { "Seriennummer „{0}“ liegt außerhalb des gültigen Bereichs.", "El número de serie «{0}» está fuera del rango válido.", "Le numéro « {0} » est hors de la plage valide.", "シリアル番号「{0}」は有効範囲外です。", "Numer „{0}” jest poza prawidłowym zakresem.", "Серийный номер «{0}» вне допустимого диапазона." };
		dictionary["Serial \"{0}\" belongs to recalled batch {1} and is unusable."] = new string[6] { "Seriennummer „{0}“ gehört zur zurückgerufenen Charge {1} und ist unbrauchbar.", "El número «{0}» pertenece al lote retirado {1} y es inutilizable.", "Le numéro « {0} » appartient au lot rappelé {1} et est inutilisable.", "シリアル番号「{0}」は回収対象ロット{1}に属し、使用できません。", "Numer „{0}” należy do wycofanej partii {1} i jest niezdatny do użycia.", "Серийный номер «{0}» относится к отозванной партии {1}; использование невозможно." };
		dictionary["The brand lettering is missing."] = new string[6] { "Der Markenschriftzug fehlt.", "Falta el nombre de la marca.", "Le nom de marque est absent.", "ブランドの文字がありません。", "Brak napisu marki.", "Надпись бренда отсутствует." };
		dictionary["The brand uses an incorrect uppercase block font."] = new string[6] { "Der Markenname steht in falschen Großbuchstaben.", "La marca usa una fuente de bloque mayúscula incorrecta.", "La marque utilise une police majuscule incorrecte.", "ブランドの書体が誤った大文字の角字体です。", "Marka używa niewłaściwej blokowej czcionki wielkich liter.", "Название бренда набрано неверным рубленым шрифтом в верхнем регистре." };
		dictionary["Letters are missing or replaced in the Hemingway name."] = new string[6] { "Im Namen Hemingway fehlen Buchstaben oder sind ersetzt.", "Faltan letras o hay sustituciones en Hemingway.", "Des lettres manquent ou sont remplacées dans Hemingway.", "Hemingwayの文字が欠けているか、別の文字になっています。", "W nazwie Hemingway brakuje liter lub są zamienione.", "В названии Hemingway пропущены или заменены буквы." };
		dictionary["The security seal is missing."] = new string[6] { "Das Sicherheitssiegel fehlt.", "Falta el sello de seguridad.", "Le sceau de sécurité est absent.", "偽造防止シールがありません。", "Brak plomby zabezpieczającej.", "Защитная пломба отсутствует." };
		dictionary["The security seal is torn or damaged."] = new string[6] { "Das Sicherheitssiegel ist zerrissen oder beschädigt.", "El sello de seguridad está roto o dañado.", "Le sceau de sécurité est déchiré ou endommagé.", "偽造防止シールが破れているか、破損しています。", "Plomba jest rozerwana lub uszkodzona.", "Защитная пломба порвана или повреждена." };
		dictionary["The logo is missing."] = new string[6] { "Das Logo fehlt.", "Falta el logotipo.", "Le logo est absent.", "ロゴがありません。", "Brak logo.", "Логотип отсутствует." };
		dictionary["The logo is simplified and lacks standard details."] = new string[6] { "Das Logo ist vereinfacht; typische Details fehlen.", "El logotipo está simplificado y le faltan detalles estándar.", "Le logo est simplifié et manque de détails standard.", "ロゴが簡略化され、正規の細部がありません。", "Logo jest uproszczone i brakuje mu standardowych detali.", "Логотип упрощён, стандартные детали отсутствуют." };
		dictionary["The logo has extra decorations absent from the genuine design."] = new string[6] { "Das Logo hat zusätzliche Verzierungen, die beim Original fehlen.", "El logotipo tiene adornos que no aparecen en el original.", "Le logo comporte des ornements absents de l’original.", "正規品にない装飾がロゴに付いています。", "Logo ma ozdoby nieobecne w oryginale.", "У логотипа лишние украшения, которых нет на подлиннике." };
		dictionary["The logo is upside down, rotated 180 degrees."] = new string[6] { "Das Logo steht auf dem Kopf, um 180 Grad gedreht.", "El logotipo está invertido, girado 180 grados.", "Le logo est à l’envers, tourné de 180 degrés.", "ロゴが180度回転し、上下逆です。", "Logo jest obrócone o 180 stopni.", "Логотип перевёрнут на 180 градусов." };
		dictionary["The packaging is too pale."] = new string[6] { "Die Verpackung ist zu hell.", "El envase es demasiado claro.", "L’emballage est trop pâle.", "包装の色が薄すぎます。", "Opakowanie jest zbyt blade.", "Упаковка слишком бледная." };
		dictionary["The packaging is too dark."] = new string[6] { "Die Verpackung ist zu dunkel.", "El envase es demasiado oscuro.", "L’emballage est trop sombre.", "包装の色が暗すぎます。", "Opakowanie jest zbyt ciemne.", "Упаковка слишком тёмная." };
		dictionary["The packaging has a red tint."] = new string[6] { "Die Verpackung hat einen Rotstich.", "El envase tiene un tono rojizo.", "L’emballage a une teinte rouge.", "包装が赤みがかっています。", "Opakowanie ma czerwony odcień.", "Упаковка имеет красный оттенок." };
		dictionary["The packaging has an orange tint."] = new string[6] { "Die Verpackung hat einen Orangestich.", "El envase tiene un tono anaranjado.", "L’emballage a une teinte orange.", "包装がオレンジ色がかっています。", "Opakowanie ma pomarańczowy odcień.", "Упаковка имеет оранжевый оттенок." };
		dictionary["All printed lettering is missing."] = new string[6] { "Die gesamte Beschriftung fehlt.", "Falta todo el texto impreso.", "Tout le texte imprimé est absent.", "券面の文字がすべてありません。", "Brak wszystkich drukowanych napisów.", "Все печатные надписи отсутствуют." };
		dictionary["The lettering uses a different font."] = new string[6] { "Die Beschriftung hat eine andere Schriftart.", "El texto usa una fuente diferente.", "Le texte utilise une police différente.", "文字の書体が見本と異なります。", "Napis ma inną czcionkę.", "Надпись набрана другим шрифтом." };
		dictionary["SOCAL / PROGRM omit I and A from SOCIAL / PROGRAM."] = new string[6] { "SOCAL / PROGRM: I und A fehlen in SOCIAL / PROGRAM.", "SOCAL / PROGRM omiten I y A de SOCIAL / PROGRAM.", "SOCAL / PROGRM : I et A manquent dans SOCIAL / PROGRAM.", "SOCAL / PROGRMと誤記され、SOCIAL / PROGRAMのIとAが抜けています。", "SOCAL / PROGRM: brak I i A w SOCIAL / PROGRAM.", "В SOCAL / PROGRM пропущены I и A из SOCIAL / PROGRAM." };
		dictionary["The first line, REPUBLIC, is missing."] = new string[6] { "Die erste Zeile REPUBLIC fehlt.", "Falta la primera línea, REPUBLIC.", "La première ligne, REPUBLIC, est absente.", "1行目のREPUBLICがありません。", "Brak pierwszego wiersza, REPUBLIC.", "Первая строка REPUBLIC отсутствует." };
		dictionary["The purple lettering does not match the standard print color."] = new string[6] { "Die violette Beschriftung entspricht nicht der Standardfarbe.", "El texto morado no coincide con el color estándar.", "Le texte violet ne correspond pas à la couleur standard.", "文字が紫色で、標準の印刷色と異なります。", "Fioletowy napis nie odpowiada standardowemu kolorowi druku.", "Фиолетовая надпись не соответствует стандартному цвету печати." };
		dictionary["The printed letters have visible gaps and broken strokes."] = new string[6] { "Die gedruckten Buchstaben haben Lücken und unterbrochene Striche.", "Las letras impresas tienen huecos y trazos cortados.", "Les lettres imprimées présentent des trous et des traits interrompus.", "印刷文字に目立つ欠けや途切れがあります。", "Drukowane litery mają widoczne ubytki i przerwane kreski.", "В печатных буквах видны пробелы и разрывы штрихов." };
		dictionary["The logo design differs from the genuine example."] = new string[6] { "Das Logo weicht vom Original ab.", "El diseño del logotipo no coincide con el original.", "Le dessin du logo diffère de l’original.", "ロゴの図柄が正規品の見本と異なります。", "Wzór logo różni się od oryginału.", "Рисунок логотипа отличается от подлинного образца." };
		dictionary["The seal uses a nonstandard holographic design."] = new string[6] { "Das Siegel hat ein falsches Hologramm.", "El sello tiene un diseño holográfico no estándar.", "Le sceau utilise un motif holographique non standard.", "シールのホログラム図柄が標準と異なります。", "Plomba ma niestandardowy wzór holograficzny.", "На пломбе нестандартный голографический рисунок." };
		dictionary["The printed amount is {0} credits, but the seal is missing."] = new string[6] { "Der Nennwert beträgt {0} Credits, aber das Siegel fehlt.", "El valor impreso es {0} créditos, pero falta el sello.", "La valeur imprimée est de {0} crédits, mais le sceau est absent.", "額面は{0}クレジットですが、シールがありません。", "Nominał wynosi {0} kredytów, ale brakuje plomby.", "Номинал — {0} кредитов, но пломба отсутствует." };
		dictionary["The printed amount is {0} credits, but a seal is present."] = new string[6] { "Der Nennwert beträgt {0} Credits, aber ein Siegel ist vorhanden.", "El valor impreso es {0} créditos, pero hay un sello.", "La valeur imprimée est de {0} crédits, mais un sceau est présent.", "額面は{0}クレジットですが、不要なシールがあります。", "Nominał wynosi {0} kredytów, ale jest plomba, której nie powinno być.", "Номинал — {0} кредитов, но присутствует лишняя пломба." };
		dictionary["The printed amount, {0} credits, is not an issued denomination."] = new string[6] { "Der Nennwert von {0} Credits ist nicht zugelassen.", "El valor de {0} créditos no corresponde a ninguna denominación emitida.", "La valeur de {0} crédits ne correspond à aucun montant émis.", "額面の{0}クレジットは発行されている金額ではありません。", "Nominał {0} kredytów nie występuje w emisji.", "Номинал {0} кредитов не выпускался." };
		dictionary["The chip is missing; the stamp cannot be used."] = new string[6] { "Der Chip fehlt; der Gutschein ist unbrauchbar.", "Falta el chip; el cupón no se puede usar.", "La puce est absente ; le ticket est inutilisable.", "チップがないため、券を使用できません。", "Brak chipa; bon jest niezdatny do użycia.", "Чип отсутствует; талон нельзя использовать." };
		dictionary["Part of the chip is damaged; the stamp cannot be used."] = new string[6] { "Der Chip ist teilweise beschädigt; der Gutschein ist unbrauchbar.", "Parte del chip está dañada; el cupón no se puede usar.", "La puce est partiellement endommagée ; le ticket est inutilisable.", "チップの一部が破損しているため、券を使用できません。", "Chip jest częściowo uszkodzony; bon jest niezdatny do użycia.", "Чип частично повреждён; талон нельзя использовать." };
		dictionary["The chip has a crack through it; the stamp cannot be used."] = new string[6] { "Der Chip ist durchgerissen; der Gutschein ist unbrauchbar.", "El chip tiene una grieta que lo atraviesa; el cupón no se puede usar.", "La puce est fissurée de part en part ; le ticket est inutilisable.", "チップに貫通したひび割れがあるため、券を使用できません。", "Chip ma pęknięcie na wylot; bon jest niezdatny do użycia.", "Чип имеет сквозную трещину; талон нельзя использовать." };
		dictionary["The chip has an incorrect dark color."] = new string[6] { "Der Chip hat eine falsche dunkle Farbe.", "El chip tiene un color oscuro incorrecto.", "La puce a une couleur sombre incorrecte.", "チップの色が標準と異なり、暗すぎます。", "Chip ma niewłaściwy ciemny kolor.", "Чип имеет неверный тёмный цвет." };
		dictionary["EMG+ interface"] = new string[6] { "EMG+-Schnittstelle", "Interfaz EMG+", "Interface EMG+", "EMG+インターフェース", "Interfejs EMG+", "Интерфейс EMG+" };
		dictionary["Unspecified interface"] = new string[6] { "Unbekannte Schnittstelle", "Interfaz no especificada", "Interface non spécifiée", "仕様不明のインターフェース", "Nieokreślony interfejs", "Неизвестный интерфейс" };
		dictionary["No wear or damage"] = new string[6] { "Keine Abnutzung oder Schäden", "Sin desgaste ni daños", "Sans usure ni dommage", "摩耗・損傷なし", "Bez zużycia i uszkodzeń", "Без износа и повреждений" };
		dictionary["Tactical set"] = new string[6] { "Taktisches Set", "Conjunto táctico", "Ensemble tactique", "戦術セット", "Zestaw taktyczny", "Тактический комплект" };
		dictionary["Deluxe set"] = new string[6] { "Luxus-Set", "Conjunto de lujo", "Ensemble de luxe", "豪華セット", "Zestaw luksusowy", "Роскошный комплект" };
		dictionary["Wild's Rides bonus"] = new string[6] { "Wild’s-Rides-Bonus", "Bonificación de Wild’s Rides", "Bonus Wild’s Rides", "Wild's Ridesボーナス", "Premia Wild’s Rides", "Бонус Wild’s Rides" };
		dictionary["ZhongHua bonus"] = new string[6] { "ZhongHua-Bonus", "Bonificación de ZhongHua", "Bonus ZhongHua", "ZhongHuaボーナス", "Premia ZhongHua", "Бонус ZhongHua" };
		dictionary["Republic Naval bonus"] = new string[6] { "Republikmarine-Bonus", "Bonificación naval de la República", "Bonus de la marine républicaine", "共和国海軍ボーナス", "Premia floty Republiki", "Бонус флота Республики" };
		dictionary["Ignition Lab bonus"] = new string[6] { "Ignition-Lab-Bonus", "Bonificación de Ignition Lab", "Bonus Ignition Lab", "Ignition Labボーナス", "Premia Ignition Lab", "Бонус Ignition Lab" };
		dictionary["Packaging torn open"] = new string[6] { "Verpackung aufgerissen", "Envase abierto o rasgado", "Emballage déchiré", "包装が破られています", "Rozerwane opakowanie", "Упаковка разорвана" };
		dictionary["Counterfeit: fixed value applies"] = new string[6] { "Fälschung: Festwert gilt", "Falsificación: se aplica valor fijo", "Contrefaçon : valeur fixe", "偽物のため固定価格を適用", "Podróbka: obowiązuje stała wartość", "Подделка: фиксированная стоимость" };
		dictionary["Double meat patty"] = new string[6] { "Doppeltes Fleischpatty", "Doble porción de carne", "Double galette de viande", "肉のパティ2枚", "Podwójny kotlet mięsny", "Двойная мясная котлета" };
		dictionary["Deluxe edition"] = new string[6] { "Luxusausgabe", "Edición de lujo", "Édition de luxe", "豪華版", "Wersja luksusowa", "Версия люкс" };
		dictionary["First / last production month"] = new string[6] { "Erster / letzter Produktionsmonat", "Primer / último mes de producción", "Premier / dernier mois de production", "最初・最後の製造月", "Pierwszy / ostatni miesiąc produkcji", "Первый / последний месяц производства" };
		dictionary["First production run"] = new string[6] { "Erste Produktionsserie", "Primera serie de producción", "Première série de production", "第1製造期", "Pierwsza seria produkcyjna", "Первая производственная серия" };
		dictionary["High-quality facility {0}"] = new string[6] { "Hochwertiges Werk {0}", "Planta de alta calidad {0}", "Usine de haute qualité {0}", "高品質の包装工場 {0}", "Zakład wysokiej jakości {0}", "Высококачественная фабрика {0}" };
		dictionary["Low-quality facility {0}"] = new string[6] { "Minderwertiges Werk {0}", "Planta de baja calidad {0}", "Usine de basse qualité {0}", "低品質の包装工場 {0}", "Zakład niskiej jakości {0}", "Низкокачественная фабрика {0}" };
		dictionary["Production date missing"] = new string[6] { "Produktionsdatum fehlt", "Falta la fecha de producción", "Date de production absente", "製造日付がありません", "Brak daty produkcji", "Дата производства отсутствует" };
		dictionary["Production month {0}: must be 1–12"] = new string[6] { "Produktionsmonat {0}: muss 1–12 sein", "Mes de producción {0}: debe ser 1–12", "Mois de production {0} : doit être entre 1 et 12", "製造月 {0}：1～12である必要があります", "Miesiąc produkcji {0}: wymagany zakres 1–12", "Месяц производства {0}: должен быть 1–12" };
		dictionary["Production year {0}: must be 425–429 or 432–438"] = new string[6] { "Produktionsjahr {0}: muss 425–429 oder 432–438 sein", "Año de producción {0}: debe ser 425–429 o 432–438", "Année de production {0} : doit être 425–429 ou 432–438", "製造年 {0}：425～429年または432～438年である必要があります", "Rok produkcji {0}: wymagany zakres 425–429 lub 432–438", "Год производства {0}: должен быть 425–429 или 432–438" };
		dictionary["Packaging facility number missing"] = new string[6] { "Nummer des Verpackungswerks fehlt", "Falta el número de planta de envasado", "Numéro d’usine d’emballage absent", "包装工場番号がありません", "Brak numeru zakładu pakującego", "Номер упаковочной фабрики отсутствует" };
		dictionary["Packaging facility {0}: must be 01–35"] = new string[6] { "Verpackungswerk {0}: muss 01–35 sein", "Planta de envasado {0}: debe ser 01–35", "Usine d’emballage {0} : doit être 01–35", "包装工場 {0}：01～35である必要があります", "Zakład pakujący {0}: wymagany zakres 01–35", "Упаковочная фабрика {0}: должна быть 01–35" };
		dictionary["Davre logo missing"] = new string[6] { "Davre-Logo fehlt", "Falta el logotipo de Davre", "Logo Davre absent", "Davreのロゴがありません", "Brak logo Davre", "Логотип Davre отсутствует" };
		dictionary["Incorrect Davre logo"] = new string[6] { "Falsches Davre-Logo", "Logotipo de Davre incorrecto", "Logo Davre incorrect", "Davreのロゴが不正です", "Nieprawidłowe logo Davre", "Неверный логотип Davre" };
		dictionary["First production run must not have a Ribwich sticker"] = new string[6] { "Erste Produktionsserie darf keinen Ribwich-Aufkleber haben", "La primera serie no debe tener pegatina de Ribwich", "La première série ne doit pas avoir d’autocollant Ribwich", "第1製造期にはRibwichのシールは付きません", "Pierwsza seria nie może mieć naklejki Ribwich", "На первой серии не должно быть наклейки Ribwich" };
		dictionary["Second production run: Ribwich sticker missing"] = new string[6] { "Zweite Produktionsserie: Ribwich-Aufkleber fehlt", "Segunda serie: falta pegatina de Ribwich", "Deuxième série : autocollant Ribwich absent", "第2製造期なのにRibwichのシールがありません", "Druga seria: brak naklejki Ribwich", "Вторая серия: наклейка Ribwich отсутствует" };
		dictionary["Second production run: incorrect Ribwich sticker"] = new string[6] { "Zweite Produktionsserie: falscher Ribwich-Aufkleber", "Segunda serie: pegatina de Ribwich incorrecta", "Deuxième série : autocollant Ribwich incorrect", "第2製造期のRibwichのシールが不正です", "Druga seria: nieprawidłowa naklejka Ribwich", "Вторая серия: неверная наклейка Ribwich" };
		dictionary["Sesame bun without extra pickles; deluxe edition requires both"] = new string[6] { "Sesambrötchen ohne zusätzliche Gurken; Luxusausgabe benötigt beides", "Pan de sésamo sin pepinillos extra; la edición de lujo requiere ambos", "Pain au sésame sans cornichons supplémentaires ; le luxe exige les deux", "ごま付きバンズなのに増量ピクルスがありません。豪華版には両方必要です", "Bułka z sezamem bez dodatkowych ogórków; wersja luksusowa wymaga obu", "Булочка с кунжутом без добавочных огурцов; люкс требует оба компонента" };
		dictionary["Extra pickles without a sesame bun; deluxe edition requires both"] = new string[6] { "Zusätzliche Gurken ohne Sesambrötchen; Luxusausgabe benötigt beides", "Pepinillos extra sin pan de sésamo; la edición de lujo requiere ambos", "Cornichons supplémentaires sans pain au sésame ; le luxe exige les deux", "増量ピクルスなのにごま付きバンズではありません。豪華版には両方必要です", "Dodatkowe ogórki bez bułki z sezamem; wersja luksusowa wymaga obu", "Добавочные огурцы без булочки с кунжутом; люкс требует оба компонента" };
		dictionary["Bun and pickles do not match a standard or deluxe edition"] = new string[6] { "Brötchen und Gurken passen weder zur Standard- noch zur Luxusausgabe", "El pan y los pepinillos no corresponden a la edición normal ni de lujo", "Pain et cornichons ne correspondent ni à l’édition standard ni à la version de luxe", "バンズとピクルスの組み合わせが通常版にも豪華版にも一致しません", "Bułka i ogórki nie pasują do wersji standardowej ani luksusowej", "Сочетание булочки и огурцов не соответствует обычной версии или люксу" };
		dictionary["Unnatural stillness: this client's idle movement is frozen."] = new string[6] { "Unnatürliche Starre: Der Kunde bewegt sich im Leerlauf nicht.", "Inmovilidad antinatural: el cliente no tiene movimiento en reposo.", "Immobilité anormale : le mouvement au repos du client est figé.", "不自然な静止：客の待機動作が止まっています。", "Nienaturalny bezruch: ruch spoczynkowy klienta jest zamrożony.", "Неестественная неподвижность: движения клиента в покое замерли." };
		dictionary["Twitching: this client's body repeatedly shakes sideways."] = new string[6] { "Zuckungen: Der Körper des Kunden zittert wiederholt seitlich.", "Temblores: el cuerpo del cliente se sacude repetidamente de lado a lado.", "Tressaillements : le corps du client tremble latéralement de façon répétée.", "異常な痙攣：客の体が繰り返し横に震えています。", "Drgawki: ciało klienta wielokrotnie trzęsie się na boki.", "Подёргивания: тело клиента постоянно трясётся из стороны в сторону." };
		dictionary["Unusual pupils: the exposed eyes have pale pupils."] = new string[6] { "Ungewöhnliche Pupillen: Die sichtbaren Pupillen sind blass.", "Pupilas inusuales: las pupilas visibles son pálidas.", "Pupilles inhabituelles : les pupilles visibles sont pâles.", "異常な瞳孔：見えている両目の瞳孔が白っぽいです。", "Nietypowe źrenice: widoczne źrenice są blade.", "Необычные зрачки: видимые зрачки бледные." };
		dictionary["Uncanny expression: a stiff toothy smile."] = new string[6] { "Unheimlicher Ausdruck: ein starres, zähnezeigendes Lächeln.", "Expresión inquietante: sonrisa rígida mostrando los dientes.", "Expression étrange : sourire crispé montrant les dents.", "不気味な表情：歯を見せた笑顔がこわばっています。", "Niesamowity wyraz twarzy: sztywny uśmiech z odsłoniętymi zębami.", "Жуткое выражение: застывшая зубастая улыбка." };
		dictionary["Uncanny expression: a stiff upturned mouth; sunglasses conceal the pupils."] = new string[6] { "Unheimlicher Ausdruck: starr hochgezogene Mundwinkel; Sonnenbrille verdeckt die Pupillen.", "Expresión inquietante: boca rígida hacia arriba; las gafas ocultan las pupilas.", "Expression étrange : bouche crispée vers le haut ; les lunettes cachent les pupilles.", "不気味な表情：口角が硬く上がっています。サングラスで瞳孔は確認できません。", "Niesamowity wyraz twarzy: sztywno uniesione kąciki ust; okulary zasłaniają źrenice.", "Жуткое выражение: застывшие приподнятые уголки рта; очки скрывают зрачки." };
		dictionary["Visible aug chip: a small colored implant near the temple, on the left side of the image."] = new string[6] { "Sichtbarer Aug-Chip: kleines farbiges Implantat an der Schläfe, links im Bild.", "Chip visible: pequeño implante de color junto a la sien, a la izquierda de la imagen.", "Puce visible : petit implant coloré près de la tempe, à gauche de l’image.", "露出したチップ：画面左側のこめかみ付近に小さな色付きインプラントがあります。", "Widoczny chip: mały kolorowy implant przy skroni, po lewej stronie obrazu.", "Видимый чип: небольшой цветной имплант у виска слева на изображении." };
		dictionary["Visible aug chip: a small colored implant near the temple, on the right side of the image."] = new string[6] { "Sichtbarer Aug-Chip: kleines farbiges Implantat an der Schläfe, rechts im Bild.", "Chip visible: pequeño implante de color junto a la sien, a la derecha de la imagen.", "Puce visible : petit implant coloré près de la tempe, à droite de l’image.", "露出したチップ：画面右側のこめかみ付近に小さな色付きインプラントがあります。", "Widoczny chip: mały kolorowy implant przy skroni, po prawej stronie obrazu.", "Видимый чип: небольшой цветной имплант у виска справа на изображении." };
		dictionary["Visible aug chip: a small colored implant near the temple, on the both sides of the head."] = new string[6] { "Sichtbare Aug-Chips: kleine farbige Implantate nahe den Schläfen, auf beiden Kopfseiten.", "Chips visibles: pequeños implantes de color junto a las sienes, a ambos lados de la cabeza.", "Puces visibles : petits implants colorés près des tempes, des deux côtés de la tête.", "露出したチップ：頭部の両側、こめかみ付近に小さな色付きインプラントがあります。", "Widoczne chipy: małe kolorowe implanty przy skroniach po obu stronach głowy.", "Видимые чипы: небольшие цветные импланты у висков с обеих сторон головы." };
		dictionary["Outfit mismatch: identified as “{0}”, but wearing {1}."] = new string[6] { "Kleidung passt nicht: als „{0}“ bezeichnet, trägt jedoch {1}.", "Ropa incoherente: figura como «{0}», pero lleva {1}.", "Tenue incohérente : identifié comme « {0} », mais porte {1}.", "身元と服装が不一致：表示名は「{0}」ですが、服装は{1}です。", "Niezgodny strój: określony jako „{0}”, ale nosi {1}.", "Несоответствие одежды: указан как «{0}», но носит {1}." };
		dictionary["lower-level clothing"] = new string[6] { "Kleidung der unteren Ebenen", "ropa de los niveles inferiores", "les vêtements des niveaux inférieurs", "下層の作業服", "ubranie z dolnych poziomów", "одежду нижних уровней" };
		dictionary["upper-level clothing"] = new string[6] { "Kleidung der oberen Ebenen", "ropa de los niveles superiores", "les vêtements des niveaux supérieurs", "上層の服装", "ubranie z górnych poziomów", "одежду верхних уровней" };
		dictionary["black-market clothing"] = new string[6] { "Schwarzmarktkleidung", "ropa del mercado negro", "les vêtements du marché noir", "闇市場の服装", "ubranie z czarnego rynku", "одежду чёрного рынка" };
		dictionary["a security uniform"] = new string[6] { "eine Sicherheitsuniform", "uniforme de seguridad", "un uniforme de sécurité", "警備の制服", "mundur ochrony", "форму охраны" };
		dictionary["medical clothing"] = new string[6] { "Medizinerkleidung", "ropa médica", "une tenue médicale", "医療従事者の服装", "strój medyczny", "медицинскую одежду" };
		dictionary["engineering clothing"] = new string[6] { "Technikerkleidung", "ropa de ingeniería", "une tenue d’ingénieur", "技術者の服装", "strój inżyniera", "одежду инженера" };
		dictionary["revolutionary clothing"] = new string[6] { "Revolutionärskleidung", "ropa revolucionaria", "une tenue révolutionnaire", "革命派の服装", "strój rewolucjonisty", "одежду революционера" };
		dictionary["chef clothing"] = new string[6] { "Kochkleidung", "ropa de chef", "une tenue de cuisinier", "料理人の服装", "strój kucharza", "одежду повара" };
		dictionary["farmer clothing"] = new string[6] { "Bauernkleidung", "ropa de granjero", "une tenue d’agriculteur", "農民の服装", "strój rolnika", "одежду фермера" };
		dictionary["mercenary clothing"] = new string[6] { "Söldnerkleidung", "ropa de mercenario", "une tenue de mercenaire", "傭兵の服装", "strój najemnika", "одежду наёмника" };
		dictionary["scientist clothing"] = new string[6] { "Wissenschaftlerkleidung", "ropa de científico", "une tenue de scientifique", "科学者の服装", "strój naukowca", "одежду учёного" };
		dictionary["unrecognized clothing"] = new string[6] { "unbekannte Kleidung", "ropa no identificada", "une tenue inconnue", "不明な服装", "nierozpoznany strój", "неизвестную одежду" };
		dictionary["Robotic vocabulary: “{0}”."] = new string[6] { "Robotische Wortwahl: „{0}“.", "Vocabulario robótico: «{0}».", "Vocabulaire robotique : « {0} ».", "機械的な言葉遣い：「{0}」。", "Robotyczne słownictwo: „{0}”.", "Роботизированная речь: «{0}»." };
		dictionary["Overly formal phrasing: “{0}”."] = new string[6] { "Übermäßig förmliche Sprache: „{0}“.", "Lenguaje excesivamente formal: «{0}».", "Formulation trop formelle : « {0} ».", "過度に形式的な言い回し：「{0}」。", "Nadmiernie formalna mowa: „{0}”.", "Чрезмерно формальная речь: «{0}»." };
		dictionary["Suspicious purpose: “{0}”."] = new string[6] { "Verdächtiger Zweck: „{0}“.", "Propósito sospechoso: «{0}».", "But suspect : « {0} ».", "疑わしい取引目的：「{0}」。", "Podejrzany cel: „{0}”.", "Подозрительная цель: «{0}»." };
		dictionary["Suspicious dialogue: “{0}”."] = new string[6] { "Verdächtige Aussage: „{0}“.", "Diálogo sospechoso: «{0}».", "Propos suspects : « {0} ».", "不審な台詞：「{0}」。", "Podejrzana wypowiedź: „{0}”.", "Подозрительная реплика: «{0}»." };
		dictionary["miner clothing"] = new string[6] { "Bergarbeiterkleidung", "ropa de minero", "une tenue de mineur", "鉱夫の服装", "strój górnika", "одежду шахтёра" };
		dictionary["scavenger clothing"] = new string[6] { "Plündererkleidung", "ropa de carroñero", "une tenue de récupérateur", "スカベンジャーの服装", "strój zbieracza", "одежду сборщика" };
		return dictionary;
	}

	private static Dictionary<string, string> MakeNativeKeys()
	{
		return new Dictionary<string, string>
		{
			["Indicator issue"] = "UI/inspection_indicator_issues",
			["Label issue"] = "UI/inspection_label_issues",
			["Serial number issue"] = "UI/inspection_serial_issues",
			["Body issue"] = "UI/inspection_body_issues",
			["Color issue"] = "UI/inspection_color_issues",
			["Lettering issue"] = "UI/inspection_lettering_issues",
			["Seal issue"] = "UI/inspection_seal_issues",
			["Logo issue"] = "UI/inspection_logo_issues",
			["Box issue"] = "UI/inspection_box_issues",
			["Value issue"] = "UI/inspection_value_issues",
			["Chip issue"] = "UI/inspection_chip_issues",
			["Warning"] = "UI/ui_mods_warning_title",
			["Unknown"] = "Mechanic/mech_contact_unknown",
			["Genuine"] = "Mechanic/mech_condition_genuine",
			["Counterfeit"] = "Mechanic/mech_condition_counterfeit",
			["Expired"] = "UI/ins_inj_expired",
			["Normal"] = "UI/book_wine_p3_s1",
			["Unripe"] = "UI/book_wine_p3_s2",
			["Moldy"] = "UI/book_wine_p3_s3",
			["Small"] = "UI/book_wine_p3_s4",
			["Carbon composite"] = "UI/book_hand_carbon",
			["Gold plated"] = "UI/book_hand_gold",
			["Neural interface"] = "UI/book_hand_control_neural_interface",
			["Wear"] = "UI/book_hand_condition_wears",
			["Damage"] = "UI/book_hand_condition_damages",
			["Armored add-on"] = "UI/book_hand_addon_armored",
			["Blade add-on"] = "UI/book_hand_addon_blade",
			["Light wear"] = "UI/book_fuel_p2_example2~",
			["Heavy wear"] = "UI/book_fuel_p2_example3~",
			["Cracked casing"] = "UI/book_fuel_p3_example~",
			["Exposed screws"] = "UI/book_fuel_p3_example2~",
			["Reinforced"] = "UI/book_fuel_p3_example3~",
			["Low-grade color"] = "UI/book_fuel_p4_example2~",
			["High-grade color"] = "UI/book_fuel_p4_example3~",
			["Augmented client detected"] = "Mechanic/mech_aug_scanner_status_aug_detected",
			["Explanation: the Hemingway spelling, font, color, placement and print quality must match the genuine example."] = "UI/ins_cig_lettering_info",
			["Explanation: a complete security seal is required. A missing or damaged seal is invalid."] = "UI/ins_cig_seal_info",
			["Explanation: the packaging color must match the Hemingway swatch."] = "UI/ins_cig_color_info",
			["Explanation: the body must be intact. Visible cracks or any damage make the injector unusable."] = "UI/ins_inj_body_intro",
			["Explanation: seven digits, 1250000–4559999. The first three digits are the batch; 250, 251, 301, 355, 385, 386 and 421 are recalled."] = "UI/ins_inj_serial_number_intro+UI/ins_inj_serial_number_intro2",
			["Explanation: three lines, REPUBLIC / SOCIAL / PROGRAM, with matching spelling, font, color and print."] = "UI/ins_stamp_lettering_intro",
			["Explanation: a printed amount of at least 160 credits requires the standard seal; lower amounts have no seal."] = "UI/ins_stamp_seal_intro",
			["Explanation: the only issued amounts are 40, 80, 120, 160, 200 and 240 credits."] = "UI/ins_stamp_value_intro",
			["Explanation: every food stamp has a chip. Missing or damaged chips make even genuine stamps unusable. Compare its color with the standard image."] = "UI/ins_stamp_chip_intro"
		};
	}
}
