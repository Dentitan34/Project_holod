# Исходная дефектная версия RepairLogic

Файл `RepairLogic.source.cs.txt` — точная копия `RepairLogic.cs` из архива
`Shop-variant-18.zip` (папка `stands/Shop-source`). Расширение `.txt` выбрано,
чтобы файл не компилировался вместе с исправленным проектом.

## Как воспроизвести симптомы D1–D3 в интерфейсе

1. Сохраните текущий исправленный файл:

   ```powershell
   Copy-Item src\Shop\RepairLogic.cs src\Shop\RepairLogic.fixed.cs.bak
   ```

2. Замените его исходной версией:

   ```powershell
   Copy-Item docs\source\RepairLogic.source.cs.txt src\Shop\RepairLogic.cs -Force
   ```

3. Соберите и запустите приложение:

   ```powershell
   dotnet build Holod.sln
   run.cmd
   ```

4. Воспроизведите:
   - **D1** — войдите как `nobody`: приложение покажет ФИО первого пользователя
     и откроет поиск;
   - **D2** — войдите как `client`, добавьте P1/R134a/1, нажмите «Назад к
     каталогу» и откройте P5: строка заявки исчезнет;
   - **D3** — введите `сервисный`, выберите «Холодильные узлы»: появятся P1, P2,
     P3, P5, а стоимость 200 окажется после 1000.

5. Верните исправление:

   ```powershell
   Copy-Item src\Shop\RepairLogic.fixed.cs.bak src\Shop\RepairLogic.cs -Force
   Remove-Item src\Shop\RepairLogic.fixed.cs.bak
   dotnet build Holod.sln
   ```

Автоматическое сравнение «до/после» без замены файлов выполняет
`tests/Shop.Diagnostics`: в нём дефектная логика сохранена под именем
`SourceRepairLogic`.
