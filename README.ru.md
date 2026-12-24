<p align="center"><img src="docs/banner.png" alt="FreeDrop"></p>

<h1 align="center">FreeDrop</h1>

<p align="center"><b>Бесплатные игры Epic Games Store на всех ваших аккаунтах в один клик.</b><br>Бесплатная программа для Windows 10/11 с открытым кодом. Следит за еженедельными и праздничными раздачами Epic, присылает уведомление и забирает игру на каждом вашем аккаунте по очереди — без выхода и повторного входа. Пароли остаются на сайте Epic; своих серверов и телеметрии нет.</p>

<p align="center"><a href="https://github.com/kinogrant/FreeDrop/releases/latest/download/FreeDrop.exe"><b>⬇ Скачать FreeDrop.exe</b></a> · <a href="https://sudorgin.net/ru/catalog/freedrop/">Страница программы</a> · <a href="https://sudorgin.net/ru/catalog/freedrop/#reviews">Оставить отзыв</a> · <a href="README.md">English</a> · <a href="README.uk.md">Українська</a></p>

<p align="center">
  <a href="https://github.com/kinogrant/FreeDrop/releases/latest"><img src="https://img.shields.io/github/v/release/kinogrant/FreeDrop?label=release" alt="Release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-2fc477" alt="Windows 10/11">
  <img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT">
  <img src="https://img.shields.io/badge/telemetry-none-2fc477" alt="No telemetry">
  <img src="https://img.shields.io/badge/lang-EN%20%7C%20RU%20%7C%20UA-lightgrey" alt="EN RU UA">
</p>

## Возможности

- **Несколько аккаунтов — одна кнопка.** У каждого аккаунта свой профиль браузера: вошли один раз, больше не переключаетесь.
- **Уведомление Windows** с обложкой, временем до конца и числом аккаунтов, где игры ещё нет; **боковая панель** у края экрана — только пока есть что забрать.
- **Два способа получения** (Настройки → Раздачи): *Вручную — по правилам Epic* (по умолчанию): «Получить» и «Добавить в библиотеку» нажимаете вы, FreeDrop замечает успех и переходит к следующему аккаунту. *Автоматически — риск бана*:  FreeDrop может сам нажать «Получить» и «Добавить в библиотеку» на странице Epic. По умолчанию выключено, см. предупреждение ниже. Капчу всегда проходите вы.
- **Статусы по аккаунтам**: получено, отмечено вами, не получено, нужен вход.
- **Лёгкая**: около 60 МБ памяти и около 0 % процессора в трее; браузер работает только в окне входа или получения. Не мешает в полноэкранных играх.
- **Проверенные обновления** с GitHub: подписанный манифест (RSA-SHA256) + SHA-256 + запрет отката.
- Русский, украинский, английский. Ставится без прав администратора, удаляется через «Параметры → Приложения».

<p align="center"><img src="docs/ru/main.png" width="820" alt="FreeDrop"></p>

## Безопасность и приватность

- Вход — **на сайте Epic Games** в окне Microsoft Edge WebView2. FreeDrop не запрашивает, не считывает и не сохраняет пароль; сохранение паролей и автозаполнение выключены.
- Сессии хранятся только на вашем ПК в `%LOCALAPPDATA%\FreeDrop`, их шифрует Edge ключом вашей учётной записи Windows. Другие пользователи ПК их не прочитают; вирус, запущенный от вашего имени, — сможет, как и в любом браузере.
- Свои скрипты FreeDrop запускает только на страницах магазина Epic, никогда на страницах входа. В его окнах открываются только https-страницы.
- Сеть: открытый список раздач Epic, страницы Epic, GitHub для обновлений. Больше ничего: ни наших аккаунтов, ни аналитики.
- Exe пока без цифровой подписи, поэтому SmartScreen может предупредить. Исходный код — здесь; у каждого релиза указан SHA-256.

## ⚠️ Правила Epic — прочитайте

По условиям Epic каждый аккаунт должен быть вашим (§2), боты, автоматизирующие использование, запрещены (§4), а за нарушение Epic может принять меры ко всем аккаунтам одного человека (§14b). С выключенным автонажатием кнопки Epic нажимаете вы, FreeDrop только открывает нужную страницу. Включаете автонажатие — на свой риск. FreeDrop не связан с Epic Games.

## Как пользоваться

1. Скачайте и запустите FreeDrop.exe, выберите, что показывать, нажмите «Установить».
2. Аккаунты → Добавить аккаунт → войдите на сайте Epic (один раз на аккаунт).
3. Когда начнётся раздача, нажмите **Начать получение** в уведомлении или в программе.

## Вопросы

**Двухфакторная защита и вход через Google/Apple?** Да — это обычная страница входа Epic со всеми её окнами.

**Капча?** Если Epic её покажет, пройдите; FreeDrop подождёт.

**Игры-сюрпризы?** Да: в праздничных раздачах открывается страница игры вместо оформления.

**Заберёт ночью сам?** Нет. FreeDrop забирает только после вашего нажатия.

## Сборка из исходников

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
dist\FreeDrop.exe --selftest tests\fixtures\free-games-2026-12-20.json
```

`lib\` — Microsoft WebView2 SDK 1.0.4370.26 (NuGet, Microsoft-signed, checked by build.ps1). `--portable` runs without installing; `--install --silent` / `--uninstall --silent` for scripts and package managers.

## Автор

Автор FreeDrop — **Валерий Судоргин**. [Страница программы](https://sudorgin.net/ru/catalog/freedrop/), [оставить отзыв](https://sudorgin.net/ru/catalog/freedrop/#reviews), [другие программы и плагины](https://sudorgin.net/ru/catalog/), [Telegram](https://t.me/kinogrant).

## Лицензия

MIT © 2026 kinogrant
