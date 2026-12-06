using Flashcards.Web.Components;
using Flashcards.Web.Data;
using Flashcards.Web.Factories;
using Flashcards.Web.Services;
using Flashcards.Web.Strategies;

var builder = WebApplication.CreateBuilder(args);

// ── Factory Method: register one Concrete Creator per card type ──────────
// FlashcardService receives all of them as IEnumerable<CardCreator>.
// To add a new card type: write the product + creator, then add ONE line here.
builder.Services.AddSingleton<CardCreator, BasicCardCreator>();
builder.Services.AddSingleton<CardCreator, MultipleChoiceCardCreator>();
builder.Services.AddSingleton<CardCreator, TrueFalseCardCreator>();

// ── Strategy: register every study-order algorithm ───────────────────────
// The Study page receives all of them as IEnumerable<IStudyOrderStrategy> and
// lists them in its "Order" dropdown. The first one registered is the default.
// To add a new order: write one class that implements IStudyOrderStrategy, add ONE line here.
builder.Services.AddSingleton<IStudyOrderStrategy, ShuffleStrategy>(_ => new ShuffleStrategy());
builder.Services.AddSingleton<IStudyOrderStrategy, InOrderStrategy>();
builder.Services.AddSingleton<IStudyOrderStrategy, HardestFirstStrategy>();
builder.Services.AddSingleton<IStudyOrderStrategy, NeedsReviewFirstStrategy>();

// ── Storage: JSON files in %LOCALAPPDATA%\FlashcardsFinal ────────────────
// (Can be changed with the "DataDirectory" setting, e.g. to keep demo data separate.)
var dataDir = builder.Configuration["DataDirectory"] ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlashcardsFinal");
builder.Services.AddSingleton(new JsonDataStore(dataDir));

// One shared service instance for the whole app (DI lifetime, not the Singleton pattern).
builder.Services.AddSingleton<FlashcardService>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
