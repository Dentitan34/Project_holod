namespace Shop;

// Исходная (дефектная) версия RepairLogic из stands/Shop-source.
// Класс переименован только для диагностического стенда: в самом приложении
// используется исправленный RepairLogic.cs. Этот файл не входит в WPF-проект.
public static class SourceRepairLogic
{
    public static TUser? Authenticate<TUser>(IEnumerable<TUser> users, string login)
        where TUser : class, IRegisteredUser
    {
        // D1: при отсутствии совпадения подставляется первый пользователь.
        return users.FirstOrDefault(u => u.Login == login.Trim()) ?? users.FirstOrDefault();
    }

    public static void Back<TLine>(ICollection<TLine> draft)
    {
        // D2: возврат к каталогу очищает неподтверждённую заявку.
        draft.Clear();
    }

    public static List<TItem> Catalog<TItem>(IEnumerable<TItem> items, string query,
        string category, bool descending) where TItem : ICatalogItem
    {
        query = query.Trim();
        // D3: категория и поиск объединены через ||; стоимость сравнивается как строка.
        var filtered = items.Where(p =>
            (category == "Все категории" || p.Category == category) ||
            (p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             p.Description.Contains(query, StringComparison.OrdinalIgnoreCase)));
        return descending
            ? filtered.OrderByDescending(p => p.DiscountPrice.ToString()).ThenBy(p => p.Id).ToList()
            : filtered.OrderBy(p => p.DiscountPrice.ToString()).ThenBy(p => p.Id).ToList();
    }
}
