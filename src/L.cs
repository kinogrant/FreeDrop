// Localization: en / ru / uk. Language follows Windows unless the user picks one.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace FreeDrop
{
    static class L
    {
        public static string Lang = "en";
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            ["app_sub"] = new[] { "Watches Epic giveaways and helps you get them on your accounts.", "Следит за раздачами Epic и помогает получить их на ваших аккаунтах.", "Стежить за роздачами Epic і допомагає отримати їх на ваших акаунтах." },
            ["tab_home"] = new[] { "Home", "Главная", "Головна" },
            ["tab_offers"] = new[] { "Giveaways", "Раздачи", "Роздачі" },
            ["tab_accounts"] = new[] { "Accounts", "Аккаунты", "Акаунти" },
            ["tab_settings"] = new[] { "Settings", "Настройки", "Налаштування" },
            ["home_title"] = new[] { "Free games on Epic Games", "Бесплатные игры в Epic Games", "Безкоштовні ігри в Epic Games" },
            ["now_free"] = new[] { "Free now", "Сейчас бесплатно", "Зараз безкоштовно" },
            ["kind_game"] = new[] { "Game", "Игра", "Гра" },
            ["kind_dlc"] = new[] { "Add-on", "Дополнение", "Доповнення" },
            ["kind_mystery"] = new[] { "Mystery game", "Игра-сюрприз", "Гра-сюрприз" },
            ["left"] = new[] { "{0} left · until {1}", "Осталось {0} · до {1}", "Залишилось {0} · до {1}" },
            ["starts"] = new[] { "{0} · in {1}", "{0} · через {1}", "{0} · через {1}" },
            ["got_n"] = new[] { "Received {0} of {1}", "Получено {0} из {1}", "Отримано {0} з {1}" },
            ["start_claim"] = new[] { "Start claiming ({0})", "Начать получение ({0})", "Почати отримання ({0})" },
            ["start_claim1"] = new[] { "Start claiming", "Начать получение", "Почати отримання" },
            ["confirm_each"] = new[] { "Confirm the order in each account", "Подтвердите заказ в каждом аккаунте", "Підтвердіть замовлення в кожному акаунті" },
            ["open_site"] = new[] { "Open on Epic", "Открыть на сайте Epic", "Відкрити на сайті Epic" },
            ["upcoming"] = new[] { "Coming soon ({0})", "Ближайшие раздачи ({0})", "Найближчі роздачі ({0})" },
            ["recent"] = new[] { "Recent activity", "Последние действия", "Останні дії" },
            ["no_offers"] = new[] { "Epic has not announced giveaways yet. Last check: {0}", "Epic пока не объявил раздач. Проверено: {0}", "Epic поки не оголосив роздач. Перевірено: {0}" },
            ["no_data"] = new[] { "No data yet: no connection to Epic. We will retry.", "Данных пока нет: нет связи с Epic. Повторим позже.", "Даних поки немає: немає зв'язку з Epic. Повторимо пізніше." },
            ["offline"] = new[] { "No internet — showing data from {0}", "Нет интернета — показаны данные на {0}", "Немає інтернету — показано дані на {0}" },
            ["all_got"] = new[] { "All received", "Всё получено", "Усе отримано" },
            ["my_accounts"] = new[] { "My accounts ({0})", "Мои аккаунты ({0})", "Мої акаунти ({0})" },
            ["add"] = new[] { "+ Add", "+ Добавить", "+ Додати" },
            ["add_account"] = new[] { "+ Add account", "+ Добавить аккаунт", "+ Додати акаунт" },
            ["st_got"] = new[] { "Received", "Получено", "Отримано" },
            ["st_manual"] = new[] { "Marked by you", "Отмечено вручную", "Позначено вручну" },
            ["st_not"] = new[] { "Not received", "Не получено", "Не отримано" },
            ["st_login"] = new[] { "Sign-in needed", "Нужен вход", "Потрібен вхід" },
            ["st_off"] = new[] { "Paused", "Не участвует", "Не бере участі" },
            ["acc_hint"] = new[] { "Statuses are for the selected game. The name is your label, not the Epic login.", "Статусы — для выбранной игры. Имя — ваша подпись, не логин Epic.", "Статуси — для вибраної гри. Ім'я — ваш підпис, не логін Epic." },
            ["state"] = new[] { "Status", "Состояние", "Стан" },
            ["internet"] = new[] { "Internet", "Интернет", "Інтернет" },
            ["online"] = new[] { "online", "в сети", "у мережі" },
            ["offline_s"] = new[] { "offline", "нет связи", "немає зв'язку" },
            ["signed_in_n"] = new[] { "{0} of {1} signed in", "{0} из {1} со входом", "{0} з {1} з входом" },
            ["found"] = new[] { "found", "найден", "знайдено" },
            ["missing"] = new[] { "missing", "нет", "немає" },
            ["updates"] = new[] { "Updates", "Обновления", "Оновлення" },
            ["upd_none"] = new[] { "latest", "последняя версия", "остання версія" },
            ["upd_have"] = new[] { "{0} available", "есть {0}", "є {0}" },
            ["quick"] = new[] { "Quick actions", "Быстрые действия", "Швидкі дії" },
            ["q_check"] = new[] { "Check giveaways now", "Проверить раздачи сейчас", "Перевірити роздачі зараз" },
            ["q_panel"] = new[] { "Show side panel", "Показать боковую панель", "Показати бічну панель" },
            ["q_log"] = new[] { "Open log", "Открыть журнал", "Відкрити журнал" },
            ["checked_at"] = new[] { "Checked at {0} · next at {1}", "Проверено в {0} · следующая в {1}", "Перевірено о {0} · наступна о {1}" },
            ["checking"] = new[] { "Checking…", "Проверяю…", "Перевіряю…" },
            ["no_servers"] = new[] { "No servers of our own, no telemetry", "Без своих серверов и телеметрии", "Без власних серверів і телеметрії" },
            ["not_epic"] = new[] { "FreeDrop is not an Epic Games product.", "FreeDrop — не продукт Epic Games.", "FreeDrop — не продукт Epic Games." },
            ["tos_note"] = new[] { "Epic's rules: every account must be yours (ToS §2); a violation may affect all your accounts at once (§14b).", "По правилам Epic каждый аккаунт должен быть вашим (ToS §2), а за нарушение Epic может наказать все ваши аккаунты сразу (§14b).", "За правилами Epic кожен акаунт має бути вашим (ToS §2), а за порушення Epic може покарати всі ваші акаунти одразу (§14b)." },
            ["tos_ok"] = new[] { "I understand: every account is mine.", "Понимаю: каждый аккаунт — мой.", "Розумію: кожен акаунт — мій." },
            ["acc_name"] = new[] { "Account name (only you see it)", "Имя аккаунта (видите только вы)", "Ім'я акаунта (бачите лише ви)" },
            ["acc_default"] = new[] { "Account {0}", "Аккаунт {0}", "Акаунт {0}" },
            ["signin"] = new[] { "Sign in", "Войти", "Увійти" },
            ["signin_again"] = new[] { "Sign in again", "Войти заново", "Увійти знову" },
            ["rename"] = new[] { "Rename", "Переименовать", "Перейменувати" },
            ["signout"] = new[] { "Sign out (erase session on this PC)", "Выйти (стереть сессию на этом ПК)", "Вийти (стерти сесію на цьому ПК)" },
            ["remove"] = new[] { "Remove from FreeDrop", "Удалить из FreeDrop", "Видалити з FreeDrop" },
            ["remove_q"] = new[] { "Remove account \"{0}\" from FreeDrop and erase its browser data on this PC?\nYour Epic account itself is not affected.", "Удалить аккаунт «{0}» из FreeDrop и стереть его данные браузера на этом ПК?\nСам аккаунт Epic не затрагивается.", "Видалити акаунт «{0}» з FreeDrop і стерти його дані браузера на цьому ПК?\nСам акаунт Epic не зачіпається." },
            ["participates"] = new[] { "Takes part", "Участвует", "Бере участь" },
            ["move_up"] = new[] { "Move up", "Выше", "Вище" },
            ["signed"] = new[] { "signed in", "вход есть", "вхід є" },
            ["need_signin"] = new[] { "sign-in needed", "нужен вход", "потрібен вхід" },
            ["login_title"] = new[] { "Sign in to Epic · \"{0}\"", "Вход в Epic · «{0}»", "Вхід в Epic · «{0}»" },
            ["login_hint"] = new[] { "You sign in directly on the Epic Games website. FreeDrop does not ask for, read or store your password. Password saving and autofill are off here. Session data stays on this PC only.", "Вы входите прямо на сайте Epic Games. FreeDrop не запрашивает, не считывает и не сохраняет ваш пароль. Сохранение паролей и автозаполнение здесь выключены. Данные сессии хранятся только на этом ПК.", "Ви входите прямо на сайті Epic Games. FreeDrop не запитує, не зчитує і не зберігає ваш пароль. Збереження паролів і автозаповнення тут вимкнено. Дані сесії зберігаються лише на цьому ПК." },
            ["claim_title"] = new[] { "Claiming {0} · account {1} of {2}", "Получение {0} · аккаунт {1} из {2}", "Отримання {0} · акаунт {1} з {2}" },
            ["claim_hint"] = new[] { "Press \"Get\", then \"Add to library\" on the Epic page. FreeDrop notices success and moves to the next account.", "Нажмите «Получить», затем «Добавить в библиотеку» на странице Epic. FreeDrop заметит успех и перейдёт к следующему аккаунту.", "Натисніть «Отримати», потім «Додати до бібліотеки» на сторінці Epic. FreeDrop помітить успіх і перейде до наступного акаунта." },
            ["claim_hint_page"] = new[] { "This is a mystery giveaway: press \"Get\" on the game page, then \"Add to library\". FreeDrop notices success and moves on.", "Это игра-сюрприз: нажмите «Получить» на странице игры, затем «Добавить в библиотеку». FreeDrop заметит успех и перейдёт дальше.", "Це гра-сюрприз: натисніть «Отримати» на сторінці гри, потім «Додати до бібліотеки». FreeDrop помітить успіх і перейде далі." },
            ["auto_hint"] = new[] { "FreeDrop presses \"Get\" and \"Add to library\" for you. If a captcha appears, solve it — FreeDrop waits.", "FreeDrop сам нажимает «Получить» и «Добавить в библиотеку». Если появится капча — пройдите её, FreeDrop подождёт.", "FreeDrop сам натискає «Отримати» і «Додати до бібліотеки». Якщо з'явиться капча — пройдіть її, FreeDrop зачекає." },
            ["auto_wait"] = new[] { "Order placed, waiting for Epic's confirmation… If a captcha is shown, solve it.", "Заказ отправлен, жду подтверждения Epic… Если видна капча — пройдите её.", "Замовлення надіслано, чекаю підтвердження Epic… Якщо видно капчу — пройдіть її." },
            ["auto_stuck"] = new[] { "Could not finish automatically. Press the buttons on the Epic page yourself or skip the account.", "Не получилось автоматически. Нажмите кнопки на странице Epic сами или пропустите аккаунт.", "Не вдалося автоматично. Натисніть кнопки на сторінці Epic самі або пропустіть акаунт." },
            ["s_claim_mode"] = new[] { "How to claim", "Способ получения", "Спосіб отримання" },
            ["cm_manual"] = new[] { "Manual — by Epic's rules", "Вручную — по правилам Epic", "Вручну — за правилами Epic" },
            ["cm_auto"] = new[] { "Automatic — ban risk", "Автоматически — риск бана", "Автоматично — ризик бану" },
            ["cm_manual_note"] = new[] { "Manual: you press \"Get\" and \"Add to library\" on the Epic page; FreeDrop opens the page, notices success and moves to the next account. Automatic: FreeDrop presses them too.", "Вручную: «Получить» и «Добавить в библиотеку» на странице Epic нажимаете вы; FreeDrop открывает страницу, замечает успех и переходит к следующему аккаунту. Автоматически: FreeDrop нажимает и их.", "Вручну: «Отримати» і «Додати до бібліотеки» на сторінці Epic натискаєте ви; FreeDrop відкриває сторінку, помічає успіх і переходить до наступного акаунта. Автоматично: FreeDrop натискає і їх." },
            ["cm_confirm"] = new[] { "Turn on automatic claiming anyway?", "Всё равно включить автоматическое получение?", "Все одно увімкнути автоматичне отримання?" },
            ["s_auto_click"] = new[] { "Press \"Get\" and \"Add to library\" for me", "Нажимать «Получить» и «Добавить в библиотеку» за меня", "Натискати «Отримати» і «Додати до бібліотеки» за мене" },
            ["s_auto_warn"] = new[] { "Epic's rules (ToS §4) forbid bots; a violation may affect all your accounts (§14b). You turn this on at your own risk. Captchas are always yours.", "Правила Epic (ToS §4) запрещают ботов; за нарушение могут наказать все ваши аккаунты (§14b). Включаете на свой риск. Капчу всегда проходите вы.", "Правила Epic (ToS §4) забороняють ботів; за порушення можуть покарати всі ваші акаунти (§14b). Вмикаєте на свій ризик. Капчу завжди проходите ви." },
            ["unmark"] = new[] { "Remove the mark for this giveaway", "Снять отметку для этой раздачи", "Зняти позначку для цієї роздачі" },
            ["mark_next"] = new[] { "Mark received and continue", "Отметить полученной и дальше", "Позначити отриманою і далі" },
            ["next"] = new[] { "Next", "Дальше", "Далі" },
            ["skip"] = new[] { "Skip account", "Пропустить аккаунт", "Пропустити акаунт" },
            ["summary"] = new[] { "Summary", "Итог", "Підсумок" },
            ["sum_got"] = new[] { "Received · confirmed by the Epic page", "Получено · подтвердила страница Epic", "Отримано · підтвердила сторінка Epic" },
            ["sum_manual"] = new[] { "Marked received by you", "Отмечено вами", "Позначено вами" },
            ["sum_skip"] = new[] { "Skipped", "Пропущен", "Пропущено" },
            ["sum_login"] = new[] { "Skipped · sign-in needed", "Пропущен · нужен вход", "Пропущено · потрібен вхід" },
            ["close"] = new[] { "Close", "Закрыть", "Закрити" },
            ["ended"] = new[] { "The giveaway has ended.", "Раздача закончилась.", "Роздача закінчилася." },
            ["no_webview"] = new[] { "Microsoft Edge WebView2 Runtime is not installed. Giveaways are shown, but signing in and claiming need it. Open the official Microsoft download page?", "Не установлен компонент Microsoft Edge WebView2. Раздачи видны, но для входа и получения он нужен. Открыть официальную страницу загрузки Microsoft?", "Не встановлено компонент Microsoft Edge WebView2. Роздачі видно, але для входу й отримання він потрібен. Відкрити офіційну сторінку завантаження Microsoft?" },
            ["blocked_nav"] = new[] { "An unsafe (non-https) address was not opened.", "Небезопасный адрес (не https) не открыт.", "Небезпечну адресу (не https) не відкрито." },
            ["cert_err"] = new[] { "The page has a certificate error and was not opened.", "У страницы ошибка сертификата, она не открыта.", "Сторінка має помилку сертифіката, її не відкрито." },
            ["toast_title"] = new[] { "{0} — free", "{0} — бесплатно", "{0} — безкоштовно" },
            ["toast_left"] = new[] { "{0} left", "Осталось {0}", "Залишилось {0}" },
            ["toast_not"] = new[] { "Not received on {0} accounts", "Не получено на {0} аккаунтах", "Не отримано на {0} акаунтах" },
            ["toast_open"] = new[] { "Open", "Открыть", "Відкрити" },
            ["toast_later"] = new[] { "Later", "Позже", "Пізніше" },
            ["remind_title"] = new[] { "{0}: ends in {1}", "{0}: до конца {1}", "{0}: до кінця {1}" },
            ["collapse"] = new[] { "Collapse ›", "Свернуть ›", "Згорнути ›" },
            ["soon"] = new[] { "Soon", "Скоро", "Незабаром" },
            ["in_x"] = new[] { "in {0}", "через {0}", "через {0}" },
            ["u_d"] = new[] { "d", "дн", "дн" },
            ["u_h"] = new[] { "h", "ч", "год" },
            ["u_m"] = new[] { "min", "мин", "хв" },
            ["today"] = new[] { "today, {0}", "сегодня, {0}", "сьогодні, {0}" },
            ["yesterday"] = new[] { "yesterday, {0}", "вчера, {0}", "вчора, {0}" },
            ["c_general"] = new[] { "General", "Общие", "Загальні" },
            ["c_offers"] = new[] { "Giveaways", "Раздачи", "Роздачі" },
            ["c_notify"] = new[] { "Notifications", "Уведомления", "Сповіщення" },
            ["c_widgets"] = new[] { "Widgets", "Виджеты", "Віджети" },
            ["c_data"] = new[] { "Data and security", "Данные и безопасность", "Дані та безпека" },
            ["c_updates"] = new[] { "Updates", "Обновления", "Оновлення" },
            ["s_autostart"] = new[] { "Start with Windows", "Запуск с Windows", "Запуск з Windows" },
            ["s_lang"] = new[] { "Language", "Язык", "Мова" },
            ["s_auto"] = new[] { "Auto", "Авто", "Авто" },
            ["s_every"] = new[] { "Check every", "Проверять каждые", "Перевіряти кожні" },
            ["s_atchange"] = new[] { "Also right after a giveaway changes", "Ещё сразу после смены раздачи", "Ще одразу після зміни роздачі" },
            ["s_dlc"] = new[] { "Show add-ons (DLC)", "Показывать дополнения (DLC)", "Показувати доповнення (DLC)" },
            ["s_region"] = new[] { "Store region: Windows region (changes only the giveaway list)", "Регион витрины: регион Windows (меняет только список раздач)", "Регіон вітрини: регіон Windows (змінює лише список роздач)" },
            ["s_new"] = new[] { "Notify about new giveaways", "Уведомлять о новой раздаче", "Сповіщати про нову роздачу" },
            ["s_remind"] = new[] { "Remind before the end if not received", "Напомнить до конца, если не получено", "Нагадати до кінця, якщо не отримано" },
            ["s_none"] = new[] { "No", "Нет", "Ні" },
            ["s_games"] = new[] { "Quiet during full-screen games", "Не беспокоить в полноэкранных играх", "Не турбувати в повноекранних іграх" },
            ["s_panel"] = new[] { "Side panel", "Боковая панель", "Бічна панель" },
            ["s_panel_mode"] = new[] { "Show the side panel", "Показывать боковую панель", "Показувати бічну панель" },
            ["pm_need"] = new[] { "When there is something to claim", "Когда есть что забрать", "Коли є що забрати" },
            ["pm_always"] = new[] { "Always", "Всегда", "Завжди" },
            ["pm_never"] = new[] { "Never", "Никогда", "Ніколи" },
            ["pm_hint"] = new[] { "By default the panel appears only while a giveaway is not claimed on all accounts, and hides itself after that.", "По умолчанию панель появляется, только пока раздача не забрана на всех аккаунтах, и сама прячется после этого.", "За замовчуванням панель з'являється, лише поки роздачу не забрано на всіх акаунтах, і сама ховається після цього." },
            ["s_screen"] = new[] { "Monitor", "Монитор", "Монітор" },
            ["scr_main"] = new[] { "Main", "Основной", "Основний" },
            ["scr_n"] = new[] { "Screen {0}", "Экран {0}", "Екран {0}" },
            ["hide_new"] = new[] { "Hide until a new giveaway", "Скрыть до новой раздачи", "Сховати до нової роздачі" },
            ["s_side"] = new[] { "Side", "Сторона", "Сторона" },
            ["s_left"] = new[] { "Left", "Слева", "Ліворуч" },
            ["s_right"] = new[] { "Right", "Справа", "Праворуч" },
            ["s_collapsed"] = new[] { "Start collapsed", "Свёрнутой при запуске", "Згорнутою під час запуску" },
            ["s_v11"] = new[] { "Desktop card and taskbar line — in version 1.1", "Карточка на рабочем столе и строка на панели задач — в версии 1.1", "Картка на робочому столі та рядок на панелі завдань — у версії 1.1" },
            ["s_folder"] = new[] { "Data folder", "Папка данных", "Тека даних" },
            ["s_open"] = new[] { "Open", "Открыть", "Відкрити" },
            ["s_wipe"] = new[] { "Erase all data and sign out of all accounts", "Удалить все данные и выйти из всех аккаунтов", "Видалити всі дані й вийти з усіх акаунтів" },
            ["s_wipe_btn"] = new[] { "Erase", "Удалить", "Видалити" },
            ["wipe_q"] = new[] { "Erase all FreeDrop data on this PC: accounts, sessions, received marks, settings? Your Epic accounts are not affected.", "Стереть все данные FreeDrop на этом ПК: аккаунты, сессии, отметки, настройки? Сами аккаунты Epic не затрагиваются.", "Стерти всі дані FreeDrop на цьому ПК: акаунти, сесії, позначки, налаштування? Самі акаунти Epic не зачіпаються." },
            ["s_upd_auto"] = new[] { "Check for updates automatically", "Проверять обновления автоматически", "Перевіряти оновлення автоматично" },
            ["s_upd_sig"] = new[] { "Every update is checked: author signature and SHA-256", "Каждое обновление проверяется: подпись автора и SHA-256", "Кожне оновлення перевіряється: підпис автора і SHA-256" },
            ["upd_check"] = new[] { "Check now", "Проверить сейчас", "Перевірити зараз" },
            ["upd_latest"] = new[] { "latest version", "последняя версия", "остання версія" },
            ["upd_fail"] = new[] { "no connection to GitHub", "нет связи с GitHub", "немає зв'язку з GitHub" },
            ["upd_bad"] = new[] { "The update failed verification and was not installed. Your version keeps working.", "Обновление не прошло проверку и не установлено. Ваша версия работает дальше.", "Оновлення не пройшло перевірку і не встановлене. Ваша версія працює далі." },
            ["upd_check_link"] = new[] { "check for updates", "проверить обновления", "перевірити оновлення" },
            ["upd_banner"] = new[] { "FreeDrop {0} is out — update to keep claiming working when Epic changes its site.", "Вышла версия FreeDrop {0} — обновите: в новых версиях исправления под изменения сайта Epic.", "Вийшла версія FreeDrop {0} — оновіть: у нових версіях виправлення під зміни сайту Epic." },
            ["stuck_upd"] = new[] { "Could not finish automatically — Epic may have changed its page. FreeDrop {0} is out: update it (footer → Update).", "Не получилось автоматически — возможно, Epic изменил страницу. Вышла версия FreeDrop {0}: обновите (внизу окна → «Обновить»).", "Не вдалося автоматично — можливо, Epic змінив сторінку. Вийшла версія FreeDrop {0}: оновіть (унизу вікна → «Оновити»)." },
            ["report_bug"] = new[] { "If it keeps happening, report it on GitHub (Issues).", "Если повторяется — сообщите на GitHub (Issues).", "Якщо повторюється — повідомте на GitHub (Issues)." },
            ["upd_install"] = new[] { "Update to {0}", "Обновить до {0}", "Оновити до {0}" },
            ["upd_loading"] = new[] { "Downloading {0}…", "Скачиваю {0}…", "Завантажую {0}…" },
            ["about_line"] = new[] { "FreeDrop {0} · author kinogrant · MIT license", "FreeDrop {0} · автор kinogrant · лицензия MIT", "FreeDrop {0} · автор kinogrant · ліцензія MIT" },
            ["setup_title"] = new[] { "FreeDrop setup", "Установка FreeDrop", "Встановлення FreeDrop" },
            ["w1"] = new[] { "What it is", "Что это", "Що це" },
            ["w2"] = new[] { "How to show", "Как показывать", "Як показувати" },
            ["w3"] = new[] { "Accounts", "Аккаунты", "Акаунти" },
            ["does"] = new[] { "Does", "Делает", "Робить" },
            ["doesnt"] = new[] { "Does not", "Не делает", "Не робить" },
            ["does_1"] = new[] { "Reads Epic's public giveaway list", "Смотрит открытый список раздач Epic", "Дивиться відкритий список роздач Epic" },
            ["does_2"] = new[] { "Shows a notification and a side panel", "Показывает уведомление и боковую панель", "Показує сповіщення і бічну панель" },
            ["does_3"] = new[] { "Opens the checkout page in an Epic window", "Открывает страницу оформления в окне Epic", "Відкриває сторінку оформлення у вікні Epic" },
            ["dont_1"] = new[] { "Does not ask for or store passwords", "Не запрашивает и не хранит пароль", "Не запитує і не зберігає пароль" },
            ["dont_2"] = new[] { "Does not click on Epic pages or solve captchas", "Не нажимает кнопки на сайте Epic, не решает капчу", "Не натискає кнопки на сайті Epic, не розв'язує капчу" },
            ["dont_3"] = new[] { "Sends nothing: there are no servers of ours", "Не отправляет данные: своих серверов нет", "Не надсилає дані: власних серверів немає" },
            ["w_notif"] = new[] { "Windows notifications", "Уведомления Windows", "Сповіщення Windows" },
            ["w_webview"] = new[] { "WebView2 component (sign-in and checkout window)", "Компонент WebView2 (окно входа и оформления)", "Компонент WebView2 (вікно входу й оформлення)" },
            ["w_acc_hint"] = new[] { "Add accounts after setup on the Accounts tab. Giveaways work without accounts.", "Аккаунты добавите после установки, на вкладке «Аккаунты». Раздачи видны и без аккаунтов.", "Акаунти додасте після встановлення, на вкладці «Акаунти». Роздачі видно і без акаунтів." },
            ["back"] = new[] { "Back", "Назад", "Назад" },
            ["further"] = new[] { "Next", "Далее", "Далі" },
            ["install"] = new[] { "Install", "Установить", "Встановити" },
            ["uninstall_q"] = new[] { "Remove FreeDrop from this PC? Accounts, sessions and settings on this PC are erased too.", "Удалить FreeDrop с этого ПК? Аккаунты, сессии и настройки на этом ПК тоже будут стёрты.", "Видалити FreeDrop з цього ПК? Акаунти, сесії та налаштування на цьому ПК теж буде стерто." },
            ["uninstalled"] = new[] { "FreeDrop has been removed.", "FreeDrop удалён.", "FreeDrop видалено." },
            ["m_open"] = new[] { "Open", "Открыть", "Відкрити" },
            ["m_exit"] = new[] { "Exit", "Выход", "Вихід" },
            ["log_got"] = new[] { "{0} — received on {1} of {2}", "{0} — получено на {1} из {2}", "{0} — отримано на {1} з {2}" },
            ["log_check"] = new[] { "Giveaway check — {0} active", "Проверка раздач — активных: {0}", "Перевірка роздач — активних: {0}" },
            ["log_fail"] = new[] { "Giveaway check — no connection", "Проверка раздач — нет связи", "Перевірка роздач — немає зв'язку" },
            ["log_login"] = new[] { "{0} — sign-in needed", "{0} — нужен повторный вход", "{0} — потрібен повторний вхід" },
        };

        public static string S(string key, params object[] a)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            string s = v[Lang == "ru" ? 1 : Lang == "uk" ? 2 : 0];
            return a.Length > 0 ? string.Format(s, a) : s;
        }

        public static string Detect()
        {
            string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return c == "ru" || c == "uk" ? c : "en";
        }

        public static void Apply(Settings s) { Lang = s.Lang == "auto" ? Detect() : s.Lang; }

        public static CultureInfo Culture { get { return new CultureInfo(Lang == "ru" ? "ru-RU" : Lang == "uk" ? "uk-UA" : "en-US"); } }

        // "1 d 3 h" / "1 h 38 min" / "12 min": computed from UTC deadlines, so it stays right after sleep
        public static string Span(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            if (t.TotalDays >= 1) return (int)t.TotalDays + " " + S("u_d") + (t.Hours > 0 ? " " + t.Hours + " " + S("u_h") : "");
            if (t.TotalHours >= 1) return (int)t.TotalHours + " " + S("u_h") + " " + t.Minutes + " " + S("u_m");
            return Math.Max(1, (int)Math.Ceiling(t.TotalMinutes)) + " " + S("u_m");
        }

        public static string When(DateTime utc) { return utc.ToLocalTime().ToString("d MMM, HH:mm", Culture); }

        public static string Ago(DateTime local)
        {
            if (local.Date == DateTime.Today) return S("today", local.ToString("HH:mm"));
            if (local.Date == DateTime.Today.AddDays(-1)) return S("yesterday", local.ToString("HH:mm"));
            return local.ToString("d MMM, HH:mm", Culture);
        }
    }
}
