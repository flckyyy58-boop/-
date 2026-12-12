# Dynamic Island (Android C#) — Готовый комплект для GitHub

Внутри лежит готовая структура для загрузки в корень репозитория GitHub, включая workflow **GitHub Actions** (`.github/workflows/build-apk.yml`), который сам соберёт `.apk` в облаке.

## Как загрузить в GitHub с телефона
1. Создай новый пустой репозиторий на GitHub (например, `DynamicIslandCSharp`).
2. Распакуй архив и залей файлы **в корень репозитория** так, чтобы `DynamicIslandApp.csproj` лежал в корне, а workflow лежал по пути `.github/workflows/build-apk.yml`.
3. Перейди во вкладку **Actions** -> выбери **Build C# Android APK** -> нажми **Run workflow** (или залей файлы в ветку `main`).
4. После зелёной галочки открой запуск и внизу в разделе **Artifacts** скачай `DynamicIsland-APK`.
