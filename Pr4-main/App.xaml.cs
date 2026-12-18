using PR3_WPF.Services;
using System.Windows;

namespace PR3_WPF;

public partial class App : Application
{
    public static ApiClient Api { get; } = new ApiClient();
}
