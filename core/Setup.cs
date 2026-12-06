// SPDX-License-Identifier: GPL-3.0-or-later
// SwarlexBattery-Setup.exe: per-user install wizard (no administrator rights) and uninstaller.
// The app exe and LICENSE are embedded as resources ("app.exe", "LICENSE").
//   SwarlexBattery-Setup.exe                     wizard
//   SwarlexBattery-Setup.exe /silent [/dir:<folder>] [/noautostart] [/lang:<code>, e.g. en, tr, zh-TW]   install without UI
//   Uninstall.exe /uninstall [/silent]           (copied into the install folder; listed in Settings > Apps)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SwarlexBatterySetup
{
    static class S
    {
        // the wizard's languages, in the order of each text below (the same languages as the app)
        public static readonly string[] Codes = { "en", "tr", "de", "es", "it", "fr", "pt", "pl", "ru", "uk", "ja", "kk", "zh", "zh-TW" };
        public static readonly string[] Names = { "English", "Türkçe", "Deutsch", "Español", "Italiano", "Français", "Português", "Polski", "Русский", "Українська", "日本語", "Қазақша", "简体中文", "繁體中文" };
        public static int Lang = FirstLang();
        // the language already chosen in the app (an upgrade keeps it: the wizard writes its language into the settings),
        // else the Windows display language, else English
        static int FirstLang()
        {
            string saved = null;
            try
            {
                var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SwarlexBattery", "config.json");
                if (File.Exists(file))
                {
                    var cfg = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(file));
                    object v; if (cfg != null && cfg.TryGetValue("language", out v)) saved = v as string;
                }
            }
            catch { }
            int i = saved == null ? -1 : Array.FindIndex(Codes, c => string.Equals(c, saved, StringComparison.OrdinalIgnoreCase));
            return i >= 0 ? i : Math.Max(0, Array.IndexOf(Codes, SystemCode(Thread.CurrentThread.CurrentUICulture)));
        }
        // as the app picks it: Chinese is Traditional in Taiwan, Hong Kong, Macau and for the Hant script
        static string SystemCode(System.Globalization.CultureInfo ui)
        {
            if (ui.TwoLetterISOLanguageName != "zh") return ui.TwoLetterISOLanguageName;
            var n = ui.Name;
            return n.Contains("Hant") || n == "zh-CHT" || n.EndsWith("-TW") || n.EndsWith("-HK") || n.EndsWith("-MO") ? "zh-TW" : "zh";
        }
        public static string Code { get { return Codes[Lang]; } }
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]> {
            // key                en / tr / de / es / it
            { "title",        new[] { "SwarlexBattery Setup", "SwarlexBattery Kurulumu", "SwarlexBattery-Setup", "Instalación de SwarlexBattery", "Installazione di SwarlexBattery",
                                      "Installation de SwarlexBattery", "Instalação do SwarlexBattery", "Instalator SwarlexBattery", "Установка SwarlexBattery", "Встановлення SwarlexBattery", "SwarlexBattery セットアップ", "SwarlexBattery орнату", "SwarlexBattery 安装程序", "SwarlexBattery 安裝程式" } },
            { "welcomeH",     new[] { "Welcome", "Hoş geldin", "Willkommen", "Bienvenido", "Benvenuto",
                                      "Bienvenue", "Bem-vindo", "Witaj", "Добро пожаловать", "Ласкаво просимо", "ようこそ", "Қош келдіңіз", "欢迎", "歡迎" } },
            { "welcomeS",     new[] { "This wizard installs SwarlexBattery {0}.", "Bu sihirbaz SwarlexBattery {0} sürümünü kurar.", "Dieser Assistent installiert SwarlexBattery {0}.",
                                      "Este asistente instala SwarlexBattery {0}.", "Questa procedura installa SwarlexBattery {0}.",
                                      "Cet assistant installe SwarlexBattery {0}.", "Este assistente instala o SwarlexBattery {0}.", "Ten kreator zainstaluje SwarlexBattery {0}.", "Этот мастер установит SwarlexBattery {0}.", "Цей майстер встановить SwarlexBattery {0}.", "このウィザードは SwarlexBattery {0} をインストールします。", "Бұл шебер SwarlexBattery {0} орнатады.", "此向导将安装 SwarlexBattery {0}。", "此精靈將安裝 SwarlexBattery {0}。" } },
            { "welcome",      new[] { "SwarlexBattery shows the battery of your wireless mouse, keyboard and headset in the system tray, next to the clock.\r\n\r\nIt is installed for your user only and does not need administrator rights.",
                                      "SwarlexBattery, kablosuz mouse, klavye ve kulaklığının pilini sistem tepsisinde, saatin yanında gösterir.\r\n\r\nSadece senin kullanıcın için kurulur ve yönetici izni gerektirmez.",
                                      "SwarlexBattery zeigt den Akkustand deiner kabellosen Maus, Tastatur und deines Headsets im Infobereich neben der Uhr.\r\n\r\nEs wird nur für deinen Benutzer installiert und braucht keine Administratorrechte.",
                                      "SwarlexBattery muestra la batería de tu ratón, teclado y auriculares inalámbricos en la bandeja del sistema, junto al reloj.\r\n\r\nSe instala solo para tu usuario y no necesita permisos de administrador.",
                                      "SwarlexBattery mostra la batteria di mouse, tastiera e cuffie wireless nell'area di notifica, accanto all'orologio.\r\n\r\nViene installato solo per il tuo utente e non richiede diritti di amministratore.",
                                      "SwarlexBattery affiche la batterie de votre souris, clavier et casque sans fil dans la zone de notification, près de l'horloge.\r\n\r\nIl s'installe pour votre utilisateur seulement et ne demande pas de droits d'administrateur.", "O SwarlexBattery mostra a bateria do seu mouse, teclado e headset sem fio na bandeja do sistema, ao lado do relógio.\r\n\r\nEle é instalado só para o seu usuário e não precisa de permissão de administrador.", "SwarlexBattery pokazuje stan baterii bezprzewodowej myszy, klawiatury i słuchawek w zasobniku systemowym, obok zegara.\r\n\r\nInstaluje się tylko dla Twojego użytkownika i nie wymaga uprawnień administratora.", "SwarlexBattery показывает заряд беспроводной мыши, клавиатуры и гарнитуры в области уведомлений рядом с часами.\r\n\r\nПрограмма устанавливается только для вашего пользователя и не требует прав администратора.", "SwarlexBattery показує заряд бездротової миші, клавіатури та гарнітури в області сповіщень біля годинника.\r\n\r\nПрограма встановлюється лише для вашого користувача й не потребує прав адміністратора.", "SwarlexBattery は、ワイヤレスのマウス・キーボード・ヘッドセットのバッテリー残量を、時計の横の通知領域に表示します。\r\n\r\nお使いのユーザーだけにインストールされ、管理者権限は必要ありません。", "SwarlexBattery сымсыз тінтуірдің, пернетақтаның және гарнитураның зарядын сағаттың жанындағы хабарландыру аймағында көрсетеді.\r\n\r\nТек сіздің пайдаланушыңыз үшін орнатылады және әкімші құқығын қажет етпейді.", "SwarlexBattery 会在时钟旁的系统托盘中显示无线鼠标、键盘和耳机的电量。\r\n\r\n它只为你的用户安装，不需要管理员权限。", "SwarlexBattery 會在時鐘旁的系統匣中顯示無線滑鼠、鍵盤和耳機的電量。\r\n\r\n它只為你的使用者安裝，不需要系統管理員權限。" } },
            { "upgrade",      new[] { "SwarlexBattery {0} is already installed. It will be upgraded; your settings are kept.", "SwarlexBattery {0} zaten kurulu. Yükseltilecek; ayarların korunur.",
                                      "SwarlexBattery {0} ist bereits installiert. Es wird aktualisiert; deine Einstellungen bleiben erhalten.",
                                      "SwarlexBattery {0} ya está instalado. Se actualizará; tu configuración se conserva.",
                                      "SwarlexBattery {0} è già installato. Verrà aggiornato; le tue impostazioni restano.",
                                      "SwarlexBattery {0} est déjà installé. Il sera mis à jour ; vos réglages sont conservés.", "O SwarlexBattery {0} já está instalado. Ele será atualizado; suas configurações são mantidas.", "SwarlexBattery {0} jest już zainstalowany. Zostanie zaktualizowany; ustawienia zostaną zachowane.", "SwarlexBattery {0} уже установлен. Он будет обновлён; ваши настройки сохранятся.", "SwarlexBattery {0} вже встановлено. Його буде оновлено; ваші налаштування збережуться.", "SwarlexBattery {0} は既にインストールされています。アップグレードされ、設定はそのまま残ります。", "SwarlexBattery {0} орнатылып қойған. Ол жаңартылады; баптауларыңыз сақталады.", "SwarlexBattery {0} 已安装。它将被升级，你的设置会保留。", "SwarlexBattery {0} 已安裝。將會升級，你的設定會保留。" } },
            { "language",     new[] { "Language:", "Dil:", "Sprache:", "Idioma:", "Lingua:",
                                      "Langue :", "Idioma:", "Język:", "Язык:", "Мова:", "言語:", "Тіл:", "语言：", "語言：" } },
            { "licenseH",     new[] { "License", "Lisans", "Lizenz", "Licencia", "Licenza",
                                      "Licence", "Licença", "Licencja", "Лицензия", "Ліцензія", "ライセンス", "Лицензия", "许可协议", "授權合約" } },
            { "licenseS",     new[] { "SwarlexBattery is free software under the GNU GPL v3.", "GNU GPL v3 lisanslı özgür yazılım. Lisansın geçerli resmî metni İngilizcedir.",
                                      "Freie Software unter der GNU GPL v3. Rechtsgültig ist der englische Lizenztext.",
                                      "Software libre bajo la GNU GPL v3. El texto oficial de la licencia es el inglés.",
                                      "Software libero con licenza GNU GPL v3. Il testo ufficiale della licenza è quello inglese.",
                                      "Logiciel libre sous GNU GPL v3. Le texte officiel de la licence est l'anglais.", "Software livre sob a GNU GPL v3. O texto oficial da licença é o inglês.", "Wolne oprogramowanie na licencji GNU GPL v3. Oficjalny tekst licencji jest po angielsku.", "Свободная программа под лицензией GNU GPL v3. Официальный текст лицензии на английском.", "Вільна програма за ліцензією GNU GPL v3. Офіційний текст ліцензії англійською.", "GNU GPL v3 のフリーソフトウェアです。ライセンスの正式な本文は英語版です。", "GNU GPL v3 лицензиясымен еркін бағдарлама. Лицензияның ресми мәтіні ағылшын тілінде.", "基于 GNU GPL v3 的自由软件。许可证的正式文本为英文。", "以 GNU GPL v3 授權的自由軟體。授權的正式文本為英文。" } },
            { "accept",       new[] { "I accept the license", "Lisansı kabul ediyorum", "Ich akzeptiere die Lizenz", "Acepto la licencia", "Accetto la licenza",
                                      "J'accepte la licence", "Aceito a licença", "Akceptuję licencję", "Я принимаю лицензию", "Я приймаю ліцензію", "ライセンスに同意します", "Лицензияны қабылдаймын", "我接受许可协议", "我接受授權合約" } },
            { "optionsH",     new[] { "Options", "Seçenekler", "Optionen", "Opciones", "Opzioni",
                                      "Options", "Opções", "Opcje", "Параметры", "Параметри", "オプション", "Параметрлер", "选项", "選項" } },
            { "optionsS",     new[] { "Choose where to install and what to set up.", "Nereye kurulacağını ve nelerin ayarlanacağını seç.", "Wähle den Installationsort und was eingerichtet wird.",
                                      "Elige dónde instalar y qué configurar.", "Scegli dove installare e cosa configurare.",
                                      "Choisissez où installer et ce qu'il faut configurer.", "Escolha onde instalar e o que configurar.", "Wybierz miejsce instalacji i co skonfigurować.", "Выберите, куда установить и что настроить.", "Виберіть, куди встановити і що налаштувати.", "インストール先と設定する項目を選んでください。", "Қайда орнату керегін және нені баптау керегін таңдаңыз.", "选择安装位置以及要设置的内容。", "選擇安裝位置以及要設定的項目。" } },
            { "folder",       new[] { "Install folder:", "Kurulum klasörü:", "Installationsordner:", "Carpeta de instalación:", "Cartella di installazione:",
                                      "Dossier d'installation :", "Pasta de instalação:", "Folder instalacji:", "Папка установки:", "Тека встановлення:", "インストール先フォルダー:", "Орнату қалтасы:", "安装文件夹：", "安裝資料夾：" } },
            { "browse",       new[] { "Browse...", "Gözat...", "Durchsuchen...", "Examinar...", "Sfoglia...",
                                      "Parcourir...", "Procurar...", "Przeglądaj...", "Обзор...", "Огляд...", "参照...", "Шолу...", "浏览...", "瀏覽..." } },
            { "startMenu",    new[] { "Start menu shortcut", "Başlat menüsü kısayolu", "Verknüpfung im Startmenü", "Acceso directo en el menú Inicio", "Collegamento nel menu Start",
                                      "Raccourci dans le menu Démarrer", "Atalho no menu Iniciar", "Skrót w menu Start", "Ярлык в меню «Пуск»", "Ярлик у меню «Пуск»", "スタート メニューのショートカット", "Бастау мәзіріндегі жарлық", "开始菜单快捷方式", "開始功能表捷徑" } },
            { "desktop",      new[] { "Desktop shortcut", "Masaüstü kısayolu", "Verknüpfung auf dem Desktop", "Acceso directo en el escritorio", "Collegamento sul desktop",
                                      "Raccourci sur le bureau", "Atalho na área de trabalho", "Skrót na pulpicie", "Ярлык на рабочем столе", "Ярлик на робочому столі", "デスクトップのショートカット", "Жұмыс үстеліндегі жарлық", "桌面快捷方式", "桌面捷徑" } },
            { "autostart",    new[] { "Start with Windows", "Windows ile başlat", "Mit Windows starten", "Iniciar con Windows", "Avvia con Windows",
                                      "Démarrer avec Windows", "Iniciar com o Windows", "Uruchamiaj z systemem Windows", "Запускать вместе с Windows", "Запускати разом з Windows", "Windows と同時に起動", "Windows-пен бірге іске қосу", "随 Windows 启动", "隨 Windows 啟動" } },
            { "launch",       new[] { "Start SwarlexBattery when setup finishes", "Kurulum bitince SwarlexBattery'yi başlat", "SwarlexBattery nach der Installation starten",
                                      "Iniciar SwarlexBattery al terminar", "Avvia SwarlexBattery al termine",
                                      "Lancer SwarlexBattery à la fin de l'installation", "Iniciar o SwarlexBattery ao terminar", "Uruchom SwarlexBattery po zakończeniu", "Запустить SwarlexBattery после установки", "Запустити SwarlexBattery після встановлення", "完了後に SwarlexBattery を起動する", "Орнату біткенде SwarlexBattery іске қосу", "安装完成后启动 SwarlexBattery", "安裝完成後啟動 SwarlexBattery" } },
            { "installingH",  new[] { "Installing", "Kuruluyor", "Installation", "Instalando", "Installazione",
                                      "Installation", "Instalando", "Instalowanie", "Установка", "Встановлення", "インストール中", "Орнатылуда", "正在安装", "正在安裝" } },
            { "installingS",  new[] { "Please wait...", "Lütfen bekle...", "Bitte warten...", "Espera, por favor...", "Attendere...",
                                      "Veuillez patienter...", "Aguarde...", "Proszę czekać...", "Подождите...", "Зачекайте...", "お待ちください...", "Күте тұрыңыз...", "请稍候...", "請稍候..." } },
            { "doneH",        new[] { "Done", "Tamamlandı", "Fertig", "Listo", "Fatto",
                                      "Terminé", "Concluído", "Gotowe", "Готово", "Готово", "完了", "Дайын", "完成", "完成" } },
            { "doneS",        new[] { "SwarlexBattery is installed.", "SwarlexBattery kuruldu.", "SwarlexBattery ist installiert.", "SwarlexBattery está instalado.", "SwarlexBattery è installato.",
                                      "SwarlexBattery est installé.", "O SwarlexBattery está instalado.", "SwarlexBattery został zainstalowany.", "SwarlexBattery установлен.", "SwarlexBattery встановлено.", "SwarlexBattery がインストールされました。", "SwarlexBattery орнатылды.", "SwarlexBattery 已安装。", "SwarlexBattery 已安裝。" } },
            { "done",         new[] { "The battery icon appears next to the clock. Left click shows the details, right click opens the menu.\r\n\r\nUpdates are offered in the right-click menu. You can uninstall it from Settings > Apps.",
                                      "Pil ikonu saatin yanında görünür. Sol tık detayları, sağ tık menüyü açar.\r\n\r\nGüncellemeler sağ tık menüsünde çıkar. Ayarlar > Uygulamalar'dan kaldırabilirsin.",
                                      "Das Akkusymbol erscheint neben der Uhr. Linksklick zeigt die Details, Rechtsklick öffnet das Menü.\r\n\r\nUpdates werden im Rechtsklick-Menü angeboten. Deinstallieren kannst du es unter Einstellungen > Apps.",
                                      "El icono de la batería aparece junto al reloj. Clic izquierdo muestra los detalles, clic derecho abre el menú.\r\n\r\nLas actualizaciones se ofrecen en el menú del clic derecho. Puedes desinstalarlo en Configuración > Aplicaciones.",
                                      "L'icona della batteria compare accanto all'orologio. Clic sinistro mostra i dettagli, clic destro apre il menu.\r\n\r\nGli aggiornamenti vengono offerti nel menu del clic destro. Puoi disinstallarlo da Impostazioni > App.",
                                      "L'icône de batterie apparaît près de l'horloge. Un clic gauche affiche les détails, un clic droit ouvre le menu.\r\n\r\nLes mises à jour sont proposées dans le menu du clic droit. Vous pouvez le désinstaller dans Paramètres > Applications.", "O ícone da bateria aparece ao lado do relógio. O clique esquerdo mostra os detalhes, o clique direito abre o menu.\r\n\r\nAs atualizações aparecem no menu do clique direito. Você pode desinstalá-lo em Configurações > Aplicativos.", "Ikona baterii pojawi się obok zegara. Lewy klik pokazuje szczegóły, prawy klik otwiera menu.\r\n\r\nAktualizacje są dostępne w menu prawego kliknięcia. Odinstalujesz go w Ustawieniach > Aplikacje.", "Значок батареи появится рядом с часами. Левый клик показывает подробности, правый открывает меню.\r\n\r\nОбновления предлагаются в меню правого клика. Удалить программу можно в разделе Параметры > Приложения.", "Значок батареї з'явиться біля годинника. Лівий клік показує подробиці, правий відкриває меню.\r\n\r\nОновлення пропонуються в меню правого кліку. Видалити програму можна в розділі Параметри > Програми.", "時計の横にバッテリー アイコンが表示されます。左クリックで詳細、右クリックでメニューが開きます。\r\n\r\n更新は右クリック メニューに表示されます。アンインストールは [設定] > [アプリ] から行えます。", "Батарея белгішесі сағаттың жанында пайда болады. Сол жақ шерту мәліметтерді, оң жақ шерту мәзірді ашады.\r\n\r\nЖаңартулар оң жақ шерту мәзірінде ұсынылады. Оны Параметрлер > Қолданбалар бөлімінен жоюға болады.", "电池图标会出现在时钟旁。左键显示详细信息，右键打开菜单。\r\n\r\n更新会在右键菜单中提供。可在“设置 > 应用”中卸载。", "電池圖示會出現在時鐘旁。左鍵顯示詳細資訊，右鍵開啟選單。\r\n\r\n更新會在右鍵選單中提供。可在「設定 > 應用程式」中解除安裝。" } },
            { "back",         new[] { "< Back", "< Geri", "< Zurück", "< Atrás", "< Indietro",
                                      "< Retour", "< Voltar", "< Wstecz", "< Назад", "< Назад", "< 戻る", "< Артқа", "< 上一步", "< 上一步" } },
            { "next",         new[] { "Next >", "İleri >", "Weiter >", "Siguiente >", "Avanti >",
                                      "Suivant >", "Avançar >", "Dalej >", "Далее >", "Далі >", "次へ >", "Келесі >", "下一步 >", "下一步 >" } },
            { "install",      new[] { "Install", "Kur", "Installieren", "Instalar", "Installa",
                                      "Installer", "Instalar", "Zainstaluj", "Установить", "Встановити", "インストール", "Орнату", "安装", "安裝" } },
            { "finish",       new[] { "Finish", "Bitir", "Fertigstellen", "Finalizar", "Fine",
                                      "Terminer", "Concluir", "Zakończ", "Готово", "Готово", "完了", "Аяқтау", "完成", "完成" } },
            { "cancel",       new[] { "Cancel", "İptal", "Abbrechen", "Cancelar", "Annulla",
                                      "Annuler", "Cancelar", "Anuluj", "Отмена", "Скасувати", "キャンセル", "Бас тарту", "取消", "取消" } },
            { "cancelQ",      new[] { "Cancel the setup?", "Kurulum iptal edilsin mi?", "Installation abbrechen?", "¿Cancelar la instalación?", "Annullare l'installazione?",
                                      "Annuler l'installation ?", "Cancelar a instalação?", "Anulować instalację?", "Отменить установку?", "Скасувати встановлення?", "セットアップをキャンセルしますか?", "Орнатудан бас тарту керек пе?", "取消安装？", "取消安裝？" } },
            { "stStop",       new[] { "Closing the running SwarlexBattery...", "Çalışan SwarlexBattery kapatılıyor...", "Laufendes SwarlexBattery wird beendet...",
                                      "Cerrando SwarlexBattery en ejecución...", "Chiusura di SwarlexBattery in esecuzione...",
                                      "Fermeture de SwarlexBattery en cours d'exécution...", "Fechando o SwarlexBattery em execução...", "Zamykanie uruchomionego SwarlexBattery...", "Закрытие запущенного SwarlexBattery...", "Закриття запущеного SwarlexBattery...", "実行中の SwarlexBattery を終了しています...", "Іске қосулы SwarlexBattery жабылуда...", "正在关闭运行中的 SwarlexBattery...", "正在關閉執行中的 SwarlexBattery..." } },
            { "stCopy",       new[] { "Copying files...", "Dosyalar kopyalanıyor...", "Dateien werden kopiert...", "Copiando archivos...", "Copia dei file...",
                                      "Copie des fichiers...", "Copiando arquivos...", "Kopiowanie plików...", "Копирование файлов...", "Копіювання файлів...", "ファイルをコピーしています...", "Файлдар көшірілуде...", "正在复制文件...", "正在複製檔案..." } },
            { "stShortcuts",  new[] { "Creating shortcuts...", "Kısayollar oluşturuluyor...", "Verknüpfungen werden erstellt...", "Creando accesos directos...", "Creazione dei collegamenti...",
                                      "Création des raccourcis...", "Criando atalhos...", "Tworzenie skrótów...", "Создание ярлыков...", "Створення ярликів...", "ショートカットを作成しています...", "Жарлықтар жасалуда...", "正在创建快捷方式...", "正在建立捷徑..." } },
            { "stRegister",   new[] { "Registering in Settings > Apps...", "Ayarlar > Uygulamalar'a kaydediliyor...", "Eintrag unter Einstellungen > Apps...",
                                      "Registrando en Configuración > Aplicaciones...", "Registrazione in Impostazioni > App...",
                                      "Inscription dans Paramètres > Applications...", "Registrando em Configurações > Aplicativos...", "Rejestrowanie w Ustawienia > Aplikacje...", "Регистрация в разделе Параметры > Приложения...", "Реєстрація в розділі Параметри > Програми...", "[設定] > [アプリ] に登録しています...", "Параметрлер > Қолданбалар бөліміне тіркелуде...", "正在注册到“设置 > 应用”...", "正在登錄到「設定 > 應用程式」..." } },
            { "failed",       new[] { "Setup failed:\r\n{0}", "Kurulum başarısız:\r\n{0}", "Installation fehlgeschlagen:\r\n{0}", "La instalación falló:\r\n{0}", "Installazione non riuscita:\r\n{0}",
                                      "Échec de l'installation :\r\n{0}", "A instalação falhou:\r\n{0}", "Instalacja nie powiodła się:\r\n{0}", "Ошибка установки:\r\n{0}", "Помилка встановлення:\r\n{0}", "セットアップに失敗しました:\r\n{0}", "Орнату сәтсіз аяқталды:\r\n{0}", "安装失败：\r\n{0}", "安裝失敗：\r\n{0}" } },
            { "unQ",          new[] { "Uninstall SwarlexBattery?", "SwarlexBattery kaldırılsın mı?", "SwarlexBattery deinstallieren?", "¿Desinstalar SwarlexBattery?", "Disinstallare SwarlexBattery?",
                                      "Désinstaller SwarlexBattery ?", "Desinstalar o SwarlexBattery?", "Odinstalować SwarlexBattery?", "Удалить SwarlexBattery?", "Видалити SwarlexBattery?", "SwarlexBattery をアンインストールしますか?", "SwarlexBattery жою керек пе?", "卸载 SwarlexBattery？", "解除安裝 SwarlexBattery？" } },
            { "unSettings",   new[] { "Also delete your SwarlexBattery settings and logs?", "SwarlexBattery ayarların ve günlüklerin de silinsin mi?",
                                      "Auch die Einstellungen und Protokolle von SwarlexBattery löschen?", "¿Eliminar también la configuración y los registros de SwarlexBattery?",
                                      "Eliminare anche le impostazioni e i log di SwarlexBattery?",
                                      "Supprimer aussi les réglages et journaux de SwarlexBattery ?", "Excluir também as configurações e os registros do SwarlexBattery?", "Usunąć też ustawienia i dzienniki SwarlexBattery?", "Удалить также настройки и журналы SwarlexBattery?", "Видалити також налаштування й журнали SwarlexBattery?", "SwarlexBattery の設定とログも削除しますか?", "SwarlexBattery баптаулары мен журналдарын да жою керек пе?", "同时删除 SwarlexBattery 的设置和日志？", "同時刪除 SwarlexBattery 的設定和記錄？" } },
            { "unDone",       new[] { "SwarlexBattery was uninstalled.", "SwarlexBattery kaldırıldı.", "SwarlexBattery wurde deinstalliert.", "SwarlexBattery se ha desinstalado.", "SwarlexBattery è stato disinstallato.",
                                      "SwarlexBattery a été désinstallé.", "O SwarlexBattery foi desinstalado.", "SwarlexBattery został odinstalowany.", "SwarlexBattery удалён.", "SwarlexBattery видалено.", "SwarlexBattery をアンインストールしました。", "SwarlexBattery жойылды.", "SwarlexBattery 已卸载。", "SwarlexBattery 已解除安裝。" } },
            { "unTitle",      new[] { "Uninstall SwarlexBattery", "SwarlexBattery'yi kaldır", "SwarlexBattery deinstallieren", "Desinstalar SwarlexBattery", "Disinstalla SwarlexBattery",
                                      "Désinstaller SwarlexBattery", "Desinstalar o SwarlexBattery", "Odinstaluj SwarlexBattery", "Удаление SwarlexBattery", "Видалення SwarlexBattery", "SwarlexBattery のアンインストール", "SwarlexBattery жою", "卸载 SwarlexBattery", "解除安裝 SwarlexBattery" } },
        };
        public static string Get(string k, params object[] a)
        {
            string[] v; if (!T.TryGetValue(k, out v)) return k;
            var f = Lang < v.Length ? v[Lang] : v[0];
            return a.Length > 0 ? string.Format(f, a) : f;
        }
    }

    static class Installer
    {
        public const string AppName = "SwarlexBattery";
        public const string ExeName = "SwarlexBattery.exe";
        public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SwarlexBattery";
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string RepoUrl = "https://github.com/swarlex/SwarlexBattery";

        public static string Version { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; } }
        public static string DefaultDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName); } }

        public static string InstalledDir()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(UninstallKey))
                return k == null ? null : k.GetValue("InstallLocation") as string;
        }
        public static string InstalledVersion()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(UninstallKey))
                return k == null ? null : k.GetValue("DisplayVersion") as string;
        }

        static string StartMenuLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); } }
        static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); } }

        public static void StopRunning(string exePath)
        {
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExeName)))
            {
                try
                {
                    string path = null; try { path = p.MainModule.FileName; } catch { }
                    if (path == null || string.Equals(Path.GetFullPath(path), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase))
                    { p.Kill(); p.WaitForExit(5000); }
                }
                catch { }
            }
        }

        static void Shortcut(string lnk, string target, string dir)
        {
            // WScript.Shell through reflection: no extra assembly needed
            var t = Type.GetTypeFromProgID("WScript.Shell");
            object sh = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
            var st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { dir });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "SwarlexBattery" });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }

        public static void Install(string dir, bool startMenu, bool desktop, bool autostart, Action<string, int> progress)
        {
            dir = Path.GetFullPath(dir);
            string exe = Path.Combine(dir, ExeName);
            progress(S.Get("stStop"), 10);
            StopRunning(exe);
            Thread.Sleep(300);

            progress(S.Get("stCopy"), 35);
            Directory.CreateDirectory(dir);
            using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
            using (var dst = File.Create(exe + ".new")) src.CopyTo(dst);
            if (File.Exists(exe)) File.Delete(exe);
            File.Move(exe + ".new", exe);
            foreach (var old in new[] { exe + ".old" }) { try { if (File.Exists(old)) File.Delete(old); } catch { } }
            string me = Assembly.GetExecutingAssembly().Location;
            string uninst = Path.Combine(dir, "Uninstall.exe");
            if (!string.Equals(Path.GetFullPath(me), uninst, StringComparison.OrdinalIgnoreCase)) File.Copy(me, uninst, true);
            using (var lic = Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE"))
            using (var dst = File.Create(Path.Combine(dir, "LICENSE.txt"))) lic.CopyTo(dst);

            progress(S.Get("stShortcuts"), 65);
            if (startMenu) Shortcut(StartMenuLnk, exe, dir); else TryDelete(StartMenuLnk);
            if (desktop) Shortcut(DesktopLnk, exe, dir); else TryDelete(DesktopLnk);
            using (var run = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (autostart) run.SetValue(AppName, "\"" + exe + "\"");
                else if (run.GetValue(AppName) != null) run.DeleteValue(AppName, false);
            }

            SetAppLanguage(S.Code);   // the language picked in the wizard is the app's language too

            progress(S.Get("stRegister"), 85);
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "swarlex");
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("InstallLocation", dir);
                k.SetValue("UninstallString", "\"" + uninst + "\" /uninstall");
                k.SetValue("QuietUninstallString", "\"" + uninst + "\" /uninstall /silent");
                k.SetValue("URLInfoAbout", RepoUrl);
                k.SetValue("HelpLink", RepoUrl + "/issues");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                long size = 0; foreach (var f in Directory.GetFiles(dir)) size += new FileInfo(f).Length;
                k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            }
            progress(S.Get("doneS"), 100);
        }

        static void TryDelete(string f) { try { if (File.Exists(f)) File.Delete(f); } catch { } }

        // Writes "language" into %APPDATA%\SwarlexBattery\config.json and keeps every other setting.
        // A config file that cannot be read is left alone rather than overwritten.
        static void SetAppLanguage(string lang)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
            string file = Path.Combine(dir, "config.json");
            var js = new System.Web.Script.Serialization.JavaScriptSerializer();
            Dictionary<string, object> cfg = null;
            if (File.Exists(file))
            {
                try { cfg = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(file)); }
                catch { return; }
            }
            if (cfg == null) cfg = new Dictionary<string, object>();
            cfg["language"] = lang;
            Directory.CreateDirectory(dir);
            File.WriteAllText(file, js.Serialize(cfg), new System.Text.UTF8Encoding(false));
        }

        public static void Uninstall(string dir, bool deleteSettings)
        {
            string exe = Path.Combine(dir, ExeName);
            StopRunning(exe);
            Thread.Sleep(300);
            TryDelete(StartMenuLnk); TryDelete(DesktopLnk);
            using (var run = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (run != null && run.GetValue(AppName) != null) run.DeleteValue(AppName, false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\AppUserModelId\Swarlex.SwarlexBattery", false);   // Windows notification registration
            foreach (var f in new[] { exe, exe + ".old", exe + ".new", Path.Combine(dir, "LICENSE.txt"), Path.Combine(dir, "Uninstall.exe") }) TryDelete(f);
            try { if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir); } catch { }
            if (deleteSettings)
            {
                foreach (var d in new[] {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName) })
                    try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { }
            }
        }
    }

    class Wizard : Form
    {
        readonly Panel header = new Panel(), body = new Panel(), footer = new Panel();
        readonly Label hTitle = new Label(), hSub = new Label();
        readonly Button back = new Button(), next = new Button(), cancel = new Button();
        readonly List<Panel> pages = new List<Panel>();
        int page;
        readonly ComboBox lang = new ComboBox();
        readonly Label welcomeText = new Label(), upgradeText = new Label(), langLabel = new Label(), doneText = new Label(), status = new Label(), folderLabel = new Label();
        readonly TextBox license = new TextBox(), folder = new TextBox();
        readonly CheckBox accept = new CheckBox(), cbStart = new CheckBox(), cbDesk = new CheckBox(), cbAuto = new CheckBox(), cbLaunch = new CheckBox();
        readonly Button browse = new Button();
        readonly ProgressBar bar = new ProgressBar();
        readonly string existingVersion;
        bool installed;

        public Wizard()
        {
            existingVersion = Installer.InstalledVersion();
            Text = S.Get("title");
            Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            ClientSize = new Size(600, 430); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 9.5f);
            AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;

            header.Dock = DockStyle.Top; header.Height = 72; header.BackColor = Color.White;
            var pic = new PictureBox { Image = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location).ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(40, 40), Location = new Point(538, 16) };
            hTitle.Font = new Font("Segoe UI Semibold", 13f); hTitle.Location = new Point(20, 12); hTitle.AutoSize = true;
            hSub.Location = new Point(22, 42); hSub.AutoSize = true; hSub.ForeColor = Color.DimGray;
            header.Controls.AddRange(new Control[] { pic, hTitle, hSub });
            var line = new Label { Dock = DockStyle.Top, Height = 1, BackColor = Color.Gainsboro };

            footer.Dock = DockStyle.Bottom; footer.Height = 52;
            var fline = new Label { Dock = DockStyle.Top, Height = 1, BackColor = Color.Gainsboro };
            foreach (var b in new[] { back, next, cancel }) { b.Size = new Size(92, 30); b.FlatStyle = FlatStyle.System; footer.Controls.Add(b); }
            back.Location = new Point(300, 12); next.Location = new Point(396, 12); cancel.Location = new Point(498, 12);
            footer.Controls.Add(fline);
            back.Click += (s, e) => Show(page - 1);
            next.Click += (s, e) => Next();
            cancel.Click += (s, e) => Close();

            body.Dock = DockStyle.Fill; body.Padding = new Padding(24, 16, 24, 8);
            Controls.Add(body); Controls.Add(line); Controls.Add(header); Controls.Add(footer);

            // 0 welcome
            var p0 = Page();
            welcomeText.SetBounds(0, 0, 550, 110);
            upgradeText.SetBounds(0, 116, 550, 44); upgradeText.ForeColor = Color.FromArgb(0, 95, 184);
            langLabel.SetBounds(0, 186, 80, 24); langLabel.TextAlign = ContentAlignment.MiddleLeft;
            lang.SetBounds(84, 186, 160, 24); lang.DropDownStyle = ComboBoxStyle.DropDownList;
            lang.Items.AddRange(S.Names); lang.SelectedIndex = S.Lang;
            lang.SelectedIndexChanged += (s, e) => { S.Lang = Math.Max(0, lang.SelectedIndex); ApplyTexts(); };
            p0.Controls.AddRange(new Control[] { welcomeText, upgradeText, langLabel, lang });

            // 1 license
            var p1 = Page();
            license.Multiline = true; license.ReadOnly = true; license.ScrollBars = ScrollBars.Vertical; license.BackColor = Color.White;
            license.Font = new Font("Consolas", 8.5f); license.SetBounds(0, 0, 550, 226);
            using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE"))) license.Text = r.ReadToEnd().Replace("\r\n", "\n").Replace("\n", "\r\n");
            accept.SetBounds(0, 234, 400, 24);
            accept.CheckedChanged += (s, e) => UpdateButtons();
            p1.Controls.AddRange(new Control[] { license, accept });

            // 2 options
            var p2 = Page();
            folderLabel.SetBounds(0, 0, 300, 22);
            folder.SetBounds(0, 24, 450, 26); folder.Text = Installer.InstalledDir() ?? Installer.DefaultDir;
            browse.SetBounds(458, 23, 92, 28); browse.FlatStyle = FlatStyle.System;
            browse.Click += (s, e) => { using (var d = new FolderBrowserDialog { SelectedPath = folder.Text }) if (d.ShowDialog(this) == DialogResult.OK) folder.Text = Path.Combine(d.SelectedPath, Installer.AppName); };
            cbStart.SetBounds(0, 72, 400, 24); cbStart.Checked = true;
            cbDesk.SetBounds(0, 100, 400, 24);
            cbAuto.SetBounds(0, 128, 400, 24); cbAuto.Checked = true;
            cbLaunch.SetBounds(0, 156, 400, 24); cbLaunch.Checked = true;
            p2.Controls.AddRange(new Control[] { folderLabel, folder, browse, cbStart, cbDesk, cbAuto, cbLaunch });

            // 3 installing
            var p3 = Page();
            status.SetBounds(0, 40, 550, 24); bar.SetBounds(0, 70, 550, 22);
            p3.Controls.AddRange(new Control[] { status, bar });

            // 4 done
            var p4 = Page();
            doneText.SetBounds(0, 0, 550, 120);
            p4.Controls.Add(doneText);

            FormClosing += (s, e) =>
            {
                if (!installed && page != 3 && e.CloseReason == CloseReason.UserClosing &&
                    MessageBox.Show(this, S.Get("cancelQ"), S.Get("title"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) e.Cancel = true;
                if (page == 3 && !installed) e.Cancel = true;
            };
            ApplyTexts();
            Show(0);
        }

        Panel Page() { var p = new Panel { Dock = DockStyle.Fill, Visible = false }; body.Controls.Add(p); pages.Add(p); return p; }

        void ApplyTexts()
        {
            Text = S.Get("title");
            welcomeText.Text = S.Get("welcome");
            upgradeText.Text = existingVersion != null ? S.Get("upgrade", existingVersion) : "";
            langLabel.Text = S.Get("language"); accept.Text = S.Get("accept");
            folderLabel.Text = S.Get("folder"); browse.Text = S.Get("browse");
            cbStart.Text = S.Get("startMenu"); cbDesk.Text = S.Get("desktop"); cbAuto.Text = S.Get("autostart"); cbLaunch.Text = S.Get("launch");
            doneText.Text = S.Get("done");
            back.Text = S.Get("back"); cancel.Text = S.Get("cancel");
            Show(page);
        }

        void Show(int i)
        {
            if (i < 0 || i >= pages.Count) return;
            page = i;
            for (int k = 0; k < pages.Count; k++) pages[k].Visible = k == i;
            string[] h = { "welcomeH", "licenseH", "optionsH", "installingH", "doneH" };
            string[] sub = { "welcomeS", "licenseS", "optionsS", "installingS", "doneS" };
            hTitle.Text = S.Get(h[i]); hSub.Text = S.Get(sub[i], Installer.Version);
            UpdateButtons();
        }

        void UpdateButtons()
        {
            back.Enabled = page > 0 && page < 3;
            next.Text = page == 2 ? S.Get("install") : page == 4 ? S.Get("finish") : S.Get("next");
            next.Enabled = page != 3 && (page != 1 || accept.Checked);
            cancel.Enabled = page < 3;
            if (page == 4) cancel.Visible = false;
        }

        void Next()
        {
            if (page == 2) { Show(3); DoInstall(); return; }
            if (page == 4)
            {
                if (cbLaunch.Checked) try { Process.Start(Path.Combine(folder.Text, Installer.ExeName)); } catch { }
                Close(); return;
            }
            Show(page + 1);
        }

        void DoInstall()
        {
            string dir = folder.Text; bool sm = cbStart.Checked, dk = cbDesk.Checked, au = cbAuto.Checked;
            var t = new Thread(() =>
            {
                try
                {
                    Installer.Install(dir, sm, dk, au, (msg, pct) => BeginInvoke((Action)(() => { status.Text = msg; bar.Value = pct; })));
                    BeginInvoke((Action)(() => { installed = true; Show(4); }));
                }
                catch (Exception ex)
                {
                    BeginInvoke((Action)(() => { MessageBox.Show(this, S.Get("failed", ex.Message), S.Get("title"), MessageBoxButtons.OK, MessageBoxIcon.Error); Show(2); }));
                }
            });
            t.IsBackground = true; t.Start();
        }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var a = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string dirArg = null;
            foreach (var x in args)
            {
                if (x.StartsWith("/dir:", StringComparison.OrdinalIgnoreCase)) dirArg = x.Substring(5);
                else if (x.StartsWith("/lang:", StringComparison.OrdinalIgnoreCase)) S.Lang = Math.Max(0, Array.FindIndex(S.Codes, c => string.Equals(c, x.Substring(6), StringComparison.OrdinalIgnoreCase)));
                else a.Add(x);
            }
            bool silent = a.Contains("/silent") || a.Contains("/S");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                if (a.Contains("/uninstall")) return Uninstall(dirArg, silent);
                if (silent) { Installer.Install(dirArg ?? Installer.InstalledDir() ?? Installer.DefaultDir, true, false, !a.Contains("/noautostart"), (m, p) => { }); return 0; }
                Application.Run(new Wizard());
                return 0;
            }
            catch (Exception e)
            {
                if (!silent) MessageBox.Show(S.Get("failed", e.Message), S.Get("title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        static int Uninstall(string dir, bool silent)
        {
            string me = Assembly.GetExecutingAssembly().Location;
            if (dir == null)
            {
                // running from the install folder: continue from a temp copy so the folder can be deleted
                dir = Installer.InstalledDir() ?? Path.GetDirectoryName(me);
                if (!silent && MessageBox.Show(S.Get("unQ"), S.Get("unTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 1;
                bool del = !silent && MessageBox.Show(S.Get("unSettings"), S.Get("unTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
                string tmp = Path.Combine(Path.GetTempPath(), "SwarlexBattery-uninstall-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
                File.Copy(me, tmp, true);
                var psi = new ProcessStartInfo(tmp, "/uninstall /continue" + (silent ? " /silent" : "") + (del ? " /settings" : "") + " \"/dir:" + dir + "\"") { UseShellExecute = false };
                Process.Start(psi);
                return 0;
            }
            var args = new HashSet<string>(Environment.GetCommandLineArgs(), StringComparer.OrdinalIgnoreCase);
            Thread.Sleep(500);   // let the original uninstaller exit
            Installer.Uninstall(dir, args.Contains("/settings"));
            if (!silent) MessageBox.Show(S.Get("unDone"), S.Get("unTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            // remove this temp copy shortly after exiting
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del /f /q \"" + me + "\"") { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
            return 0;
        }
    }
}
