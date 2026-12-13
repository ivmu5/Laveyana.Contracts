# Laveyana.Contracts

[English](README.md) | Русский

Типизированные контракты межпрограммных операций, независимые от транспорта.

## Состояние

Начальная заготовка. Не готова к промышленному использованию. Не требует MAUI, сетевых сервисов или других пакетов Laveyana. Межбиблиотечные зависимости будут добавлены после согласования API. Сборка и выполнение проверок пока не подтверждены.

Версионированные ключи операций, виды операций и обобщённые дескрипторы запроса и ответа. Ping и SetVolume — примеры проектируемых контрактов, а не подтверждение реализации в приложениях.

## Сборка и проверки

Требуется SDK .NET 10. Проверки — консольный проект без сторонних пакетов; ненулевой код завершения означает ошибку. GitHub Actions собирает проект на Windows и Linux, запускает проверки и сохраняет NuGet-пакеты как артефакты. Публикация на NuGet.org не включена.

```sh
dotnet restore Laveyana.Contracts.slnx
dotnet build Laveyana.Contracts.slnx -c Release --no-restore
dotnet run --project tests/Laveyana.Contracts.Checks -c Release --no-build
dotnet pack src/Laveyana.Contracts -c Release --no-build -o artifacts/packages
```

## Пример API

```csharp
using Laveyana.Contracts;

var command = KnownCommands.LavPulse.SetVolume;
var request = new SetVolumeRequest(0.75);
Console.WriteLine(command.Key);
```

## Структура

```text
src/Laveyana.Contracts/
tests/Laveyana.Contracts.Checks/
.github/workflows/verify.yml
Directory.Build.props
Laveyana.Contracts.slnx
```

## Дальнейшее развитие

Согласовать постоянные идентификаторы, форматы сообщений, валидацию и совместимость. Добавить типизированные запросы, события и потоки, а также контракт согласования возможностей. Подключить идентификаторы Registry после согласованной публикации пакетов.

## Лицензия

[MIT](LICENSE). Лицензия относится к этой библиотеке, а не к конечным приложениям.
