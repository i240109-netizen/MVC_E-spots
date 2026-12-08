// Ponto de entrada da aplicação: configura serviços, autenticação, autorização e rotas.
using e_sportsMVC.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

// Cria o construtor e regista o suporte para vistas MVC.
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

// Configura a autenticação através de cookies.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = "eSports.Auth";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// Exige uma sessão iniciada por predefinição nas páginas da aplicação.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Constrói a aplicação e carrega os dados iniciais.
var app = builder.Build();
DataBaseModel.StartData();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Ativa os componentes de segurança e encaminhamento HTTP.
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
