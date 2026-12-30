using Kiem.Core;
using Kiem.UI;
using Kiem.UI.Services;
using Kiem.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.Services.AddKiemUi()
    .AddSingleton(s => (IJSInProcessRuntime)s.GetRequiredService<IJSRuntime>())
    .AddSingleton<BrowserGarden>().AddSingleton<IGarden>(s => s.GetRequiredService<BrowserGarden>())
    .AddSingleton<IDevice, Browser>();

var host = builder.Build();
host.Services.GetRequiredService<BrowserGarden>().Start();
if (host.Services.GetRequiredService<BrowserGarden>().Damaged) _ = host.Services.GetRequiredService<Dialogs>().Tell(Texts.BackupTitle, Texts.DamagedData);
await host.RunAsync();
