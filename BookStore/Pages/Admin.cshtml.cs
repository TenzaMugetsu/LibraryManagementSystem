using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace BookStore.Pages;
[Authorize(Roles="Admin")]public class AdminModel(UserManager<IdentityUser> users,StoreContext db):PageModel{
 public List<Audit> Events {get;set;}=[];
 public async Task OnGetAsync()=>Events=await db.Events.AsNoTracking().OrderByDescending(x=>x.Id).Take(100).ToListAsync();
 public async Task<IActionResult> OnPostAsync(string name,string? password,string role){if(role!="Reader"&&role!="Librarian"||string.IsNullOrWhiteSpace(name)){TempData["Msg"]="Неприпустима роль або ім’я";return RedirectToPage();}
 await using var tx=await db.Database.BeginTransactionAsync();
 var u=await users.FindByNameAsync(name);IdentityResult r;
 if(u==null){if(string.IsNullOrWhiteSpace(password)){TempData["Msg"]="Укажіть початковий пароль";return RedirectToPage();}u=new(){UserName=name};r=await users.CreateAsync(u,password);if(!r.Succeeded)return Fail(r);}
 var old=await users.GetRolesAsync(u);if(old.Contains("Admin")){TempData["Msg"]="Захищений обліковий запис";return RedirectToPage();}
 r=await users.RemoveFromRolesAsync(u,old);if(!r.Succeeded)return Fail(r);r=await users.AddToRoleAsync(u,role);if(!r.Succeeded)return Fail(r);
 r=await users.UpdateSecurityStampAsync(u);if(!r.Succeeded)return Fail(r);
 db.Events.Add(new(){Actor=User.FindFirstValue(ClaimTypes.NameIdentifier)!,Event=$"account.role {u.Id} {role}"});await db.SaveChangesAsync();await tx.CommitAsync();TempData["Msg"]="Обліковий запис збережено";return RedirectToPage();}
 IActionResult Fail(IdentityResult r){TempData["Msg"]=string.Join(", ",r.Errors.Select(x=>x.Code));return RedirectToPage();}}
