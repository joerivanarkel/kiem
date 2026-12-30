using Microsoft.Extensions.DependencyInjection;

namespace Kiem.UI.Services;

public static class Setup
{
    /// <summary>Registers the shared UI. The host adds its own <see cref="IGarden"/> and <see cref="IDevice"/>.</summary>
    public static IServiceCollection AddKiemUi(this IServiceCollection services) => services.AddScoped<Dialogs>();
}
