using BookStore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
var b=WebApplication.CreateBuilder(args);
b.Services.AddDbContext<StoreContext>(o=>o.UseMySQL(b.Configuration.GetConnectionString("Library")??throw new InvalidOperationException("Set ConnectionStrings:Library for MySQL first.")));
b.Services.AddIdentity<IdentityUser,IdentityRole>(o=>{o.Password.RequiredLength=12;o.Lockout.MaxFailedAccessAttempts=5;}).AddEntityFrameworkStores<StoreContext>();
b.Services.ConfigureApplicationCookie(o=>{o.LoginPath="/Login";o.AccessDeniedPath="/Denied";});
b.Services.AddRazorPages(o=>{o.Conventions.AuthorizeFolder("/");o.Conventions.AllowAnonymousToPage("/Login");o.Conventions.AllowAnonymousToPage("/Denied");});
b.Services.Configure<SecurityStampValidatorOptions>(o=>o.ValidationInterval=TimeSpan.Zero);
var app=b.Build();
using(var scope=app.Services.CreateScope()){
 var sp=scope.ServiceProvider;var db=sp.GetRequiredService<StoreContext>(); await db.Database.EnsureCreatedAsync();
 var roles=sp.GetRequiredService<RoleManager<IdentityRole>>();var users=sp.GetRequiredService<UserManager<IdentityUser>>();
 static void Check(IdentityResult res){if(!res.Succeeded)throw new InvalidOperationException(string.Join(", ",res.Errors.Select(e=>e.Code)));}
 foreach(var role in new[]{"Reader","Librarian","Admin"})if(!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new(role)));
 if(!(await users.GetUsersInRoleAsync("Admin")).Any()){
 var key=b.Configuration["BootstrapPassword"]??throw new InvalidOperationException("Set BootstrapPassword for first launch");
 var u=await users.FindByNameAsync("admin"); if(u==null){u=new(){UserName="admin"};Check(await users.CreateAsync(u,key));}
 Check(await users.AddToRoleAsync(u,"Admin"));}
 if(b.Configuration["DemoPassword"] is { Length: >0 } pw){if(pw==b.Configuration["BootstrapPassword"])throw new InvalidOperationException("Use distinct passwords.");await Demo.Initialize(db,users,pw,app.Environment.ContentRootPath);}
}
 
app.UseHttpsRedirection();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRazorPages();app.Run();