namespace Shop;
// Три диагностических компонента варианта 18. Исправленные версии методов.
public static class RepairLogic
{
    // D1. Неизвестный и пустой логин должны давать null: запасной выбор
    // пользователя (?? users.FirstOrDefault()) удалён.
    public static TUser? Authenticate<TUser>(IEnumerable<TUser> users, string login)
        where TUser : class, IRegisteredUser
    {
        return users.FirstOrDefault(u => u.Login == login.Trim());
    }

    // D2. Переход между экранами не отменяет неподтверждённую заявку.
    // Очистка выполняется только отдельной командой «Отменить заявку».
    public static void Back<TLine>(ICollection<TLine> draft)
    {
        // Намеренно пусто: Back сохраняет строки заявки.
    }

    // D3. Категория и поиск применяются совместно (&&), внутри поиска
    // остаётся || по имени и описанию. Стоимость сравнивается как decimal,
    // при равенстве порядок задаёт Id.
    public static List<TItem> Catalog<TItem>(IEnumerable<TItem> items, string query,
        string category, bool descending) where TItem : ICatalogItem
    {
        query = query.Trim();
        var filtered = items.Where(p =>
            (category == "Все категории" || p.Category == category) &&
            (p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             p.Description.Contains(query, StringComparison.OrdinalIgnoreCase)));
        return descending
            ? filtered.OrderByDescending(p => p.DiscountPrice).ThenBy(p => p.Id).ToList()
            : filtered.OrderBy(p => p.DiscountPrice).ThenBy(p => p.Id).ToList();
    }
}
