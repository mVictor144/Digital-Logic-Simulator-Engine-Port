# Digital Logic Sim — порт на .NET + Raylib (без Unity)

Статус: **код написан, но ещё ни разу не компилировался.** При первой сборке ожидаются мелкие правки (см. «Риски»).

Оригинал: https://github.com/SebLague/Digital-Logic-Sim (Unity). Исходная папка не менялась.

## Как собрать (когда будете готовы)

Нужен только .NET 8 SDK.

```
cd DLS.PC
dotnet build -c Release
dotnet run -c Release
```

## Что здесь что

| Папка / файл | Что это |
|---|---|
| `src/` | Игровой код из `Assets/Scripts` оригинала (≈100 файлов, ≈19 000 строк): симуляция, чипы, сохранения, редактор, все меню и UI-библиотека SebVis. Перенесён как есть, кроме файлов ниже |
| `platform/UnityShim/` | Свои реализации нужных типов `UnityEngine` (`Vector2`, `Color`, `Mathf`, `Input`, `KeyCode`, `Time`, `Screen`, `Camera`, …). Благодаря им код в `src/` компилируется без правок |
| `platform/Rendering/` | Новая отрисовка на Raylib: фигуры (`ShapeRenderer`), буквы (`GlyphRasterizer` + `GlyphRenderer`), перевод координат |
| `platform/Audio/` | Звук: замена `AudioUnity` |
| `Program.cs` | Точка входа: окно, главный цикл (замена `UnityMain`) |
| `assets/` | Шрифты (`.ttf`) и иконка |
| `unity_shaders_reference/` | Оригинальные шейдеры — только для справки, в сборку не входят |

## Что изменено в перенесённых файлах (`src/`)

- `Seb/SebVis/DrawManager.cs` — переписан: вместо `CommandBuffer` и камер Unity слои рисуются вызовом `Draw.RenderFrame()` в конце кадра. Шрифты читаются из `assets/fonts`.
- `Seb/SebVis/Internal/SebText/Renderer/TextRenderer.cs` — разметка текста оригинальная, финальная отрисовка заменена (буквы — текстуры из `GlyphRasterizer`).
- `Seb/SebVis/Internal/ShapeTypes/ShapeData.cs` — третья вершина треугольника хранится точно (раньше упаковывалась в half-float для шейдера).
- Удалены: `ComputeHelper`, `InstancedDrawer`, генераторы мешей, `UnityMain`, `AudioUnity`.

## Что отличается от оригинала

- Сглаживание: MSAA 4x вместо сглаживания в шейдере. Тонкие линии могут выглядеть чуть иначе.
- Текст: буквы растеризуются на CPU из тех же контуров шрифта и кэшируются. Выглядит близко, но не пиксель-в-пиксель.
- Сохранения: путь тот же, что у оригинальной сборки (`%USERPROFILE%\AppData\LocalLow\SebastianLague\Digital-Logic-Sim`), поэтому проекты совместимы в обе стороны.
- Не перенесено: всё, что было только в редакторе Unity (отладочные поля `UnityMain`, тестовые сцены, `_Dev`).

## Риски при первой сборке

1. **Имена в Raylib-cs.** Код писался под Raylib-cs 7.0.x (имена в PascalCase: `Color.White`, `ConfigFlags.Msaa4xHint`, `KeyboardKey.Kp0`, …). Если у пакета другая версия, часть имён придётся поправить.
2. **Сигнатуры с указателями** (`UpdateAudioStream`, `LoadTextureFromImage` с `Image.Data`) — в разных версиях могут слегка отличаться.
3. **Порядок вершин треугольников** для `DrawTriangle` выбирается автоматически, но если фигуры не видны — проверьте именно это (`ShapeRenderer.Tri`).
4. **Не проверено визуально:** положение текста, маски (обрезка прокручиваемых списков), палитра цвета.
