using System.IO;
using System.Text.Json;

namespace Shop;

// Регистрация нового пользователя в локальном JSON-стенде.
// Модель входа прежняя: логин + ФИО, без пароля.
public static class RegistrationService
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string Validate(StoreData data, string login, string fullName)
    {
        var normalizedLogin = login.Trim();
        if (normalizedLogin.Length == 0)
            return "Поле «Логин»: введите логин.";
        if (normalizedLogin.Length < 3 || normalizedLogin.Length > 32)
            return "Поле «Логин»: длина должна быть от 3 до 32 символов.";
        if (normalizedLogin.Any(char.IsWhiteSpace))
            return "Поле «Логин»: пробелы не допускаются.";
        if (!normalizedLogin.All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '_' or '-'))
            return "Поле «Логин»: используйте буквы, цифры, точку, дефис или подчёркивание.";
        if (data.Users.Any(u => u.Login == normalizedLogin))
            return "Поле «Логин»: такой логин уже зарегистрирован.";

        var normalizedName = NormalizeFullName(fullName);
        if (normalizedName.Length == 0)
            return "Поле «ФИО»: введите фамилию и имя.";
        if (normalizedName.Length < 3 || normalizedName.Length > 100)
            return "Поле «ФИО»: длина должна быть от 3 до 100 символов.";
        if (!normalizedName.Any(char.IsLetter))
            return "Поле «ФИО»: используйте буквы.";
        if (normalizedName.Any(char.IsControl))
            return "Поле «ФИО»: недопустимые символы.";

        return "";
    }

    // Сначала проверяется копия данных, затем она атомарно записывается в рабочий
    // файл. Только после успешной записи новый пользователь появляется в data.Users.
    public static bool TryRegister(StoreData data, string dataPath, string login, string fullName,
        out User? user, out string error)
    {
        user = null;
        error = Validate(data, login, fullName);
        if (error.Length > 0)
            return false;

        var candidate = JsonSerializer.Deserialize<StoreData>(JsonSerializer.Serialize(data))!;
        var created = new User
        {
            Login = login.Trim(),
            FullName = NormalizeFullName(fullName)
        };
        candidate.Users.Add(created);

        try
        {
            File.WriteAllText(dataPath + ".tmp", JsonSerializer.Serialize(candidate, Json));
            File.Move(dataPath + ".tmp", dataPath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = "Не удалось сохранить регистрацию. Проверьте доступ к рабочей папке. " + ex.Message;
            return false;
        }

        data.Users = candidate.Users;
        user = created;
        return true;
    }

    private static string NormalizeFullName(string fullName) =>
        string.Join(" ", fullName.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
