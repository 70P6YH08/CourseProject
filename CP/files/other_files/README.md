# Реплика

Веб-чат на Blazor Server и .NET 10. Для работы нужны MySQL и SMTP с TLS. Общие настройки доступны на экране входа по кнопке ⚙. В чате настройки, профиль и создание группы находятся в меню ☰.

## Запуск

Из каталога решения укажите строку подключения и параметры почты через user-secrets или переменные окружения. Параметры SMTP в `appsettings.json` рассчитаны на STARTTLS, порт 587. Для почтового провайдера может понадобиться пароль приложения.

```sh
dotnet user-secrets --project ReplicaWebApp set ConnectionStrings:ReplicaDBConnectionString "Server=localhost;Database=replica_db;User=replica;Password=<пароль>"
dotnet user-secrets --project ReplicaWebApp set SMTP:SenderAddress "<почтовый адрес>"
dotnet user-secrets --project ReplicaWebApp set SMTP:Password "<пароль SMTP>"
```

Для новой базы следующая команда создаёт таблицы и справочники типов чата и ролей. Существующую схему из проекта можно использовать сразу.

```sh
dotnet run --project ReplicaWebApp -- --init-db
dotnet run --project ReplicaWebApp --launch-profile https
```

Адрес профиля HTTPS — `https://localhost:7160`. Для разработки можно доверить локальный сертификат командой `dotnet dev-certs https --trust`. Для публикации сохраните ключи ASP.NET Core Data Protection в постоянном хранилище с доступом только для приложения. Серверные сессии входа, почтовые коды и уведомления о новых сообщениях обслуживает один экземпляр приложения.

## Резервное копирование

Скрипту `ops/Backup-Replica.ps1` нужны PowerShell, клиент `mysqldump` и файл настроек MySQL с секцией `[client]` и полями `host`, `user`, `password`. Ограничьте доступ к файлу и каталогу копий системной учётной записью резервного копирования. Храните копии отдельно от сервера БД.

Пример ежедневного задания в планировщике Windows. Укажите абсолютные пути к проекту, конфигурации и целевому каталогу.

```powershell
$action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument '-NoProfile -File "C:\Replica\ops\Backup-Replica.ps1" -ClientConfig "C:\Private\backup.cnf" -Directory "D:\Backups\Replica"'
Register-ScheduledTask -TaskName 'Replica Database Backup' -Action $action -Trigger (New-ScheduledTaskTrigger -Daily -At 3am)
```

Скрипт сохраняет таблицы и данные в SQL-файл через `--single-transaction` и `--hex-blob` для двоичных GUID. Для проверки восстановления на отдельном экземпляре MySQL откройте клиент `mysql` и выполните `source /путь/к/копии.sql`. Дамп содержит имя исходной базы.

