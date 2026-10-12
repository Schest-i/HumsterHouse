# Хомякокалипсис

Лабораторный мини-проект на .NET MAUI с локальной SQLite и MVVM.

## Структура

```text
Lab4.MAUI.SQLite/
├── Configuration/         # Параметры игры: GameRules
├── Data/                  # SQLite: AppDatabase и DatabaseSettings
├── Models/                # Хомяки, беременности, события и состояние игры
├── Services/              # Симуляция, генетика и сражения
│   ├── Names/             # Выбор имени по полу и чтение каталога
│   └── Time/              # Часы игры и интерфейс для подмены времени
├── ViewModels/            # Состояние экранов, команды и строки списков
├── Views/                 # Экраны и общие элементы интерфейса
├── Resources/             # Имена, изображения, шрифты и стили
├── Platforms/             # Код платформ MAUI
├── App.xaml               # Ресурсы приложения
├── AppShell.xaml          # Навигация
└── MauiProgram.cs         # Настройка приложения и регистрация зависимостей
```

`Views` отображают данные и привязывают команды к `ViewModels`. ViewModel вызывают
`GameEngine`, который обрабатывает прошедшее время и выполняет действия через
`AppDatabase` в одной транзакции. Генетика и сражения вынесены в отдельные сервисы.

Параметры размножения и ухода находятся в `Configuration/GameRules.cs`.
Путь и флаги SQLite находятся в `Data/DatabaseSettings.cs`; база сохраняется в
каталоге данных приложения. Имена находятся в `Resources/Data/HamsterNames.json`.

## Сборка

Команда выполняется из корня репозитория:

```powershell
dotnet build Lab4.MAUI.SQLite/Lab4.MAUI.SQLite.csproj -f net10.0-windows10.0.19041.0
```

Для сборки приложения нужен workload MAUI.
