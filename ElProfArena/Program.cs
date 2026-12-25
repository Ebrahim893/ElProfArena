using ElProfArena.Data;
using ElProfArena.Hubs;
using ElProfArena.Models;
using ElProfArena.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Database ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// ---------- Identity ----------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // مطابقة لشرط الواجهة الحالي: 8 حروف على الأقل بس
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;

    options.User.RequireUniqueEmail = true;

    options.SignIn.RequireConfirmedAccount = false;
    options.SignIn.RequireConfirmedEmail = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromSeconds(15);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/Login";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;
});

// ---------- Antiforgery (عشان نبعت الـ token كـ header مع طلبات fetch) ----------
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});
builder.Services.AddScoped<ElProfArena.Services.IAppEmailSender, ElProfArena.Services.GmailEmailSender>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<ElProfArena.Services.MatchmakingQueueService>();
builder.Services.AddScoped<BingoGridService>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

builder.Services.AddRazorPages(options =>
{
    // أي صفحة جوه Areas/Admin محمية تلقائيًا - محدش يدخلها غير اللي معاه رول Admin
    options.Conventions.AuthorizeAreaFolder("Admin", "/", "AdminOnly");
});

var app = builder.Build();
using (var warmupScope = app.Services.CreateScope())
{
    var warmup = warmupScope.ServiceProvider.GetRequiredService<ElProfArena.Services.BingoGridService>();
    _ = warmup.WarmupAsync();
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.MapHub<ElProfArena.Hubs.MatchmakingHub>("/hubs/matchmaking");
app.MapHub<ElProfArena.Hubs.CatchPlayerHub>("/hubs/catchplayer");
app.MapHub<ElProfArena.Hubs.BingoHub>("/hubs/bingo");

app.Run();