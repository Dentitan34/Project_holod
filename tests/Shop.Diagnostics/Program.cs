using System.Text;
using System.Text.Json;
using Shop;

namespace Shop.Diagnostics;

// Диагностический стенд варианта 18. Запускается без WPF и печатает
// доказательства «до → причина → после» для D1–D3, проверяет готовую
// операцию OrderService и дополнительный сценарий «пустой поиск с категорией».
internal static class Program
{
    private static int passed;
    private static int failed;

    private static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("Диагностический стенд ПМ.04, вариант 18");
        Console.WriteLine("Обслуживание холодильного оборудования");
        Console.WriteLine(new string('=', 74));

        var dataPath = Path.Combine(AppContext.BaseDirectory, "data.json");
        var data = JsonSerializer.Deserialize<StoreData>(File.ReadAllText(dataPath))
                   ?? throw new InvalidDataException("Не удалось прочитать data.json.");
        // Приложение делает это в RefreshCatalog перед каждым отбором.
        foreach (var product in data.Products)
            product.DiscountPrice = decimal.Round(product.Price, 2);

        CheckInitialData(data);
        CheckD1(data);
        CheckRegistration(data);
        CheckD2(data);
        CheckD3(data);
        CheckEmptySearchScenario(data);
        CheckOrderOperation(data);
        CheckReusableContract();

