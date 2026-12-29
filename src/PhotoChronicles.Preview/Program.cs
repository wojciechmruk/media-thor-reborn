using PhotoChronicles.Preview.Components;
using PhotoChronicles.UI;

// Podgląd UI w przeglądarce (renderowanie po stronie serwera). Nie zastępuje hosta Photino.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddPhotoChroniclesUi();

var app = builder.Build();

app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>();

app.Run();
