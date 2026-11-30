using System.Windows;

namespace Shop;

public partial class RegisterWindow : Window
{
    private readonly StoreData data;
    private readonly string dataPath;

    public User? RegisteredUser { get; private set; }

    public RegisterWindow(StoreData data, string dataPath)
    {
        InitializeComponent();
        this.data = data;
        this.dataPath = dataPath;
        Loaded += (_, _) => LoginBox.Focus();
    }

    private void Register_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (!RegistrationService.TryRegister(data, dataPath, LoginBox.Text, FullNameBox.Text,
                out var user, out var error))
        {
            ErrorText.Text = error;
            if (error.StartsWith("Поле «Логин»", StringComparison.Ordinal))
            {
                LoginBox.Focus();
                LoginBox.SelectAll();
            }
            else if (error.StartsWith("Поле «ФИО»", StringComparison.Ordinal))
            {
                FullNameBox.Focus();
                FullNameBox.SelectAll();
            }
            return;
        }

        RegisteredUser = user;
        DialogResult = true;
    }
}
