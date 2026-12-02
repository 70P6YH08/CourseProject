# Web chat — CSS themes

## Подключение

Подключите базовые стили и один файл темы:

```html
<link rel="stylesheet" href="styles/base.css">
<link rel="stylesheet" href="styles/themes/theme-retro-car.css">
<body class="app theme--retro-car">
  ...
</body>
```

Для смены темы замените оба совпадающих значения `retro-car` на:
`y2k`, `urban`, `lunar`, `brutal-cat`, `panelki` или `retro-bus`.
Подключать одновременно несколько файлов тем не нужно.

## Файлы

- `base.css` — общие компоненты, адаптивность и БЭМ-классы.
- `themes/*.css` — только значения CSS custom properties для конкретной темы.

## Принципы

- Компоненты используют семантические переменные (`--color-bg`, `--color-accent` и т. п.).
- Логотип `.brand-mark` фиксирует фирменные цвета через `--brand-logo-front` и `--brand-logo-back`, поэтому не меняется между темами.
- Фоновые круги авторизации используют `--auth-orb-primary` и `--auth-orb-secondary`, поэтому меняются с темой.
- Имена блоков и элементов оформлены по БЭМ: `.chat-header__name`, `.auth-card__title`, `.settings-panel__section-title`; модификаторы — например `.message--outgoing`.
- Если в проекте уже есть собственные HTML-классы, сопоставьте их с классами из `base.css` либо переименуйте разметку. CSS не может автоматически определить назначение произвольного элемента.

## Основные блоки БЭМ

`app`, `button`, `icon-button`, `form-field`, `auth-page`, `auth-card`, `brand-mark`,
`code-card`, `chat-layout`, `chat-sidebar`, `chat-list-item`, `chat-main`, `chat-header`,
`message-list`, `message`, `message-composer`, `user-menu`, `profile-view`,
`profile-details`, `settings-page`, `settings-layout`, `settings-nav`, `settings-panel`,
`settings-row`, `theme-picker`, `toggle`, `divider`.
