var builder = WebApplication.CreateBuilder(args);

// MVC with Razor views: the web app only serves page shells and static files, while the data comes from the
// gateway through JavaScript.
builder.Services.AddControllersWithViews();

// Runtime compilation so .cshtml edits are picked up without a rebuild
builder.Services.AddRazorPages().AddRazorRuntimeCompilation();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    // In production show a friendly error page instead of exception details.
    app.UseExceptionHandler("/Home/Error");
    // Tell browsers to use HTTPS only for this site in future visits.
    app.UseHsts();
}

// Redirect HTTP to HTTPS when an HTTPS port is configured. With the HTTP-only local launch profile there is
// no HTTPS port, so this only logs a warning.
app.UseHttpsRedirection();
// Serve the JavaScript, CSS and images in wwwroot.
app.UseStaticFiles();

app.UseRouting();

// Conventional routing: /Doctors, /Reports and so on map to the controller of that name; the landing page is
// the default.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();