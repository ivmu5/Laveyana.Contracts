# Laveyana.Contracts

[English](README.md) | Русский

Типизированные контракты межпрограммных операций экосистемы Laveyana, независимые от транспорта. .NET 10, MIT, без сторонних пакетов.

## Состояние

Кандидат первой волны. Семь типизированных описаний, а не семь готовых IPC-обработчиков. Остальные операции вынесены в отдельный план. Библиотека не реализует транспорт, аутентификацию, авторизацию, реестр обработчиков или продуктовые интеграции.

## Быстрый старт

```csharp
using Laveyana.Contracts;

var operation = KnownCommands.LavPulse.SetVolume;
byte[] payload = ContractJson.WriteRequest(operation, new SetVolumeRequest(0.75));
SetVolumeRequest request = ContractJson.ReadRequest(operation, payload);

var catalog = OperationCatalog.Known;
bool found = catalog.TryGet(operation.Key, operation.Kind, out var descriptor);
bool validTarget = operation.AcceptsTarget("com.laveyana.lavpulse");
```

Пример проверяет DTO локально, но не изменяет громкость. Перед рекламированием SetVolume нужно согласовать, относится ли громкость к мастеру или деке.

## Возможности

- Версионированные ключи и типизированные Command/Query/Event/Stream.
- Неизменяемый каталог и отдельные пользовательские контракты.
- Метаданные для интерфейсов и типизированная валидация.
- Ограниченная сериализация UTF-8 JSON и тестовые эталоны wire-формата.
- Точное пересечение возможностей без автоматического выбора другой версии.

Подробности: [API и wire-формат](docs/API/Contracts.md), [интеграционный HANDOFF](docs/integration/HANDOFF.md).

## Сборка

Требуется SDK .NET 10. CI Windows/Linux собирает проект, запускает консольные проверки без сторонних пакетов и формирует артефакты NuGet без публикации.

```sh
dotnet restore Laveyana.Contracts.slnx
dotnet build Laveyana.Contracts.slnx -c Release --no-restore
dotnet run --project tests/Laveyana.Contracts.Checks -c Release --no-build
dotnet pack src/Laveyana.Contracts -c Release --no-build -o artifacts/packages
```

## Лицензия

[MIT](LICENSE). Относится к библиотеке, а не конечным приложениям.
