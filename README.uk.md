<p align="center"><img src="docs/banner.png" alt="FreeDrop"></p>

<h1 align="center">FreeDrop</h1>

<p align="center"><b>Безкоштовні ігри Epic Games Store на всіх ваших акаунтах в один клік.</b><br>Безкоштовна програма для Windows 10/11 з відкритим кодом. Стежить за щотижневими та святковими роздачами Epic, надсилає сповіщення і забирає гру на кожному вашому акаунті по черзі — без виходу й повторного входу. Паролі залишаються на сайті Epic; власних серверів і телеметрії немає.</p>

<p align="center"><a href="https://github.com/kinogrant/FreeDrop/releases/latest/download/FreeDrop.exe"><b>⬇ Завантажити FreeDrop.exe</b></a> · <a href="https://sudorgin.net/uk/catalog/freedrop/">Сторінка програми</a> · <a href="https://sudorgin.net/uk/catalog/freedrop/#reviews">Залишити відгук</a> · <a href="README.md">English</a> · <a href="README.ru.md">Русский</a></p>

<p align="center">
  <a href="https://github.com/kinogrant/FreeDrop/releases/latest"><img src="https://img.shields.io/github/v/release/kinogrant/FreeDrop?label=release" alt="Release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-2fc477" alt="Windows 10/11">
  <img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT">
  <img src="https://img.shields.io/badge/telemetry-none-2fc477" alt="No telemetry">
  <img src="https://img.shields.io/badge/lang-EN%20%7C%20RU%20%7C%20UA-lightgrey" alt="EN RU UA">
</p>

## Можливості

- **Кілька акаунтів — одна кнопка.** Кожен акаунт має свій профіль браузера: увійшли один раз — більше не перемикаєтеся.
- **Сповіщення Windows** з обкладинкою, часом до кінця і кількістю акаунтів без гри; **бічна панель** біля краю екрана — лише поки є що забрати.
- **Два способи отримання** (Налаштування → Роздачі): *Вручну — за правилами Epic* (за замовчуванням): «Отримати» і «Додати до бібліотеки» натискаєте ви, FreeDrop помічає успіх і переходить до наступного акаунта. *Автоматично — ризик бану*:  FreeDrop може сам натиснути «Отримати» і «Додати до бібліотеки» на сторінці Epic. За замовчуванням вимкнено, див. попередження нижче. Капчу завжди проходите ви.
- **Статуси по акаунтах**: отримано, позначено вами, не отримано, потрібен вхід.
- **Легка**: близько 60 МБ пам'яті та близько 0 % процесора в треї; браузер працює лише у вікні входу чи отримання. Не заважає в повноекранних іграх.
- **Перевірені оновлення** з GitHub: підписаний маніфест (RSA-SHA256) + SHA-256 + заборона відкату.
- Українська, російська, англійська. Встановлюється без прав адміністратора, видаляється через «Параметри → Програми».

<p align="center"><img src="docs/uk/main.png" width="820" alt="FreeDrop"></p>

## Безпека і приватність

- Вхід — **на сайті Epic Games** у вікні Microsoft Edge WebView2. FreeDrop не запитує, не зчитує і не зберігає пароль; збереження паролів і автозаповнення вимкнено.
- Сесії зберігаються лише на вашому ПК у `%LOCALAPPDATA%\FreeDrop`, їх шифрує Edge ключем вашого облікового запису Windows. Інші користувачі ПК їх не прочитають; вірус, запущений від вашого імені, — зможе, як і в будь-якому браузері.
- Свої скрипти FreeDrop запускає лише на сторінках магазину Epic, ніколи на сторінках входу. У його вікнах відкриваються лише https-сторінки.
- Мережа: відкритий список роздач Epic, сторінки Epic, GitHub для оновлень. Більше нічого: ні наших акаунтів, ні аналітики.
- Exe поки без цифрового підпису, тому SmartScreen може попередити. Вихідний код — тут; у кожного релізу вказано SHA-256.

## ⚠️ Правила Epic — прочитайте

За умовами Epic кожен акаунт має бути вашим (§2), боти, що автоматизують використання, заборонені (§4), а за порушення Epic може вжити заходів до всіх акаунтів однієї людини (§14b). З вимкненим автонатисканням кнопки Epic натискаєте ви, FreeDrop лише відкриває потрібну сторінку. Вмикаєте автонатискання — на свій ризик. FreeDrop не пов'язаний з Epic Games.

## Як користуватися

1. Завантажте й запустіть FreeDrop.exe, оберіть, що показувати, натисніть «Встановити».
2. Акаунти → Додати акаунт → увійдіть на сайті Epic (один раз на акаунт).
3. Коли почнеться роздача, натисніть **Почати отримання** у сповіщенні чи в програмі.

## Питання

**Двофакторний захист і вхід через Google/Apple?** Так — це звичайна сторінка входу Epic з усіма її вікнами.

**Капча?** Якщо Epic її покаже, пройдіть; FreeDrop зачекає.

**Ігри-сюрпризи?** Так: у святкових роздачах відкривається сторінка гри замість оформлення.

**Забере вночі сам?** Ні. FreeDrop забирає лише після вашого натискання.

## Збірка з вихідного коду

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
dist\FreeDrop.exe --selftest tests\fixtures\free-games-2026-12-20.json
```

`lib\` — Microsoft WebView2 SDK 1.0.4370.26 (NuGet, Microsoft-signed, checked by build.ps1). `--portable` runs without installing; `--install --silent` / `--uninstall --silent` for scripts and package managers.

## Автор

Автор FreeDrop — **Валерій Судоргін**. [Сторінка програми](https://sudorgin.net/uk/catalog/freedrop/), [залишити відгук](https://sudorgin.net/uk/catalog/freedrop/#reviews), [інші програми та плагіни](https://sudorgin.net/uk/catalog/), [Telegram](https://t.me/kinogrant).

## Ліцензія

MIT © 2026 kinogrant