        Console.WriteLine(new string('=', 74));
        Console.WriteLine($"Итог: успешно {passed}, с ошибкой {failed}.");
        return failed == 0 ? 0 : 1;
    }

    private static void CheckInitialData(StoreData data)
    {
        Section("Исходные данные варианта 18");
        Check("Название области", data.Subject == "Обслуживание холодильного оборудования", data.Subject);
        Check("Пользователи: client и buyer",
            string.Join(", ", data.Users.Select(u => u.Login)) == "client, buyer",
            string.Join(", ", data.Users.Select(u => $"{u.Login} = {u.FullName}")));
        Check("Пять позиций P1–P5",
            string.Join(", ", data.Products.Select(p => p.Id)) == "P1, P2, P3, P4, P5",
            string.Join(", ", data.Products.Select(p => $"{p.Id} {p.Name} / {p.Category} / {p.Price:F2}")));
        Check("История заявок пуста", data.Orders.Count == 0, $"Orders = {data.Orders.Count}");
        Check("P1: R134a = 5, R290 = 3",
            data.Products.Single(p => p.Id == "P1").Stock["R134a"] == 5 &&
            data.Products.Single(p => p.Id == "P1").Stock["R290"] == 3);
        Check("Исполнения заданы строковыми ключами R134a/R290",
            data.Products.All(p => p.Stock.ContainsKey("R134a") && p.Stock.ContainsKey("R290")));
    }

    private static void CheckD1(StoreData data)
    {
        Section("D1. Вход: неизвестный и пустой логин");
        var sourceNobody = SourceRepairLogic.Authenticate(data.Users, "nobody");
        Check("ДО: nobody ошибочно получает первого пользователя",
            sourceNobody?.Login == "client", sourceNobody is null ? "null" : $"{sourceNobody.Login} = {sourceNobody.FullName}");
        var sourceEmpty = SourceRepairLogic.Authenticate(data.Users, "   ");
        Check("ДО: пустой логин ошибочно получает первого пользователя",
            sourceEmpty?.Login == "client", sourceEmpty is null ? "null" : sourceEmpty.Login);

        var fixedNobody = RepairLogic.Authenticate(data.Users, "nobody");
        Check("ПОСЛЕ: nobody отклонён", fixedNobody is null, fixedNobody?.Login ?? "null");
        var fixedEmpty = RepairLogic.Authenticate(data.Users, "   ");
        Check("ПОСЛЕ: пустой логин отклонён", fixedEmpty is null, fixedEmpty?.Login ?? "null");

        var client = RepairLogic.Authenticate(data.Users, "client");
        Check("ПОСЛЕ: client получает своё ФИО",
            client?.FullName == "Иванов Иван Иванович", client?.FullName ?? "null");
        var buyer = RepairLogic.Authenticate(data.Users, "buyer");
        Check("ПОСЛЕ: buyer получает другое ФИО",
            buyer?.FullName == "Петрова Анна Сергеевна", buyer?.FullName ?? "null");
        var trimmed = RepairLogic.Authenticate(data.Users, "  client  ");
        Check("ПОСЛЕ: крайние пробелы удаляются", trimmed?.Login == "client", trimmed?.Login ?? "null");
        var wrongCase = RepairLogic.Authenticate(data.Users, "CLIENT");
        Check("ПОСЛЕ: регистр логина учитывается", wrongCase is null, wrongCase?.Login ?? "null");
    }

    private static void CheckRegistration(StoreData data)
    {
        Section("Регистрация нового пользователя");
        var registrationData = Clone(data);
        var directory = Path.Combine(Path.GetTempPath(), "shop-registration-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var dataPath = Path.Combine(directory, "work-data.json");
        try
        {
            var registered = RegistrationService.TryRegister(registrationData, dataPath, "  master  ",
                "  Сидоров   Пётр  Ильич ", out var user, out var error);
            Check("Регистрация master выполнена", registered, error);
            Check("Логин нормализован", user?.Login == "master", user?.Login ?? "null");
            Check("ФИО нормализовано", user?.FullName == "Сидоров Пётр Ильич", user?.FullName ?? "null");
            Check("Новый пользователь добавлен в Users",
                registrationData.Users.Any(u => u.Login == "master"), $"Users = {registrationData.Users.Count}");

            var saved = JsonSerializer.Deserialize<StoreData>(File.ReadAllText(dataPath))!;
            Check("Пользователь сохранён в рабочий JSON",
                saved.Users.Any(u => u.Login == "master" && u.FullName == "Сидоров Пётр Ильич"),
                string.Join(", ", saved.Users.Select(u => u.Login)));
            Check("Новый пользователь проходит вход",
                RepairLogic.Authenticate(registrationData.Users, "master")?.FullName == "Сидоров Пётр Ильич");

            var duplicate = RegistrationService.TryRegister(registrationData, dataPath, "master",
                "Другой Пользователь", out _, out var duplicateError);
            Check("Повторный логин отклонён",
                !duplicate && duplicateError.Contains("уже зарегистрирован"), duplicateError);
            Check("Дубликат не добавлен",
                registrationData.Users.Count(u => u.Login == "master") == 1,
                $"Users = {registrationData.Users.Count}");

            var existing = RegistrationService.Validate(registrationData, "client", "Кто-то Другой");
            Check("Существующий логин client занят", existing.Contains("уже зарегистрирован"), existing);

            foreach (var invalidLogin in new[] { "", "  ", "ab", "a b", "user!" })
            {
                var invalid = RegistrationService.TryRegister(registrationData, dataPath, invalidLogin,
                    "Тестовый Пользователь", out _, out var invalidError);
                Check($"Отклонён логин «{invalidLogin}»", !invalid && invalidError.Length > 0, invalidError);
            }

            var emptyName = RegistrationService.TryRegister(registrationData, dataPath, "validlogin", "   ",
                out _, out var nameError);
            Check("Пустое ФИО отклонено", !emptyName && nameError.Contains("ФИО"), nameError);

            var usersBefore = registrationData.Users.Count;
            var badPath = Path.Combine(directory, "missing", "work-data.json");
            var failed = RegistrationService.TryRegister(registrationData, badPath, "faileduser",
                "Тестовый Пользователь", out _, out var saveError);
            Check("Отказ записи не добавляет пользователя",
                !failed && registrationData.Users.Count == usersBefore,
                $"Users = {registrationData.Users.Count}, было {usersBefore}");
            Check("Отказ записи сообщает об ошибке", saveError.Contains("Не удалось сохранить"), saveError);

            var orderData = Clone(registrationData);
            var newUser = orderData.Users.Single(u => u.Login == "master");
            var cart = new List<CartLine>
            {
                new() { ProductId = "P4", Name = "Датчик оттайки", Size = "R290", Quantity = 1, Price = 90 }
            };
            var orderError = OrderService.Commit(orderData, newUser, cart,
                new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Local));
            Check("Новый пользователь может подтвердить заявку",
                orderError == "" && orderData.Orders.Count == 1 && orderData.Orders[0].Login == "master",
                orderError);

            var evidence = Path.Combine(AppContext.BaseDirectory, "registered-work-data.json");
            File.Copy(dataPath, evidence, true);
            Console.WriteLine($"  [INFO] Пример данных после регистрации: {evidence}");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static void CheckD2(StoreData data)
    {
        Section("D2. Возврат к каталогу с неподтверждённой заявкой");
        var draft = NewDraft();
        SourceRepairLogic.Back(draft);
        Check("ДО: Back очищает заявку", draft.Count == 0, $"строк = {draft.Count}");

        draft = NewDraft();
        var before = string.Join("; ", draft.Select(x => $"{x.ProductId}/{x.Size}/{x.Quantity}"));
        RepairLogic.Back(draft);
        var after = string.Join("; ", draft.Select(x => $"{x.ProductId}/{x.Size}/{x.Quantity}"));
        Check("ПОСЛЕ: Back сохраняет строку P1/R134a/1", draft.Count == 1 && before == after,
            $"до: {before}; после: {after}");

        var stockBefore = data.Products.Single(p => p.Id == "P1").Stock["R134a"];
        draft.Clear();
        var stockAfter = data.Products.Single(p => p.Id == "P1").Stock["R134a"];
        Check("ПОСЛЕ: отдельная отмена очищает заявку и не меняет Stock",
            draft.Count == 0 && stockBefore == stockAfter, $"Stock R134a = {stockAfter}");
    }

    private static void CheckD3(StoreData data)
    {
        Section("D3. Совместный отбор и числовой порядок");
        var sourceJoint = SourceRepairLogic.Catalog(data.Products, "сервисный", "Холодильные узлы", false);
        Check("ДО: запрос и категория объединены через OR",
            Ids(sourceJoint) == "P1, P2, P5, P3", Ids(sourceJoint));
        var fixedJoint = RepairLogic.Catalog(data.Products, "сервисный", "Холодильные узлы", false);
        Check("ПОСЛЕ: только P1 и P5 (категория И поиск)",
            Ids(fixedJoint) == "P1, P5", Ids(fixedJoint));

        var sourceAsc = SourceRepairLogic.Catalog(data.Products, "", "Все категории", false);
        Check("ДО: строковая сортировка по возрастанию",
            Ids(sourceAsc) == "P1, P2, P5, P3, P4", Ids(sourceAsc));
        var fixedAsc = RepairLogic.Catalog(data.Products, "", "Все категории", false);
        Check("ПОСЛЕ: decimal-сортировка по возрастанию: 90, 200, 1000, 1000, 1000",
            Ids(fixedAsc) == "P4, P3, P1, P2, P5", Ids(fixedAsc));
        var fixedDesc = RepairLogic.Catalog(data.Products, "", "Все категории", true);
        Check("ПОСЛЕ: убывание, равенство 1000 разрешается по Id",
            Ids(fixedDesc) == "P1, P2, P5, P3, P4", Ids(fixedDesc));

        var descriptionOnly = RepairLogic.Catalog(data.Products, "диагностики", "Все категории", false);
        Check("ПОСЛЕ: поиск только по описанию",
            Ids(descriptionOnly) == "P3, P1, P5", Ids(descriptionOnly));
        var noMatch = RepairLogic.Catalog(data.Products, "нет-такого-слова", "Все категории", false);
        Check("ПОСЛЕ: нет совпадений — пустой список", noMatch.Count == 0, $"элементов = {noMatch.Count}");
    }

    private static void CheckEmptySearchScenario(StoreData data)
    {
        Section("Дополнительный сценарий 18. Пустой поиск с категорией");
        var source = SourceRepairLogic.Catalog(data.Products, "   ", "Холодильные узлы", false);
        Check("ДО: пустой поиск OR-условием пропускает все пять позиций",
            Ids(source) == "P1, P2, P5, P3, P4", Ids(source));

        var fixedColdAsc = RepairLogic.Catalog(data.Products, "   ", "Холодильные узлы", false);
        Check("ПОСЛЕ: «Холодильные узлы» по возрастанию — только P1, P2, P5",
            Ids(fixedColdAsc) == "P1, P2, P5", Ids(fixedColdAsc));
        var fixedColdDesc = RepairLogic.Catalog(data.Products, "   ", "Холодильные узлы", true);
        Check("ПОСЛЕ: «Холодильные узлы» по убыванию — направление сохранено",
            Ids(fixedColdDesc) == "P1, P2, P5", Ids(fixedColdDesc));

        var fixedRegAsc = RepairLogic.Catalog(data.Products, "   ", "Регуляторы", false);
        Check("ПОСЛЕ: «Регуляторы» по возрастанию — P4 (90), P3 (200)",
            Ids(fixedRegAsc) == "P4, P3", Ids(fixedRegAsc));
        var fixedRegDesc = RepairLogic.Catalog(data.Products, "   ", "Регуляторы", true);
        Check("ПОСЛЕ: «Регуляторы» по убыванию — P3 (200), P4 (90)",
            Ids(fixedRegDesc) == "P3, P4", Ids(fixedRegDesc));

        var allAsc = RepairLogic.Catalog(data.Products, "     ", "Все категории", false);
        Check("ПОСЛЕ: пробелы равны пустому запросу, общий порядок не сброшен",
            Ids(allAsc) == "P4, P3, P1, P2, P5", Ids(allAsc));
    }

    private static void CheckOrderOperation(StoreData data)
    {
        Section("Готовая операция OrderService и отказ ввода");
        var p1 = data.Products.Single(p => p.Id == "P1");
        var p3 = data.Products.Single(p => p.Id == "P3");
        var client = data.Users.Single(u => u.Login == "client");
        var cart = new List<CartLine>();

        foreach (var invalid in new[] { "0", "-1", "abc", "1,5", "99999999999999999999", "", "   " })
        {
            var error = OrderService.ValidateQuantity(p1, "R134a", invalid, cart);
            Check($"Отклонено количество «{invalid}»", error != "", error);
            var recovery = OrderService.ValidateQuantity(p1, "R134a", "1", cart);
            Check($"  после отказа значение 1 принимается", recovery == "", recovery);
        }

        Check("Добавление 3 при остатке 5 разрешено",
            OrderService.ValidateQuantity(p1, "R134a", "3", cart) == "");
        cart.Add(new CartLine
        {
            ProductId = p1.Id, Name = p1.Name, Size = "R134a", Quantity = 3, Price = p1.DiscountPrice
        });

        var rejected = OrderService.ValidateQuantity(p1, "R134a", "3", cart);
        Check("Повторные 3 при уже добавленных 3 отклонены (3 + 3 > 5)", rejected != "", rejected);
        Check("Отказ сохранил первую строку и выбор исполнения",
            cart.Count == 1 && cart[0].Size == "R134a" && cart[0].Quantity == 3,
            cart.Count == 1 ? $"строк = {cart.Count}, {cart[0].Size} = {cart[0].Quantity}" : $"строк = {cart.Count}");
        Check("Отказ не изменил Stock", p1.Stock["R134a"] == 5, $"R134a = {p1.Stock["R134a"]}");

        Check("Исправление поля на 2 принимается",
            OrderService.ValidateQuantity(p1, "R134a", "2", cart) == "");
        cart.Add(new CartLine
        {
            ProductId = p1.Id, Name = p1.Name, Size = "R134a", Quantity = 2, Price = p1.DiscountPrice
        });
        Check("Две строки дают общее количество 5", cart.Sum(x => x.Quantity) == 5,
            string.Join(" + ", cart.Select(x => x.Quantity)));

        var candidate = Clone(data);
        var confirmCart = new List<CartLine>
        {
            new() { ProductId = "P1", Name = p1.Name, Size = "R134a", Quantity = 2, Price = 1000 },
            new() { ProductId = "P3", Name = p3.Name, Size = "R134a", Quantity = 1, Price = 200 }
        };
        var date = new DateTime(2026, 11, 21, 10, 30, 0, DateTimeKind.Local);
        var commitError = OrderService.Commit(candidate, client, confirmCart, date);
        Check("Подтверждение 2 × P1/R134a + 1 × P3/R134a выполнено", commitError == "", commitError);
        var order = candidate.Orders.FirstOrDefault();
        Check("Заявка сохранила пользователя, дату и две строки",
            candidate.Orders.Count == 1 &&
            order?.Login == "client" &&
            order?.Date == date &&
            order?.Lines.Count == 2,
            order is null
                ? $"Orders = {candidate.Orders.Count}"
                : $"Orders = {candidate.Orders.Count}, Login = {order.Login}, Lines = {order.Lines.Count}");
        Check("P1: R134a = 3, R290 = 3",
            candidate.Products.Single(p => p.Id == "P1").Stock["R134a"] == 3 &&
            candidate.Products.Single(p => p.Id == "P1").Stock["R290"] == 3,
            $"R134a = {candidate.Products.Single(p => p.Id == "P1").Stock["R134a"]}, " +
            $"R290 = {candidate.Products.Single(p => p.Id == "P1").Stock["R290"]}");
        Check("P3: R134a = 1, R290 = 1",
            candidate.Products.Single(p => p.Id == "P3").Stock["R134a"] == 1 &&
            candidate.Products.Single(p => p.Id == "P3").Stock["R290"] == 1,
            $"R134a = {candidate.Products.Single(p => p.Id == "P3").Stock["R134a"]}, " +
            $"R290 = {candidate.Products.Single(p => p.Id == "P3").Stock["R290"]}");
        Check("После Commit рабочая заявка очищена", confirmCart.Count == 0, $"строк = {confirmCart.Count}");

        var saved = JsonSerializer.Serialize(candidate, new JsonSerializerOptions { WriteIndented = true });
        var evidencePath = Path.Combine(AppContext.BaseDirectory, "confirmed-work-data.json");
        File.WriteAllText(evidencePath, saved);
        Console.WriteLine($"  [INFO] Пример подтверждённых данных: {evidencePath}");
        var restored = JsonSerializer.Deserialize<StoreData>(saved)!;
        Check("Повторный запуск (JSON round-trip) видит заявку и остатки",
            restored.Orders.Count == 1 &&
            restored.Orders[0].Lines.Count == 2 &&
            restored.Products.Single(p => p.Id == "P1").Stock["R134a"] == 3,
            $"Orders = {restored.Orders.Count}, P1/R134a = {restored.Products.Single(p => p.Id == "P1").Stock["R134a"]}");

        var rejectedData = Clone(data);
        var tooMany = new List<CartLine>
        {
            new() { ProductId = "P1", Name = p1.Name, Size = "R134a", Quantity = 6, Price = 1000 }
        };
        var rejectCommit = OrderService.Commit(rejectedData, client, tooMany, date);
        Check("Commit отклоняет 6 при остатке 5", rejectCommit != "", rejectCommit);
        Check("Отказ Commit не создал заявку и не списал ресурсы",
            rejectedData.Orders.Count == 0 &&
            rejectedData.Products.Single(p => p.Id == "P1").Stock["R134a"] == 5 &&
            tooMany.Count == 1,
            $"Orders = {rejectedData.Orders.Count}, R134a = {rejectedData.Products.Single(p => p.Id == "P1").Stock["R134a"]}");
    }

    private static void CheckReusableContract()
    {
        Section("Контракт повторного использования: другая модель через адаптер");
        var adapted = new[]
        {
            new AdaptedItem { Code = "A1", Title = "Фильтр-осушитель", Note = "Сервисный узел", Group = "Контур", Cost = 700 },
            new AdaptedItem { Code = "A2", Title = "Вентилятор", Note = "Плановое обслуживание", Group = "Контур", Cost = 300 }
        };
        var result = RepairLogic.Catalog(adapted, "сервисный", "Контур", false);
        Check("RepairLogic.Catalog работает с чужими полями через ICatalogItem",
            result.Count == 1 && result[0].Id == "A1", Ids(result));
        Check("ComponentContracts.cs и RepairLogic.cs не зависят от StoreData",
            result.Count == 1 && result[0].DiscountPrice == 700, result.Count == 1 ? $"{result[0].DiscountPrice:F2}" : "");
    }

    private static List<CartLine> NewDraft() => new()
    {
        new CartLine
        {
            ProductId = "P1", Name = "Компрессорный модуль", Size = "R134a", Quantity = 1, Price = 1000
        }
    };

    private static StoreData Clone(StoreData data) =>
        JsonSerializer.Deserialize<StoreData>(JsonSerializer.Serialize(data))!;

    private static string Ids<T>(IEnumerable<T> items) where T : ICatalogItem =>
        string.Join(", ", items.Select(x => x.Id));

    private static void Section(string title)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        Console.WriteLine(new string('-', 74));
    }

    private static void Check(string name, bool ok, string? detail = null)
    {
        if (ok) passed++; else failed++;
        Console.WriteLine($"  [{(ok ? "OK" : "FAIL")}] {name}" + (detail is null ? "" : $" -> {detail}"));
    }

    private sealed class AdaptedItem : ICatalogItem
    {
        public string Code { get; init; } = "";
        public string Title { get; init; } = "";
        public string Note { get; init; } = "";
        public string Group { get; init; } = "";
        public decimal Cost { get; init; }
        public string Id => Code;
        public string Name => Title;
        public string Description => Note;
        public string Category => Group;
        public decimal DiscountPrice => Cost;
    }
}
